using System;
using System.Collections.Generic;
using System.Linq;
using HsbgKifu.Cards;
using HsbgKifu.Model;

namespace HsbgKifu.Capture;

/// <summary>BLOCK_START の情報（Python 参照実装 recon_patch.py の Block）。</summary>
internal sealed class HiddenBlock
{
    public string Type { get; init; } = "";
    public int Source { get; init; }
    public string CardId { get; init; } = "";
    public string? TriggerKeyword { get; init; }
}

/// <summary>
/// 戦闘開始時のスナップショットを、戦闘中の観測で補正する（Python 参照実装 recon_patch.py の TurnPatcher の移植）。
/// 相手盤面に隠れているエンチャント（トリガーで明らかになるもの）、ネリーの船、ロック・アンド・ロード、
/// 合体した自動機械・カニのデスラトル数を、戦闘中の召喚とタグの変化から数え直す。
/// </summary>
internal sealed class HiddenCombatPatcher
{
    private static readonly Dictionary<string, string> SpecialEnchants = new(StringComparer.Ordinal)
    {
        ["BG26_354"] = "BG26_354e",
        ["BG26_354_G"] = "BG26_354e",
        ["BG34_Giant_321"] = "BG26_354e",
        ["BG34_142"] = "BG34_142e",
        ["BG34_142_G"] = "BG34_142e",
        ["BG34_143"] = "BG34_143e",
        ["BG35_MagicItem_754"] = "BG35_MagicItem_754e",
    };

    private static readonly HashSet<string> CopiesDeathrattles = new(StringComparer.Ordinal)
    {
        "TB_BaconShop_HP_105t", "TB_BaconShop_HP_105t_SKIN_A",
        "BG21_HERO_030_Buddy", "BG34_Giant_599", "BG31_999",
    };

    private const string Kangors = "BGS_012";
    private const string NelliesEnchantment = "BACON_FAKE_NelliesShip_Enchantment";

    private sealed class AutoEntry
    {
        public AutoEntry(int sourceId, int triggerMult) { SourceId = sourceId; TriggerMult = triggerMult; }
        public int SourceId { get; }
        public int TriggerMult { get; }
        public List<int> Ids { get; } = new();
    }

    private sealed class CrabEntry
    {
        public CrabEntry(int sourceId, int triggerMult) { SourceId = sourceId; TriggerMult = triggerMult; }
        public int SourceId { get; }
        public int TriggerMult { get; }
        public List<bool> Flags { get; } = new();
    }

    private readonly HiddenState _g;
    private readonly HiddenTurn _snap;
    private readonly List<HiddenBlock> _blockStack;
    private readonly HiddenSnapshotBuilder _builder;
    private readonly CardDb _cards;
    private readonly List<AutoEntry> _pendingAuto = new();
    private readonly Dictionary<int, int> _autoFirings = new();
    private bool _autoFlag;
    private readonly List<CrabEntry> _pendingCrab = new();
    private bool _crabFlag;

    public HiddenCombatPatcher(HiddenState state, HiddenTurn snapshot, List<HiddenBlock> blockStack, CardDb cards)
    {
        _g = state;
        _snap = snapshot;
        _blockStack = blockStack;
        _cards = cards;
        _builder = new HiddenSnapshotBuilder(state, cards);
    }

    // ---------------------------------------------------------------- helpers

    private HiddenSide Side(bool human) => human ? _snap.Human : _snap.Opponent;

    private static HiddenMinion? FindBoard(HiddenSide side, int eid)
    {
        foreach (var m in side.Board)
            if (m.EntityId == eid) return m;
        return null;
    }

    private HiddenMinion? FindAnyBoard(int eid) => FindBoard(_snap.Human, eid) ?? FindBoard(_snap.Opponent, eid);

    private HiddenMinion? FindHand(int eid)
    {
        foreach (var side in new[] { _snap.Human, _snap.Opponent })
            foreach (var m in side.Hand)
                if (m.EntityId == eid) return m;
        return null;
    }

    private static void AttachBuff(HiddenMinion minion, string cardId, int s1, int s2)
    {
        minion.Buffs ??= new List<HiddenBuff>();
        minion.Buffs.Add(new HiddenBuff { Id = cardId, Attack = s1, Health = s2 });
    }

    private bool IsMechCard(string? cid) => _cards.IsMechanicalOrAll(cid);

    // ---------------------------------------------------------------- callbacks

