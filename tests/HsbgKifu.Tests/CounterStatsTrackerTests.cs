using HearthDb.Enums;
using HsbgKifu.Capture;
using HsbgKifu.Logic;
using HsbgKifu.Parse;
using Xunit;

namespace HsbgKifu.Tests
{
    public sealed class CounterStatsTrackerTests
    {
        [Fact]
        public void AtShopEnd_IgnoresMissingAndZero()
        {
            Assert.Null(CounterStatsTracker.AtShopEnd(null));
            Assert.Null(CounterStatsTracker.AtShopEnd(0));
            var rec = CounterStatsTracker.AtShopEnd(2)!;
            Assert.Equal(2, rec.Count);
            Assert.Null(rec.CountAfterCombat);
        }

        [Fact]
        public void Player_AfterCombat_IsLastReadingOrFallback()
        {
            var t = new CounterStatsTracker();
            var rec = CounterStatsTracker.AtShopEnd(2)!;
            t.ObservePlayer(0);
            t.ObservePlayer(3);
            t.ObservePlayer(4);
            var done = t.CompletePlayer(rec, fallback: 10)!;
            Assert.Same(rec, done);
            Assert.Equal(4, done.CountAfterCombat);

            var t2 = new CounterStatsTracker();
            Assert.Equal(10, t2.CompletePlayer(null, fallback: 10)!.CountAfterCombat);
            Assert.Null(t2.CompletePlayer(null, fallback: null));
        }

        [Fact]
        public void Opponent_FirstAndLast_AndResetClears()
        {
            // 2026-12-24 のゲームの T10: 相手の自動機械のカウンタは 15 で始まり、戦闘中に 20 まで伸びた
            var t = new CounterStatsTracker();
            t.ObserveOpponent(0);
            t.ObserveOpponent(15);
            t.ObserveOpponent(20);
            var r = t.OpponentRecord()!;
            Assert.Equal(15, r.Count);
            Assert.Equal(20, r.CountAfterCombat);
            t.Reset();
            Assert.Null(t.OpponentRecord());
            Assert.Null(t.PlayerLast);
        }

        [Fact]
        public void Automaton_ReadsScriptDataNum1()
        {
            var e = new Entity(1);
            e.SetTag((int)GameTag.TAG_SCRIPT_DATA_NUM_1, 5);
            Assert.Equal(5, PlayerCounterKind.Automaton.Read(e));
            Assert.Null(PlayerCounterKind.Automaton.Read(null));
        }
    }
}
