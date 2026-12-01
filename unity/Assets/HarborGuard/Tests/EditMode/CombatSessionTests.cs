using HarborGuard.Core;
using NUnit.Framework;

namespace HarborGuard.Tests
{
    public class CombatSessionTests
    {
        [Test] public void EarlySinglePressFiresOnceAfterCooldownButNeverAcrossTrackingOrPause()
        {
            var game=new CombatSession();game.Start();
            Assert.True(game.QueueFire());Assert.True(game.TryFireQueued(out var first));game.ResolveShot(first,false);
            game.Tick(.12f);Assert.True(game.QueueFire());Assert.False(game.TryFireQueued(out _));
            game.Tick(.08f);Assert.True(game.TryFireQueued(out var second));game.ResolveShot(second,false);
            game.Tick(1);Assert.False(game.TryFireQueued(out _));Assert.AreEqual(2,game.Shots);
            game.QueueFire();game.CancelQueuedFire();Assert.False(game.TryFireQueued(out _));
            game.QueueFire();game.SetPaused(true);game.SetPaused(false);Assert.False(game.TryFireQueued(out _));
            game.QueueFire();game.Reload();game.Tick(2);Assert.False(game.TryFireQueued(out _));
            game.QueueFire();game.Start();Assert.False(game.TryFireQueued(out _));
            game.QueueFire();game.Tick(.2f);Assert.False(game.TryFireQueued(out _),"Expired presses cannot fire later.");
        }
        [Test] public void NearAttacksRepeatWithoutResolvingMonstersAndRejectStaleOrPausedTickets()
        {
            var game=new CombatSession();game.Start();var enemy=game.CreateEnemyTicket(0);
            Assert.True(game.EnemyAttack(enemy));Assert.True(game.EnemyAttack(enemy));
            Assert.AreEqual(76,game.Health);Assert.AreEqual(0,game.ResolvedThisWave);
            game.SetPaused(true);Assert.False(game.EnemyAttack(enemy));game.SetPaused(false);
            game.EnemyDefeated(enemy);Assert.False(game.EnemyAttack(enemy));
            game.Start();Assert.False(game.EnemyAttack(enemy));Assert.AreEqual(100,game.Health);
            game.Start(true);Assert.False(game.EnemyAttack(game.CreateEnemyTicket(0)));
        }
        [Test] public void ShotConsumesAmmoOnceAndCooldownBlocksBurst()
        {
            var game=new CombatSession();Assert.False(game.TryFire(out _));game.Start();
            Assert.True(game.TryFire(out var shot));Assert.False(game.TryFire(out _));
            Assert.AreEqual(7,game.Ammo);Assert.AreEqual(1,game.Shots);
            Assert.True(game.ResolveShot(shot,true,true));Assert.False(game.ResolveShot(shot,true,true));
            Assert.AreEqual(1,game.Hits);Assert.AreEqual(150,game.Score);
        }
        [Test] public void ReloadAndCooldownFreezeDuringPause()
        {
            var game=new CombatSession();game.Start();game.TryFire(out var shot);game.ResolveShot(shot,false);
            Assert.True(game.Reload());game.Tick(.5f);float progress=game.ReloadProgress;
            game.SetPaused(true);game.Tick(40);Assert.AreEqual(progress,game.ReloadProgress);
            Assert.False(game.TryFire(out _));game.SetPaused(false);game.Tick(.75f);
            Assert.AreEqual(8,game.Ammo);Assert.False(game.Reloading);Assert.True(game.TryFire(out _));
        }
        [Test] public void EightStagesFinishOnceAndRejectRepeatedEnemyResults()
        {
            var game=new CombatSession();game.Start();
            for(int wave=1;wave<=8;wave++)
            {
                Assert.AreEqual(wave,game.Wave);int count=game.EnemiesThisWave;
                for(int i=0;i<count;i++)
                {
                    var enemy=game.CreateEnemyTicket(i);game.EnemyDefeated(enemy);game.EnemyDefeated(enemy);
                }
                Assert.AreEqual(wave==8?RoundPhase.Victory:RoundPhase.WaveBreak,game.Phase);
                if(wave!=8)game.Tick(CombatSession.BreakDuration);
            }
            Assert.AreEqual(97,game.Kills);Assert.False(game.TryFire(out _));
        }
        [Test] public void OldWaveAndOldRoundCallbacksCannotChangeNewRound()
        {
            var game=new CombatSession();game.Start();game.TryFire(out var oldShot);
            var oldEnemy=game.CreateEnemyTicket(0);
            for(int i=0;i<game.EnemiesThisWave;i++)game.EnemyDefeated(game.CreateEnemyTicket(i));
            game.Tick(CombatSession.BreakDuration);int kills=game.Kills;
            game.EnemyEscaped(oldEnemy);Assert.AreEqual(100,game.Health);Assert.AreEqual(kills,game.Kills);
            game.Start();Assert.False(game.ResolveShot(oldShot,true));game.EnemyDefeated(oldEnemy);
            Assert.AreEqual(0,game.Kills);Assert.AreEqual(0,game.Score);Assert.AreEqual(8,game.Ammo);
        }
        [Test] public void DefeatStopsTheRoundAndRestartRestoresIt()
        {
            var game=new CombatSession();game.Start();
            for(int i=0;i<5;i++)game.EnemyEscaped(game.CreateEnemyTicket(i));
            game.Tick(CombatSession.BreakDuration);game.EnemyEscaped(game.CreateEnemyTicket(0));game.EnemyEscaped(game.CreateEnemyTicket(1));
            Assert.AreEqual(RoundPhase.Defeat,game.Phase);Assert.AreEqual(0,game.Health);
            Assert.False(game.Reload());game.Tick(100);Assert.AreEqual(2,game.Wave);
            game.Start();Assert.AreEqual(RoundPhase.Playing,game.Phase);Assert.AreEqual(100,game.Health);
        }
        [Test] public void BreakRemainsPausedAndRequiresAnExplicitResume()
        {
            var game=new CombatSession();game.Start();
            for(int i=0;i<game.EnemiesThisWave;i++)game.EnemyDefeated(game.CreateEnemyTicket(i));
            game.SetPaused(true);game.Tick(100);Assert.AreEqual(1,game.Wave);
            game.SetPaused(false);game.Tick(CombatSession.BreakDuration);Assert.AreEqual(2,game.Wave);
        }
        [Test] public void InputLossAndMenuActionRequireReleaseBeforeFiring()
        {
            var gate=new TriggerGate();gate.Sample(true,true);Assert.False(gate.Held);
            gate.Sample(false,true);gate.Sample(true,true);Assert.True(gate.Pressed);
            gate.Sample(true,true);Assert.True(gate.Held);Assert.False(gate.Pressed);
            gate.Sample(true,false);gate.Sample(true,true);Assert.False(gate.Held);
            gate.Sample(false,true);gate.Sample(true,true);Assert.True(gate.Pressed);
            gate.Block();gate.Sample(true,true);Assert.False(gate.Held);
        }
        [Test] public void InvalidDeltaAndInvalidEnemyIdsDoNotCorruptState()
        {
            var game=new CombatSession();game.Start();game.Tick(float.NaN);game.Tick(float.PositiveInfinity);game.Tick(-1);
            game.EnemyEscaped(game.CreateEnemyTicket(-1));game.EnemyDefeated(game.CreateEnemyTicket(99));
            Assert.AreEqual(0,game.Elapsed);Assert.AreEqual(100,game.Health);Assert.AreEqual(0,game.Kills);
        }
        [Test] public void MissBreaksComboButPreservesBestAndAccuracy()
        {
            var game=new CombatSession();game.Start();
            for(int i=0;i<3;i++){game.Tick(.2f);game.TryFire(out var shot);game.ResolveShot(shot,true);}
            game.Tick(.2f);game.TryFire(out var miss);game.ResolveShot(miss,false);
            Assert.AreEqual(0,game.Combo);Assert.AreEqual(3,game.BestCombo);Assert.AreEqual(75,game.Accuracy);
        }

