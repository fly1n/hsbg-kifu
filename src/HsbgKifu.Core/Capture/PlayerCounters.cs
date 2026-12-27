using System;
using System.Collections.Generic;
using HearthDb.Enums;
using HsbgKifu.Logic;
using HsbgKifu.Model;
using HsbgKifu.Parse;

namespace HsbgKifu.Capture
{
    /// <summary>
    /// 盤面に乗らない「この対戦中」の回数カウンタ 1 種類の読み方。
    /// 値はプレイヤー Entity に付くエンチャントの TAG_SCRIPT_DATA_NUM_1。
    /// 相手の値は戦闘ごとに作られるエンチャントのコピーから読む。
    /// </summary>
    internal sealed class PlayerCounterKind
    {
        /// <summary>events.jsonl のフィールド名の頭（automaton_count 等）</summary>
        public string Key { get; set; } = "";
        public string? EnchantCardId { get; set; }
        public Func<TurnRecord, CounterRecord?> GetPlayer { get; set; } = _ => null;
        public Action<TurnRecord, CounterRecord?> SetPlayer { get; set; } = (_, __) => { };
        public Action<CombatRecord, CounterRecord?> SetOpponent { get; set; } = (_, __) => { };

        /// <summary>
        /// 先祖の自動機械: "Ancestral Automaton Player Enchant [DNT]"（BG_TTN_401pe）。
        /// TAG_SCRIPT_DATA_NUM_1 = この対戦中に召喚した先祖の自動機械の数（「他の」ではなく全数）。
        /// </summary>
        public static readonly PlayerCounterKind Automaton = new PlayerCounterKind
        {
            Key = "automaton",
            EnchantCardId = "BG_TTN_401pe",
            GetPlayer = t => t.Automaton,
            SetPlayer = (t, r) => t.Automaton = r,
            SetOpponent = (c, r) => c.OpponentAutomaton = r,
        };

        public static readonly PlayerCounterKind[] All = { Automaton };

        /// <summary>自分のエンチャント。強化と同じ読み方（プレイヤー Entity に付いている最新のもの）。</summary>
        public Entity? PlayerEnchant(IEnumerable<Entity> entities, int playerId, int? playerEntityId)
            => PlayerEnchantLookup.PlayerEnchant(entities, EnchantCardId, playerId, playerEntityId);

        /// <summary>戦闘相手のコピー。前の戦闘の残骸（REMOVEDFROMGAME）と minId 以下を除く。</summary>
        public Entity? OpponentSource(IEnumerable<Entity> entities, int opponentId, int minId)
            => PlayerEnchantLookup.OpponentSource(entities, EnchantCardId, opponentId, minId);

        /// <summary>カウンタの値（エンチャントの TAG_SCRIPT_DATA_NUM_1）。無ければ null。</summary>
        public int? Read(Entity? source) => source?.GetTag(GameTag.TAG_SCRIPT_DATA_NUM_1);
    }

    /// <summary>1 種類のカウンタの、1 戦闘ぶんの観測。</summary>
    internal sealed class PlayerCounterChannel
    {
        public PlayerCounterChannel(PlayerCounterKind kind) => Kind = kind;

        public PlayerCounterKind Kind { get; }
        public CounterStatsTracker Tracker { get; } = new CounterStatsTracker();
        public Entity? PlayerEnchant { get; set; }
        public Entity? OpponentSource { get; set; }

        public bool NeedsScan => PlayerEnchant == null || OpponentSource == null;

        public void Reset(bool keepPlayer)
        {
            Tracker.Reset();
            OpponentSource = null;
            if (!keepPlayer) PlayerEnchant = null;
        }
    }
}
