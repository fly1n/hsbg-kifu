using System;
using System.Collections.Generic;
using System.Linq;
using HsbgKifu.Capture;
using HsbgKifu.Cards;
using HsbgKifu.Model;
using HsbgKifu.Output;
using HsbgKifu.Parse;
using HsbgKifu.Watch;
using Newtonsoft.Json.Linq;
using Xunit;

namespace HsbgKifu.Tests;

public class HiddenStateTests
{
    private static CardDb FixtureCards(TempDir dir)
    {
        var path = System.IO.Path.Combine(dir.Path, "CardDefs.test.xml");
        System.IO.File.WriteAllText(path, """
<?xml version="1.0" encoding="utf-8"?>
<CardDefs build="1">
  <Entity CardID="BG21_000" ID="1001">
    <Tag enumID="202" value="4" name="CARDTYPE" type="Int"/>
    <Tag enumID="1440" value="1" name="TECH_LEVEL" type="Int"/>
    <Tag enumID="200" value="17" name="CARDRACE" type="Int"/>
  </Entity>
  <Entity CardID="TEST_GOLD" ID="1002">
    <Tag enumID="202" value="4" name="CARDTYPE" type="Int"/>
    <Tag enumID="1440" value="1" name="TECH_LEVEL" type="Int"/>
    <Tag enumID="1471" value="1001" name="BACON_TRIPLED_BASE_MINION_ID" type="Int"/>
  </Entity>
  <Entity CardID="TB_Bacon_Secrets_12" ID="1003">
    <Tag enumID="202" value="5" name="CARDTYPE" type="Int"/>
  </Entity>
  <Entity CardID="BG24_Reward" ID="2000">
    <Tag enumID="202" value="4" name="CARDTYPE" type="Int"/>
  </Entity>
  <Entity CardID="BG_OldGod" ID="3001">
    <Tag enumID="202" value="4" name="CARDTYPE" type="Int"/>
  </Entity>
  <Entity CardID="BG24_Deity" ID="3000">
    <Tag enumID="202" value="4" name="CARDTYPE" type="Int"/>
  </Entity>
  <Entity CardID="BG28_825e" ID="5000">
    <Tag enumID="202" value="6" name="CARDTYPE" type="Int"/>
  </Entity>
  <Entity CardID="BG24_Quest_1" ID="6000">
    <Tag enumID="202" value="5" name="CARDTYPE" type="Int"/>
  </Entity>
  <Entity CardID="BG32_HERO_001_Buddy" ID="103600">
    <Tag enumID="202" value="4" name="CARDTYPE" type="Int"/>
    <Tag enumID="1440" value="1" name="TECH_LEVEL" type="Int"/>
    <Tag enumID="47" value="4" name="ATK" type="Int"/>
    <Tag enumID="45" value="5" name="HEALTH" type="Int"/>
  </Entity>
  <Entity CardID="BG32_HERO_001_Buddy_G" ID="103601">
    <Tag enumID="202" value="4" name="CARDTYPE" type="Int"/>
    <Tag enumID="1440" value="1" name="TECH_LEVEL" type="Int"/>
    <Tag enumID="47" value="8" name="ATK" type="Int"/>
    <Tag enumID="45" value="10" name="HEALTH" type="Int"/>
  </Entity>
  <Entity CardID="BG35_MagicItem_754" ID="131307">
    <Tag enumID="202" value="44" name="CARDTYPE" type="Int"/>
    <Tag enumID="3407" value="1" name="BACON_TRINKET" type="Int"/>
  </Entity>
  <Entity CardID="BG35_MagicItem_732" ID="131132">
    <Tag enumID="202" value="44" name="CARDTYPE" type="Int"/>
    <Tag enumID="3407" value="1" name="BACON_TRINKET" type="Int"/>
  </Entity>
  <Entity CardID="BG35_MagicItem_754e" ID="131754">
    <Tag enumID="202" value="6" name="CARDTYPE" type="Int"/>
  </Entity>
  <Entity CardID="BG34_Giant_619" ID="132000">
    <Tag enumID="202" value="4" name="CARDTYPE" type="Int"/>
    <Tag enumID="1440" value="1" name="TECH_LEVEL" type="Int"/>
    <Tag enumID="47" value="4" name="ATK" type="Int"/>
    <Tag enumID="45" value="4" name="HEALTH" type="Int"/>
  </Entity>
  <Entity CardID="BG37_Giant_825" ID="132001">
    <Tag enumID="202" value="4" name="CARDTYPE" type="Int"/>
    <Tag enumID="1440" value="1" name="TECH_LEVEL" type="Int"/>
    <Tag enumID="47" value="4" name="ATK" type="Int"/>
    <Tag enumID="45" value="4" name="HEALTH" type="Int"/>
  </Entity>
  <Entity CardID="BG37_Giant_825e" ID="132002">
    <Tag enumID="202" value="6" name="CARDTYPE" type="Int"/>
  </Entity>
  <Entity CardID="BG35_952" ID="132003">
    <Tag enumID="202" value="5" name="CARDTYPE" type="Int"/>
  </Entity>
  <Entity CardID="BG35_952e" ID="132004">
    <Tag enumID="202" value="6" name="CARDTYPE" type="Int"/>
  </Entity>
  <Entity CardID="BG36_360t9" ID="132005">
    <Tag enumID="202" value="4" name="CARDTYPE" type="Int"/>
    <Tag enumID="1440" value="1" name="TECH_LEVEL" type="Int"/>
  </Entity>
  <Entity CardID="BG31_999" ID="132006">
    <Tag enumID="202" value="4" name="CARDTYPE" type="Int"/>
    <Tag enumID="1440" value="1" name="TECH_LEVEL" type="Int"/>
  </Entity>
  <Entity CardID="BG27_Anomaly_810" ID="103541">
    <Tag enumID="202" value="43" name="CARDTYPE" type="Int"/>
  </Entity>
  <Entity CardID="BG36_MidGameEffect_000t61e" ID="132010">
    <Tag enumID="202" value="6" name="CARDTYPE" type="Int"/>
  </Entity>
  <Entity CardID="BG36_MidGameEffect_000te2" ID="132011">
    <Tag enumID="202" value="6" name="CARDTYPE" type="Int"/>
  </Entity>
  <Entity CardID="BG36_MidGameEffect_000t2e2" ID="132012">
    <Tag enumID="202" value="6" name="CARDTYPE" type="Int"/>
  </Entity>
</CardDefs>
""");
        return CardDb.Load(path);
    }

