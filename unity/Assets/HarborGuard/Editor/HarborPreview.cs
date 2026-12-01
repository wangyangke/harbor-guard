using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using HarborGuard.Core;

namespace HarborGuard.Editor
{
    // Batch preview renders the actual world-space scene without a headset or GUI window.
    [InitializeOnLoad]
    public static class HarborPreview
    {
        private const string Key="HarborGuard.CaptureStage";
        private static double started;
        private static Mouse previewMouse;
        private static bool arrivalArmed;
        private static double downClock=-1;
        private static InputSettings.BackgroundBehavior oldBackground;
        private static InputSettings.EditorInputBehaviorInPlayMode oldRouting;
        static HarborPreview(){EditorApplication.update+=Tick;started=EditorApplication.timeSinceStartup;}
        public static void CaptureAndBuild(){SessionState.SetBool("HarborGuard.CaptureAndBuild",true);Capture();}
        public static void Capture()
        {
            HarborBuild.Prepare();SessionState.SetInt(Key,1);started=EditorApplication.timeSinceStartup;
            EditorApplication.EnterPlaymode();
        }
        private static void Tick()
        {
            int stage=SessionState.GetInt(Key,0);if(stage==0)return;
            try
            {
                if(stage==4&&!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    SessionState.SetInt(Key,0);
                    if(SessionState.GetBool("HarborGuard.CaptureAndBuild",false))
                    {SessionState.SetBool("HarborGuard.CaptureAndBuild",false);HarborBuild.Android();}
                    EditorApplication.Exit(0);return;
                }
                if(!EditorApplication.isPlaying||EditorApplication.timeSinceStartup-started<3)return;
                var game=UnityEngine.Object.FindAnyObjectByType<HarborGame>();
                if(game==null||game.Session==null)return;
                if(stage==1)
                {
                    Save(game,"menu");
                    var camera=game.GetComponentInChildren<Camera>();
                    var rotation=camera.transform.rotation;
                    var canvases=game.GetComponentsInChildren<Canvas>();
                    foreach(var canvas in canvases)canvas.enabled=false;
                    camera.transform.rotation=Quaternion.Euler(0,32,0);
                    try { Save(game,"quayside"); }
                    finally
                    {
                        camera.transform.rotation=rotation;
                        foreach(var canvas in canvases)canvas.enabled=true;
                    }
                    CaptureCreatures(game);
                    CaptureWarden(game);
                    CaptureElites(game);
                    game.SendMessage("StartPractice");
                    oldBackground=InputSystem.settings.backgroundBehavior;oldRouting=InputSystem.settings.editorInputBehaviorInPlayMode;
                    InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    game.SendMessage("OnApplicationFocus",true);game.SendMessage("OnApplicationPause",false);
                    previewMouse=InputSystem.AddDevice<Mouse>();
                    InputSystem.QueueStateEvent(previewMouse,new MouseState{position=new Vector2(Screen.width*.5f,Screen.height*.5f)});
                    SessionState.SetInt(Key,3);started=EditorApplication.timeSinceStartup;
                }
                else if(stage==3)
                {
                    // The strip is suppressed while the briefing is up, so the elite is planted
                    // after practice has already started and gets a moment to fade in.
                    if(!arrivalArmed)
                    {
                        arrivalArmed=true;
                        var hud=game.GetComponentInChildren<HarborHud>();
                        var elite=new GameObject("Preview arrival").AddComponent<HarborEnemy>();
                        elite.transform.SetParent(game.transform,false);
                        elite.Initialize(game,game.Session.CreateEnemyTicket(0),new Vector3(1.5f,.05f,8f),5);
                        elite.Tick(.9f);
                        if(hud!=null)hud.ShowElite("废钢巨汉");
                        return;
                    }
                    if(EditorApplication.timeSinceStartup-started<.6)return;
                    arrivalArmed=false;
                    Save(game,"elite-arrival");
                    SessionState.SetInt(Key,6);started=EditorApplication.timeSinceStartup;
                }
                else if(stage==6)
                {
                    // Kill the preview elite, let the muzzle flash burn out, then take the shot
                    // while the closing banner still has most of its 2.8 seconds left.
                    if(downClock<0)
                    {
                        foreach(var e in game.GetComponentsInChildren<HarborEnemy>())
                            if(e.CreatureName=="废钢巨汉")
                            {
                                int shots=0;
                                while(e.Alive&&shots<60){e.Hit(true);shots++;}
                            }
                        downClock=(float)EditorApplication.timeSinceStartup;
                        return;
                    }
                    if(EditorApplication.timeSinceStartup-downClock<.45)return;
                    downClock=-1;
                    Save(game,"elite-down");
                    SessionState.SetInt(Key,5);started=EditorApplication.timeSinceStartup;
                }
                else if(stage==7)
                {
                    // The medal needs a couple of frames to build and swing into place.
                    if(EditorApplication.timeSinceStartup-started<.7)return;
                    Save(game,"victory");
                    RestoreInput();
                    File.WriteAllText("Screenshots/preview-state.json",$"{{\"frameCount\":{Time.frameCount},\"phase\":\"{game.Session.Phase}\",\"wave\":{game.Session.Wave}\",\"targets\":{game.GetComponentsInChildren<HarborEnemy>().Length}}}");
                    SessionState.SetInt(Key,4);EditorApplication.ExitPlaymode();
                }
                else if(stage==5)
                {
                    Save(game,"practice");
                    game.SendMessage("StartRound");
                    SessionState.SetInt(Key,2);started=EditorApplication.timeSinceStartup;
                }
                else if(stage==2)
                {
                    int wave=game.Session.Wave;
                    var targets=game.GetComponentsInChildren<HarborEnemy>();
                    if(targets.Length>0)
                    {
                        var camera=game.GetComponentInChildren<Camera>();
                        InputSystem.QueueStateEvent(previewMouse,new MouseState{position=camera.WorldToScreenPoint(targets[0].AimPoint)});
                        InputSystem.Update();game.SendMessage("Update");
                    }
                    // Stages 7 and 8 field their named elite around the middle of the wave, and
                    // the deck is only cleared when slots free up, so the shot has to wait for it.
                    // Only this stage's own elite counts: a leftover from the previous stage
                    // would otherwise satisfy the wait and the shot would show the wrong creature.
                    int eliteType=game.Session.Stage.EliteType;
                    string eliteName=eliteType==5?"废钢巨汉":eliteType==6?"潮汐恐魔":null;
                    bool eliteOnDeck=false;
                    if(eliteName!=null)
                        foreach(var old in targets)if(old.CreatureName==eliteName)eliteOnDeck=true;
                    if(eliteName!=null&&!eliteOnDeck)
                    {
                        foreach(var old in targets)if(old.CreatureName!=eliteName)UnityEngine.Object.Destroy(old.gameObject);
                        return;
                    }
                    Save(game,$"stage-{wave:00}");
                    if(wave==1)Save(game,"gameplay");
                    if(wave<CampaignStage.Count)
                    {
                        for(int i=0;i<game.Session.EnemiesThisWave;i++)game.Session.EnemyDefeated(game.Session.CreateEnemyTicket(i));
                        game.SendMessage("ObservePhase");
                        game.Session.Tick(CombatSession.BreakDuration);game.SendMessage("ObservePhase");
                        started=EditorApplication.timeSinceStartup;return;
                    }
                    for(int i=0;i<game.Session.EnemiesThisWave;i++)game.Session.EnemyDefeated(game.Session.CreateEnemyTicket(i));
                    game.SendMessage("ObservePhase");
                    SessionState.SetInt(Key,7);started=EditorApplication.timeSinceStartup;return;
                }
            }
            catch(Exception e){RestoreInput();SessionState.SetInt(Key,0);Debug.LogException(e);EditorApplication.Exit(1);}
        }
        private static void CaptureCreatures(HarborGame game)
        {
            var camera=game.GetComponentInChildren<Camera>();var canvases=game.GetComponentsInChildren<Canvas>();
            float fov=camera.fieldOfView;camera.fieldOfView=48;
            foreach(var canvas in canvases)canvas.enabled=false;
            var gallery=new GameObject("Preview creature cast");gallery.transform.SetParent(game.transform,false);
            game.Session.Start(true);
            try
            {
                int[] kinds={2,0,1,4};
                for(int i=0;i<kinds.Length;i++)
                {
                    var enemy=new GameObject("Preview creature").AddComponent<HarborEnemy>();enemy.transform.SetParent(gallery.transform,false);
                    enemy.Initialize(game,game.Session.CreateEnemyTicket(i),new Vector3((i-1.5f)*2.5f,.65f,6.8f),kinds[i]);enemy.Tick(.8f);
                }
                Save(game,"creatures");
            }
            finally
            {
                gallery.SetActive(false);UnityEngine.Object.Destroy(gallery);camera.fieldOfView=fov;
                foreach(var canvas in canvases)canvas.enabled=true;
            }
        }
        // Late stages field one named elite each, so they get a shared reference shot too.
        private static void CaptureElites(HarborGame game)
        {
            var camera=game.GetComponentInChildren<Camera>();var canvases=game.GetComponentsInChildren<Canvas>();
            float fov=camera.fieldOfView;camera.fieldOfView=52;
            foreach(var canvas in canvases)canvas.enabled=false;
            var gallery=new GameObject("Preview elite cast");gallery.transform.SetParent(game.transform,false);
            game.Session.Start(true);
            try
            {
                int[] kinds={5,6};
                for(int i=0;i<kinds.Length;i++)
                {
                    var enemy=new GameObject("Preview elite").AddComponent<HarborEnemy>();enemy.transform.SetParent(gallery.transform,false);
                    enemy.Initialize(game,game.Session.CreateEnemyTicket(i),new Vector3((i-.5f)*3.4f,.05f,7.4f),kinds[i]);enemy.Tick(.9f);
                }
                Save(game,"elites");
            }
            finally
            {
                gallery.SetActive(false);UnityEngine.Object.Destroy(gallery);camera.fieldOfView=fov;
                foreach(var canvas in canvases)canvas.enabled=true;
            }
        }
        // The warden only closes the last wave of stage eight, so it gets its own reference shot.
        private static void CaptureWarden(HarborGame game)
        {
            var camera=game.GetComponentInChildren<Camera>();var canvases=game.GetComponentsInChildren<Canvas>();
            float fov=camera.fieldOfView;camera.fieldOfView=64;
            foreach(var canvas in canvases)canvas.enabled=false;
            var gallery=new GameObject("Preview warden");gallery.transform.SetParent(game.transform,false);
            game.Session.Start(true);
            try
            {
                var enemy=new GameObject("Preview warden").AddComponent<HarborEnemy>();
                enemy.transform.SetParent(gallery.transform,false);
                enemy.Initialize(game,game.Session.CreateEnemyTicket(0),new Vector3(0,-.05f,6.4f),3);
                enemy.Tick(.6f);
                Save(game,"boss");
            }
            finally
            {
                gallery.SetActive(false);UnityEngine.Object.Destroy(gallery);camera.fieldOfView=fov;
                foreach(var canvas in canvases)canvas.enabled=true;
            }
        }
        private static void RestoreInput()
        {
            if(previewMouse==null)return;
            InputSystem.RemoveDevice(previewMouse);previewMouse=null;
            InputSystem.settings.backgroundBehavior=oldBackground;InputSystem.settings.editorInputBehaviorInPlayMode=oldRouting;
        }
        private static void Save(HarborGame game,string name)
        {
            var camera=game.GetComponentInChildren<Camera>();
            var rt=new RenderTexture(1600,1000,24,RenderTextureFormat.ARGB32);rt.Create();
            var previous=RenderTexture.active;
            var texture=new Texture2D(1600,1000,TextureFormat.RGB24,false);
            try
            {
                Canvas.ForceUpdateCanvases();
                RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest{destination=rt});
                RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1600,1000),0,0);texture.Apply();
                Directory.CreateDirectory("Screenshots");File.WriteAllBytes("Screenshots/"+name+".png",texture.EncodeToPNG());
                Debug.Log("[HarborGuard] Scene render saved: "+name);
            }
            finally{RenderTexture.active=previous;rt.Release();UnityEngine.Object.Destroy(texture);UnityEngine.Object.Destroy(rt);}
        }
    }
}
