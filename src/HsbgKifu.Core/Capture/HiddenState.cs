using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using HearthDb.Enums;
using HsbgKifu.Cards;
using HsbgKifu.Model;

namespace HsbgKifu.Capture;

/// <summary>隠れた状態の再構築で使うタグ番号（Python 参照実装 recon_state.py の TAGS と同じ値）。</summary>
internal static class HiddenTags
{
    public const int PlayerId = 30;
    public const int Controller = 50;
    public const int LettuceController = 1653;
    public const int Zone = 49;
    public const int ZonePosition = 263;
    public const int FakeZone = 1702;
    public const int FakeZonePosition = 1703;
    public const int CardType = 202;
    public const int CardRace = 200;
    public const int Atk = 47;
    public const int Health = 45;
    public const int Damage = 44;
    public const int Premium = 12;
    public const int Taunt = 190;
    public const int DivineShield = 194;
    public const int Poisonous = 363;
    public const int Venomous = 2853;
    public const int Windfury = 189;
    public const int MegaWindfury = 1207;
    public const int Stealth = 191;
    public const int Reborn = 1085;
    public const int KeywordResilient = 4983;
    public const int Script1 = 2;
    public const int Script2 = 3;
    public const int Script3 = 2889;
    public const int Script4 = 2919;
    public const int ScriptEntity1 = 4;
    public const int Attached = 40;
    public const int Creator = 313;
    public const int CreatorDbid = 1284;
    public const int CopiedFromEntityId = 1565;
    public const int ModularPart1 = 471;
    public const int ModularPart2 = 472;
    public const int Magnetic = 849;
    public const int Exhausted = 43;
    public const int HeroPowerActivated = 1398;
    public const int ImmuneWhileAttacking = 373;
    public const int StartOfCombat = 1531;
    public const int TriggerVisual = 32;
    public const int Secret = 219;
    public const int Quest = 462;
    public const int Questline = 1725;
    public const int SideQuest = 1192;
    public const int Objective = 2311;
    public const int QuestRewardDbid = 1089;
    public const int QuestProgress = 534;
    public const int QuestProgressTotal = 535;
    public const int EvolutionCardId = 2519;
    public const int OverwriteAtk = 4906;
    public const int OverwriteHealth = 4907;
    public const int DummyPlayer = 1349;
    public const int Turn = 20;

    public const int ExtraDeathrattles = 1131;
    public const int MagicItemFlag = 3224;
    public const int BaconTrinket = 3407;
    public const int BaconGlobalAnomalyDbid = 2897;

    // プレイヤーの「この対戦中」カウンタ
    public const int TotalDamageTaken = 1853;
    public const int Battlecry = 3873;
    public const int ElementalPlay = 2878;
    public const int ElementalExtraAtk = 4002;
    public const int ElementalExtraHp = 4001;
    public const int BloodGemAtk = 1844;
    public const int BloodGemHp = 2827;
    public const int TavernSpell = 3088;
    public const int TavernSpellAtk = 3989;
    public const int TavernSpellHp = 3990;
    public const int Magnetize = 3670;
    public const int GoldenPlayed = 4799;
    public const int TastyLobster = 4803;
    public const int Deathrattle = 4639;
    public const int Discard = 4768;
    public const int VolumizerAtk = 4468;
    public const int VolumizerHp = 4469;
    public const int SpellsPlayed = 1780;
    public const int ResourcesSpent = 418;
}

/// <summary>
/// 隠れた状態のための Entity。Python 参照実装の Entity と同じく、タグは変わったものだけを持つ
/// （<see cref="ContainsTag"/> は Python の <c>tag in entity.tags</c> と同じ意味）。
/// </summary>
internal sealed class HiddenEntity
{
    public HiddenEntity(int id) => Id = id;

    public int Id { get; }
    /// <summary>HDT の Entity.CardId に当たる（Python の entity.card_id）。</summary>
    public string? CardId { get; set; }
    /// <summary>最後の SHOW_ENTITY / CHANGE_ENTITY の CardID（Python の entity.latest_card_id）。</summary>
    public string? LatestCardId { get; set; }
    public Dictionary<int, int> Tags { get; } = new();
    /// <summary>ZONE が最後に変わったときのターン番号（Python の entity.turn）。</summary>
    public int Turn { get; set; }

    public int GetTag(int tag) => Tags.TryGetValue(tag, out var v) ? v : 0;
    public bool HasTag(int tag) => GetTag(tag) > 0;
    public bool ContainsTag(int tag) => Tags.ContainsKey(tag);
    public string? LatestId() => LatestCardId ?? CardId;
}

/// <summary>
/// 隠れた状態のゲームの状態。Python 参照実装の GameState と同じ読み方をする
/// （HIDE_ENTITY は無視し、同じ値の上書きは何もしない。Entity の並びは現れた順）。
/// </summary>
internal sealed class HiddenState
{
    private readonly Dictionary<int, HiddenEntity> _byId = new();
    private readonly List<HiddenEntity> _order = new();

    public int? GameEid { get; set; }
    public int? LocalId { get; set; }
    public int? OppId { get; set; }
    public Dictionary<int, int> PlayerEntities { get; } = new();
    public Dictionary<int, int> OppHandMap { get; set; } = new();

    public IEnumerable<HiddenEntity> Values => _order;

    public void Reset()
    {
        _byId.Clear();
        _order.Clear();
        GameEid = null;
        LocalId = null;
        OppId = null;
        PlayerEntities.Clear();
        OppHandMap = new Dictionary<int, int>();
    }

    public bool Contains(int eid) => _byId.ContainsKey(eid);

    public HiddenEntity? Get(int eid) => _byId.TryGetValue(eid, out var e) ? e : null;

    public HiddenEntity Ensure(int eid)
    {
        if (_byId.TryGetValue(eid, out var e)) return e;
        e = new HiddenEntity(eid);
        _byId[eid] = e;
        _order.Add(e);
        return e;
    }

    public int TurnNumber()
    {
        if (GameEid is not { } gid || Get(gid) is not { } ge) return 0;
        return (ge.GetTag(HiddenTags.Turn) + 1) / 2;
    }