    [Fact]
    public void SetTag_MatchesPythonSemantics()
    {
        var g = new HiddenState();
        g.Reset();
        g.Ensure(1);
        g.GameEid = 1;
        g.SetTag(1, HiddenTags.Turn, 3); // turn number = (3 + 1) / 2 = 2
        g.LocalId = 2;
        g.OppId = 10;

        var src = g.Ensure(31);
        g.SetTag(31, HiddenTags.Zone, 3);
        g.SetTag(31, HiddenTags.Zone, 1);
        Assert.Equal(2, src.Turn);

        // 相手の手札に戻ったカード（SETASIDE 6 → PLAY 1、COPIED_FROM が手札の見えないカード）
        var copy = g.Ensure(32);
        g.SetTag(32, HiddenTags.Controller, 10);
        g.SetTag(32, HiddenTags.CopiedFromEntityId, 31);
        g.SetTag(32, HiddenTags.Zone, 6);
        g.SetTag(32, HiddenTags.Zone, 1);
        // 手札の元カードは zone 1 なのでマップされない
        Assert.False(g.OppHandMap.ContainsKey(31));

        var handSrc = g.Ensure(33);
        g.SetTag(33, HiddenTags.Zone, 3);
        var copy2 = g.Ensure(34);
        g.SetTag(34, HiddenTags.Controller, 10);
        g.SetTag(34, HiddenTags.CopiedFromEntityId, 33);
        g.SetTag(34, HiddenTags.Zone, 6);
        g.SetTag(34, HiddenTags.Zone, 1);
        Assert.Equal(34, g.OppHandMap[33]);

        // 同じ値の上書きは何もしない
        var (_, changed) = g.SetTag(31, HiddenTags.Zone, 1);
        Assert.False(changed);
        // 0 に戻してもキーは残る（Python の tag in entity.tags）
        g.SetTag(31, HiddenTags.TriggerVisual, 1);
        g.SetTag(31, HiddenTags.TriggerVisual, 0);
        Assert.True(src.ContainsTag(HiddenTags.TriggerVisual));
        Assert.False(src.HasTag(HiddenTags.TriggerVisual));

        // FAKE_ZONE は ZONE より優先
        var m = g.Ensure(40);
        g.SetTag(40, HiddenTags.Zone, 2);
        g.SetTag(40, HiddenTags.FakeZone, 1);
        Assert.True(g.IsInZone(m, 1));
        Assert.False(g.IsInZone(m, 2));

        Assert.Equal("BG32_172", HiddenState.ResolveDeathrattleToken("AutoAssembler.Deathrattle"));
        Assert.Equal("BG32_172_G", HiddenState.ResolveDeathrattleToken("AutoAssembler.GoldenDeathrattle"));
        Assert.Equal("BG_BOT_312", HiddenState.ResolveDeathrattleToken("ReplicatingMenace.Anything"));
        Assert.Equal("TB_BaconUps_032", HiddenState.ResolveDeathrattleToken("ReplicatingMenace.GoldenDeathrattle"));
        Assert.Equal("BG27_004t", HiddenState.ResolveDeathrattleToken("GenericDeathrattles.Crab"));
        Assert.Equal("BG27_004t", HiddenState.ResolveDeathrattleToken("GenericDeathrattles.Deathrattle"));
        Assert.Equal("BG27_004_Gt", HiddenState.ResolveDeathrattleToken("GenericDeathrattles.CrabGolden"));
        Assert.Equal("BG27_004_Gt", HiddenState.ResolveDeathrattleToken("GenericDeathrattles.GoldenDeathrattle"));
        Assert.Equal("BG37_Giant_900", HiddenState.ResolveDeathrattleToken("GenericDeathrattles.Plants"));
        Assert.Equal("BG21_HERO_030p", HiddenState.ResolveDeathrattleToken("GenericDeathrattles.SneedHeroPower"));
        Assert.Equal("BG22_HERO_001p_t1_s", HiddenState.ResolveDeathrattleToken("GenericDeathrattles.EarthInvocationDeathrattle"));
        Assert.Equal("BG22_HERO_001p_t1", HiddenState.ResolveDeathrattleToken("BrukanInvocationDeathrattles.1"));
        Assert.Equal("BG22_HERO_001p_t2", HiddenState.ResolveDeathrattleToken("BrukanInvocationDeathrattles.2"));
        Assert.Equal("BG22_HERO_001p_t3", HiddenState.ResolveDeathrattleToken("BrukanInvocationDeathrattles.3"));
        Assert.Equal("BG22_HERO_001p_t4", HiddenState.ResolveDeathrattleToken("BrukanInvocationDeathrattles.4"));
        Assert.Equal("BG30_119", HiddenState.ResolveDeathrattleToken("Scallywag.Deathrattle"));
        Assert.Equal("BG30_119_G", HiddenState.ResolveDeathrattleToken("Scallywag.GoldenDeathrattle"));
        Assert.Equal("BG21_000", HiddenState.ResolveDeathrattleToken("Leapfrogger.Deathrattle"));
        Assert.Equal("BG21_000_G", HiddenState.ResolveDeathrattleToken("Leapfrogger.GoldenDeathrattle"));
        Assert.Equal("BG30_MagicItem_917", HiddenState.ResolveDeathrattleToken("RustyTrident.Deathrattle"));
        Assert.Equal("BG30_MagicItem_411", HiddenState.ResolveDeathrattleToken("HoggyBank.Deathrattle"));
        Assert.Equal("BG30_MagicItem_952", HiddenState.ResolveDeathrattleToken("JarredFrostling.Deathrattle"));
        Assert.Null(HiddenState.ResolveDeathrattleToken("NoDot"));
        Assert.Null(HiddenState.ResolveDeathrattleToken("Unknown.Deathrattle"));
    }

    private static HiddenState BuildSnapshotState(CardDb cards)
    {
        var g = new HiddenState();
        g.Reset();
        g.Ensure(1);
        g.GameEid = 1;
        g.SetTag(1, HiddenTags.Turn, 1);
        g.Ensure(2);
        g.SetTag(2, HiddenTags.PlayerId, 2);
        g.Ensure(3);
        g.SetTag(3, HiddenTags.PlayerId, 10);
        g.LocalId = 2;
        g.OppId = 10;

        HiddenEntity Make(int id, string? cardId, int type, int controller, int zone, int zonePos = 0)
        {
            var e = g.Ensure(id);
            e.CardId = cardId;
            g.SetTag(id, HiddenTags.CardType, type);
            g.SetTag(id, HiddenTags.Controller, controller);
            g.SetTag(id, HiddenTags.Zone, zone);
            if (zonePos != 0) g.SetTag(id, HiddenTags.ZonePosition, zonePos);
            return e;
        }

        // 自分の盤面のミニオン（金色、耐性、挑発、聖盾、復活、スクリプト 3）
        var m = Make(50, "BG21_000", 4, 2, 1, 1);
        g.SetTag(50, HiddenTags.Atk, 5);
        g.SetTag(50, HiddenTags.Health, 6);
        g.SetTag(50, HiddenTags.Damage, 1);
        g.SetTag(50, HiddenTags.Premium, 1);
        g.SetTag(50, HiddenTags.Taunt, 1);
        g.SetTag(50, HiddenTags.DivineShield, 1);
        g.SetTag(50, HiddenTags.Reborn, 1);
        g.SetTag(50, HiddenTags.KeywordResilient, 1);
        g.SetTag(50, HiddenTags.Script1, 3);

        // 付いているエンチャント: カニのデスラトル、固定の buff、latest_id のエンチャント
        var e60 = Make(60, "BG27_004e", 6, 2, 1);
        g.SetTag(60, HiddenTags.Attached, 50);
        var e61 = Make(61, "BG30_MagicItem_962e", 6, 2, 1);
        g.SetTag(61, HiddenTags.Attached, 50);
        var e62 = Make(62, null, 6, 2, 1);
        e62.LatestCardId = "BG28_825e";
        g.SetTag(62, HiddenTags.Attached, 50);
        g.SetTag(62, HiddenTags.Script1, 2);
        g.SetTag(62, HiddenTags.Script2, 4);

        Make(51, "BG21_000", 4, 2, 3, 1); // 自分の手札のミニオン
        Make(52, "BG21_000", 4, 10, 3, 1); // 相手の手札のミニオン

        var hp = Make(70, "TB_BaconShop_HP_103", 10, 2, 1);

        // クエストと報酬、秘策、神祇、永続効果
        var q = Make(80, "BG24_Quest_1", 5, 2, 7);
        g.SetTag(80, HiddenTags.Quest, 1);
        g.SetTag(80, HiddenTags.QuestRewardDbid, 2000);
        g.SetTag(80, HiddenTags.QuestProgress, 2);
        g.SetTag(80, HiddenTags.QuestProgressTotal, 5);
        var claim = Make(82, "BG24_Reward", 40, 2, 1);
        claim.LatestCardId = "BG24_Reward";
        Make(81, "TB_Bacon_Secrets_12", 5, 2, 7);
        g.SetTag(81, HiddenTags.Secret, 1);
        Make(83, "BG_OldGod", 4, 2, 7);
        g.SetTag(83, HiddenTags.Objective, 1);
        g.SetTag(83, HiddenTags.EvolutionCardId, 3000);
        g.SetTag(83, HiddenTags.OverwriteAtk, 7);
        g.SetTag(83, HiddenTags.OverwriteHealth, 8);
        Make(84, "BG24_Effect", 5, 2, 7);
        g.SetTag(84, HiddenTags.Objective, 1);
        Make(85, "BG24_Effect", 5, 2, 7);
        g.SetTag(85, HiddenTags.Objective, 1);

        // プレイヤーのカウンタ（プレイヤー Entity 2 のタグとエンチャント）
        g.SetTag(2, HiddenTags.Battlecry, 7);
        g.SetTag(2, HiddenTags.ElementalPlay, 2);
        g.SetTag(2, HiddenTags.TotalDamageTaken, 4);
        g.SetTag(2, HiddenTags.BloodGemAtk, 2);
        g.SetTag(2, HiddenTags.BloodGemHp, 1);
        g.SetTag(2, HiddenTags.SpellsPlayed, 5);
        g.SetTag(2, HiddenTags.ResourcesSpent, 9);
        var e90 = Make(90, "BG25_008pe", 6, 2, 1);
        g.SetTag(90, HiddenTags.Attached, 2);
        g.SetTag(90, HiddenTags.Script1, 3);
        g.SetTag(90, HiddenTags.Script3, 5);
        var e91 = Make(91, "BG26_159pe", 6, 2, 1);
        g.SetTag(91, HiddenTags.Attached, 2);
        g.SetTag(91, HiddenTags.Script1, 3);
        g.SetTag(91, HiddenTags.Script2, 4);
        return g;
    }

