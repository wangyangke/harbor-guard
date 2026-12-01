using System.Collections;
using HarborGuard.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HarborGuard.Tests
{
    // The generated medal used to sit in the catalog with nothing to show it. It now has to
    // surface exactly once: on a cleared campaign, above the result card, graded by stars.
    public class VictoryMedalTests
    {
        [UnityTest] public IEnumerator MedalAppearsOnlyAfterAClearedCampaign()
        {
            var root = new GameObject("Victory medal test");
            var game = root.AddComponent<HarborGame>();
            yield return null; yield return null;
            var hud = root.GetComponentInChildren<HarborHud>();
            Assert.NotNull(hud);
            try
            {
                Assert.False(hud.MedalVisible, "The ready menu must not hand out a medal.");
                game.SendMessage("StartRound");
                yield return null;
                Assert.False(hud.MedalVisible, "An ongoing run must not show the medal.");
                for (int wave = 1; wave <= CampaignStage.Count; wave++)
                {
                    for (int i = 0; i < game.Session.EnemiesThisWave; i++)
                        game.Session.EnemyDefeated(game.Session.CreateEnemyTicket(i));
                    game.SendMessage("ObservePhase");
                    if (wave < CampaignStage.Count)
                    {
                        game.Session.Tick(CombatSession.BreakDuration);
                        game.SendMessage("ObservePhase");
                        yield return null;
                    }
                }
                Assert.AreEqual(RoundPhase.Victory, game.Session.Phase);
                yield return null;
                yield return new WaitForSecondsRealtime(.25f);
                Assert.True(hud.MedalVisible, "A cleared campaign must show the generated medal.");
                Assert.AreEqual(game.Session.MissionStars, hud.MedalStars, "The medal must be graded by the stars earned.");

                var medal = hud.transform.Find("Station UI anchor/Victory medal");
                Assert.NotNull(medal, "The medal must be the generated victory_medal prefab.");
                var camera = root.GetComponentInChildren<Camera>();
                var viewport = camera.WorldToViewportPoint(medal.position);
                Assert.Greater(viewport.z, 0f, "The medal must sit in front of the player.");
                Assert.That(viewport.x, Is.InRange(.05f, .95f), "The medal must not hang off screen.");
                Assert.That(viewport.y, Is.InRange(.05f, .95f), "The medal must not hang off screen.");

                float yaw = medal.localRotation.eulerAngles.y;
                yield return new WaitForSecondsRealtime(.4f);
                Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(yaw, medal.localRotation.eulerAngles.y)), .5f,
                    "The medal must keep swinging so it reads as a 3D object.");

                game.SendMessage("StartRound");
                yield return null;
                Assert.False(hud.MedalVisible, "Restarting must clear the medal away.");
            }
            finally { Object.Destroy(root); }
            yield return null;
        }
    }
}
