using System.Collections.Generic;
using Newtonsoft.Json;

namespace HsbgKifu.Model
{
    /// <summary>
    /// 1 ターンの戦闘開始時の隠れた状態（自分と相手）。Python の参照実装（recon_state.py）の hidden と同じ形。
    /// 見られなかった項目はキーを省略する（null を書かない）。schema 1.14.0 で追加
    /// </summary>
    public sealed class HiddenTurn
    {
        public HiddenSide Human { get; set; } = new HiddenSide();
        public HiddenSide Opponent { get; set; } = new HiddenSide();
    }

    /// <summary>片側の隠れた状態。hand / board / quests / rewards / secrets は常に出す。それ以外は無ければ省略する</summary>
    public sealed class HiddenSide
    {
        public List<HiddenMinion> Hand { get; set; } = new List<HiddenMinion>();
        public List<HiddenMinion> Board { get; set; } = new List<HiddenMinion>();
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<HiddenMinion>? Owed { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<HiddenPower>? Powers { get; set; }
        public List<HiddenQuest> Quests { get; set; } = new List<HiddenQuest>();
        public List<string> Rewards { get; set; } = new List<string>();
        public List<string> Secrets { get; set; } = new List<string>();
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<HiddenEffect>? Effects { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public HiddenDeity? Deity { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public HiddenStats? Stats { get; set; }
        /// <summary>装着品（BACON_TRINKET を持つ盤面の Entity）。戦闘中に付いたエンチャントや救済ミニオンだけを持つ。無ければキーを省略</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<HiddenTrinket>? Trinkets { get; set; }
    }

    /// <summary>隠れた状態のミニオン 1 体（手札・盤面・借り）。</summary>
    public sealed class HiddenMinion
    {
        public string Id { get; set; } = "";
        public int Attack { get; set; }
        public int Health { get; set; }
        public bool Golden { get; set; }
        public List<string> Keywords { get; set; } = new List<string>();
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<HiddenBuff>? Buffs { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int[]? Script { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public HiddenModular? Modular { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<string>? Deathrattles { get; set; }

        /// <summary>Entity ID（盤面・手札の照合に使う。JSON には出さない）。</summary>
        [JsonIgnore]
        public int EntityId { get; set; }
        /// <summary>このターンのパッチで更新済みか（JSON には出さない）。</summary>
        [JsonIgnore]
        public bool Updated { get; set; }
    }

    /// <summary>エンチャント 1 行（buffs[]）。</summary>
    public sealed class HiddenBuff
    {
        public string Id { get; set; } = "";
        public int Attack { get; set; }
        public int Health { get; set; }
        /// <summary>エンチャントが参照するミニオン（BG37_Giant_825e / BG37_Giant_825_Ge が映すミニオン、BG37_321e の参照先）。無ければキーを省略</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public HiddenMinion? Reflected { get; set; }
        /// <summary>戦闘中に付いたエンチャント（EnchantmentUpdatedDuringCombat = true。フェイディング・リフレクションが戦闘中に取り込んだ場合など）</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public bool? Updated { get; set; }
        /// <summary>タイムワープしたヘラジカのエンチャントが召喚するミニオン（BACON_FAKE_Magnanimoose_Enchantment）</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<HiddenMinion>? Summoned { get; set; }
    }

    /// <summary>装着品 1 つ（hidden_side.trinkets[]）。</summary>
    public sealed class HiddenTrinket
    {
        public string Id { get; set; } = "";
        /// <summary>戦闘中に付いたエンチャント</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<HiddenBuff>? Buffs { get; set; }
        /// <summary>ソウル・ファーメンターが追加で救済するミニオン（ExtraSavedMinions）</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<HiddenMinion>? Saved { get; set; }

        [JsonIgnore]
        public int EntityId { get; set; }
        [JsonIgnore]
        public bool Updated { get; set; }
    }

    /// <summary>合体（modular）の元のミニオン。</summary>
    public sealed class HiddenModular
    {
        public string Id { get; set; } = "";
    }

    /// <summary>隠れたヒーローパワー 1 つ。</summary>
    public sealed class HiddenPower
    {
        public string Card { get; set; } = "";
        public int UsesTurn { get; set; }
        public int Data { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? Target { get; set; }

        [JsonIgnore]
        public int EntityId { get; set; }
        [JsonIgnore]
        public int Data3 { get; set; }
        [JsonIgnore]
        public bool AttachedMinion { get; set; }
    }

    /// <summary>クエスト（card あり）またはクエスト報酬（reward だけ）。</summary>
    public sealed class HiddenQuest
    {
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string? Card { get; set; }
        public string Reward { get; set; } = "";
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? Progress { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? Goal { get; set; }
    }

    /// <summary>永続効果（開始時効果など）の重なり。</summary>
    public sealed class HiddenEffect
    {
        public string Card { get; set; } = "";
        public int Stacks { get; set; }
    }

    /// <summary>神祇（Secret Deity の Sigil）。</summary>
    public sealed class HiddenDeity
    {
        public string Card { get; set; } = "";
        public int Attack { get; set; }
        public int Health { get; set; }
        public bool Golden { get; set; }
    }

    /// <summary>「この対戦中」のプレイヤーのカウンタ。</summary>
    public sealed class HiddenStats
    {
        public int BattlecriesTriggered { get; set; }
        public int ElementalsPlayed { get; set; }
        public int ElemGiveAtk { get; set; }
        public int ElemGiveHp { get; set; }
        public int EternalKnightDeaths { get; set; }
        public int KnightBonus { get; set; }
        public int UndeadAtk { get; set; }
        public int UndeadHp { get; set; }
        public int GemAtk { get; set; }
        public int GemHp { get; set; }
        public int SpellAtk { get; set; }
        public int SpellHp { get; set; }
        public List<int[]> RaceBonus { get; set; } = new List<int[]>();
        public int TavernSpellsCast { get; set; }
        public int BeetleAtk { get; set; }
        public int BeetleHp { get; set; }
        public int Magnetized { get; set; }
        public int GoldenPlayed { get; set; }
        public int LobsterBonus { get; set; }
        public int DeathrattlesTriggered { get; set; }
        public int CardsDiscarded { get; set; }
        public int VolumizerAtk { get; set; }
        public int VolumizerHp { get; set; }
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? DamageTakenTotal { get; set; }
        public int GrowingOozeBonus { get; set; }
        /// <summary>この対戦中に唱えた呪文の数（NUM_SPELLS_PLAYED_THIS_GAME）。タグが取れたときだけ</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? SpellsCast { get; set; }
        /// <summary>この対戦中に払ったゴールドの累計（NUM_RESOURCES_SPENT_THIS_GAME）。タグが取れたときだけ</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? GoldSpentTotal { get; set; }
        /// <summary>Back to Back（BG35_952）が積み上げた攻撃力の付与量（隠れた PlayerState.BackToBackAtk）</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? BackToBackAtk { get; set; }
        /// <summary>Back to Back（BG35_952）が積み上げた体力の付与量（隠れた PlayerState.BackToBackHealth）</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public int? BackToBackHp { get; set; }
    }
}
