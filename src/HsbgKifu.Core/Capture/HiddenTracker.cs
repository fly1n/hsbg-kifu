using System;
using System.Collections.Generic;
using HsbgKifu.Cards;
using HsbgKifu.Model;
using HsbgKifu.Parse;

namespace HsbgKifu.Capture;

/// <summary>
/// 隠れた状態（turns[].hidden）の収集。Power.log の出来事から Python の参照実装（recon_state.py /
/// recon_validate2.py）と同じように状態を組み立て、戦闘開始時にスナップショットを取り、戦闘中の観測で補正して
/// ターンの hidden に載せる。
/// </summary>
internal sealed class HiddenTracker
{
    private readonly CardDb _cards;
    private readonly Action<int, HiddenTurn> _onSnapshot;
    private readonly HiddenState _state = new();
    private readonly List<HiddenBlock> _blocks = new();
    private readonly Dictionary<int, bool> _creationExisted = new();
    private HiddenTurn? _pending;
    private HiddenCombatPatcher? _patcher;
    private int _pendingTurn;

    public HiddenTracker(CardDb cards, Action<int, HiddenTurn> onSnapshot)
    {
        _cards = cards;
        _onSnapshot = onSnapshot;
    }

    /// <summary>CREATE_GAME: 前のスナップショットを確定してから状態をやり直す。</summary>
    public void OnGameCreated(PowerGame game)
    {
        FinalizePending();
        _state.Reset();
        _blocks.Clear();
        _creationExisted.Clear();
    }

    /// <summary>CREATE_GAME の下の Entity を当てはめ終えた: 自分と相手の PlayerID を決める。</summary>
    public void OnGameSetupDone(PowerGame game) => SyncPlayers(game);

    public void OnLocalPlayerKnown(PowerGame game, int playerId) => SyncPlayers(game);

    private void SyncPlayers(PowerGame game)
    {
        if (game.LocalPlayerId is { } local)
        {
            _state.LocalId = local;
            int? opp = null;
            foreach (var kv in game.PlayerEntityIdByPlayerId)
                if (kv.Key != local) opp = kv.Key;
            _state.OppId = opp ?? 0;
            return;
        }
        int? loc = null, other = null;
        foreach (var e in _state.Values)
        {
            if (!e.HasTag(HiddenTags.PlayerId)) continue;
            var pid = e.GetTag(HiddenTags.PlayerId);
            if (e.HasTag(HiddenTags.DummyPlayer)) other = pid;
            else loc = pid;
        }
        _state.LocalId = loc ?? 0;
        _state.OppId = other ?? 0;
    }

    public void OnTagApplied(PowerGame game, Entity entity, int tag, int value, TagChangeKind kind)
    {
        if (kind == TagChangeKind.Hide) return; // Python 参照実装は HIDE_ENTITY を無視する
        if (kind == TagChangeKind.Creation && !_creationExisted.ContainsKey(entity.Id))
            _creationExisted[entity.Id] = _state.Contains(entity.Id);
        if (kind == TagChangeKind.Creation && game.GameEntity != null && entity.Id == game.GameEntity.Id)
            _state.GameEid = entity.Id;
        var (prev, changed) = _state.SetTag(entity.Id, tag, value);
        if (kind != TagChangeKind.TagChange)
            _patcher?.OnCreationTag(entity.Id, entity.CardId ?? "", tag, value);
        if (kind == TagChangeKind.TagChange && changed && _patcher != null)
            _patcher.OnTagChange(entity.Id, tag, prev, value, true);
    }

    public void OnShowEntity(PowerGame game, Entity entity)
    {
        _patcher?.OnShowEntity(entity.Id, entity.CardId ?? "");
    }

    public void OnEntityUpdated(PowerGame game, Entity entity, TagChangeKind kind)
    {
        if (kind == TagChangeKind.Hide) return;
        var isSetup = IsSetupEntity(game, entity.Id);
        var existed = false;
        if (kind == TagChangeKind.Creation)
        {
            if (_creationExisted.TryGetValue(entity.Id, out var had))
            {
                existed = had;
                _creationExisted.Remove(entity.Id);
            }
            else existed = _state.Contains(entity.Id);
        }
        var ent = _state.Ensure(entity.Id);
        if (kind == TagChangeKind.Creation)
        {
            if (isSetup) return;
            var created = !existed;
            if (created)
            {
                ent.CardId = entity.OriginalCardId;
                ent.LatestCardId = entity.CardId;
            }
            _patcher?.OnFullEntity(entity.Id, entity.CardId ?? "", created);
        }
        else
        {
            ent.CardId = entity.OriginalCardId;
            ent.LatestCardId = entity.CardId;
        }
    }

    private static bool IsSetupEntity(PowerGame game, int eid)
    {
        if (game.GameEntity != null && game.GameEntity.Id == eid) return true;
        foreach (var id in game.PlayerEntityIdByPlayerId.Values)
            if (id == eid) return true;
        return false;
    }

    public void OnBlockStart(PowerGame game, BlockStartInfo block)
    {
        var srcId = block.Source?.Id ?? 0;
        var srcEnt = _state.Get(srcId);
        _blocks.Add(new HiddenBlock
        {
            Type = block.BlockType,
            Source = srcId,
            CardId = srcEnt?.CardId ?? "",
            TriggerKeyword = block.TriggerKeyword,
        });
    }

    public void OnBlockEnd(PowerGame game)
    {
        var cur = _blocks.Count > 0 ? _blocks[^1] : null;
        _patcher?.OnBlockEnd(cur);
        if (_blocks.Count > 0) _blocks.RemoveAt(_blocks.Count - 1);
    }

    public void OnSubSpellStart(PowerGame game, string guid, int sourceId)
    {
        _patcher?.OnSubSpellStart(guid, sourceId);
    }

    /// <summary>戦闘開始（combat_start）: 今の状態のスナップショットを取り、戦闘中の補正を始める。</summary>
    public void StartSnapshot(int turn)
    {
        FinalizePending();
        var snap = new HiddenSnapshotBuilder(_state, _cards).Snapshot();
        _pending = snap;
        _pendingTurn = turn;
        var mayHaveOpponentMalorne = false;
        if (_state.GameEid is { } geid && _state.Get(geid) is { } ge)
        {
            var anomalyDbf = ge.GetTag(HiddenTags.BaconGlobalAnomalyDbid);
            if (anomalyDbf > 0 && _cards.CardIdOfDbf(anomalyDbf) == "BG27_Anomaly_810")
                mayHaveOpponentMalorne = true;
        }
        _patcher = new HiddenCombatPatcher(_state, snap, _blocks, _cards, mayHaveOpponentMalorne);
    }

    /// <summary>
    /// 戦闘終了（combat_end）またはゲーム / ログの終わり: 補正を締めてスナップショットをターンに載せる。
    /// <paramref name="onlyTurn"/> を指定すると、そのターンのスナップショットだけを締める。
    /// </summary>
    public void FinishPending(int? onlyTurn = null)
    {
        if (_pending == null) return;
        if (onlyTurn.HasValue && _pendingTurn != onlyTurn.Value) return;
        var snap = _pending;
        var turn = _pendingTurn;
        var patcher = _patcher;
        _pending = null;
        _patcher = null;
        _pendingTurn = 0;
        patcher?.OnEnd();
        _onSnapshot(turn, snap);
    }

    private void FinalizePending() => FinishPending();
}