        [Test] public void ThreePrecisionHitsRechargeOneRoundAndFourHitsEnableOverdrive()
        {
            var game=new CombatSession();game.Start();
            for(int i=0;i<3;i++)
            {
                Assert.True(game.TryFire(out var shot));Assert.True(game.ResolveShot(shot,true,true));game.Tick(.2f);
            }
            Assert.AreEqual(6,game.Ammo,"Three spent rounds plus one precision recharge leaves six rounds.");
            Assert.AreEqual(1,game.AmmoRefunds);Assert.AreEqual(0,game.PrecisionCharge);Assert.False(game.OverdriveActive);
            Assert.True(game.TryFire(out var fourth));Assert.True(game.ResolveShot(fourth,true,true));
            Assert.True(game.OverdriveActive);Assert.AreEqual(1,game.PrecisionCharge);
            game.Tick(.2f);Assert.True(game.TryFire(out var miss));Assert.True(game.ResolveShot(miss,false));
            Assert.False(game.OverdriveActive);Assert.AreEqual(0,game.PrecisionChain);
        }
        [Test] public void MissionRatingRewardsVictoryDefenceAndAccuracySeparately()
        {
            Assert.AreEqual(0,MissionRating.Stars(RoundPhase.Defeat,false,100,100));
            Assert.AreEqual(0,MissionRating.Stars(RoundPhase.Victory,true,100,100));
            Assert.AreEqual(1,MissionRating.Stars(RoundPhase.Victory,false,20,20));
            Assert.AreEqual(2,MissionRating.Stars(RoundPhase.Victory,false,70,20));
            Assert.AreEqual(2,MissionRating.Stars(RoundPhase.Victory,false,20,60));
            Assert.AreEqual(3,MissionRating.Stars(RoundPhase.Victory,false,70,60));
            Assert.AreEqual("王牌守卫",MissionRating.Label(3));
        }
    }
}