    /// <summary>Python の set_tag。変わったら true と前の値を返す。</summary>
    public (int Prev, bool Changed) SetTag(int eid, int tag, int value)
    {
        var e = Ensure(eid);
        var cur = e.GetTag(tag);
        if (value == cur) return (cur, false);
        var prev = cur;
        e.Tags[tag] = value;
        if (tag == HiddenTags.Zone)
        {
            if (eid > 3) e.Turn = TurnNumber();
            if (prev == 6 && value == 1 && e.GetTag(HiddenTags.Controller) == OppId)
            {
                var copied = e.GetTag(HiddenTags.CopiedFromEntityId);
                if (copied > 0 && Get(copied) is { } src && IsInZone(src, 3) && string.IsNullOrEmpty(src.CardId))
                    OppHandMap[copied] = eid;
            }
        }
        return (prev, true);
    }

    public bool IsInZone(HiddenEntity e, int zone)
    {
        var fz = e.GetTag(HiddenTags.FakeZone);
        if (fz > 0) return fz == zone;
        return e.GetTag(HiddenTags.Zone) == zone;
    }

    public bool IsMinion(HiddenEntity e) => e.GetTag(HiddenTags.CardType) == 4;
    public bool IsHeroPower(HiddenEntity e) => e.GetTag(HiddenTags.CardType) == 10;

    public bool IsControlledBy(HiddenEntity e, int? pid)
    {
        var tc = e.GetTag(HiddenTags.LettuceController);
        if (tc > 0) return tc == pid;
        if (e.Tags.ContainsKey(HiddenTags.Controller)) return e.GetTag(HiddenTags.Controller) == pid;
        return false;
    }

    public List<HiddenEntity> PlayerEntitiesOf(int? pid) => _order.Where(e => IsControlledBy(e, pid)).ToList();
    public List<HiddenEntity> Board(int? pid) => _order.Where(e => IsControlledBy(e, pid) && IsInZone(e, 1)).ToList();
    public List<HiddenEntity> Hand(int? pid) => _order.Where(e => IsControlledBy(e, pid) && IsInZone(e, 3)).ToList();
    public List<HiddenEntity> Secrets(int? pid) => _order.Where(e => IsControlledBy(e, pid) && IsInZone(e, 7) && e.HasTag(HiddenTags.Secret)).ToList();
    public List<HiddenEntity> Quests(int? pid) => _order.Where(e => IsControlledBy(e, pid) && IsInZone(e, 7)
        && (e.HasTag(HiddenTags.Quest) || e.HasTag(HiddenTags.Questline) || e.HasTag(HiddenTags.SideQuest))).ToList();
    public List<HiddenEntity> Objectives(int? pid) => _order.Where(e => IsControlledBy(e, pid) && IsInZone(e, 7) && e.HasTag(HiddenTags.Objective)).ToList();
    public List<HiddenEntity> QuestRewards(int? pid) => _order.Where(e => IsControlledBy(e, pid) && IsInZone(e, 1) && e.GetTag(HiddenTags.CardType) == 40).ToList();
    public List<HiddenEntity> SetAside(int? pid) => _order.Where(e => IsControlledBy(e, pid) && IsInZone(e, 6)).ToList();
    public HiddenEntity? PlayerEntity(int? pid) => _order.FirstOrDefault(e => e.HasTag(HiddenTags.PlayerId) && e.GetTag(HiddenTags.PlayerId) == pid);

    public Dictionary<int, List<HiddenEntity>> AttachedIndex()
    {
        var idx = new Dictionary<int, List<HiddenEntity>>();
        foreach (var e in _order)
        {
            var t = e.GetTag(HiddenTags.Attached);
            if (t != 0)
            {
                if (!idx.TryGetValue(t, out var list)) idx[t] = list = new List<HiddenEntity>();
                list.Add(e);
            }
        }
        return idx;
    }

    public List<HiddenEntity> GetAttached(int entityId, Dictionary<int, List<HiddenEntity>>? attIndex = null)
    {
        attIndex ??= AttachedIndex();
        var owner = Get(entityId);
        var ownerMinionInPlay = owner != null && IsMinion(owner) && IsInZone(owner, 1);
        var result = new List<HiddenEntity>();
        if (!attIndex.TryGetValue(entityId, out var list)) return result;
        foreach (var e in list)
            if (IsInZone(e, 1) || IsInZone(e, 6) || (IsInZone(e, 4) && !ownerMinionInPlay)) result.Add(e);
        return result;
    }

