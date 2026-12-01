using HarborGuard.Core;
using NUnit.Framework;

namespace HarborGuard.Tests
{
    // Late waves used to repeat the same three mobs, which made the last two stages feel
    // like a longer version of stage three. Each of them now fields one named elite.
    public class EliteStageTests
    {
        [Test] public void OnlyTheFinalTwoStagesFieldAnElite()
        {
            for (int wave = 1; wave <= CampaignStage.Count; wave++)
            {
                var stage = CampaignStage.Get(wave);
                int elites = 0;
                for (int index = 0; index < stage.Enemies; index++) if (stage.EnemyType(index) >= 5) elites++;
                if (wave < 7) Assert.AreEqual(0, elites, "Stage " + wave + " must stay with the three basic mobs.");
                else Assert.AreEqual(1, elites, "Stage " + wave + " must field exactly one elite.");
            }
        }

        [Test] public void ElitesAreStageSpecificAndDoNotStandInForArmouredMobs()
        {
            var blueNight = CampaignStage.Get(7);
            var finalStand = CampaignStage.Get(8);
            int scrap = 0, tide = 0;
            for (int index = 0; index < blueNight.Enemies; index++)
            {
                int type = blueNight.EnemyType(index);
                if (type == 5) scrap++;
                if (type == 6) tide++;
                if (type >= 5) Assert.AreNotEqual(1, type, "An elite must never overwrite the armoured slot.");
            }
            for (int index = 0; index < finalStand.Enemies; index++)
            {
                int type = finalStand.EnemyType(index);
                if (type == 5) scrap++;
                if (type == 6) tide++;
                if (type >= 5) Assert.AreNotEqual(1, type, "An elite must never overwrite the armoured slot.");
            }
            Assert.AreEqual(1, scrap, "Stage 7 belongs to the scrap colossus.");
            Assert.AreEqual(1, tide, "Stage 8 belongs to the tide horror.");
        }

        [Test] public void ElitesArriveMidWaveSoThePlayerMeetsThemAfterWarmingUp()
        {
            foreach (int wave in new[] { 7, 8 })
            {
                var stage = CampaignStage.Get(wave);
                int eliteIndex = -1;
                for (int index = 0; index < stage.Enemies; index++) if (stage.EnemyType(index) >= 5) eliteIndex = index;
                Assert.Greater(eliteIndex, 0, "The elite must not open stage " + wave + ".");
                Assert.Less(eliteIndex, stage.Enemies - 1, "The elite must not be the last spawn of stage " + wave + ".");
            }
        }

        [Test] public void OnlyTheConfiguredSpawnCountsAsAnElite()
        {
            for (int wave = 1; wave <= CampaignStage.Count; wave++)
            {
                var stage = CampaignStage.Get(wave);
                for (int index = 0; index < stage.Enemies; index++)
                {
                    bool elite = stage.IsElite(index);
                    Assert.AreEqual(stage.EnemyType(index) >= 5, elite,
                        "Stage " + wave + " spawn " + index + " disagrees with its enemy type.");
                }
            }
            Assert.IsFalse(CampaignStage.Get(6).IsElite(8), "Stage six has no elite to announce.");
            Assert.IsTrue(CampaignStage.Get(7).IsElite(8), "Stage seven announces the scrap colossus.");
            Assert.IsTrue(CampaignStage.Get(8).IsElite(10), "Stage eight announces the tide horror.");
        }

        [Test] public void ElitesDoNotDriftOutsideTheirLane()
        {
            for (int type = 5; type <= 6; type++)
            {
                float min = 100f, max = -100f;
                for (int i = 0; i < 200; i++)
                {
                    var p = MonsterMotion.Evaluate(type, i * .08f, 3, 8, false);
                    Assert.LessOrEqual(System.Math.Abs(p.X), 1.11f, "Elite " + type + " must stay inside the firing lane.");
                    Assert.GreaterOrEqual(p.Y, 0f, "Elites stay on the dock.");
                    min = System.Math.Min(min, p.X); max = System.Math.Max(max, p.X);
                }
                Assert.Greater(max - min, .2f, "Elite " + type + " must still move.");
            }
        }
    }
}