    [Fact]
    public void SnapshotBuilder_CollectsHiddenState()
    {
        using var dir = new TempDir();
        var cards = FixtureCards(dir);
        var state = BuildSnapshotState(cards);
        var snap = new HiddenSnapshotBuilder(state, cards).Snapshot();

        var human = snap.Human;
        var minion = Assert.Single(human.Board);
        Assert.Equal("BG21_000", minion.Id);
        Assert.Equal(5, minion.Attack);
        Assert.Equal(5, minion.Health);
        Assert.True(minion.Golden);
        Assert.Equal(new[] { "taunt", "divine_shield", "reborn", "resilient" }, minion.Keywords);
        Assert.Equal(new[] { 3, 0, 0, 0, 0, 0 }, minion.Script);
        Assert.Equal(new[] { "BG27_004t" }, minion.Deathrattles);
        Assert.Equal(2, minion.Buffs!.Count);
        Assert.Equal("BG30_MagicItem_962e", minion.Buffs[0].Id);
        Assert.Equal(("BG28_825e", 2, 4), (minion.Buffs[1].Id, minion.Buffs[1].Attack, minion.Buffs[1].Health));
        Assert.Equal(50, minion.EntityId);

        Assert.Equal("BG21_000", Assert.Single(human.Hand).Id);
        Assert.Equal("BG21_000", Assert.Single(snap.Opponent.Hand).Id);
        Assert.Empty(snap.Opponent.Board);

        var power = Assert.Single(human.Powers!);
        Assert.Equal("TB_BaconShop_HP_103", power.Card);
        Assert.Equal(0, power.UsesTurn);
        Assert.Null(power.Target);

        Assert.Equal(2, human.Quests.Count);
        Assert.Equal("BG24_Quest_1", human.Quests[0].Card);
        Assert.Equal("BG24_Reward", human.Quests[0].Reward);
        Assert.Equal(2, human.Quests[0].Progress);
        Assert.Equal(5, human.Quests[0].Goal);
        Assert.Null(human.Quests[1].Card);
        Assert.Null(human.Quests[1].Progress);
        Assert.Equal("BG24_Reward", human.Quests[1].Reward);
        Assert.Equal(new[] { "BG24_Reward" }, human.Rewards);
        Assert.Equal(new[] { "TB_Bacon_Secrets_12" }, human.Secrets);

        Assert.Equal("BG24_Deity", human.Deity!.Card);
        Assert.Equal(7, human.Deity.Attack);
        Assert.Equal(8, human.Deity.Health);
        Assert.False(human.Deity.Golden);
        var effect = Assert.Single(human.Effects!);
        Assert.Equal(("BG24_Effect", 2), (effect.Card, effect.Stacks));

        var stats = human.Stats!;
        Assert.Equal(7, stats.BattlecriesTriggered);
        Assert.Equal(2, stats.ElementalsPlayed);
        Assert.Equal(3, stats.EternalKnightDeaths);
        Assert.Equal(5, stats.KnightBonus);
        Assert.Equal(3, stats.GemAtk);
        Assert.Equal(4, stats.GemHp);
        Assert.Equal(4, stats.DamageTakenTotal);
        Assert.Empty(stats.RaceBonus);
        Assert.Equal(0, stats.GrowingOozeBonus);
        Assert.Equal(5, stats.SpellsCast);
        Assert.Equal(9, stats.GoldSpentTotal);
        Assert.NotNull(snap.Opponent.Stats);
        Assert.Null(snap.Opponent.Stats!.SpellsCast);
        Assert.Null(snap.Opponent.Stats!.GoldSpentTotal);

        // 金色カードは基本カードに戻る
        Assert.Equal("BG21_000", cards.CanonicalCardId("TEST_GOLD"));
        Assert.Equal("BG21_000", cards.CanonicalCardId("TEST_GOLD"));
    }