    public void OnBlockEnd(HiddenBlock? block)
    {
        if (block == null) return;
        if (block.Type == "TRIGGER")
        {
            // バトルクライ / デスラトル元のエンチャントが明らかになる（相手の盤面だけ）
            if (SpecialEnchants.TryGetValue(block.CardId, out var enchId))
            {
                var src = _g.Get(block.Source);
                if (src != null && _g.IsControlledBy(src, _g.OppId))
                {
                    HiddenEntity? found = null;
                    foreach (var e in _g.Values)
                        if (e.CardId == enchId && e.GetTag(HiddenTags.Attached) == src.Id && e.GetTag(HiddenTags.Creator) == src.Id)
                        {
                            found = e;
                            break;
                        }
                    if (found != null) UpdateMinionEnchantment(found, src.Id, false);
                }
            }
            // ロック・アンド・ロード（タヴィッシュの代替ヒーローパワー）
            if (block.CardId == "BG22_HERO_000p_Alt" && block.TriggerKeyword == "TRIGGER_VISUAL")
            {
                var src = _g.Get(block.Source);
                if (src != null)
                {
                    HiddenEntity? e9 = null;
                    foreach (var e in _g.Values)
                        if (e.GetTag(HiddenTags.CardType) == 4 && e.GetTag(HiddenTags.Creator) == src.Id
                            && (e.GetTag(HiddenTags.Zone) is 1 or 4))
                        {
                            e9 = e;
                            break;
                        }
                    if (e9 != null) UpdateLockAndLoad(e9, _g.IsControlledBy(src, _g.OppId));
                }
            }
            // ネリーの船
            if ((block.CardId is "BG34_Giant_074t" or "BG34_Giant_074t_G") && block.TriggerKeyword == "DEATHRATTLE")
            {
                var src = _g.Get(block.Source);
                if (src != null)
                {
                    var arr = new List<int>();
                    foreach (var x in _g.Values)
                        if (x.GetTag(HiddenTags.CardType) == 4 && x.GetTag(HiddenTags.Creator) == src.Id
                            && (x.GetTag(HiddenTags.Zone) is 1 or 6))
                            arr.Add(_cards.DbfIdOfCard(!string.IsNullOrEmpty(x.CardId) ? x.CardId : x.LatestId()));
                    if (arr.Count > 0) UpdateNellies(arr, src.Id, _g.IsControlledBy(src, _g.LocalId));
                }
            }
        }
    }

    private void UpdateMinionEnchantment(HiddenEntity ench, int attachedTo, bool isPlayerMinion)
    {
        var minion = FindBoard(Side(isPlayerMinion), attachedTo);
        if (minion == null || minion.Updated) return;
        var lid = ench.LatestId();
        if (lid == null) return;
        var c = _cards.ByCardId(lid);
        if (c != null && c.Type == HearthDb.Enums.CardType.ENCHANTMENT && HiddenCardData.EnchantmentIds.Contains(lid))
        {
            AttachBuff(minion, lid, ench.GetTag(HiddenTags.Script1), ench.GetTag(HiddenTags.Script2));
            minion.Updated = true;
        }
    }

    private void UpdateNellies(List<int> arr, int attachedTo, bool isPlayerMinion)
    {
        var minion = FindBoard(Side(isPlayerMinion), attachedTo);
        if (minion == null) return;
        var buffs = minion.Buffs ?? new List<HiddenBuff>();
        var existing = buffs.FirstOrDefault(b => b.Id == NelliesEnchantment);
        if (existing != null)
        {
            if (minion.Golden && existing.Health == 0 && arr.Count >= 2) existing.Health = arr[1];
            return;
        }
        if (HiddenCardData.EnchantmentIds.Contains(NelliesEnchantment))
        {
            AttachBuff(minion, NelliesEnchantment, arr.Count >= 1 ? arr[0] : 0, arr.Count >= 2 ? arr[1] : 0);
            minion.Updated = true;
        }
    }

    private void UpdateLockAndLoad(HiddenEntity attachedEntity, bool isOpponent)
    {
        if (!isOpponent) return;
        var creatorId = attachedEntity.GetTag(HiddenTags.Creator);
        var powers = _snap.Opponent.Powers ?? new List<HiddenPower>();
        HiddenPower? hp = null;
        foreach (var p in powers)
            if (p.Card == "BG22_HERO_000p_Alt" && p.EntityId == creatorId) { hp = p; break; }
        if (hp == null)
            foreach (var p in powers)
                if (p.Card == "BG22_HERO_000p_Alt") { hp = p; break; }
        if (hp == null) return;
        if (!hp.AttachedMinion && hp.Data3 == 0)
        {
            var att = _g.GetAttached(attachedEntity.Id, _g.AttachedIndex());
            var entry = _builder.GetMinion(attachedEntity, att, true, false);
            _snap.Opponent.Owed ??= new List<HiddenMinion>();
            _snap.Opponent.Owed.Add(entry);
            hp.AttachedMinion = true;
        }
    }

