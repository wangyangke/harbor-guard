using System;
using HarborGuard.Core;
using NUnit.Framework;

namespace HarborGuard.Tests
{
    public class BossStageTests
    {
        [Test] public void OnlyTheLastEnemyOfTheFinalStageIsTheBoss()
        {
            Assert.IsTrue(CampaignStage.FinalBoss(8,19),"The lighthouse warden closes the last wave.");
            Assert.IsFalse(CampaignStage.FinalBoss(8,18),"Earlier raiders must stay regular creatures.");
            Assert.IsFalse(CampaignStage.FinalBoss(7,16),"Stage seven still ends on a normal raider.");
            Assert.IsFalse(CampaignStage.FinalBoss(1,4),"The intro wave never spawns a boss.");
            Assert.IsFalse(CampaignStage.FinalBoss(9,0));
            Assert.IsFalse(CampaignStage.FinalBoss(0,0));
        }

        [Test] public void WraithsJoinOnlyTheLargestLateWaves()
        {
            for(int wave=1;wave<=CampaignStage.Count;wave++)
            {
                var stage=CampaignStage.Get(wave);
                for(int index=0;index<stage.Enemies;index++)
                    if(stage.EnemyType(index)==4)
                        Assert.GreaterOrEqual(stage.Enemies,15,"Wraiths must not thin out the short early waves: wave "+wave);
                if(wave>=6)Assert.IsTrue(HasType(stage,4),"The late waves need sea-fog pressure: wave "+wave);
            }
        }

        [Test] public void WraithDriftStaysInsideTheLane()
        {
            float peak=0;
            for(float age=0;age<12;age+=.1f)
            {
                var offset=MonsterMotion.Evaluate(4,age,3,7,false);
                Assert.LessOrEqual(Math.Abs(offset.X),.95f,"A wraith that drifts further leaves its spawn lane.");
                Assert.LessOrEqual(Math.Abs(offset.Z),.45f);
                peak=Math.Max(peak,Math.Abs(offset.X));
            }
            Assert.Greater(peak,.2f,"A rigid ghost loses the sea-fog read.");
        }

        private static bool HasType(CampaignStage stage,int type)
        {
            for(int index=0;index<stage.Enemies;index++)if(stage.EnemyType(index)==type)return true;
            return false;
        }

        [Test] public void BossSwayStaysCenteredAndIsVisible()
        {
            float peak=0;
            for(float age=0;age<14;age+=.1f)
            {
                var offset=MonsterMotion.Evaluate(3,age,7,8,false);
                Assert.LessOrEqual(Math.Abs(offset.X),.35f,"A four metre warden cannot drift off its slot.");
                Assert.LessOrEqual(Math.Abs(offset.Y),.2f);
                Assert.LessOrEqual(Math.Abs(offset.Z),.2f);
                peak=Math.Max(peak,Math.Abs(offset.X));
            }
            Assert.Greater(peak,.06f,"A stone-still boss reads as scenery instead of a threat.");
        }
    }
}