    [Fact]
    public void SnapshotBuilder_CapturesReflectedMinionForReferencingEnchantments()
    {
        using var dir = new TempDir();
        var cards = FixtureCards(dir);
        var g = new HiddenState();
        g.Reset();
        g.Ensure(1);
        g.GameEid = 1;
        g.SetTag(1, HiddenTags.Turn, 1);
        g.Ensure(2);
        g.SetTag(2, HiddenTags.PlayerId, 2);
        g.Ensure(3);
        g.SetTag(3, HiddenTags.PlayerId, 10);
        g.LocalId = 2;
        g.OppId = 10;

        HiddenEntity Make(int id, string? cardId, int type, int controller, int zone, int zonePos = 0)
        {
            var e = g.Ensure(id);
            e.CardId = cardId;
            g.SetTag(id, HiddenTags.CardType, type);
            g.SetTag(id, HiddenTags.Controller, controller);
            g.SetTag(id, HiddenTags.Zone, zone);
            if (zonePos != 0) g.SetTag(id, HiddenTags.ZonePosition, zonePos);
            return e;
        }

        // 盤面のミニオン 3 体。それぞれ 825e（Script1）、825_Ge（ScriptEntity1）、321e（Script2 の dbf）が付く
        Make(50, "BG21_000", 4, 2, 1, 1);
        Make(51, "BG21_000", 4, 2, 1, 2);
        Make(52, "BG21_000", 4, 2, 1, 3);
        var e60 = Make(60, "BG37_Giant_825e", 6, 2, 1);
        g.SetTag(60, HiddenTags.Attached, 50);
        g.SetTag(60, HiddenTags.Script1, 70);
        var e61 = Make(61, "BG37_Giant_825_Ge", 6, 2, 1);
        g.SetTag(61, HiddenTags.Attached, 51);
        g.SetTag(61, HiddenTags.ScriptEntity1, 71);
        var e62 = Make(62, "BG37_Giant_825e", 6, 2, 1);
        g.SetTag(62, HiddenTags.Attached, 51);
        g.SetTag(62, HiddenTags.Script1, 72);
        var e63 = Make(63, "BG37_321e", 6, 2, 1);
        g.SetTag(63, HiddenTags.Attached, 52);
        g.SetTag(63, HiddenTags.Script2, 1001);

        // 参照先のミニオン（盤面には出さない墓地の Entity）。70 は金色でバフ付き
        Make(70, "BG21_000", 4, 2, 4);
        g.SetTag(70, HiddenTags.Atk, 9);
        g.SetTag(70, HiddenTags.Health, 8);
        g.SetTag(70, HiddenTags.Damage, 2);
        g.SetTag(70, HiddenTags.Premium, 1);
        g.SetTag(70, HiddenTags.Taunt, 1);
        var b70 = Make(73, "BG30_MagicItem_962e", 6, 2, 1);
        g.SetTag(73, HiddenTags.Attached, 70);
        Make(71, "BG21_000", 4, 2, 4);
        g.SetTag(71, HiddenTags.Atk, 4);
        g.SetTag(71, HiddenTags.Health, 4);
        Make(72, "BG21_000", 4, 2, 4);
        g.SetTag(72, HiddenTags.Atk, 6);
        g.SetTag(72, HiddenTags.Health, 6);

        var snap = new HiddenSnapshotBuilder(g, cards).Snapshot();
        Assert.Equal(3, snap.Human.Board.Count);

        var reflection = snap.Human.Board[0].Buffs!.Single(b => b.Id == "BG37_Giant_825e");
        Assert.NotNull(reflection.Reflected);
        Assert.Equal("BG21_000", reflection.Reflected!.Id);
        Assert.Equal(9, reflection.Reflected.Attack);
        Assert.Equal(6, reflection.Reflected.Health);
        Assert.True(reflection.Reflected.Golden);
        Assert.Equal(new[] { "taunt" }, reflection.Reflected.Keywords);
        Assert.Equal("BG30_MagicItem_962e", reflection.Reflected.Buffs!.Single().Id);

        var goldenReflection = snap.Human.Board[1].Buffs!.Single(b => b.Id == "BG37_Giant_825_Ge");
        Assert.NotNull(goldenReflection.Reflected);
        Assert.Equal(4, goldenReflection.Reflected!.Attack);
        Assert.Equal(4, goldenReflection.Reflected.Health);
        Assert.False(goldenReflection.Reflected.Golden);

        var scriptReflection = snap.Human.Board[1].Buffs!.Single(b => b.Id == "BG37_Giant_825e");
        Assert.Equal(6, scriptReflection.Reflected!.Attack);
        Assert.Equal(6, scriptReflection.Reflected.Health);

        var cunning = snap.Human.Board[2].Buffs!.Single(b => b.Id == "BG37_321e");
        Assert.Equal("BG21_000", cunning.Reflected!.Id);
        Assert.Equal(0, cunning.Reflected.Attack);
        Assert.Equal(0, cunning.Reflected.Health);

        var json = JObject.Parse(Newtonsoft.Json.JsonConvert.SerializeObject(snap.Human.Board[0], JsonSettings.Create()));
        var reflectedJson = Assert.IsType<JObject>(json["buffs"]!.Children().Single(b => (string?)b["id"] == "BG37_Giant_825e")!["reflected"]);
        Assert.Equal("BG21_000", (string?)reflectedJson["id"]);
        Assert.Equal(9, (int)reflectedJson["attack"]!);
        Assert.Equal(6, (int)reflectedJson["health"]!);
        Assert.True((bool)reflectedJson["golden"]!);
        Assert.NotNull(reflectedJson["buffs"]);
        Assert.DoesNotContain(reflectedJson.Descendants().OfType<JValue>(), v => v.Type == JTokenType.Null);
    }

    [Fact]
    public void SnapshotBuilder_ResolvesHiddenDeathrattleTokens()
    {
        using var dir = new TempDir();
        var cards = FixtureCards(dir);
        var g = new HiddenState();
        g.Reset();
        g.Ensure(1);
        g.GameEid = 1;
        g.SetTag(1, HiddenTags.Turn, 1);
        g.Ensure(2);
        g.SetTag(2, HiddenTags.PlayerId, 2);
        g.LocalId = 2;
        g.OppId = 10;

        HiddenEntity Make(int id, string? cardId, int type, int controller, int zone, int zonePos = 0)
        {
            var e = g.Ensure(id);
            e.CardId = cardId;
            g.SetTag(id, HiddenTags.CardType, type);
            g.SetTag(id, HiddenTags.Controller, controller);
            g.SetTag(id, HiddenTags.Zone, zone);
            if (zonePos != 0) g.SetTag(id, HiddenTags.ZonePosition, zonePos);
            return e;
        }

        Make(50, "BG21_000", 4, 2, 1, 1);
        var enchantments = new[]
        {
            "BG_BOT_312e", "TB_BaconUps_032e", "UNG_999t2e", "BG21_HERO_030pe",
            "BG22_HERO_001p_t1e", "BG22_HERO_001_Buddy_e1", "BG22_HERO_001_Buddy_e2",
            "BG22_HERO_001_Buddy_e3", "BG22_HERO_001_Buddy_e4",
            "BG27_004e", "BG27_004_Ge",
            "BG30_119e", "BG30_119_Ge", "BG21_000e", "BG21_000_Ge",
            "BG30_MagicItem_917e", "BG30_MagicItem_411e", "BG30_MagicItem_952e",
        };
        for (var i = 0; i < enchantments.Length; i++)
        {
            var ench = Make(100 + i, enchantments[i], 6, 2, 1);
            g.SetTag(ench.Id, HiddenTags.Attached, 50);
        }

        var minion = Assert.Single(new HiddenSnapshotBuilder(g, cards).Snapshot().Human.Board);
        Assert.Equal(new[]
        {
            "BG_BOT_312", "TB_BaconUps_032", "BG37_Giant_900", "BG21_HERO_030p",
            "BG22_HERO_001p_t1_s", "BG22_HERO_001p_t1", "BG22_HERO_001p_t2",
            "BG22_HERO_001p_t3", "BG22_HERO_001p_t4",
            "BG27_004t", "BG27_004_Gt",
            "BG30_119", "BG30_119_G", "BG21_000", "BG21_000_G",
            "BG30_MagicItem_917", "BG30_MagicItem_411", "BG30_MagicItem_952",
        }, minion.Deathrattles);
    }