    private static readonly Regex NonAlnum = new("[^a-z0-9]", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static string? ResolveDeathrattleToken(string tok)
    {
        var dot = tok.LastIndexOf('.');
        if (dot < 0) return null;
        var cls = tok[..dot];
        var kind = tok[(dot + 1)..];
        var norm = NonAlnum.Replace(cls.ToLowerInvariant(), "");
        var golden = kind is "GoldenDeathrattle" or "CrabGolden";
        if (norm == "autoassembler")
        {
            if (kind == "GoldenDeathrattle") return "BG32_172_G";
            if (kind == "Deathrattle") return "BG32_172";
            return null;
        }
        if (norm == "replicatingmenace") return golden ? "TB_BaconUps_032" : "BG_BOT_312";
        if (norm == "genericdeathrattles")
        {
            if (kind is "Crab" or "CrabGolden" or "Deathrattle" or "GoldenDeathrattle")
                return golden ? "BG27_004_Gt" : "BG27_004t";
            if (kind == "Plants") return "BG37_Giant_900";
            if (kind == "SneedHeroPower") return "BG21_HERO_030p";
            if (kind == "EarthInvocationDeathrattle") return "BG22_HERO_001p_t1_s";
        }
        if (norm == "brukaninvocationdeathrattles")
        {
            return kind switch
            {
                "1" => "BG22_HERO_001p_t1",
                "2" => "BG22_HERO_001p_t2",
                "3" => "BG22_HERO_001p_t3",
                "4" => "BG22_HERO_001p_t4",
                _ => null,
            };
        }
        if (norm == "scallywag") return golden ? "BG30_119_G" : "BG30_119";
        if (norm == "leapfrogger") return golden ? "BG21_000_G" : "BG21_000";
        if (norm == "rustytrident") return "BG30_MagicItem_917";
        if (norm == "hoggybank") return "BG30_MagicItem_411";
        if (norm == "jarredfrostling") return "BG30_MagicItem_952";
        return null;
    }
}

/// <summary>
/// 戦闘開始時の隠れた状態を作る（Python 参照実装 recon_state.py の SnapshotBuilder の移植）。
/// </summary>
internal sealed class HiddenSnapshotBuilder
{
    private static readonly HashSet<string> CleaveCards = new(StringComparer.Ordinal)
    {
        "BG_LOOT_078", "BG_GVG_113", "BG26_817", "BG31_HERO_811t10", "BG34_Treasure_994", "BG34_Giant_680",
    };
    private static readonly HashSet<string> WarpgateGoldenCards = new(StringComparer.Ordinal)
    {
        "BG31_HERO_802pt", "BG31_HERO_802pt1", "BG31_HERO_802pt4", "BG31_HERO_802pt5", "BG31_HERO_802pt7",
    };
    private static readonly HashSet<string> NoImmuneMinionCards = new(StringComparer.Ordinal)
    {
        "BG24_004", "BG31_HERO_811t8", "BG34_Treasure_990",
    };
    private static readonly Dictionary<string, string[]> GiftKeywords = new(StringComparer.Ordinal)
    {
        ["BG36_MidGameEffect_000t60e"] = new[] { "immune_attacking" },
        ["BG36_MidGameEffect_000t69e"] = new[] { "venomous" },
        ["BG36_MidGameEffect_000t79e"] = new[] { "stealth" },
        ["BG36_MidGameEffect_000t12e"] = new[] { "reborn" },
        ["BG36_MidGameEffect_000t13e"] = new[] { "divine_shield", "windfury" },
    };
    private static readonly HashSet<string> EnchantmentIds = HiddenCardData.EnchantmentIds;

    private readonly HiddenState _g;
    private readonly CardDb _cards;
    private readonly Dictionary<int, List<HiddenEntity>> _attIndex;

    public HiddenSnapshotBuilder(HiddenState state, CardDb cards)
    {
        _g = state;
        _cards = cards;
        _attIndex = state.AttachedIndex();
    }

    private int LatestCardDbf(HiddenEntity e) => _cards.DbfIdOfCard(e.LatestId());

    private bool LatestCardTypeIs(HiddenEntity e, CardType type)
    {
        var c = _cards.ByCardId(e.LatestId());
        return c != null && c.Type == type;
    }

    private string CreateFromCardId(string? text) => _cards.CanonicalCardId(text);

    private static HiddenBuff MakeEnchantment(string cardId, int s1 = 0, int s2 = 0) =>
        new() { Id = cardId, Attack = s1, Health = s2 };

    private bool IsMinionCard(string? cid)
    {
        var c = _cards.ByCardId(cid);
        return c != null && c.Type == CardType.MINION;
    }

    private HiddenMinion? GetMinionReferencedByEnchantment(HiddenEntity ench, bool player, bool allEntities)
    {
        HiddenMinion? MinionFromEntityId(int rid)
        {
            if (rid <= 0 || _g.Get(rid) is not { } v) return null;
            if (!_g.IsMinion(v)) return null;
            var attached = _g.GetAttached(rid, _attIndex).Where(x => x.Id != ench.Id).ToList();
            return GetMinion(v, attached, allEntities, player);
        }

        var m = MinionFromEntityId(ench.GetTag(HiddenTags.ScriptEntity1));
        if (m != null) return m;
        var cardId = ench.CardId;
        if (cardId is "BG37_Giant_825e" or "BG37_Giant_825_Ge")
            return MinionFromEntityId(ench.GetTag(HiddenTags.Script1));
        var tag = ench.GetTag(HiddenTags.Script1);
        if (cardId == "BG37_321e") tag = ench.GetTag(HiddenTags.Script2);
        var cid = _cards.CardIdOfDbf(tag);
        if (string.IsNullOrEmpty(cid) || !IsMinionCard(cid)) return null;
        return new HiddenMinion { Id = CreateFromCardId(cid) };
    }

