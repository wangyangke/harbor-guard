using System;
using HarborGuard.Core;
using NUnit.Framework;

namespace HarborGuard.Tests
{
    public class CampaignTests
    {
        [Test] public void DifficultyIncreasesAndArmorStartsAfterIntro()
        {
            Assert.AreEqual(8,CampaignStage.Count);
            var names=new System.Collections.Generic.HashSet<string>();
            for(int wave=1;wave<=CampaignStage.Count;wave++)
            {
                var stage=CampaignStage.Get(wave);Assert.True(names.Add(stage.Name));
                Assert.LessOrEqual(stage.MaxActive,stage.SlotCount);
                Assert.GreaterOrEqual(5.5f*stage.AttackScale,3.9f,"Bare-hand aiming still needs a usable reaction window.");
                if(wave==1){for(int i=0;i<stage.Enemies;i++)Assert.AreNotEqual(1,stage.EnemyType(i));continue;}
                var previous=CampaignStage.Get(wave-1);
                Assert.Greater(stage.Enemies,previous.Enemies);
                Assert.Less(stage.SpawnInterval,previous.SpawnInterval);
                Assert.Less(stage.AttackScale,previous.AttackScale);
                Assert.GreaterOrEqual(stage.MaxActive,previous.MaxActive);
                Assert.GreaterOrEqual(stage.SlotCount,previous.SlotCount);
                Assert.AreEqual(1,stage.EnemyType(stage.ArmorEvery-1));
            }
            Assert.Throws<ArgumentOutOfRangeException>(()=>CampaignStage.Get(0));
            Assert.Throws<ArgumentOutOfRangeException>(()=>CampaignStage.Get(9));
        }
        [Test] public void RecoveryOccursOnlyOnceAndRefillWaitsForNextStage()
        {
            var game=new CombatSession();game.Start();game.TryFire(out _);
            var escaped=game.CreateEnemyTicket(0);game.EnemyEscaped(escaped);
            for(int i=1;i<game.EnemiesThisWave;i++)game.EnemyDefeated(game.CreateEnemyTicket(i));
            Assert.AreEqual(RoundPhase.WaveBreak,game.Phase);Assert.AreEqual(94,game.Health);
            game.EnemyEscaped(escaped);Assert.AreEqual(94,game.Health);Assert.AreEqual(7,game.Ammo);
            game.SetPaused(true);game.Tick(100);Assert.AreEqual(1,game.Wave);
            game.SetPaused(false);game.Tick(CombatSession.BreakDuration);
            Assert.AreEqual(2,game.Wave);Assert.AreEqual(8,game.Ammo);Assert.AreEqual(94,game.Health);
        }
    }
}
