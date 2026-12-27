using HsbgKifu.Model;

namespace HsbgKifu.Logic
{
    /// <summary>
    /// 1 戦闘ぶんの回数カウンタ（先祖の自動機械の召喚数など）の観測を集める。
    /// 強化と同じく、戦闘中に約 100ms ごとに自分と相手のエンチャントを渡す。
    /// 相手のカウンタは戦闘ごとに複製されるので、最初と最後の値を覚えておく。
    /// </summary>
    public sealed class CounterStatsTracker
    {
        public int? PlayerLast { get; private set; }
        public int? OpponentFirst { get; private set; }
        public int? OpponentLast { get; private set; }

        public void Reset()
        {
            PlayerLast = null;
            OpponentFirst = null;
            OpponentLast = null;
        }

        public void ObservePlayer(int? value)
        {
            if (value is > 0) PlayerLast = value;
        }

        public void ObserveOpponent(int? value)
        {
            if (value is not int v || v <= 0) return;
            OpponentFirst ??= v;
            OpponentLast = v;
        }

        /// <summary>ショップ終了時の自分の値。カウンタが無ければ null。</summary>
        public static CounterRecord? AtShopEnd(int? value)
            => value is > 0 ? new CounterRecord { Count = value } : null;

        public CounterRecord? CompletePlayer(CounterRecord? record, int? fallback)
        {
            var after = PlayerLast ?? (fallback is int f && f > 0 ? f : null);
            if (after == null) return record;
            record ??= new CounterRecord();
            record.CountAfterCombat = after;
            return record;
        }

        public CounterRecord? OpponentRecord()
        {
            if (OpponentFirst == null || OpponentLast == null) return null;
            return new CounterRecord { Count = OpponentFirst, CountAfterCombat = OpponentLast };
        }
    }
}