    public HiddenMinion GetMinion(HiddenEntity entity, List<HiddenEntity> attachedList, bool allEntities, bool player)
    {
        var g = _g;
        var latest = entity.LatestId();
        var text = latest ?? "Unknown";
        var baseId = CreateFromCardId(text);
        var primaryRace = entity.GetTag(HiddenTags.CardRace);
        var golden = entity.HasTag(HiddenTags.Premium) && !WarpgateGoldenCards.Contains(text);
        var d207 = LatestCardDbf(entity);
        var t471 = entity.GetTag(HiddenTags.ModularPart1);
        var t472 = entity.GetTag(HiddenTags.ModularPart2);
        string? modularId = null;
        if (t471 > 0 && t472 > 0 && (t471 == d207 || t472 == d207))
        {
            var other = t471 == d207 ? t472 : t471;
            var otherCid = _cards.CardIdOfDbf(other);
            if (!string.IsNullOrEmpty(otherCid)) modularId = CreateFromCardId(otherCid);
        }

        var s1 = entity.GetTag(HiddenTags.Script1);
        var s2 = entity.GetTag(HiddenTags.Script2);
        var s3 = entity.GetTag(HiddenTags.Script3);
        var s4 = entity.GetTag(HiddenTags.Script4);
        if (!player && baseId == "BG34_Giant_332" && entity.ContainsTag(HiddenTags.TriggerVisual) && entity.GetTag(HiddenTags.TriggerVisual) == 0)
            s1 = 0;

        var buffs = new List<HiddenBuff>();
        var deathrattles = new List<string>();
        foreach (var a in attachedList)
        {
            var cid = a.CardId;
            if (cid == "BG_BOT_312e") deathrattles.Add("ReplicatingMenace.Deathrattle");
            else if (cid == "TB_BaconUps_032e") deathrattles.Add("ReplicatingMenace.GoldenDeathrattle");
            else if (cid is "BG33_807e" or "BG33_807_Ge") { }
            else if (cid == "UNG_999t2e") deathrattles.Add("GenericDeathrattles.Plants");
            else if (cid == "BG21_HERO_030pe") deathrattles.Add("GenericDeathrattles.SneedHeroPower");
            else if (cid == "BG22_HERO_001p_t1e") deathrattles.Add("GenericDeathrattles.EarthInvocationDeathrattle");
            else if (cid == "BG27_004e") deathrattles.Add("GenericDeathrattles.Crab");
            else if (cid == "BG27_004_Ge") deathrattles.Add("GenericDeathrattles.CrabGolden");
            else if (cid is "BG22_HERO_001_Buddy_e1" or "BG22_HERO_001_Buddy_e2" or "BG22_HERO_001_Buddy_e3" or "BG22_HERO_001_Buddy_e4")
                deathrattles.Add("BrukanInvocationDeathrattles." + cid![^1]);
            else if (cid == "TB_BaconShop_HP_069e") { }
            else if (cid == "BG30_119e") deathrattles.Add("Scallywag.Deathrattle");
            else if (cid == "BG30_119_Ge") deathrattles.Add("Scallywag.GoldenDeathrattle");
            else if (cid == "BG21_000e") deathrattles.Add("Leapfrogger.Deathrattle");
            else if (cid == "BG21_000_Ge") deathrattles.Add("Leapfrogger.GoldenDeathrattle");
            else if (cid == "BG30_MagicItem_917e") deathrattles.Add("RustyTrident.Deathrattle");
            else if (cid == "BG30_MagicItem_411e") deathrattles.Add("HoggyBank.Deathrattle");
            else if (cid == "BG30_MagicItem_952e") deathrattles.Add("JarredFrostling.Deathrattle");
            else if (cid == "BG20_GEMe2") { }
            else if (cid == "BG36_MidGameEffect_000t15e")
            {
                if (EnchantmentIds.Contains("BG36_MidGameEffect_000t15e"))
                    buffs.Add(MakeEnchantment("BG36_MidGameEffect_000t15e", entity.GetTag(HiddenTags.DivineShield), 0));
            }
            else if (cid == "BG31_176e2")
            {
                var sib = attachedList.FirstOrDefault(x => x.CardId is "BG31_176e" or "BG31_176_Ge");
                if (sib != null && EnchantmentIds.Contains("BG31_176e2"))
                    buffs.Add(MakeEnchantment("BG31_176e2", sib.GetTag(HiddenTags.Script1), sib.GetTag(HiddenTags.Script2)));
            }
            else if (cid == "BG30_MagicItem_995e")
            {
                var lastId = attachedList.Where(x => x.CardId == "BG30_MagicItem_995e").Max(x => x.Id);
                var flag = attachedList.Any(x => x.GetTag(HiddenTags.MagicItemFlag) > 0 && x.Id > lastId);
                if (a.Id == lastId && !flag && EnchantmentIds.Contains("BG30_MagicItem_995e"))
                    buffs.Add(MakeEnchantment("BG30_MagicItem_995e", 0, 0));
            }
            else if (cid == "BG30_MagicItem_962e")
            {
                if (!buffs.Any(b => b.Id == "BG30_MagicItem_962e") && EnchantmentIds.Contains("BG30_MagicItem_962e"))
                    buffs.Add(MakeEnchantment("BG30_MagicItem_962e", 0, 0));
            }
            else if (cid is "BG37_321e" or "BG37_Giant_825e" or "BG37_Giant_825_Ge")
            {
                if (cid != null && EnchantmentIds.Contains(cid))
                {
                    var buff = MakeEnchantment(cid, 0, 0);
                    buff.Reflected = GetMinionReferencedByEnchantment(a, player, allEntities);
                    buffs.Add(buff);
                }
            }
            else if (cid == "BG26_055e")
            {
                var creatorDbf = a.GetTag(HiddenTags.CreatorDbid);
                var text2 = _cards.CardIdOfDbf(creatorDbf);
                var eid2 = "BG26_055e";
                if (text2 == "BG37_Giant_822") eid2 = "BACON_FAKE_TimewarpedNightmareInside";
                else if (!string.IsNullOrEmpty(text2) && _cards.NormalIdOf(text2) == "BG37_Giant_822") eid2 = "BACON_FAKE_TimewarpedNightmareInsideGolden";
                if (EnchantmentIds.Contains(eid2)) buffs.Add(MakeEnchantment(eid2, 0, 0));
            }
            else
            {
                var lid = a.LatestId();
                if (LatestCardTypeIs(a, CardType.ENCHANTMENT) && lid is not null && EnchantmentIds.Contains(lid))
                    buffs.Add(MakeEnchantment(lid, a.GetTag(HiddenTags.Script1), a.GetTag(HiddenTags.Script2)));
            }
        }

        // 攻撃中の機械は無敵（IMMUNE_WHILE_ATTACKING）
        if ((primaryRace == 17 || primaryRace == 26) && entity.HasTag(HiddenTags.ImmuneWhileAttacking)
            && !NoImmuneMinionCards.Contains(baseId)
            && !buffs.Any(b => b.Id == "BG36_MidGameEffect_000t60e")
            && EnchantmentIds.Contains("BG36_MidGameEffect_000t60e"))
            buffs.Add(MakeEnchantment("BG36_MidGameEffect_000t60e", 0, 0));

        // ネリーの船
        if ((entity.CardId is "BG34_Giant_074t" or "BG34_Giant_074t_G")
            && !buffs.Any(b => b.Id == "BACON_FAKE_NelliesShip_Enchantment"))
        {
            var lst = g.Values.Where(x => x.GetTag(HiddenTags.CardType) == 4 && x.GetTag(HiddenTags.Creator) == entity.Id)
                .OrderBy(x => x.Id).ToList();
            var count = lst.Count;
            var values = new List<int>();
            if (!golden && count >= 1) values.Add(_cards.DbfIdOfCard(lst[count - 1].CardId));
            else if (golden && count >= 5)
            {
                values.Add(_cards.DbfIdOfCard(lst[count - 5].CardId));
                values.Add(_cards.DbfIdOfCard(lst[count - 1].CardId));
            }
            if (values.Count > 0 && EnchantmentIds.Contains("BACON_FAKE_NelliesShip_Enchantment"))
                buffs.Add(MakeEnchantment("BACON_FAKE_NelliesShip_Enchantment", values[0], values.Count > 1 ? values[1] : 0));
        }

        if (attachedList.Any(a => a.HasTag(HiddenTags.Magnetic)))
        {
            if (primaryRace == 17 || primaryRace == 11 || primaryRace == 26)
            {
                if (allEntities)
                {
                    var magIds = new List<int>();
                    foreach (var a in attachedList)
                    {
                        if (!a.HasTag(HiddenTags.Magnetic)) continue;
                        var cid = a.GetTag(HiddenTags.Creator);
                        if (cid > 0 && cid != entity.Id && !magIds.Contains(cid)) magIds.Add(cid);
                    }
                    foreach (var mid in magIds)
                    {
                        if (!g.Contains(mid)) continue;
                        var n172 = g.Values.Count(x => x.GetTag(HiddenTags.Attached) == mid && x.CardId == "BG32_172e");
                        var ng172 = g.Values.Count(x => x.GetTag(HiddenTags.Attached) == mid && x.CardId == "BG32_172_Ge");
                        for (var i = 0; i < n172; i++) deathrattles.Add("AutoAssembler.Deathrattle");
                        for (var i = 0; i < ng172; i++) deathrattles.Add("AutoAssembler.GoldenDeathrattle");
                        var n900 = g.Values.Count(x => x.GetTag(HiddenTags.Attached) == mid && x.CardId == "BG37_900e");
                        for (var i = 0; i < n900; i++)
                            if (EnchantmentIds.Contains("BG37_900e")) buffs.Add(MakeEnchantment("BG37_900e", 0, 0));
                    }
                }
                if (allEntities)
                {
                    // サーフンサーフの合体モジュール
                    var modules = g.Values.Where(x => x.GetTag(HiddenTags.Script1) == entity.Id && x.HasTag(HiddenTags.Magnetic)
                        && LatestCardTypeIs(x, CardType.MINION)).OrderBy(x => x.Id).ToList();
                    foreach (var mod in modules)
                        foreach (var item in g.Values.Where(x => x.GetTag(HiddenTags.Attached) == mod.Id).OrderBy(x => x.Id))
                        {
                            if (item.CardId == "BG27_004e") deathrattles.Add("GenericDeathrattles.Crab");
                            else if (item.CardId == "BG27_004_Ge") deathrattles.Add("GenericDeathrattles.CrabGolden");
                        }
                    // 重ねた合体した自動機械
                    var d = new Dictionary<int, bool>();
                    foreach (var a in attachedList)
                    {
                        if (!a.HasTag(HiddenTags.Magnetic)) continue;
                        var cdbf = a.GetTag(HiddenTags.CreatorDbid);
                        var cfrom = _cards.CardIdOfDbf(cdbf);
                        if (cfrom is "BG32_172" or "BG32_172_G")
                        {
                            var val = cfrom == "BG32_172_G";
                            var creator = a.GetTag(HiddenTags.Creator);
                            if (creator > 0) d[creator] = val;
                        }
                    }
                    foreach (var x in g.Values)
                        if (x.GetTag(HiddenTags.Script1) == entity.Id && x.GetTag(HiddenTags.Zone) == 5 && (x.CardId is "BG32_172" or "BG32_172_G"))
                            d[x.Id] = x.CardId == "BG32_172_G";
                    if (d.Count > 0)
                    {
                        var num = attachedList.Count(a => a.CardId is "BG32_172e" or "BG32_172_Ge");
                        if (entity.CardId is "BG32_172" or "BG32_172_G") num += 1;
                        foreach (var key in d.Keys.OrderBy(k => k).Skip(num))
                            deathrattles.Add(d[key] ? "AutoAssembler.GoldenDeathrattle" : "AutoAssembler.Deathrattle");
                    }
                    // 合体モジュールに付いた悪夢の恵み
                    var magIds2 = new List<int>();
                    foreach (var a in attachedList)
                    {
                        if (!a.HasTag(HiddenTags.Magnetic)) continue;
                        var cid = a.GetTag(HiddenTags.Creator);
                        if (cid > 0 && cid != entity.Id && !magIds2.Contains(cid)) magIds2.Add(cid);
                    }
                    var stop = false;
                    foreach (var mid in magIds2)
                    {
                        if (stop) break;
                        foreach (var item in g.Values.Where(x => x.GetTag(HiddenTags.Attached) == mid).OrderBy(x => x.Id))
                        {
                            var icid = item.CardId;
                            if (icid is "BG36_MidGameEffect_000t16e" or "BG36_MidGameEffect_000t7e2" or "BG36_MidGameEffect_000t71e")
                            {
                                if (entity.GetTag(HiddenTags.StartOfCombat) == 0) { stop = true; break; }
                                if (icid != null && EnchantmentIds.Contains(icid)) buffs.Add(MakeEnchantment(icid, 0, 0));
                            }
                            else if (icid is "BG36_MidGameEffect_000te2" or "BG36_MidGameEffect_000t2e2" or "BG36_MidGameEffect_000t60e")
                            {
                                if (icid != null && EnchantmentIds.Contains(icid)) buffs.Add(MakeEnchantment(icid, 0, 0));
                            }
                        }
                    }
                }
            }
        }

        var kws = new List<string>();
        if (entity.HasTag(HiddenTags.Taunt)) kws.Add("taunt");
        if (entity.GetTag(HiddenTags.DivineShield) > 0) kws.Add("divine_shield");
        if (CleaveCards.Contains(baseId)) kws.Add("cleave");
        if (entity.HasTag(HiddenTags.Poisonous)) kws.Add("poisonous");
        if (entity.HasTag(HiddenTags.Venomous)) kws.Add("venomous");
        if (entity.HasTag(HiddenTags.Windfury)) kws.Add("windfury");
        if (entity.HasTag(HiddenTags.MegaWindfury)) kws.Add("mega_windfury");
        if (entity.HasTag(HiddenTags.Stealth)) kws.Add("stealth");
        if (entity.HasTag(HiddenTags.Reborn)) kws.Add("reborn");
        if (entity.HasTag(HiddenTags.KeywordResilient)) kws.Add("resilient");
        foreach (var b in buffs)
        {
            if (!GiftKeywords.TryGetValue(b.Id, out var gift)) continue;
            foreach (var kw in gift)
                if (!kws.Contains(kw)) kws.Add(kw);
        }

        var entry = new HiddenMinion
        {
            Id = baseId,
            Attack = entity.GetTag(HiddenTags.Atk),
            Health = entity.GetTag(HiddenTags.Health) - entity.GetTag(HiddenTags.Damage),
            Golden = golden,
            Keywords = kws,
        };
        if (buffs.Count > 0) entry.Buffs = buffs;
        if (s1 > 0 || s2 > 0 || s3 > 0 || s4 > 0) entry.Script = new[] { s1, s2, s3, s4, 0, 0 };
        if (modularId != null) entry.Modular = new HiddenModular { Id = modularId };
        if (deathrattles.Count > 0)
        {
            var dr = new List<string>();
            foreach (var tok in deathrattles)
            {
                var cid = HiddenState.ResolveDeathrattleToken(tok);
                if (cid != null) dr.Add(cid);
            }
            entry.Deathrattles = dr;
        }
        return entry;
    }

