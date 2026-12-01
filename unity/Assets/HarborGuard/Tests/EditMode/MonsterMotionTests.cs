using HarborGuard.Core;
using NUnit.Framework;
namespace HarborGuard.Tests
{
    public class MonsterMotionTests
    {
        [Test] public void AllCreaturesMoveWithinSafeFiringLanesAndPracticeStaysStill()
        {
            for(int kind=0;kind<3;kind++)
            {
                float min=100,max=-100;
                for(int i=0;i<200;i++)
                {
                    var p=MonsterMotion.Evaluate(kind,i*.08f,2,8,false);
                    Assert.LessOrEqual(System.Math.Abs(p.X),1.11f);Assert.GreaterOrEqual(p.Y,0);Assert.LessOrEqual(p.Y,1.16f);
                    Assert.LessOrEqual(System.Math.Abs(p.Z),1.11f);min=System.Math.Min(min,p.X);max=System.Math.Max(max,p.X);
                    var practice=MonsterMotion.Evaluate(kind,i*.08f,2,8,true);
                    Assert.AreEqual(0,practice.X);Assert.AreEqual(0,practice.Y);Assert.AreEqual(0,practice.Z);
                }
                Assert.Greater(max-min,.8f,"Creature should visibly traverse its lane.");
            }
        }
    }
}