    private static HiddenState BuildPatcherState(CardDb cards)
    {
        var g = new HiddenState();
        g.Reset();
        g.Ensure(1);
        g.GameEid = 1;
        g.SetTag(1, HiddenTags.Turn, 1);
        g.Ensure(2);
        g.SetTag(2, HiddenTags.PlayerId, 2);
        g.Ensure(3);
        g.SetTag(3, HiddenTags.PlayerId, 10);
        g.LocalId = 2;
        g.OppId = 10;
        var m = g.Ensure(50);
        m.CardId = "BG21_000";
        g.SetTag(50, HiddenTags.CardType, 4);
        g.SetTag(50, HiddenTags.Controller, 2);
        g.SetTag(50, HiddenTags.Zone, 1);
        g.SetTag(50, HiddenTags.ZonePosition, 1);
        g.SetTag(50, HiddenTags.Atk, 3);
        g.SetTag(50, HiddenTags.Health, 3);
        return g;
    }

    [Fact]
    public void CombatPatcher_ReconcilesCrabDeathrattle()
    {
        using var dir = new TempDir();
        var cards = FixtureCards(dir);
        var state = BuildPatcherState(cards);
        var snap = new HiddenSnapshotBuilder(state, cards).Snapshot();
        var blocks = new List<HiddenBlock>
        {
            new() { Type = "TRIGGER", Source = 50, CardId = "BG21_000", TriggerKeyword = "DEATHRATTLE" },
        };
        var patcher = new HiddenCombatPatcher(state, snap, blocks, cards);
        state.SetTag(50, HiddenTags.Zone, 4); // 死んで墓地へ
        patcher.OnFullEntity(60, "BG27_004t2", true);
        state.Ensure(70); // タグ変化の対象は既存エンティティ
        patcher.OnTagChange(70, 39, 0, 70, true); // 攻撃でフラッシュ
        Assert.Equal(new[] { "BG27_004t2" }, Assert.Single(snap.Human.Board).Deathrattles);
        Assert.True(Assert.Single(snap.Human.Board).Updated);
    }

    [Fact]
    public void CombatPatcher_ReconcilesMagnetizedAutomaton()
    {
        using var dir = new TempDir();
        var cards = FixtureCards(dir);
        var state = BuildPatcherState(cards);
        var snap = new HiddenSnapshotBuilder(state, cards).Snapshot();
        var blocks = new List<HiddenBlock>
        {
            new() { Type = "TRIGGER", Source = 50, CardId = "BG21_000", TriggerKeyword = "DEATHRATTLE" },
        };
        var patcher = new HiddenCombatPatcher(state, snap, blocks, cards);
        state.SetTag(50, HiddenTags.Zone, 4);
        var gold = state.Ensure(61);
        gold.CardId = "BG_TTN_401_G";
        patcher.OnFullEntity(61, "BG_TTN_401", true);
        patcher.OnEnd();
        Assert.Equal(new[] { "BG32_172_G" }, Assert.Single(snap.Human.Board).Deathrattles);
    }

    private static HiddenState NewHiddenState(bool withAnomaly = false)
    {
        var g = new HiddenState();
        g.Reset();
        g.Ensure(1);
        g.GameEid = 1;
        g.SetTag(1, HiddenTags.Turn, 1);
        if (withAnomaly) g.SetTag(1, HiddenTags.BaconGlobalAnomalyDbid, 103541);
        g.Ensure(2);
        g.SetTag(2, HiddenTags.PlayerId, 2);
        g.Ensure(3);
        g.SetTag(3, HiddenTags.PlayerId, 10);
        g.LocalId = 2;
        g.OppId = 10;
        return g;
    }

    private static HiddenEntity MakeEntity(HiddenState g, int id, string? cardId, int type, int controller, int zone, int zonePos = 0)
    {
        var e = g.Ensure(id);
        e.CardId = cardId;
        e.LatestCardId = cardId;
        g.SetTag(id, HiddenTags.CardType, type);
        g.SetTag(id, HiddenTags.Controller, controller);
        g.SetTag(id, HiddenTags.Zone, zone);
        if (zonePos != 0) g.SetTag(id, HiddenTags.ZonePosition, zonePos);
        return e;
    }

    [Fact]
    public void SnapshotBuilder_CollectsHiddenTrinkets()
    {
        using var dir = new TempDir();
        var cards = FixtureCards(dir);
        var g = NewHiddenState();
        var humanTrinket = MakeEntity(g, 95, "BG35_MagicItem_754", 44, 2, 1, 1);
        g.SetTag(humanTrinket.Id, HiddenTags.BaconTrinket, 1);
        var oppTrinket = MakeEntity(g, 96, "BG35_MagicItem_732", 44, 10, 1, 1);
        g.SetTag(oppTrinket.Id, HiddenTags.BaconTrinket, 1);

        var snap = new HiddenSnapshotBuilder(g, cards).Snapshot();
        var ht = Assert.Single(snap.Human.Trinkets!);
        Assert.Equal("BG35_MagicItem_754", ht.Id);
        Assert.Equal(95, ht.EntityId);
        Assert.Null(ht.Buffs);
        Assert.Null(ht.Saved);
        var ot = Assert.Single(snap.Opponent.Trinkets!);
        Assert.Equal("BG35_MagicItem_732", ot.Id);
        Assert.Equal(96, ot.EntityId);
    }

    [Fact]
    public void CombatPatcher_UpdatesTrinketEnchantment()
    {
        using var dir = new TempDir();
        var cards = FixtureCards(dir);
        var g = NewHiddenState();
        var trinketEnt = MakeEntity(g, 90, "BG35_MagicItem_754", 44, 10, 1, 1);
        g.SetTag(trinketEnt.Id, HiddenTags.BaconTrinket, 1);
        var ench = MakeEntity(g, 91, "BG35_MagicItem_754e", 6, 10, 1);
        g.SetTag(ench.Id, HiddenTags.Creator, 90);
        g.SetTag(ench.Id, HiddenTags.Script1, 5);
        g.SetTag(ench.Id, HiddenTags.Script2, 7);

        var snap = new HiddenSnapshotBuilder(g, cards).Snapshot();
        var patcher = new HiddenCombatPatcher(g, snap, new List<HiddenBlock>(), cards);
        var block = new HiddenBlock { Type = "TRIGGER", Source = 90, CardId = "BG35_MagicItem_754", TriggerKeyword = "TRIGGER_VISUAL" };
        patcher.OnBlockEnd(block);

        var trinket = Assert.Single(snap.Opponent.Trinkets!);
        var buff = Assert.Single(trinket.Buffs!);
        Assert.Equal(("BG35_MagicItem_754e", 5, 7), (buff.Id, buff.Attack, buff.Health));
        Assert.Null(buff.Updated);
        Assert.True(trinket.Updated);
        patcher.OnBlockEnd(block);
        Assert.Single(trinket.Buffs!);
    }