    public HiddenSide BuildSide(bool friendly)
    {
        var g = _g;
        var pid = friendly ? g.LocalId : g.OppId;
        var pEnt = g.PlayerEntity(pid);
        var side = new HiddenSide();

        // 手札
        var handEnts = g.Hand(pid).OrderBy(e => e.GetTag(HiddenTags.ZonePosition)).ToList();
        var hand = new List<HiddenMinion>();
        foreach (var he in handEnts)
        {
            if (friendly)
            {
                if (!g.IsMinion(he)) continue;
                var ent = GetMinion(he, g.GetAttached(he.Id, _attIndex), false, true);
                ent.EntityId = he.Id;
                hand.Add(ent);
            }
            else
            {
                var target = he;
                if (g.OppHandMap.TryGetValue(he.Id, out var mapped) && g.Get(mapped) is { } mappedEnt)
                    target = mappedEnt;
                if (g.IsMinion(target))
                {
                    var ent = GetMinion(target, g.GetAttached(target.Id, _attIndex), false, false);
                    ent.EntityId = target.Id;
                    hand.Add(ent);
                }
            }
        }
        side.Hand = hand;

        // 盤面
        var board = new List<HiddenMinion>();
        foreach (var be in g.Board(pid).Where(g.IsMinion).OrderBy(e => e.GetTag(HiddenTags.ZonePosition)))
        {
            var att = g.GetAttached(be.Id, _attIndex);
            var cardId = be.CardId;
            if ((cardId is "BG37_Giant_825" or "BG37_Giant_825_G")
                && !att.Any(x => x.CardId is "BG37_Giant_825e" or "BG37_Giant_825_Ge"))
            {
                var copied = be.GetTag(HiddenTags.CopiedFromEntityId);
                if (copied > 0)
                    att = att.Concat(g.GetAttached(copied, _attIndex).Where(x => x.CardId is "BG37_Giant_825e" or "BG37_Giant_825_Ge")).ToList();
            }
            var entry = GetMinion(be, att, true, friendly);
            entry.EntityId = be.Id;
            board.Add(entry);
        }
        side.Board = board;

        // 装着品（HDT の Player.Trinkets: BACON_TRINKET を持つ盤面の Entity）
        var trinkets = new List<HiddenTrinket>();
        foreach (var te in g.Board(pid).Where(e => e.HasTag(HiddenTags.BaconTrinket)).OrderBy(e => e.GetTag(HiddenTags.ZonePosition)))
        {
            trinkets.Add(new HiddenTrinket
            {
                Id = te.LatestId() ?? "",
                EntityId = te.Id,
            });
        }
        if (trinkets.Count > 0) side.Trinkets = trinkets;

        // ヒーローパワー
        var hps = g.Board(pid).Where(g.IsHeroPower).OrderBy(e => e.GetTag(3919)).Take(2).ToList();
        if (hps.Count > 0)
        {
            var powers = new List<HiddenPower>();
            var claimed = new HashSet<int>();
            var boardMinionIds = g.Board(pid).Where(e => g.IsMinion(e) && g.IsControlledBy(e, pid)).Select(e => e.Id).ToList();
            foreach (var hp in hps)
            {
                var data = hp.GetTag(HiddenTags.Script1);
                var data3 = hp.GetTag(HiddenTags.Script3);
                HiddenMinion? attached = null;
                if (hp.CardId is "BG25_HERO_103p" or "BGDUO_HERO_101p")
                {
                    var attachCard = hp.CardId == "BG25_HERO_103p" ? "BG25_HERO_103pe" : "BGDUO_HERO_101pe2";
                    var found = 0;
                    foreach (var x in g.PlayerEntitiesOf(pid))
                    {
                        if (x.CardId == attachCard && (!friendly || g.IsInZone(x, 1)))
                        {
                            var a = x.GetTag(HiddenTags.Attached);
                            if (boardMinionIds.Contains(a) && !claimed.Contains(a))
                            {
                                found = a;
                                break;
                            }
                        }
                    }
                    if (found > 0)
                    {
                        data = found;
                        claimed.Add(found);
                    }
                }
                if (hp.CardId == "BG22_HERO_000p_Alt")
                {
                    var attachedEid = hp.GetTag(HiddenTags.ScriptEntity1);
                    HiddenEntity? ent = null;
                    foreach (var x in g.SetAside(pid))
                        if (x.Id == attachedEid) { ent = x; break; }
                    if (ent != null)
                        attached = GetMinion(ent, g.GetAttached(attachedEid, _attIndex), true, friendly);
                    else
                    {
                        var curTurn = g.TurnNumber();
                        HiddenEntity? ent2 = null;
                        foreach (var x in g.Values)
                            if (x.GetTag(HiddenTags.CardType) == 4 && x.GetTag(HiddenTags.Creator) == hp.Id && x.Turn == curTurn
                                && (x.GetTag(HiddenTags.Zone) is 1 or 4 or 5))
                            {
                                ent2 = x;
                                break;
                            }
                        if (ent2 != null)
                        {
                            if (ent2.GetTag(HiddenTags.Zone) == 5) data3 = _cards.DbfIdOfCard(ent2.LatestId());
                            else attached = GetMinion(ent2, g.GetAttached(ent2.Id, _attIndex), true, friendly);
                        }
                    }
                }
                var used = hp.HasTag(HiddenTags.Exhausted) || hp.HasTag(HiddenTags.HeroPowerActivated) ? 1 : 0;
                var pw = new HiddenPower
                {
                    Card = hp.CardId ?? "",
                    UsesTurn = used,
                    Data = data,
                    EntityId = hp.Id,
                    Data3 = data3,
                    AttachedMinion = attached != null,
                };
                if (hp.CardId == "BG25_HERO_103p" && used == 1 && data != 0)
                {
                    int? targetIdx = null;
                    var sortedBoard = g.Board(pid).Where(g.IsMinion).OrderBy(e => e.GetTag(HiddenTags.ZonePosition)).ToList();
                    for (var i = 0; i < sortedBoard.Count; i++)
                        if (sortedBoard[i].Id == data) { targetIdx = i; break; }
                    if (targetIdx != null) pw.Target = targetIdx;
                }
                if (attached != null)
                {
                    side.Owed ??= new List<HiddenMinion>();
                    side.Owed.Add(attached);
                }
                powers.Add(pw);
            }
            side.Powers = powers;
        }

        // クエストと報酬
        var quests = new List<HiddenQuest>();
        var rewards = new List<string>();
        foreach (var q in g.Quests(pid))
        {
            var reward = _cards.CardIdOfDbf(q.GetTag(HiddenTags.QuestRewardDbid)) ?? "";
            quests.Add(new HiddenQuest
            {
                Card = q.CardId ?? "",
                Reward = reward,
                Progress = q.GetTag(HiddenTags.QuestProgress),
                Goal = q.GetTag(HiddenTags.QuestProgressTotal),
            });
        }
        foreach (var qr in g.QuestRewards(pid))
        {
            var lid = qr.LatestId() ?? "";
            quests.Add(new HiddenQuest { Reward = lid });
            if (!string.IsNullOrEmpty(lid) && !rewards.Contains(lid)) rewards.Add(lid);
        }
        side.Quests = quests;
        side.Rewards = rewards;

        // 秘策
        var secrets = new List<string>();
        var seenDbf = new HashSet<int?>();
        foreach (var s in g.Secrets(pid))
        {
            var lid = s.LatestId();
            if (!friendly)
            {
                int? dbf = !string.IsNullOrEmpty(s.CardId) ? _cards.DbfIdOfCard(lid) : null;
                if (!seenDbf.Add(dbf)) continue;
            }
            if (!string.IsNullOrEmpty(lid) && _cards.HasCard(lid)) secrets.Add(lid);
        }
        side.Secrets = secrets;

        // 永続効果と神祇
        var effects = new List<HiddenEffect>();
        var effectIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var obj in g.Objectives(pid))
        {
            if (obj.CardId == "BG_OldGod")
            {
                var cid = _cards.CardIdOfDbf(obj.GetTag(HiddenTags.EvolutionCardId));
                if (!string.IsNullOrEmpty(cid))
                {
                    side.Deity = new HiddenDeity
                    {
                        Card = cid,
                        Attack = obj.GetTag(HiddenTags.OverwriteAtk),
                        Health = obj.GetTag(HiddenTags.OverwriteHealth),
                        Golden = _cards.HasNormalId(cid),
                    };
                }
            }
            else
            {
                var cid = obj.CardId;
                if (!string.IsNullOrEmpty(cid))
                {
                    if (effectIndex.TryGetValue(cid, out var idx)) effects[idx].Stacks += 1;
                    else
                    {
                        effectIndex[cid] = effects.Count;
                        effects.Add(new HiddenEffect { Card = cid, Stacks = 1 });
                    }
                }
            }
        }
        if (effects.Count > 0) side.Effects = effects;