    // ---------------------------------------------------------------- observations

    private HiddenBlock? CurrentBlock => _blockStack.Count > 0 ? _blockStack[^1] : null;

    private int ExtraDeathrattles(HiddenEntity src)
    {
        var controller = src.GetTag(HiddenTags.Controller);
        var pe = _g.PlayerEntity(controller);
        return pe?.GetTag(HiddenTags.ExtraDeathrattles) ?? 0;
    }

    public void OnFullEntity(int eid, string name, bool created)
    {
        if (!created) return;
        var block = CurrentBlock;
        if (block == null || block.Type != "TRIGGER" || block.TriggerKeyword != "DEATHRATTLE") return;
        var src = _g.Get(block.Source);
        if (src == null || !_g.IsMinion(src)) return;
        if (name is "BG_TTN_401" or "BG_TTN_401_G")
        {
            var race = src.GetTag(HiddenTags.CardRace);
            var cardId = !string.IsNullOrEmpty(src.CardId) ? src.CardId : src.LatestId();
            if (!((race == 17 || race == 26) || IsMechCard(cardId))) return;
            if (src.GetTag(HiddenTags.Zone) != 4) return;
            var extra = ExtraDeathrattles(src);
            ObserveMagnetizedAuto(block.Source, extra, eid);
        }
        else if (name is "BG27_004t2" or "BG27_004_Gt2")
        {
            if (src.GetTag(HiddenTags.Zone) != 4) return;
            var extra = ExtraDeathrattles(src);
            ObserveCrab(block.Source, extra, name == "BG27_004_Gt2");
        }
    }

    private void ObserveMagnetizedAuto(int sourceId, int extra, int summonedId)
    {
        var entry = _pendingAuto.FirstOrDefault(e => e.SourceId == sourceId);
        if (entry == null)
        {
            entry = new AutoEntry(sourceId, 1 + extra);
            _pendingAuto.Add(entry);
        }
        entry.Ids.Add(summonedId);
        _autoFlag = true;
    }

    private void ObserveCrab(int sourceId, int extra, bool isGolden)
    {
        var entry = _pendingCrab.FirstOrDefault(e => e.SourceId == sourceId);
        if (entry == null)
        {
            entry = new CrabEntry(sourceId, 1 + extra);
            _pendingCrab.Add(entry);
        }
        entry.Flags.Add(isGolden);
        _crabFlag = true;
    }

    public void OnSubSpellStart(string guid, int sourceId)
    {
        if (!guid.StartsWith("ReuseFX_Mech_OverrideSpawn_Gears_Super", StringComparison.Ordinal)) return;
        var block = CurrentBlock;
        if (block == null || block.Type != "TRIGGER" || block.TriggerKeyword != "DEATHRATTLE") return;
        var src = _g.Get(sourceId);
        if (src == null || !_g.IsMinion(src)) return;
        if (src.GetTag(HiddenTags.Zone) is not (1 or 4)) return;
        _autoFirings[sourceId] = _autoFirings.GetValueOrDefault(sourceId) + 1;
        _autoFlag = true;
    }

    public void OnTagChange(int eid, int tag, int prev, int val, bool changed)
    {
        if (!changed) return;
        if (tag == 39)
        {
            if (val > 0 && _g.Contains(val))
            {
                if (_autoFlag) FlushAuto();
                if (_crabFlag) FlushCrab();
            }
        }
        else if (tag == HiddenTags.Zone && prev == 1 && val == 4)
        {
            var e = _g.Get(eid);
            if (e != null && _g.IsMinion(e) && _autoFlag) FlushAuto();
        }
    }

    public void OnEnd()
    {
        if (_autoFlag) FlushAuto();
        if (_crabFlag) FlushCrab();
    }

    // ---------------------------------------------------------------- reconciliation

    private void FlushAuto()
    {
        _autoFlag = false;
        if (_pendingAuto.Count == 0)
        {
            _autoFirings.Clear();
            return;
        }
        var items = new List<AutoEntry>(_pendingAuto);
        _pendingAuto.Clear();
        foreach (var it in items) ReconcileAuto(it.SourceId, it.TriggerMult, it.Ids);
        _autoFirings.Clear();
    }

    private void FlushCrab()
    {
        _crabFlag = false;
        if (_pendingCrab.Count == 0) return;
        var items = new List<CrabEntry>(_pendingCrab);
        _pendingCrab.Clear();
        foreach (var it in items) ReconcileCrab(it.SourceId, it.TriggerMult, it.Flags);
    }

