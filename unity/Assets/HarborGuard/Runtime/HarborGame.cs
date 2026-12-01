using System;
using System.Collections.Generic;
using System.IO;
using HarborGuard.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using Unity.XR.CoreUtils;

namespace HarborGuard
{
    public sealed class HarborGame : MonoBehaviour
    {
        public CombatSession Session { get; private set; }
        public HarborEffects Effects { get; private set; }
        private HarborHud hud;
        private HarborWorld world;
        private PlayerInput input;
        private Camera view;
        private Transform rig, trackingSpace, gun, reticle;
        private LineRenderer pointer;
        private Mesh scopeMesh;
        private Material reticleMaterial, pointerMaterial,gunNavy,gunOrange,gunSteel,gunGlow;
        private readonly List<HarborEnemy> enemies=new List<HarborEnemy>();
        private readonly List<int> freeSlots=new List<int>();
        private readonly Dictionary<HarborEnemy,int> occupied=new Dictionary<HarborEnemy,int>();
        private HarborButton hovered;
        public Vector3 PlayerGround => new Vector3(view.transform.position.x,0,view.transform.position.z);
        private RoundPhase observedPhase;
        private int observedWave,best,bestStars,victories,spawned;
        private float bestAccuracy;
        private float spawnClock,recoil;
        private bool hasFocus=true,applicationPaused,recorded,flatStarted,flatSaved;
        private Camera captureCamera;
        private RenderTexture captureTarget;
        private readonly List<InputAction> headActions=new List<InputAction>();
        private bool NativeXR => !PreviewMode.Flat&&Application.platform==RuntimePlatform.Android&&!Application.isEditor;
        private bool Focused => hasFocus && !applicationPaused;
        private const string BestKey="harbor-guard.best-score.campaign8.v4";
        private const string StarsKey="harbor-guard.best-stars.campaign8.v5";
        private const string AccuracyKey="harbor-guard.best-accuracy.campaign8.v5";
        private const string VictoriesKey="harbor-guard.victories.campaign8.v5";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            string scene=SceneManager.GetActiveScene().name;
            if(scene!="SampleScene"&&scene!="HarborGuard")return;
            if(FindAnyObjectByType<HarborGame>()!=null)return;
            foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {root.SetActive(false);Destroy(root);}
            new GameObject("Harbor Guard").AddComponent<HarborGame>();
        }
        private void Start()
        {
            Application.targetFrameRate=72;
            Session=new CombatSession();best=Mathf.Max(0,PlayerPrefs.GetInt(BestKey,0));
            bestStars=Mathf.Clamp(PlayerPrefs.GetInt(StarsKey,0),0,3);
            bestAccuracy=Mathf.Clamp(PlayerPrefs.GetFloat(AccuracyKey,0),0,100);
            victories=Mathf.Max(0,PlayerPrefs.GetInt(VictoriesKey,0));
            CreateView();
            world=gameObject.AddComponent<HarborWorld>();world.Build();
            Effects=gameObject.AddComponent<HarborEffects>();Effects.Initialize();
            hud=gameObject.AddComponent<HarborHud>();
            hud.Build(view.transform,StartRound,Resume,RestartRound,Reload,Pause,StartPractice);
            input=new PlayerInput(view,trackingSpace);
            CreateWeaponAndPointer();
            observedPhase=RoundPhase.Ready;
            Debug.Log("[HarborGuard] Ready: fixed-position PICO XR scene, input release required.");
        }
        // Also used by the Editor build preparation so SDK validation sees the actual saved rig.
        public void PrepareSceneView()
        {
            CreateView();
            rig.GetComponent<XROrigin>().enabled=true;
            if(rig.GetComponent<ByteDance.PICO.XR.PXR_Manager>()==null)
                rig.gameObject.AddComponent<ByteDance.PICO.XR.PXR_Manager>();
            rig.GetComponent<ByteDance.PICO.XR.PXR_Manager>().openMRC=false;
            rig.GetComponent<ByteDance.PICO.XR.PXR_Manager>().eyeTracking=true;
        }
        private void CreateView()
        {
            view=GetComponentInChildren<Camera>(true);
            if(view==null)
            {
                rig=new GameObject("XR Origin").transform;rig.SetParent(transform,false);
                trackingSpace=new GameObject("Camera Offset").transform;trackingSpace.SetParent(rig,false);
                var cameraObject=new GameObject("Main Camera");cameraObject.tag="MainCamera";
                cameraObject.transform.SetParent(trackingSpace,false);view=cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }
            else
            {
                trackingSpace=view.transform.parent;rig=trackingSpace.parent;
            }
            trackingSpace.localPosition=Vector3.up*1.65f;
            view.nearClipPlane=.06f;view.farClipPlane=150;view.fieldOfView=65;
            view.clearFlags=CameraClearFlags.Skybox;view.backgroundColor=new Color(.47f,.40f,.43f);
            var origin=rig.GetComponent<XROrigin>();
            if(origin==null)origin=rig.gameObject.AddComponent<XROrigin>();
            origin.Camera=view;origin.Origin=rig.gameObject;origin.CameraFloorOffsetObject=trackingSpace.gameObject;
            origin.CameraYOffset=1.65f;origin.RequestedTrackingOriginMode=XROrigin.TrackingOriginMode.Device;
            // XROrigin owns initialization retries, floor-mode fallback and recenter height updates.
            origin.enabled=NativeXR;
            var driver=view.GetComponent<TrackedPoseDriver>();
            if(driver==null)driver=view.gameObject.AddComponent<TrackedPoseDriver>();
            driver.enabled=false;
            if(driver.positionInput.action==null||driver.positionInput.action.bindings.Count==0)
                driver.positionInput=new InputActionProperty(new InputAction("Head position",InputActionType.Value,"<XRHMD>/centerEyePosition",expectedControlType:"Vector3"));
            if(driver.rotationInput.action==null||driver.rotationInput.action.bindings.Count==0)
                driver.rotationInput=new InputActionProperty(new InputAction("Head rotation",InputActionType.Value,"<XRHMD>/centerEyeRotation",expectedControlType:"Quaternion"));
            if(driver.trackingStateInput.action==null||driver.trackingStateInput.action.bindings.Count==0)
                driver.trackingStateInput=new InputActionProperty(new InputAction("Head tracking",InputActionType.Value,"<XRHMD>/trackingState",expectedControlType:"Integer"));
            headActions.Add(driver.positionInput.action);headActions.Add(driver.rotationInput.action);headActions.Add(driver.trackingStateInput.action);
            driver.enabled=NativeXR;
            if(NativeXR&&rig.GetComponent<ByteDance.PICO.XR.PXR_Manager>()==null)
                rig.gameObject.AddComponent<ByteDance.PICO.XR.PXR_Manager>().openMRC=false;
            var manager=rig.GetComponent<ByteDance.PICO.XR.PXR_Manager>();
            if(manager!=null)manager.eyeTracking=true;
        }
        private void CreateWeaponAndPointer()
        {
            gun=new GameObject("Pulse pistol").transform;gun.SetParent(view.transform,false);
            gun.localPosition=new Vector3(.22f,-.21f,.52f);
            var tripo=Resources.Load<HarborTripoModels>("HarborTripoModels");
            var harpoon=tripo!=null?tripo.Find("harpoon_gun"):null;
            bool generated=harpoon!=null&&harpoon.Prefab!=null;
            var model=Instantiate(generated?harpoon.Prefab:Resources.Load<HarborScenery>("HarborScenery").Find("blaster/blaster-b").Prefab,gun,false);
            if(generated)
            {
                // The generated harpoon is bottom-centred and its muzzle already faces +Z.
                model.transform.localScale=Vector3.one*.88f;
                model.transform.localRotation=Quaternion.identity;
                model.transform.localPosition=new Vector3(0,-.03f,.12f);
            }
            else
            {
                model.transform.localScale=Vector3.one*.30f;
                // The source blaster faces -Z; align its muzzle with the existing +Z aiming ray.
                model.transform.localRotation=Quaternion.Euler(0,180,0);
                model.transform.localPosition=new Vector3(0,-.17f,.06f);
            }
            gunNavy=HarborWorld.Finish(HarborWorld.Material("Weapon navy",new Color(.018f,.055f,.08f)),.72f,.58f);
            gunOrange=HarborWorld.Finish(HarborWorld.Material("Weapon signal",new Color(.92f,.18f,.045f)),.48f,.46f);
            gunSteel=HarborWorld.Finish(HarborWorld.Material("Weapon steel",new Color(.28f,.38f,.42f)),.86f,.64f);
            gunGlow=HarborWorld.Material("Weapon emitter",new Color(5.2f,.34f,.06f),true);
            int rendererIndex=0;
            if(!generated)
            foreach(var renderer in model.GetComponentsInChildren<Renderer>())
            {
                var slots=renderer.sharedMaterials;
                for(int i=0;i<slots.Length;i++)slots[i]=slots.Length==1?gunSteel:
                    (rendererIndex+i)%4==0?gunOrange:(rendererIndex+i)%3==0?gunSteel:gunNavy;
                renderer.sharedMaterials=slots;rendererIndex++;
            }
            var strip=GameObject.CreatePrimitive(PrimitiveType.Cube);strip.name="Pulse charge strip";strip.layer=2;
            strip.transform.SetParent(gun,false);strip.transform.localPosition=new Vector3(0,.035f,.12f);
            strip.transform.localScale=new Vector3(.014f,.008f,.13f);Destroy(strip.GetComponent<Collider>());
            strip.GetComponent<Renderer>().sharedMaterial=gunGlow;
            reticleMaterial=new Material(Resources.Load<ShaderBank>("HarborShaders").Scope){name="Gaze scope overlay"};
            reticle=new GameObject("Gaze scope - actual impact point").transform;reticle.SetParent(transform,false);
            reticle.gameObject.layer=2;
            var vertices=new List<Vector3>();var indices=new List<int>();
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                int n=vertices.Count;vertices.AddRange(new[]{a,b,c,d});indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            for(int i=0;i<48;i++)
            {
                float a=i*Mathf.PI*2/48,b=(i+1)*Mathf.PI*2/48;
                Vector3 u=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0),v=new Vector3(Mathf.Cos(b),Mathf.Sin(b),0);
                Quad(u,v,v*.80f,u*.80f);
            }
            for(int i=0;i<4;i++)
            {
                var rotation=Quaternion.Euler(0,0,i*90);
                Quad(rotation*new Vector3(.40f,-.07f,0),rotation*new Vector3(.75f,-.07f,0),
                    rotation*new Vector3(.75f,.07f,0),rotation*new Vector3(.40f,.07f,0));
            }
            Quad(new Vector3(-.07f,-.07f,0),new Vector3(.07f,-.07f,0),new Vector3(.07f,.07f,0),new Vector3(-.07f,.07f,0));
            scopeMesh=new Mesh{name="Gaze scope ring and crosshair"};scopeMesh.SetVertices(vertices);scopeMesh.SetTriangles(indices,0);scopeMesh.RecalculateBounds();
            reticle.gameObject.AddComponent<MeshFilter>().sharedMesh=scopeMesh;
            var scopeRenderer=reticle.gameObject.AddComponent<MeshRenderer>();scopeRenderer.sharedMaterial=reticleMaterial;
            scopeRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;scopeRenderer.receiveShadows=false;
            pointer=new GameObject("Aim ray").AddComponent<LineRenderer>();pointer.transform.SetParent(transform,false);
            pointerMaterial=HarborWorld.Material("Aim ray",new Color(.26f,.65f,.64f),true);
            pointer.sharedMaterial=pointerMaterial;pointer.startWidth=.004f;pointer.endWidth=.002f;pointer.positionCount=2;
        }
        private void Update()
        {
            if(Session==null)return;
            float visualDelta=Mathf.Min(Time.unscaledDeltaTime,.1f);
            input.Sample(Focused);
            if(input.LostTracking&&(Session.Phase==RoundPhase.Playing||Session.Phase==RoundPhase.WaveBreak))Pause();
            if(input.PausePressed)
            {
                if(Session.Paused)Resume();else Pause();
            }
            if(input.ReloadPressed)Reload();
            Session.Tick(Time.unscaledDeltaTime);
            if(PreviewMode.Flat)FlatPreview();
            ObservePhase();
            if(Session.Active)
            {
                TickEnemies(visualDelta);
                spawnClock-=visualDelta;
                if(spawned<Session.EnemiesThisWave&&spawnClock<=0&&enemies.Count<(Session.IsPractice?1:Session.Stage.MaxActive)&&freeSlots.Count>0)SpawnEnemy();
            }
            recoil=Mathf.MoveTowards(recoil,0,visualDelta*.35f);
            if(input.InXR&&!input.HandsMode)
            {
                gun.position=input.Aim.origin+input.Aim.direction*(.1f-recoil);
                gun.rotation=Quaternion.LookRotation(input.Aim.direction,view.transform.up);
            }
            else
            {
                gun.localPosition=new Vector3(.22f,-.2f,.5f-recoil);
                gun.rotation=Quaternion.LookRotation(input.Aim.direction,view.transform.up);
            }
            Physics.SyncTransforms();
            RaycastHit contact=default;
            bool hit=input.AimAvailable&&Physics.Raycast(input.Aim,out contact,90,~(1<<2),QueryTriggerInteraction.Ignore);
            Vector3 point=hit?contact.point:input.Aim.GetPoint(35);
            reticle.position=point-input.Aim.direction*.015f;
            reticle.localScale=Vector3.one*Mathf.Max(.012f,Vector3.Distance(view.transform.position,point)*.008f);
            reticle.rotation=Quaternion.LookRotation(input.Aim.direction,view.transform.up);
            reticle.gameObject.SetActive(input.AimAvailable);
            var button=hit?contact.collider.GetComponent<HarborButton>():null;
            var aimedZone=hit&&Session.Active?contact.collider.GetComponent<HitZone>():null;
            var target=aimedZone!=null?aimedZone.Enemy:null;
            hud.SetAim(target,aimedZone!=null&&aimedZone.Precision);
            Color aimColor=Session.OverdriveActive?new Color(1,.26f,.08f):
                target!=null?(aimedZone.Precision?new Color(1,.4f,.23f):new Color(1,.78f,.32f)):new Color(.45f,1,.85f);
            reticleMaterial.color=aimColor;reticleMaterial.SetColor("_BaseColor",aimColor);
            if(button!=hovered)
            {
                if(hovered!=null)hovered.Hover(false);
                hovered=button;if(hovered!=null)hovered.Hover(true);
            }
            pointer.enabled=input.InXR&&!input.HandsMode&&input.AimAvailable;
            pointer.startColor=aimColor;pointer.endColor=new Color(aimColor.r,aimColor.g,aimColor.b,.18f);
            pointer.SetPosition(0,input.Aim.origin+input.Aim.direction*.15f);pointer.SetPosition(1,point);
            if(button!=null||!input.Available)Session.CancelQueuedFire();
            else if(input.FirePressed)Session.QueueFire();
            if(input.FirePressed&&button!=null)
            {
                button.Click?.Invoke();input.Block();
            }
            else if(button==null&&input.Available&&Session.TryFireQueued(out ShotTicket ticket))
            {
                bool targetHit=false,precision=false;
                if(hit)
                {
                    var zone=contact.collider.GetComponent<HitZone>();
                    if(zone!=null&&zone.Enemy!=null&&zone.Enemy.Alive)
                    {
                        precision=zone.Precision;
                        // Score before a final enemy transitions the wave to its break state.
                        int before=Session.Score,refunds=Session.AmmoRefunds;
                        targetHit=true;Session.ResolveShot(ticket,true,precision);
                        bool overdrive=Session.OverdriveActive;
                        bool killed=zone.Enemy.Hit(precision,overdrive);
                        hud.ShowHit(precision,killed,Session.Score-before,Session.Combo,Session.IsPractice,
                            Session.AmmoRefunds>refunds,overdrive);
                    }
                }
                if(!targetHit)Session.ResolveShot(ticket,false);
                Effects.Shot(gun.position+gun.forward*.25f,point);recoil=Session.OverdriveActive?.065f:.05f;
            }
            Effects.Tick(visualDelta);
            if((input.HandsMode||Session.IsPractice)&&Session.Active&&Session.Ammo==0&&!Session.Reloading)Reload();
            hud.UpdateView(Session,input.Scheme,best,bestStars,bestAccuracy,victories,visualDelta,input.HandsMode,input.Hint,input.Available);
            gun.gameObject.SetActive(!hud.MenuVisible);
            ObservePhase();
        }
        private void ObservePhase()
        {
            if(Session.Phase==observedPhase&&Session.Wave==observedWave)return;
            observedPhase=Session.Phase;observedWave=Session.Wave;
            if(Session.Phase==RoundPhase.Playing)
            {
                ClearEnemies();spawned=0;spawnClock=Session.IsPractice?.45f:.8f;ResetSlots();
                world.ApplyStage(Session.IsPractice?1:Session.Wave);
                if(!Session.IsPractice)hud.ShowStage(Session.Stage,Session.Wave);
            }
            if(Session.Phase==RoundPhase.WaveBreak)world.ApplyStage(Session.Wave+1);
            if(Session.Phase==RoundPhase.WaveBreak||Session.Finished)ClearEnemies();
            if(Session.Finished&&!recorded)
            {
                recorded=true;
                if(!Session.IsPractice)
                {
                    if(Session.Score>best){best=Session.Score;PlayerPrefs.SetInt(BestKey,best);}
                    if(Session.Phase==RoundPhase.Victory)
                    {
                        victories++;bestStars=Mathf.Max(bestStars,Session.MissionStars);bestAccuracy=Mathf.Max(bestAccuracy,Session.Accuracy);
                        PlayerPrefs.SetInt(VictoriesKey,victories);PlayerPrefs.SetInt(StarsKey,bestStars);PlayerPrefs.SetFloat(AccuracyKey,bestAccuracy);
                    }
                    PlayerPrefs.Save();
                }
                input.Block();
                Debug.Log($"[HarborGuard] {Session.Phase}: score={Session.Score}, shots={Session.Shots}, hits={Session.Hits}");
            }
        }
        private void TickEnemies(float delta)
        {
            // A callback can finish the wave and clear the list while this snapshot is ticking.
            foreach(var enemy in enemies.ToArray())if(enemy!=null&&enemy.Alive&&Session.Active)enemy.Tick(delta);
            for(int i=enemies.Count-1;i>=0;i--)
            {
                var enemy=enemies[i];
                if(enemy==null||!enemy.Alive)
                {
                    if(!ReferenceEquals(enemy,null)&&occupied.TryGetValue(enemy,out int slot)){freeSlots.Add(slot);occupied.Remove(enemy);}
                    enemies.RemoveAt(i);
                }
            }
            HarborEnemy priority=null;float nearest=float.PositiveInfinity;
            foreach(var enemy in enemies)if(enemy!=null&&enemy.Alive&&enemy.DistanceToDefence<nearest)
            {nearest=enemy.DistanceToDefence;priority=enemy;}
            foreach(var enemy in enemies)if(enemy!=null)enemy.SetPriority(enemy==priority);
            hud.SetThreat(priority,nearest);
        }
        private void SpawnEnemy()
        {
            int pick=Session.IsPractice?freeSlots.IndexOf(new[]{1,2,0}[spawned]):UnityEngine.Random.Range(0,freeSlots.Count);
            int slot=freeSlots[pick];freeSlots.RemoveAt(pick);
            var enemy=new GameObject("Raider "+spawned).AddComponent<HarborEnemy>();enemy.transform.SetParent(transform,false);
            int type=Session.IsPractice?new[]{2,0,1}[spawned]:CampaignStage.FinalBoss(Session.Wave,spawned)?3:Session.Stage.EnemyType(spawned);
            enemy.Initialize(this,Session.CreateEnemyTicket(spawned),HarborWorld.Slots[slot],type);
            if(type>=5&&hud!=null)hud.ShowElite(enemy.CreatureName);
            enemies.Add(enemy);occupied[enemy]=slot;spawned++;spawnClock=Session.IsPractice ? .4f : Session.Stage.SpawnInterval;
        }
        public void EnemyDefeated(EnemyTicket ticket){Session.EnemyDefeated(ticket);}
        // The arrival strip already introduced the elite by name, so its fall should close it.
        public void EliteDefeated(string name){if(hud!=null)hud.ShowElite(name,true);}
        public void EnemyEscaped(EnemyTicket ticket,Vector3 position)
        {
            if(!Session.Active)return;
            int health=Session.Health;Session.EnemyEscaped(ticket);
            if(Session.Health<health){Effects.EnemyShot(position,view.transform.position);hud.Damaged();}
        }
        public void EnemyAttacked(EnemyTicket ticket,Vector3 position)
        {
            if(Session.EnemyAttack(ticket)){Effects.EnemyShot(position,view.transform.position);hud.Damaged();}
        }
        private void ResetSlots(){freeSlots.Clear();for(int i=0;i<(Session.IsPractice?4:Session.Stage.SlotCount);i++)freeSlots.Add(i);}
        private void ClearEnemies()
        {
            foreach(var enemy in enemies)if(enemy!=null){enemy.gameObject.SetActive(false);Destroy(enemy.gameObject);}
            enemies.Clear();occupied.Clear();hud?.SetThreat(null,float.PositiveInfinity);
        }
        private void StartRound()
        {
            BeginRound(false);
        }
        private void StartPractice(){BeginRound(true);}
        private void RestartRound(){BeginRound(Session.IsPractice);}
        private void BeginRound(bool practice)
        {
            ClearEnemies();Effects.Clear();hud.ClearHit();Session.Start(practice);recorded=false;
            observedPhase=RoundPhase.Ready;observedWave=0;input.Block();ObservePhase();
            // Hide the briefing in the same frame the round starts so its world-space
            // colliders can never sit between the player and a close first-wave target.
            hud.UpdateView(Session,input.Scheme,best,bestStars,bestAccuracy,victories,0,input.HandsMode,input.Hint,input.Available);
        }
        // The flat preview runs on a phone or emulator where nothing can be clicked at boot,
        // so it opens a practice round by itself and renders one frame to disk. The frame comes
        // from an offscreen camera because backbuffer capture is unreliable on these drivers.
        private void FlatPreview()
        {
            if(!flatStarted&&Time.unscaledTime>5f){flatStarted=true;StartPractice();return;}
            if(flatStarted&&!flatSaved&&Time.unscaledTime>9f&&captureCamera==null)BuildCaptureCamera();
            if(flatStarted&&!flatSaved&&Time.unscaledTime>13f)SaveCaptureFrame();
        }
        private void BuildCaptureCamera()
        {
            captureTarget=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);
            captureTarget.Create();
            var host=new GameObject("Preview capture");
            host.transform.SetParent(view.transform,false);
            captureCamera=host.AddComponent<Camera>();
            captureCamera.clearFlags=view.clearFlags;
            captureCamera.backgroundColor=view.backgroundColor;
            captureCamera.cullingMask=view.cullingMask;
            captureCamera.fieldOfView=view.fieldOfView;
            captureCamera.nearClipPlane=view.nearClipPlane;
            captureCamera.farClipPlane=view.farClipPlane;
            captureCamera.allowHDR=view.allowHDR;
            captureCamera.enabled=true;
            captureCamera.targetTexture=captureTarget;
        }
        private void SaveCaptureFrame()
        {
            flatSaved=true;
            if(captureCamera==null||captureTarget==null){Debug.Log("[HarborGuard] Preview capture camera missing.");return;}
            var previous=RenderTexture.active;
            RenderTexture.active=captureTarget;
            var shot=new Texture2D(captureTarget.width,captureTarget.height,TextureFormat.RGB24,false);
            shot.ReadPixels(new Rect(0,0,captureTarget.width,captureTarget.height),0,0);
            shot.Apply();
            RenderTexture.active=previous;
            string path=Path.Combine(Application.persistentDataPath,"preview-frame.png");
            File.WriteAllBytes(path,shot.EncodeToPNG());
            Debug.Log("[HarborGuard] Preview frame: "+path+" ("+shot.width+"x"+shot.height+")");
            captureCamera.enabled=false;
            Destroy(shot);
        }
        private void Reload(){if(Session.Reload())Effects.Reload();}
        private void Pause(){Session.SetPaused(true);input?.Block();}
        private void Resume()
        {
            if(!Focused||!input.Available)return;
            Session.SetPaused(false);input.Block();
        }
        private void OnApplicationFocus(bool hasFocus)
        {
            this.hasFocus=hasFocus;
            if(!hasFocus){input?.Suspend();if(Session!=null)Pause();}
        }
        private void OnApplicationPause(bool paused)
        {
            applicationPaused=paused;
            if(paused){input?.Suspend();if(Session!=null)Pause();}
        }
        private void OnDestroy()
        {
            input?.Dispose();
            foreach(var action in headActions)action.Dispose();
            if(hovered!=null)hovered.Hover(false);
            ClearEnemies();
            if(scopeMesh!=null)Destroy(scopeMesh);
            foreach(var material in new[]{reticleMaterial,pointerMaterial,gunNavy,gunOrange,gunSteel,gunGlow})if(material!=null)Destroy(material);
        }
    }
}