    [Fact]
    public void CombatPatcher_UpdatesFadingReflection()
    {
        using var dir = new TempDir();
        var cards = FixtureCards(dir);
        var g = NewHiddenState();
        var graverobber = MakeEntity(g, 70, "BG37_Giant_825", 4, 2, 1, 1);
        g.SetTag(graverobber.Id, HiddenTags.Atk, 4);
        g.SetTag(graverobber.Id, HiddenTags.Health, 4);
        var ench = MakeEntity(g, 60, "BG37_Giant_825e", 6, 2, 1);
        g.SetTag(ench.Id, HiddenTags.Attached, 70);

        var snap = new HiddenSnapshotBuilder(g, cards).Snapshot();
        var minion = Assert.Single(snap.Human.Board);
        var buff = Assert.Single(minion.Buffs!);
        Assert.Equal("BG37_Giant_825e", buff.Id);
        Assert.Null(buff.Reflected);
        Assert.Null(buff.Updated);

        var summoned = MakeEntity(g, 80, "BG21_000", 4, 2, 1);
        g.SetTag(summoned.Id, HiddenTags.Creator, 70);
        g.SetTag(summoned.Id, HiddenTags.CopiedFromEntityId, 999);
        g.SetTag(summoned.Id, HiddenTags.Atk, 6);
        g.SetTag(summoned.Id, HiddenTags.Health, 7);
        var patcher = new HiddenCombatPatcher(g, snap, new List<HiddenBlock>(), cards);
        patcher.OnBlockEnd(new HiddenBlock { Type = "TRIGGER", Source = 70, CardId = "BG37_Giant_825", TriggerKeyword = "DEATHRATTLE" });

        Assert.NotNull(buff.Reflected);
        Assert.Equal("BG21_000", buff.Reflected!.Id);
        Assert.Equal(6, buff.Reflected.Attack);
        Assert.Equal(7, buff.Reflected.Health);
        Assert.True(buff.Updated);
        Assert.False(minion.Updated);
    }

    [Fact]
    public void CombatPatcher_UpdatesTimewarpedMagnanimoose()
    {
        using var dir = new TempDir();
        var cards = FixtureCards(dir);
        var g = NewHiddenState();
        var magnanimoose = MakeEntity(g, 70, "BG34_Giant_619", 4, 2, 1, 1);
        g.SetTag(magnanimoose.Id, HiddenTags.Atk, 4);
        g.SetTag(magnanimoose.Id, HiddenTags.Health, 4);
        var snap = new HiddenSnapshotBuilder(g, cards).Snapshot();
        var minion = Assert.Single(snap.Human.Board);
        Assert.Null(minion.Buffs);
        var s1 = MakeEntity(g, 80, "BG21_000", 4, 2, 1);
        g.SetTag(s1.Id, HiddenTags.Creator, 70);
        g.SetTag(s1.Id, HiddenTags.Atk, 5);
        g.SetTag(s1.Id, HiddenTags.Health, 6);
        var s2 = MakeEntity(g, 81, "BG21_000", 4, 2, 1);
        g.SetTag(s2.Id, HiddenTags.Creator, 70);
        g.SetTag(s2.Id, HiddenTags.Atk, 3);
        g.SetTag(s2.Id, HiddenTags.Health, 8);
        var patcher = new HiddenCombatPatcher(g, snap, new List<HiddenBlock>(), cards);
        var block = new HiddenBlock { Type = "TRIGGER", Source = 70, CardId = "BG34_Giant_619", TriggerKeyword = "DEATHRATTLE" };
        patcher.OnBlockEnd(block);

        var buff = Assert.Single(minion.Buffs!);
        Assert.Equal("BACON_FAKE_Magnanimoose_Enchantment", buff.Id);
        Assert.Equal((0, 0), (buff.Attack, buff.Health));
        Assert.Null(buff.Updated);
        Assert.True(minion.Updated);
        Assert.Equal(2, buff.Summoned!.Count);
        Assert.Equal(("BG21_000", 5, 6), (buff.Summoned[0].Id, buff.Summoned[0].Attack, buff.Summoned[0].Health));
        Assert.Equal(("BG21_000", 3, 8), (buff.Summoned[1].Id, buff.Summoned[1].Attack, buff.Summoned[1].Health));
        patcher.OnBlockEnd(block);
        Assert.Single(minion.Buffs!);
    }

    [Fact]
    public void CombatPatcher_AttachesGolemancyAndSacrificeGiftsFromCreationTags()
    {
        using var dir = new TempDir();
        var cards = FixtureCards(dir);
        var g = NewHiddenState();
        MakeEntity(g, 50, "BG21_000", 4, 2, 1, 1);
        MakeEntity(g, 51, "BG31_999", 4, 2, 1, 2);
        MakeEntity(g, 52, "BG36_360t9", 4, 2, 1, 3);
        MakeEntity(g, 53, "BG21_000", 4, 2, 1, 4);
        var snap = new HiddenSnapshotBuilder(g, cards).Snapshot();
        var target = snap.Human.Board.Single(m => m.EntityId == 50);
        var copies = snap.Human.Board.Single(m => m.EntityId == 51);
        var paradox = snap.Human.Board.Single(m => m.EntityId == 52);
        var other = snap.Human.Board.Single(m => m.EntityId == 53);
        var blocks = new List<HiddenBlock>
        {
            new() { Type = "TRIGGER", Source = 60, CardId = "BG36_MidGameEffect_000t61e2", TriggerKeyword = "DEATHRATTLE" },
        };
        var patcher = new HiddenCombatPatcher(g, snap, blocks, cards);

        patcher.OnCreationTag(61, "BG36_MidGameEffect_000t61e2", HiddenTags.Creator, 50);
        patcher.OnCreationTag(61, "BG36_MidGameEffect_000t61e2", HiddenTags.Creator, 50);
        patcher.OnCreationTag(62, "BG36_MidGameEffect_000t61e2", HiddenTags.Creator, 51);
        patcher.OnCreationTag(63, "BG36_MidGameEffect_000t61e2", HiddenTags.Creator, 52);
        var golem = Assert.Single(target.Buffs!);
        Assert.Equal("BG36_MidGameEffect_000t61e", golem.Id);
        Assert.True(golem.Updated);
        Assert.Null(copies.Buffs);
        Assert.Null(paradox.Buffs);

        blocks[0] = new HiddenBlock { Type = "TRIGGER", Source = 64, CardId = "BG36_MidGameEffect_000te3", TriggerKeyword = "DEATHRATTLE" };
        patcher.OnCreationTag(64, "BG36_MidGameEffect_000te3", HiddenTags.Creator, 50);
        patcher.OnCreationTag(65, "BG36_MidGameEffect_000te3", HiddenTags.Creator, 51);
        blocks[0] = new HiddenBlock { Type = "TRIGGER", Source = 66, CardId = "BG36_MidGameEffect_000t2e3", TriggerKeyword = "DEATHRATTLE" };
        patcher.OnCreationTag(66, "BG36_MidGameEffect_000t2e3", HiddenTags.Creator, 50);
        patcher.OnCreationTag(67, "BG36_MidGameEffect_000t2e3", HiddenTags.Creator, 51);
        Assert.Equal(3, target.Buffs!.Count);
        Assert.Contains(target.Buffs, b => b.Id == "BG36_MidGameEffect_000t61e" && b.Updated == true);
        Assert.Contains(target.Buffs, b => b.Id == "BG36_MidGameEffect_000te2" && b.Updated == true);
        Assert.Contains(target.Buffs, b => b.Id == "BG36_MidGameEffect_000t2e2" && b.Updated == true);
        Assert.Null(copies.Buffs);

        blocks[0] = new HiddenBlock { Type = "TRIGGER", Source = 68, CardId = "BG36_MidGameEffect_000t61e2", TriggerKeyword = "TRIGGER_VISUAL" };
        patcher.OnCreationTag(68, "BG36_MidGameEffect_000t61e2", HiddenTags.Creator, 53);
        Assert.Null(other.Buffs);
    }