        if (pEnt != null) side.Stats = BuildStats(pid, pEnt, friendly);
        return side;
    }

    private HiddenStats BuildStats(int? pid, HiddenEntity pEnt, bool friendly)
    {
        var g = _g;
        var list3 = g.GetAttached(pEnt.Id, _attIndex);
        HiddenEntity? pTagTransfer = null;
        if (!friendly)
        {
            foreach (var x in list3)
                if (x.CardId == "Bacon_TagTransferPlayerE" && g.IsInZone(x, 1)) { pTagTransfer = x; break; }
        }

        HiddenEntity? FirstCard(string cid)
        {
            foreach (var x in list3)
                if (x.CardId == cid) return x;
            return null;
        }

        int ReadCounter(int tag) => pTagTransfer != null ? pTagTransfer.GetTag(tag) : pEnt.GetTag(tag);

        var stats = new HiddenStats();
        stats.BattlecriesTriggered = ReadCounter(HiddenTags.Battlecry);
        stats.ElementalsPlayed = ReadCounter(HiddenTags.ElementalPlay);
        stats.ElemGiveAtk = ReadCounter(HiddenTags.ElementalExtraAtk);
        stats.ElemGiveHp = ReadCounter(HiddenTags.ElementalExtraHp);
        var e = FirstCard("BG25_008pe");
        if (e != null)
        {
            stats.EternalKnightDeaths = e.GetTag(HiddenTags.Script1);
            stats.KnightBonus = e.GetTag(HiddenTags.Script3);
        }
        if (stats.KnightBonus == 0)
        {
            e = FirstCard("BG36_MagicItem_216pe");
            if (e != null) stats.KnightBonus = e.GetTag(HiddenTags.Script1);
        }
        if (stats.KnightBonus == 0)
        {
            foreach (var item in g.Board(pid))
            {
                foreach (var x in g.GetAttached(item.Id, _attIndex))
                {
                    if (x.CardId == "BG36_MagicItem_216e" && x.GetTag(HiddenTags.Script1) > 0)
                    {
                        stats.KnightBonus = x.GetTag(HiddenTags.Script1) / 4;
                        break;
                    }
                }
                if (stats.KnightBonus != 0) break;
            }
        }
        e = FirstCard("BG25_011pe");
        if (e != null)
        {
            stats.UndeadAtk = e.GetTag(HiddenTags.Script1);
            stats.UndeadHp = e.GetTag(HiddenTags.Script2);
        }
        e = FirstCard("BG26_159pe");
        var v1 = e?.GetTag(HiddenTags.Script1) ?? 0;
        var v2 = e?.GetTag(HiddenTags.Script2) ?? 0;
        stats.GemAtk = Math.Max(v1, pEnt.GetTag(HiddenTags.BloodGemAtk));
        stats.GemHp = Math.Max(v2, pEnt.GetTag(HiddenTags.BloodGemHp));
        var ta = pEnt.HasTag(HiddenTags.TavernSpellAtk)
            ? pEnt.GetTag(HiddenTags.TavernSpellAtk)
            : (pTagTransfer != null ? pTagTransfer.GetTag(HiddenTags.TavernSpellAtk) : 0);
        var th = pEnt.HasTag(HiddenTags.TavernSpellHp)
            ? pEnt.GetTag(HiddenTags.TavernSpellHp)
            : (pTagTransfer != null ? pTagTransfer.GetTag(HiddenTags.TavernSpellHp) : 0);
        stats.SpellAtk = ta;
        stats.SpellHp = th;
        var beastAtk = 0;
        var beastHp = 0;
        e = FirstCard("BG34_Giant_362pe");
        if (e != null)
        {
            beastAtk += e.GetTag(HiddenTags.Script1);
            beastHp += e.GetTag(HiddenTags.Script2);
        }
        foreach (var x in list3)
        {
            if (x.CardId == "BGS_018pe" && g.IsInZone(x, 1))
            {
                beastAtk += x.GetTag(HiddenTags.Script1);
                beastHp += x.GetTag(HiddenTags.Script2);
            }
        }
        if (!friendly)
        {
            e = FirstCard("BG35_MagicItem_701pe");
            if (e != null)
            {
                beastAtk += e.GetTag(HiddenTags.Script1);
                beastHp += e.GetTag(HiddenTags.Script2);
            }
        }
        stats.RaceBonus = beastAtk != 0 || beastHp != 0
            ? new List<int[]> { new[] { 1, beastAtk, beastHp } }
            : new List<int[]>();
        stats.TavernSpellsCast = ReadCounter(HiddenTags.TavernSpell);
        e = FirstCard("BG31_808pe");
        stats.BeetleAtk = e?.GetTag(HiddenTags.Script1) ?? 0;
        stats.BeetleHp = e?.GetTag(HiddenTags.Script2) ?? 0;
        stats.Magnetized = ReadCounter(HiddenTags.Magnetize);
        stats.GoldenPlayed = ReadCounter(HiddenTags.GoldenPlayed);
        stats.LobsterBonus = ReadCounter(HiddenTags.TastyLobster);
        stats.DeathrattlesTriggered = ReadCounter(HiddenTags.Deathrattle);
        stats.CardsDiscarded = ReadCounter(HiddenTags.Discard);
        stats.VolumizerAtk = ReadCounter(HiddenTags.VolumizerAtk);
        stats.VolumizerHp = ReadCounter(HiddenTags.VolumizerHp);
        var dmg = ReadCounter(HiddenTags.TotalDamageTaken);
        if (dmg > 0) stats.DamageTakenTotal = dmg;
        e = FirstCard("BG36_305pe");
        stats.GrowingOozeBonus = e?.GetTag(HiddenTags.Script1) ?? 0;
        // Spells cast / Gold spent (1780 / 418). Hearthstone logs the local player's
        // counters on their player entity, while the opponent's combat copy
        // (Bacon_TagTransferPlayerE) currently does not carry these two tags. Emit them
        // only when the side exposes the counter, so an unavailable opponent value is
        // omitted instead of being written as a false zero.
        var counterSource = friendly ? pEnt : (pTagTransfer ?? pEnt);
        if (friendly || counterSource.ContainsTag(HiddenTags.SpellsPlayed))
            stats.SpellsCast = counterSource.GetTag(HiddenTags.SpellsPlayed);
        if (friendly || counterSource.ContainsTag(HiddenTags.ResourcesSpent))
            stats.GoldSpentTotal = counterSource.GetTag(HiddenTags.ResourcesSpent);
        if (!friendly && (stats.GoldSpentTotal ?? 0) <= 0)
        {
            var malorne = g.Board(pid).Where(g.IsMinion)
                .OrderBy(e => e.GetTag(HiddenTags.ZonePosition))
                .FirstOrDefault(e => e.CardId is "BG32_HERO_001_Buddy" or "BG32_HERO_001_Buddy_G");
            var latest = malorne != null ? _cards.ByCardId(malorne.LatestId()) : null;
            if (malorne != null && latest != null)
            {
                var attached = g.GetAttached(malorne.Id, _attIndex)
                    .Where(x => x.CardId != "BG32_HERO_001_Buddye").ToList();
                var bonusAtk = attached.Sum(x => x.GetTag(HiddenTags.Script1));
                var bonusHp = attached.Sum(x => x.GetTag(HiddenTags.Script2));
                var num3 = Math.Min(
                    malorne.GetTag(HiddenTags.Atk) - latest.Attack - bonusAtk,
                    malorne.GetTag(HiddenTags.Health) - latest.Health - bonusHp);
                if (malorne.CardId == "BG32_HERO_001_Buddy_G") num3 /= 2;
                if (num3 > 0) stats.GoldSpentTotal = num3 * 3;
            }
        }
        return stats;
    }

    public HiddenTurn Snapshot() => new()
    {
        Human = BuildSide(true),
        Opponent = BuildSide(false),
    };
}