    private static int TDiv(int a, int b)
    {
        if (b == 0) return 0;
        var q = Math.Abs(a) / Math.Abs(b);
        return (a >= 0) == (b > 0) ? q : -q;
    }

    private bool ReconcileAuto(int sourceId, int triggerMult, List<int> summonedIds)
    {
        var minion = FindAnyBoard(sourceId);
        var srcEnt = _g.Get(sourceId);
        if (minion == null && srcEnt != null && srcEnt.HasTag(HiddenTags.CopiedFromEntityId))
        {
            var handCardId = srcEnt.GetTag(HiddenTags.CopiedFromEntityId);
            minion = FindHand(handCardId);
        }
        if (minion == null || minion.Updated) return false;
        if (CopiesDeathrattles.Contains(minion.Id) || minion.Id == Kangors) return false;
        var lst = new List<bool>();
        foreach (var sid in summonedIds)
        {
            var e = _g.Get(sid);
            if (e != null && !e.HasTag(HiddenTags.CopiedFromEntityId))
                lst.Add(e.CardId == "BG_TTN_401_G");
        }
        var num = 1;
        if (srcEnt != null)
        {
            var controller = srcEnt.GetTag(HiddenTags.Controller);
            var pe = _g.PlayerEntity(controller);
            if (pe != null) num += pe.GetTag(HiddenTags.ExtraDeathrattles);
        }
        var num2 = triggerMult > num ? 1 : 0;
        triggerMult = num;
        var observed = _autoFirings.GetValueOrDefault(sourceId);
        var num3 = TDiv(observed - num2, triggerMult);
        var val = TDiv(lst.Count - num2, triggerMult);
        var m = Math.Max(val, num3);
        var list2 = m > 0 ? lst.Take(m).ToList() : new List<bool>();
        while (list2.Count < num3 && lst.Count > 0) list2.Add(lst[^1]);
        var buffs = minion.Buffs ?? new List<HiddenBuff>();
        var num4 = buffs.Count(b => b.Id == "BG32_172e");
        var num5 = buffs.Count(b => b.Id == "BG32_172_Ge");
        if (minion.Id is "BG32_172" or "BG32_172_G")
        {
            var golden = minion.Golden;
            var flag = !golden && srcEnt != null && srcEnt.HasTag(HiddenTags.Premium);
            if (golden || flag) num5 += 1;
            else num4 += 1;
        }
        for (var i = 0; i < num4; i++)
        {
            var idx = list2.IndexOf(false);
            if (idx < 0) break;
            list2.RemoveAt(idx);
        }
        for (var i = 0; i < num5; i++)
        {
            var idx = list2.IndexOf(true);
            if (idx < 0) break;
            list2.RemoveAt(idx);
        }
        var drs = minion.Deathrattles != null ? new List<string>(minion.Deathrattles) : new List<string>();
        var autoIndices = new List<int>();
        for (var i = 0; i < drs.Count; i++)
            if (drs[i] is "BG32_172" or "BG32_172_G") autoIndices.Add(i);
        if (list2.Count <= autoIndices.Count) return false;
        var index = autoIndices.Count > 0 ? autoIndices[0] : drs.Count;
        for (var i = autoIndices.Count - 1; i >= 0; i--) drs.RemoveAt(autoIndices[i]);
        var insert = list2.Select(b => b ? "BG32_172_G" : "BG32_172").ToList();
        drs.InsertRange(index, insert);
        minion.Deathrattles = drs;
        minion.Updated = true;
        return true;
    }

    private bool ReconcileCrab(int sourceId, int triggerMult, List<bool> flags)
    {
        var minion = FindAnyBoard(sourceId);
        if (minion == null || minion.Updated) return false;
        if (CopiesDeathrattles.Contains(minion.Id)) return false;
        var take = triggerMult != 0 ? TDiv(flags.Count, triggerMult) : 0;
        var lst = take > 0 ? flags.Take(take).ToList() : new List<bool>();
        var drs = minion.Deathrattles != null ? new List<string>(minion.Deathrattles) : new List<string>();
        var crabIndices = new List<int>();
        for (var i = 0; i < drs.Count; i++)
            if (drs[i] is "BG27_004t2" or "BG27_004_Gt2") crabIndices.Add(i);
        if (lst.Count <= crabIndices.Count) return false;
        var index = crabIndices.Count > 0 ? crabIndices[0] : drs.Count;
        for (var i = crabIndices.Count - 1; i >= 0; i--) drs.RemoveAt(crabIndices[i]);
        var insert = lst.Select(b => b ? "BG27_004_Gt2" : "BG27_004t2").ToList();
        drs.InsertRange(index, insert);
        minion.Deathrattles = drs;
        minion.Updated = true;
        return true;
    }
}