    [Fact]
    public void CombatPatcher_UpdatesSoulFermenterSavedMinions()
    {
        using var dir = new TempDir();
        var cards = FixtureCards(dir);
        var g = NewHiddenState();
        var trinketEnt = MakeEntity(g, 90, "BG35_MagicItem_732", 44, 10, 1, 1);
        g.SetTag(trinketEnt.Id, HiddenTags.BaconTrinket, 1);
        var snap = new HiddenSnapshotBuilder(g, cards).Snapshot();
        var block = new HiddenBlock { Type = "TRIGGER", Source = 90, CardId = "BG35_MagicItem_732", TriggerKeyword = "TRIGGER_VISUAL" };
        var blocks = new List<HiddenBlock> { block };
        var patcher = new HiddenCombatPatcher(g, snap, blocks, cards);
        for (var i = 0; i < 5; i++)
        {
            var eid = 100 + i;
            patcher.OnShowEntity(eid, "BG21_000");
            patcher.OnCreationTag(eid, "BG21_000", HiddenTags.CardType, 4);
            patcher.OnCreationTag(eid, "BG21_000", HiddenTags.Atk, i + 1);
            patcher.OnCreationTag(eid, "BG21_000", HiddenTags.Health, i + 10);
        }
        patcher.OnBlockEnd(block);

        var trinket = Assert.Single(snap.Opponent.Trinkets!);
        Assert.True(trinket.Updated);
        Assert.Equal(2, trinket.Saved!.Count);
        Assert.Equal(("BG21_000", 1, 10), (trinket.Saved[0].Id, trinket.Saved[0].Attack, trinket.Saved[0].Health));
        Assert.Equal(("BG21_000", 2, 11), (trinket.Saved[1].Id, trinket.Saved[1].Attack, trinket.Saved[1].Health));
        patcher.OnBlockEnd(block);
        Assert.Equal(2, trinket.Saved!.Count);
    }

    [Fact]
    public void CombatPatcher_UpdatesBackToBackSpellBonus()
    {
        using var dir = new TempDir();
        var cards = FixtureCards(dir);
        var g = NewHiddenState();
        var src = MakeEntity(g, 90, "BG35_952", 5, 10, 1, 1);
        var ench = MakeEntity(g, 91, "BG35_952e", 6, 10, 1);
        g.SetTag(ench.Id, HiddenTags.Creator, 90);
        g.SetTag(ench.Id, HiddenTags.Script1, 8);
        g.SetTag(ench.Id, HiddenTags.Script2, 12);
        var snap = new HiddenSnapshotBuilder(g, cards).Snapshot();
        var patcher = new HiddenCombatPatcher(g, snap, new List<HiddenBlock>(), cards);
        var block = new HiddenBlock { Type = "POWER", Source = 90, CardId = "BG35_952" };
        patcher.OnBlockEnd(block);
        Assert.Equal(8, snap.Opponent.Stats!.BackToBackAtk);
        Assert.Equal(12, snap.Opponent.Stats.BackToBackHp);

        g.SetTag(ench.Id, HiddenTags.Script1, 20);
        g.SetTag(ench.Id, HiddenTags.Script2, 30);
        patcher.OnBlockEnd(block);
        Assert.Equal(8, snap.Opponent.Stats.BackToBackAtk);
        Assert.Equal(12, snap.Opponent.Stats.BackToBackHp);
    }

    [Fact]
    public void SnapshotBuilder_InfersOpponentMalorneGoldSpent()
    {
        using var dir = new TempDir();
        var cards = FixtureCards(dir);
        var g = NewHiddenState();
        var malorne = MakeEntity(g, 50, "BG32_HERO_001_Buddy", 4, 10, 1, 1);
        g.SetTag(malorne.Id, HiddenTags.Atk, 13);
        g.SetTag(malorne.Id, HiddenTags.Health, 13);
        var buddye = MakeEntity(g, 60, "BG32_HERO_001_Buddye", 6, 10, 1);
        g.SetTag(buddye.Id, HiddenTags.Attached, 50);
        g.SetTag(buddye.Id, HiddenTags.Script1, 100);
        g.SetTag(buddye.Id, HiddenTags.Script2, 100);
        var buff = MakeEntity(g, 61, "TEST_ATTACHMENT", 6, 10, 1);
        g.SetTag(buff.Id, HiddenTags.Attached, 50);
        g.SetTag(buff.Id, HiddenTags.Script1, 2);
        g.SetTag(buff.Id, HiddenTags.Script2, 1);

        var snap = new HiddenSnapshotBuilder(g, cards).Snapshot();
        Assert.Equal(21, snap.Opponent.Stats!.GoldSpentTotal);
        Assert.Null(snap.Opponent.Stats.SpellsCast);

        var g2 = NewHiddenState();
        var golden = MakeEntity(g2, 50, "BG32_HERO_001_Buddy_G", 4, 10, 1, 1);
        g2.SetTag(golden.Id, HiddenTags.Atk, 20);
        g2.SetTag(golden.Id, HiddenTags.Health, 20);
        var snap2 = new HiddenSnapshotBuilder(g2, cards).Snapshot();
        Assert.Equal(15, snap2.Opponent.Stats!.GoldSpentTotal);
    }

    [Fact]
    public void CombatPatcher_InfersOpponentMalorneGoldSpentFromAtkChange()
    {
        using var dir = new TempDir();
        var cards = FixtureCards(dir);
        var g = NewHiddenState();
        var malorne = MakeEntity(g, 50, "BG32_HERO_001_Buddy", 4, 10, 1, 1);
        g.SetTag(malorne.Id, HiddenTags.Atk, 4);
        g.SetTag(malorne.Id, HiddenTags.Health, 5);
        var buddye = MakeEntity(g, 60, "BG32_HERO_001_Buddye", 6, 10, 1);
        g.SetTag(buddye.Id, HiddenTags.Attached, 50);
        var snap = new HiddenSnapshotBuilder(g, cards).Snapshot();
        Assert.Null(snap.Opponent.Stats!.GoldSpentTotal);

        var patcher = new HiddenCombatPatcher(g, snap, new List<HiddenBlock>(), cards, mayHaveOpponentMalorne: true);
        g.SetTag(malorne.Id, HiddenTags.Atk, 7);
        patcher.OnTagChange(50, HiddenTags.Atk, 4, 7, true);
        Assert.Equal(9, snap.Opponent.Stats.GoldSpentTotal);
        g.SetTag(malorne.Id, HiddenTags.Atk, 10);
        patcher.OnTagChange(50, HiddenTags.Atk, 7, 10, true);
        Assert.Equal(9, snap.Opponent.Stats.GoldSpentTotal);

        var g2 = NewHiddenState();
        var malorne2 = MakeEntity(g2, 50, "BG32_HERO_001_Buddy", 4, 10, 1, 1);
        g2.SetTag(malorne2.Id, HiddenTags.Atk, 4);
        g2.SetTag(malorne2.Id, HiddenTags.Health, 5);
        var buddye2 = MakeEntity(g2, 60, "BG32_HERO_001_Buddye", 6, 10, 1);
        g2.SetTag(buddye2.Id, HiddenTags.Attached, 50);
        var snap2 = new HiddenSnapshotBuilder(g2, cards).Snapshot();
        var patcher2 = new HiddenCombatPatcher(g2, snap2, new List<HiddenBlock>(), cards);
        g2.SetTag(malorne2.Id, HiddenTags.Atk, 7);
        patcher2.OnTagChange(50, HiddenTags.Atk, 4, 7, true);
        Assert.Null(snap2.Opponent.Stats!.GoldSpentTotal);
    }


