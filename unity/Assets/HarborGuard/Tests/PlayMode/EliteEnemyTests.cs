using System.Collections;
using HarborGuard.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HarborGuard.Tests
{
    // Each late stage owns one named elite. They must differ from the wave mobs in name,
    // armour and speed, and they must actually resolve to their own generated prefab.
    public class EliteEnemyTests
    {
        [UnityTest] public IEnumerator ElitesCarryTheirOwnIdentityAndModel()
        {
            var root = new GameObject("Elite enemy test");
            var game = root.AddComponent<HarborGame>();
            yield return null; yield return null;
            try
            {
                game.SendMessage("StartRound");
                var scrap = new GameObject("Scrap colossus").AddComponent<HarborEnemy>();
                scrap.transform.SetParent(root.transform, false);
                scrap.Initialize(game, game.Session.CreateEnemyTicket(0), HarborWorld.Slots[1], 5);
                Assert.AreEqual("废钢巨汉", scrap.CreatureName, "Stage seven's elite must announce itself.");
                Assert.AreEqual(12, scrap.Health, "The scrap colossus must shrug off far more than a mob.");
                Assert.True(scrap.HasAuthoredModel, "The scrap colossus must use its generated prefab.");

                var tide = new GameObject("Tide horror").AddComponent<HarborEnemy>();
                tide.transform.SetParent(root.transform, false);
                tide.Initialize(game, game.Session.CreateEnemyTicket(1), HarborWorld.Slots[2], 6);
                Assert.AreEqual("潮汐恐魔", tide.CreatureName, "Stage eight's elite must announce itself.");
                Assert.AreEqual(14, tide.Health, "The tide horror must be the toughest regular spawn.");
                Assert.True(tide.HasAuthoredModel, "The tide horror must use its generated prefab.");

                Assert.Greater(scrap.AimPoint.y, tide.AimPoint.y, "The colossus stands taller than the crawler.");
                Vector3 scrapStart = scrap.transform.position;
                scrap.Tick(.5f);
                Assert.AreNotEqual(scrapStart, scrap.transform.position, "Elites must advance like every other spawn.");
            }
            finally { Object.Destroy(root); }
            yield return null;
        }

        [UnityTest] public IEnumerator EliteArrivalStripFiresAndClearsItself()
        {
            var root = new GameObject("Elite arrival test");
            var game = root.AddComponent<HarborGame>();
            yield return null; yield return null;
            var hud = root.GetComponentInChildren<HarborHud>();
            Assert.NotNull(hud);
            try
            {
                Assert.False(hud.EliteAlertVisible, "The strip must stay dark until an elite lands.");
                game.SendMessage("StartRound");
                yield return null;
                hud.ShowElite("废钢巨汉");
                yield return null;
                Assert.True(hud.EliteAlertVisible, "A landed elite must announce itself on screen.");
                Assert.That(hud.EliteAlertText, Does.Contain("废钢巨汉"), "The strip must name the elite.");
                yield return new WaitForSecondsRealtime(3.2f);
                Assert.False(hud.EliteAlertVisible, "The strip must clear itself instead of camping the view.");
            }
            finally { Object.Destroy(root); }
            yield return null;
        }

        [UnityTest] public IEnumerator KillingAnEliteClosesTheAnnouncement()
        {
            var root = new GameObject("Elite down test");
            var game = root.AddComponent<HarborGame>();
            yield return null; yield return null;
            var hud = root.GetComponentInChildren<HarborHud>();
            Assert.NotNull(hud);
            try
            {
                game.SendMessage("StartRound");
                yield return null;
                var elite = new GameObject("Elite under test").AddComponent<HarborEnemy>();
                elite.transform.SetParent(root.transform, false);
                elite.Initialize(game, game.Session.CreateEnemyTicket(0), new Vector3(0, .05f, 8f), 5);
                yield return null;
                int hits = 0;
                while (elite.Alive && hits < 60) { elite.Hit(true); hits++; }
                Assert.False(elite.Alive, "The elite should have died inside the armour budget.");
                yield return null;
                Assert.True(hud.EliteAlertVisible, "A downed elite deserves a closing banner.");
                Assert.That(hud.EliteAlertText, Does.Contain("已击倒"), "The closing banner must say it went down, not that it landed.");
            }
            finally { Object.Destroy(root); }
            yield return null;
        }
    }
}
