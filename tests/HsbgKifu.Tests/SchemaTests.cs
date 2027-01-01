using System;
using System.IO;
using System.Linq;
using HsbgKifu.Model;
using HsbgKifu.Output;
using Newtonsoft.Json.Linq;
using NJsonSchema;
using Xunit;

namespace HsbgKifu.Tests
{
    /// <summary>schema/game-log.schema.json と DTO の整合を検証する。</summary>
    public sealed class SchemaTests
    {
        private static readonly Lazy<JsonSchema> Schema = new Lazy<JsonSchema>(() =>
        {
            var path = Path.Combine(AppContext.BaseDirectory, "game-log.schema.json");
            return JsonSchema.FromJsonAsync(File.ReadAllText(path)).GetAwaiter().GetResult();
        });

        private static string[] Validate(GameLog log)
            => Schema.Value.Validate(GameLogWriter.Serialize(log)).Select(e => $"{e.Path}: {e.Kind}").ToArray();

        [Fact]
        public void CompleteLog_IsValid()
        {
            var errors = Validate(SampleLogs.Complete());
            Assert.True(errors.Length == 0, string.Join("\n", errors));
        }

        [Fact]
        public void Phase2MinimalLog_IsValid()
        {
            var errors = Validate(SampleLogs.Phase2Minimal());
            Assert.True(errors.Length == 0, string.Join("\n", errors));
        }

        [Fact]
        public void EmptyLog_IsValid()
        {
            // 何も取れなかった incomplete ログでもスキーマには適合する（game_id だけは必要）
            var log = new GameLog { Game = { GameId = "x" } };
            var errors = Validate(log);
            Assert.True(errors.Length == 0, string.Join("\n", errors));
        }

        [Fact]
        public void UnknownProperty_IsRejected()
        {
            var json = JObject.Parse(GameLogWriter.Serialize(SampleLogs.Complete()));
            json["result"]!["mmr_after_2"] = 1;
            var errors = Schema.Value.Validate(json.ToString());
            Assert.NotEmpty(errors);
        }

        [Fact]
        public void HiddenLog_IsValid()
        {
            var log = SampleLogs.Complete();
            log.Turns[0].Hidden = new HiddenTurn
            {
                Human = new HiddenSide
                {
                    Hand = new List<HiddenMinion>
                    {
                        new()
                        {
                            Id = "BG21_000", Attack = 1, Health = 1, Keywords = new List<string>(),
                            Buffs = new List<HiddenBuff>
                            {
                                new()
                                {
                                    Id = "BACON_FAKE_Magnanimoose_Enchantment", Attack = 0, Health = 0,
                                    Summoned = new List<HiddenMinion>
                                    {
                                        new() { Id = "BG21_000", Attack = 2, Health = 2, Keywords = new List<string>() },
                                    },
                                },
                                new() { Id = "BG37_Giant_825e", Attack = 0, Health = 0, Updated = true },
                            },
                        },
                    },
                    Board = new List<HiddenMinion>(),
                    Quests = new List<HiddenQuest>
                    {
                        new() { Card = "BG24_Quest_1", Reward = "BG24_Reward", Progress = 1, Goal = 5 },
                    },
                    Rewards = new List<string>(),
                    Secrets = new List<string>(),
                    Powers = new List<HiddenPower>
                    {
                        new() { Card = "TB_BaconShop_HP_103", UsesTurn = 0, Data = 0 },
                    },
                    Stats = new HiddenStats { BackToBackAtk = 4, BackToBackHp = 6 },
                    Trinkets = new List<HiddenTrinket>
                    {
                        new()
                        {
                            Id = "BG35_MagicItem_754",
                            Buffs = new List<HiddenBuff> { new() { Id = "BG35_MagicItem_754e", Attack = 2, Health = 3 } },
                            Saved = new List<HiddenMinion>
                            {
                                new() { Id = "BG21_000", Attack = 1, Health = 1, Keywords = new List<string>() },
                            },
                        },
                    },
                },
                Opponent = new HiddenSide
                {
                    Deity = new HiddenDeity { Card = "BG24_Deity", Attack = 1, Health = 1, Golden = false },
                },
            };
            var errors = Validate(log);
            Assert.True(errors.Length == 0, string.Join("\n", errors));
        }

        [Fact]
        public void InvalidPlacement_IsRejected()
        {
            var log = SampleLogs.Complete();
            log.Result.Placement = 9;
            Assert.NotEmpty(Validate(log));
        }

        [Fact]
        public void InvalidStatus_IsRejected()
        {
            var log = SampleLogs.Complete();
            log.Status = "done";
            Assert.NotEmpty(Validate(log));
        }
    }
}
