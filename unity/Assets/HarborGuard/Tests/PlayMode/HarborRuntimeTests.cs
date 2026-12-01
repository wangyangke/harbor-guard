using System.Collections;
using HarborGuard.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace HarborGuard.Tests
{
    public class HarborRuntimeTests
    {
        [Test] public void DownloadedCreatureClipsAnimateTheirActualBones()
        {
            var library=Resources.Load<HarborCreatures>("HarborCreatures");Assert.NotNull(library);
            for(int kind=0;kind<3;kind++)
            {
                var entry=library.Get(kind);Assert.NotNull(entry.Movement);Assert.LessOrEqual(entry.Triangles,16000);
                var specimen=Object.Instantiate(entry.Prefab);
                try
                {
                    var model=specimen.transform.Find("Alignment/Model").gameObject;
                    entry.Movement.SampleAnimation(model,0);
                    var bones=model.GetComponentsInChildren<Transform>();var rotations=new Quaternion[bones.Length];
                    for(int i=0;i<bones.Length;i++)rotations[i]=bones[i].localRotation;
                    entry.Movement.SampleAnimation(model,entry.Movement.length*.37f);
                    bool changed=false;for(int i=0;i<bones.Length;i++)if(Quaternion.Angle(rotations[i],bones[i].localRotation)>1)changed=true;
                    Assert.True(changed,entry.Name+" must contain real bone animation.");
                    Assert.NotNull(specimen.transform.Find(entry.HeadPath));
                }
                finally{Object.DestroyImmediate(specimen);}
            }
        }
        [UnityTest] public IEnumerator MenuButtonsStayInSpaceWhenTheHeadTurns()
        {
            var root=new GameObject("Station menu test");root.AddComponent<HarborGame>();
            yield return null;yield return null;
            try
            {
                var camera=root.GetComponentInChildren<Camera>();HarborButton start=null;
                foreach(var button in root.GetComponentsInChildren<HarborButton>())if(button.name=="开始战斗")start=button;
                Assert.NotNull(start);var position=start.transform.position;var rotation=start.transform.rotation;
                camera.transform.rotation=Quaternion.Euler(0,25,0);camera.transform.position+=Vector3.right*.2f;
                yield return null;
                Assert.Less(Vector3.Distance(position,start.transform.position),.001f,"Start must not chase the head.");
                Assert.Less(Quaternion.Angle(rotation,start.transform.rotation),.01f);
                var ray=new Ray(camera.transform.position,start.transform.position-camera.transform.position);
                Assert.True(Physics.Raycast(ray,out var hit,10,~(1<<2),QueryTriggerInteraction.Ignore));
                Assert.AreSame(start,hit.collider.GetComponent<HarborButton>());
            }
            finally{Object.Destroy(root);}
            yield return null;
        }
        [UnityTest] public IEnumerator PracticeStaysSafeAndCanEnterRankedFromItsResultButton()
        {
            var root=new GameObject("Practice flow test");var game=root.AddComponent<HarborGame>();
            yield return null;
            try
            {
                game.SendMessage("StartPractice");
                for(int i=0;i<3;i++)
                {
                    yield return new WaitForSecondsRealtime(.65f);
                    var targets=root.GetComponentsInChildren<HarborEnemy>();
                    Assert.AreEqual(1,targets.Length,"Practice must introduce one target at a time.");
                    targets[0].Tick(30);Assert.True(targets[0].Alive,"Practice targets must not time out or attack.");
                    Assert.AreEqual(100,game.Session.Health);
                    while(targets[0].Alive)targets[0].Hit(true);
                }
                yield return null;
                Assert.AreEqual(RoundPhase.Victory,game.Session.Phase);Assert.AreEqual(0,game.Session.Score);
                HarborButton start=null;
                foreach(var button in root.GetComponentsInChildren<HarborButton>())if(button.name=="开始战斗")start=button;
                Assert.NotNull(start);start.Click();
                Assert.False(game.Session.IsPractice);Assert.AreEqual(RoundPhase.Playing,game.Session.Phase);
                Assert.AreEqual(5,game.Session.EnemiesThisWave);Assert.AreEqual(8,game.Session.Ammo);
            }
            finally {Object.Destroy(root);}
            yield return null;
        }
        [UnityTest] public IEnumerator ActiveWaveMarksExactlyOneNearestThreat()
        {
            var root=new GameObject("Threat priority test");var game=root.AddComponent<HarborGame>();
            yield return null;
            try
            {
                game.SendMessage("StartRound");
                float timeout=2.5f;
                while(root.GetComponentsInChildren<HarborEnemy>().Length==0&&timeout>0)
                {timeout-=Time.unscaledDeltaTime;yield return null;}
                var targets=root.GetComponentsInChildren<HarborEnemy>();Assert.AreEqual(1,targets.Length);
                yield return null;
                Assert.True(targets[0].IsPriority);Assert.Less(targets[0].DistanceToDefence,20);
                Assert.NotNull(targets[0].transform.Find("Priority threat marker"));
            }
            finally{Object.Destroy(root);}
            yield return null;
        }
        [UnityTest] public IEnumerator StartButtonAcceptsAimClickAndHeldInputCannotLeakIntoShooting()
        {
            var oldBackground=InputSystem.settings.backgroundBehavior;
            var oldRouting=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var root=new GameObject("Start interaction test");var game=root.AddComponent<HarborGame>();
            var mouse=InputSystem.AddDevice<Mouse>();
            yield return null;
            try
            {
                game.SendMessage("OnApplicationFocus",true);game.SendMessage("OnApplicationPause",false);
                HarborButton start=null;
                foreach(var button in root.GetComponentsInChildren<HarborButton>())
                    if(button.name=="开始战斗")start=button;
                Assert.NotNull(start);
                var camera=root.GetComponentInChildren<Camera>();
                Vector2 point=camera.WorldToScreenPoint(start.transform.position);
                Physics.SyncTransforms();
                Assert.True(Physics.Raycast(camera.ScreenPointToRay(point),out var contact,90,~(1<<2),QueryTriggerInteraction.Ignore));
                Assert.AreSame(start,contact.collider.GetComponent<HarborButton>(),"The visible start button must be the first target along its aiming ray.");
                InputSystem.QueueStateEvent(mouse,new MouseState{position=point});InputSystem.Update();yield return null;yield return null;
                InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));InputSystem.Update();yield return null;
                var liveInput=(HarborGuard.PlayerInput)typeof(HarborGame).GetField("input",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(game);
                Assert.AreEqual(RoundPhase.Playing,game.Session.Phase,$"currentMouse={Mouse.current==mouse}, enabled={mouse.enabled}, pressed={mouse.leftButton.isPressed}, available={liveInput.Available}, xr={liveInput.InXR}, aim={liveInput.Aim}");Assert.AreEqual(8,game.Session.Ammo);
                yield return null;yield return null;
                Assert.AreEqual(8,game.Session.Ammo,"The click used to start the game must not fire a shot while still held.");
                InputSystem.QueueStateEvent(mouse,new MouseState{position=point});InputSystem.Update();yield return null;
                InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));InputSystem.Update();yield return null;
                Assert.AreEqual(7,game.Session.Ammo);Assert.AreEqual(1,game.Session.Shots);
                yield return new WaitForSecondsRealtime(.8f);
                Assert.AreEqual(7,game.Session.Ammo,"Holding fire must never repeat a single shot.");
                InputSystem.QueueStateEvent(mouse,new MouseState{position=point});InputSystem.Update();yield return null;
                InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));InputSystem.Update();yield return null;
                Assert.AreEqual(6,game.Session.Ammo);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);Object.Destroy(root);
                InputSystem.settings.backgroundBehavior=oldBackground;InputSystem.settings.editorInputBehaviorInPlayMode=oldRouting;
            }
            yield return null;
        }
        [UnityTest] public IEnumerator RapidSinglePressesNearCooldownAreNotDropped()
        {
            var oldBackground=InputSystem.settings.backgroundBehavior;
            var oldRouting=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var root=new GameObject("Rapid single fire regression");var game=root.AddComponent<HarborGame>();
            var mouse=InputSystem.AddDevice<Mouse>();yield return null;
            try
            {
                game.SendMessage("OnApplicationFocus",true);game.SendMessage("OnApplicationPause",false);
                game.SendMessage("StartPractice");
                Vector2 point=new Vector2(Screen.width*.5f,Screen.height*.3f);
                InputSystem.QueueStateEvent(mouse,new MouseState{position=point});InputSystem.Update();yield return null;
                InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));InputSystem.Update();yield return null;
                Assert.AreEqual(1,game.Session.Shots);
                yield return new WaitForSecondsRealtime(.10f);
                InputSystem.QueueStateEvent(mouse,new MouseState{position=point});InputSystem.Update();yield return null;
                InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));InputSystem.Update();yield return null;
                yield return new WaitForSecondsRealtime(.12f);
                Assert.AreEqual(2,game.Session.Shots,"A fresh press just before cooldown ends must not vanish.");
                yield return new WaitForSecondsRealtime(.25f);
                Assert.AreEqual(2,game.Session.Shots,"Holding the second press must not auto-fire.");
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);Object.Destroy(root);
                InputSystem.settings.backgroundBehavior=oldBackground;InputSystem.settings.editorInputBehaviorInPlayMode=oldRouting;
            }
            yield return null;
        }
        [UnityTest] public IEnumerator EveryCoverPositionExposesAnAimablePrecisionTarget()
        {
            var root=new GameObject("Target visibility test");var game=root.AddComponent<HarborGame>();
            yield return null;
            try
            {
                game.SendMessage("StartRound");yield return null;
                var camera=root.GetComponentInChildren<Camera>();
                for(int wave=1;wave<=CampaignStage.Count;wave++)
                {
                root.GetComponent<HarborWorld>().ApplyStage(wave);
                Assert.AreEqual(wave,root.GetComponent<HarborWorld>().CurrentStage);
                foreach(var slot in HarborWorld.Slots)
                {
                    var enemy=new GameObject("Visibility target").AddComponent<HarborEnemy>();
                    enemy.transform.SetParent(root.transform);
                    enemy.Initialize(game,game.Session.CreateEnemyTicket(0),slot,(wave+System.Array.IndexOf(HarborWorld.Slots,slot))%3);
                    enemy.Tick(.5f);Physics.SyncTransforms();
                    Vector3 head=enemy.AimPoint;
                    var ray=new Ray(camera.transform.position,head-camera.transform.position);
                    Assert.True(Physics.Raycast(ray,out var hit,90,~(1<<2),QueryTriggerInteraction.Ignore),"No target at "+slot);
                    var zone=hit.collider.GetComponent<HitZone>();
                    Assert.NotNull(zone,"Scenery blocks target at "+slot+": "+hit.collider.name);
                    Assert.AreSame(enemy,zone.Enemy);Assert.True(zone.Precision,$"slot={slot}, camera={camera.transform.position}, head={head}, hit={hit.collider.name}, contact={hit.point}");
                    enemy.gameObject.SetActive(false);Object.Destroy(enemy.gameObject);
                }
                }
            }
            finally { Object.Destroy(root); }
            yield return null;
        }
        [UnityTest] public IEnumerator CreaturesAnimateAndTheirMovingHeadsRemainHittable()
        {
            var root=new GameObject("Moving creature test");var game=root.AddComponent<HarborGame>();yield return null;
            try
            {
                game.SendMessage("StartRound");game.Session.SetPaused(true);
                var camera=root.GetComponentInChildren<Camera>();
                for(int type=0;type<3;type++)
                {
                    var enemy=new GameObject("Moving target").AddComponent<HarborEnemy>();enemy.transform.SetParent(root.transform);
                    enemy.Initialize(game,game.Session.CreateEnemyTicket(0),HarborWorld.Slots[1],type);enemy.Tick(.5f);
                    Vector3 first=enemy.AimPoint;enemy.Tick(1.5f);
                    Assert.Greater(Vector3.Distance(first,enemy.AimPoint),.15f);
                    Physics.SyncTransforms();
                    Assert.True(Physics.Raycast(camera.transform.position,enemy.AimPoint-camera.transform.position,out var hit,90,~(1<<2),QueryTriggerInteraction.Ignore));
                    var zone=hit.collider.GetComponent<HitZone>();Assert.NotNull(zone,"Moving target is blocked by: "+hit.collider.name);Assert.AreSame(enemy,zone.Enemy);Assert.True(zone.Precision);
                    Assert.True(enemy.HasAuthoredModel);
                    Assert.Greater(enemy.GetComponentsInChildren<Renderer>().Length,0);
                    if(type==1){Assert.False(enemy.Hit(false));Assert.True(enemy.Alive);}
                    enemy.gameObject.SetActive(false);Object.Destroy(enemy.gameObject);
                }
            }
            finally{Object.Destroy(root);}
            yield return null;
        }
        [UnityTest] public IEnumerator MonstersApproachThenAttackRepeatedlyAndNeedMultipleShots()
        {
            var root=new GameObject("Approach combat test");var game=root.AddComponent<HarborGame>();yield return null;
            try
            {
                game.SendMessage("StartRound");
                for(int type=0;type<3;type++)
                {
                    var enemy=new GameObject("Approaching creature").AddComponent<HarborEnemy>();enemy.transform.SetParent(root.transform);
                    enemy.Initialize(game,game.Session.CreateEnemyTicket(type),HarborWorld.Slots[1],type);
                    Assert.False(enemy.Hit(true),"No creature should die from one headshot.");
                    Vector3 start=enemy.transform.position;enemy.Tick(2);
                    Assert.Less(enemy.transform.position.z,start.z-1,"Creature must approach rather than circle its spawn.");
                    Assert.AreEqual(100,game.Session.Health,"Distant monsters cannot deal damage.");
                    for(int n=0;n<300&&game.Session.Health>76;n++)enemy.Tick(.1f);
                    Assert.Less(game.Session.Health,100);Assert.True(enemy.Alive,"An attacker stays alive at the defence line.");
                    float distance=Vector3.Distance(new Vector3(enemy.transform.position.x,0,enemy.transform.position.z),game.PlayerGround);
                    Assert.GreaterOrEqual(distance,2.19f,"Monsters must stop outside the player.");
                    enemy.gameObject.SetActive(false);Object.Destroy(enemy.gameObject);
                    game.SendMessage("StartRound");
                }
                Assert.Null(root.transform.Find("Target lock frame"));
                Assert.NotNull(root.transform.Find("Gaze scope - actual impact point"));
            }
            finally{Object.Destroy(root);}yield return null;
        }
        [UnityTest] public IEnumerator CampaignChangesSceneryDuringBreakWithoutMovingThePlayer()
        {
            var root=new GameObject("Campaign transitions");var game=root.AddComponent<HarborGame>();
            yield return null;
            try
            {
                game.SendMessage("StartRound");
                var view=root.GetComponentInChildren<Camera>();var position=view.transform.position;
                for(int wave=1;wave<=CampaignStage.Count;wave++)
                {
                    Assert.AreEqual(wave,game.Session.Wave);
                    for(int i=0;i<game.Session.EnemiesThisWave;i++)game.Session.EnemyDefeated(game.Session.CreateEnemyTicket(i));
                    game.SendMessage("ObservePhase");
                    Assert.AreEqual(wave==8?RoundPhase.Victory:RoundPhase.WaveBreak,game.Session.Phase);
                    Assert.AreEqual(wave==8?8:wave+1,root.GetComponent<HarborWorld>().CurrentStage);
                    Assert.AreEqual(position,view.transform.position);
                    Assert.AreEqual(1,root.GetComponentsInChildren<Camera>().Length);
                    int active=0;foreach(Transform child in root.transform)
                        if(child.name.StartsWith("Stage set ")&&child.gameObject.activeSelf)active++;
                    Assert.AreEqual(1,active,"Only the current scenery set should render.");
                    if(wave<8){game.Session.Tick(CombatSession.BreakDuration);game.SendMessage("ObservePhase");}
                }
                game.SendMessage("StartPractice");Assert.AreEqual(1,root.GetComponent<HarborWorld>().CurrentStage);
                Assert.True(game.Session.IsPractice);Assert.AreEqual(0,game.Session.Kills);
            }
            finally{Object.Destroy(root);}
            yield return null;
        }
        [UnityTest] public IEnumerator RestartDuringFirstWaveStillSpawnsAndFocusReturnDoesNotResume()
        {
            var root=new GameObject("Runtime integration test");var game=root.AddComponent<HarborGame>();
            yield return null;
            try
            {
                Assert.AreEqual(1,root.GetComponentsInChildren<Camera>().Length);
                Assert.AreEqual(1,root.GetComponentsInChildren<AudioListener>().Length);
                game.SendMessage("StartRound");yield return new WaitForSecondsRealtime(1);
                Assert.Greater(root.GetComponentsInChildren<HarborEnemy>().Length,0);
                game.SendMessage("StartRound");yield return new WaitForSecondsRealtime(1);
                var targets=root.GetComponentsInChildren<HarborEnemy>();Assert.Greater(targets.Length,0);
                Assert.AreEqual(0,game.Session.Score);Assert.AreEqual(8,game.Session.Ammo);
                game.SendMessage("OnApplicationFocus",false);Vector3 position=targets[0].transform.position;
                yield return new WaitForSecondsRealtime(.4f);
                Assert.True(game.Session.Paused);Assert.AreEqual(position,targets[0].transform.position);
                game.SendMessage("OnApplicationFocus",true);yield return null;
                Assert.True(game.Session.Paused);
            }
            finally { Object.Destroy(root); }
            yield return null;
        }
    }
}
