using HarborGuard.Core;
using NUnit.Framework;
namespace HarborGuard.Tests
{
    public class PracticeTests
    {
        [Test] public void PracticeFinishesAfterThreeKillsWithoutChangingRankedScore()
        {
            var game=new CombatSession();game.Start(true);
            for(int i=0;i<3;i++)
            {
                Assert.True(game.TryFire(out var shot));Assert.True(game.ResolveShot(shot,true,true));
                game.EnemyDefeated(game.CreateEnemyTicket(i));game.Tick(.3f);
            }
            Assert.True(game.IsPractice);Assert.AreEqual(RoundPhase.Victory,game.Phase);
            Assert.AreEqual(3,game.Kills);Assert.AreEqual(0,game.Score);Assert.AreEqual(100,game.Health);
        }
        [Test] public void PracticeCannotBeFailedByAnEnemyTimeoutCallback()
        {
            var game=new CombatSession();game.Start(true);var enemy=game.CreateEnemyTicket(0);
            game.EnemyEscaped(enemy);game.Tick(600);
            Assert.True(game.Active);Assert.AreEqual(100,game.Health);Assert.AreEqual(0,game.ResolvedThisWave);
            game.EnemyDefeated(enemy);Assert.AreEqual(1,game.Kills);
        }
        [Test] public void StartingRankedAfterPracticeResetsRulesAndRejectsPracticeCallbacks()
        {
            var game=new CombatSession();game.Start(true);var old=game.CreateEnemyTicket(0);
            game.Start();game.EnemyDefeated(old);
            Assert.False(game.IsPractice);Assert.AreEqual(5,game.EnemiesThisWave);Assert.AreEqual(0,game.Kills);
            game.EnemyEscaped(game.CreateEnemyTicket(0));Assert.AreEqual(82,game.Health);
        }
        [Test] public void EachPinchFiresExactlyOnceRegardlessOfHoldDuration()
        {
            var input=new PinchGesture();input.Sample(0,0,true);
            input.Sample(0,1,true,.02f);Assert.True(input.WantsFire);
            input.Sample(0,1,true,.2f);Assert.False(input.WantsFire);
            input.Sample(0,1,true,.16f);Assert.False(input.WantsFire);
            input.Sample(0,1,true,10);Assert.False(input.WantsFire);
            input.Block();input.Sample(0,1,true,1);Assert.False(input.WantsFire);
            input.Sample(0,0,true);input.Sample(0,1,true);Assert.True(input.WantsFire);
            input.Sample(0,1,true,.1f);Assert.False(input.WantsFire);
        }
    }
}