    [Fact]
    public void Recorder_EmitsHiddenAtCombatStartAndOmitsItOtherwise()
    {
        static string P(string time, string body) => $"D {time} GameState.DebugPrintPower() - {body}";
        static string PL(string time) => $"D {time} GameState.DebugPrintPowerList() - Count=1";
        static string G(string time, string body) => $"D {time} GameState.DebugPrintGame() - {body}";
        const string T0 = "10:00:01.0000000";
        var lines = new List<string>
        {
            PL(T0),
            P(T0, "CREATE_GAME"),
            P(T0, "    GameEntity EntityID=4"),
            P(T0, "        tag=TURN value=0"),
            P(T0, "    Player EntityID=5 PlayerID=2 GameAccountId=[hi=1 lo=2]"),
            P(T0, "        tag=CARDTYPE value=PLAYER"),
            P(T0, "        tag=PLAYER_ID value=2"),
            P(T0, "        tag=RESOURCES value=3"),
            P(T0, "    Player EntityID=6 PlayerID=10 GameAccountId=[hi=0 lo=0]"),
            P(T0, "        tag=CARDTYPE value=PLAYER"),
            P(T0, "        tag=PLAYER_ID value=10"),
            P(T0, "        tag=BACON_DUMMY_PLAYER value=1"),
            P(T0, "TAG_CHANGE Entity=4 tag=STATE value=RUNNING "),
            G(T0, "GameType=GT_BATTLEGROUNDS"),
            G(T0, "PlayerID=2, PlayerName=Me"),
            G(T0, "PlayerID=10, PlayerName=Bobby"),
            // ターン 1 ショップ → 戦闘開始
            PL("10:01:00.0000000"),
            P("10:01:00.0000000", "TAG_CHANGE Entity=GameEntity tag=TURN value=1"),
            P("10:01:00.0000000", "FULL_ENTITY - Creating ID=200 CardID=BG21_000"),
            P("10:01:00.0000000", "    tag=CARDTYPE value=MINION"),
            P("10:01:00.0000000", "    tag=CONTROLLER value=10"),
            P("10:01:00.0000000", "    tag=ZONE value=PLAY"),
            P("10:01:00.0000000", "    tag=ZONE_POSITION value=1"),
            P("10:01:00.0000000", "    tag=ATK value=3"),
            P("10:01:00.0000000", "    tag=HEALTH value=3"),
            P("10:01:00.0000000", "    tag=TAUNT value=1"),
            PL("10:01:30.0000000"),
            P("10:01:30.0000000", "TAG_CHANGE Entity=GameEntity tag=TURN value=2"),
            P("10:01:30.0000000", "TAG_CHANGE Entity=GameEntity tag=3533 value=1 "),
            P("10:01:30.0000000", "TAG_CHANGE Entity=GameEntity tag=3533 value=0 "),
            PL("10:02:00.0000000"),
            P("10:02:00.0000000", "TAG_CHANGE Entity=GameEntity tag=TURN value=3"),
            P("10:02:00.0000000", "TAG_CHANGE Entity=4 tag=STATE value=COMPLETE "),
        };
        var meta = new SliceMeta
        {
            Session = "Hearthstone_2026_11_20_10_00_00",
            CreateGameTime = "10:00:01.0000000",
            GameType = "GT_BATTLEGROUNDS",
            BuildNumber = 255790,
            StartTime = new DateTimeOffset(new DateTime(2026, 11, 20, 10, 0, 1)),
            EndTime = new DateTimeOffset(new DateTime(2026, 11, 20, 10, 20, 0)),
        };
        var recorder = new GameRecorder(meta, CardDb.Empty);
        var clock = new SessionClock(SessionClock.ParseSessionName(meta.Session)!.Value);
        var parser = new PowerLogParser(recorder);
        foreach (var l in lines) parser.Feed(l, clock.ToDateTime(PowerLogLine.TimeOfDay(l)!.Value));
        parser.Finish();
        recorder.Finish();

        var log = recorder.Record!;
        var t1 = log.Turns.Single(t => t.Turn == 1);
        Assert.NotNull(t1.Hidden);
        var opp = Assert.Single(t1.Hidden!.Opponent.Board);
        Assert.Equal("BG21_000", opp.Id);
        Assert.Equal(3, opp.Attack);
        Assert.Equal(new[] { "taunt" }, opp.Keywords);
        Assert.NotNull(t1.Hidden.Human.Stats);
        Assert.Null(t1.Hidden.Human.Powers);
        var t2 = log.Turns.Single(t => t.Turn == 2);
        Assert.Null(t2.Hidden);

        var json = JObject.Parse(GameLogWriter.Serialize(log));
        var hidden = Assert.IsType<JObject>(json["turns"]![0]!["hidden"]);
        Assert.NotNull(hidden["human"]!["hand"]);
        Assert.NotNull(hidden["human"]!["board"]);
        Assert.NotNull(hidden["human"]!["quests"]);
        Assert.NotNull(hidden["human"]!["rewards"]);
        Assert.NotNull(hidden["human"]!["secrets"]);
        Assert.NotNull(hidden["human"]!["stats"]);
        Assert.Null(hidden["human"]!["powers"]);
        Assert.Null(hidden["human"]!["deity"]);
        Assert.DoesNotContain(hidden.Descendants().OfType<JValue>(), v => v.Type == JTokenType.Null);
        Assert.DoesNotContain(hidden.Descendants().OfType<JProperty>(), p => p.Name == "powers" || p.Name == "deity");
        Assert.Null(json["turns"]![1]!["hidden"]);
        Assert.Equal("1.17.0", (string?)json["schema_version"]);
    }

    [Fact]
    public void SnapshotBuilder_CapturesOpponentCountersOnlyFromTransferEntity()
    {
        using var dir = new TempDir();
        var cards = FixtureCards(dir);
        var g = new HiddenState();
        g.Reset();
        g.Ensure(1);
        g.GameEid = 1;
        g.SetTag(1, HiddenTags.Turn, 1);
        g.Ensure(2);
        g.SetTag(2, HiddenTags.PlayerId, 2);
        g.Ensure(3);
        g.SetTag(3, HiddenTags.PlayerId, 10);
        g.LocalId = 2;
        g.OppId = 10;

        // Opponent's combat copy carries gold spent but not spells cast.
        var transfer = g.Ensure(95);
        transfer.CardId = "Bacon_TagTransferPlayerE";
        g.SetTag(95, HiddenTags.CardType, 6);
        g.SetTag(95, HiddenTags.Controller, 10);
        g.SetTag(95, HiddenTags.Zone, 1);
        g.SetTag(95, HiddenTags.Attached, 3);
        g.SetTag(95, HiddenTags.ResourcesSpent, 11);

        var snap = new HiddenSnapshotBuilder(g, cards).Snapshot();
        Assert.Equal(0, snap.Human.Stats!.SpellsCast);
        Assert.Equal(0, snap.Human.Stats!.GoldSpentTotal);
        Assert.Equal(11, snap.Opponent.Stats!.GoldSpentTotal);
        Assert.Null(snap.Opponent.Stats!.SpellsCast);
    }
}
