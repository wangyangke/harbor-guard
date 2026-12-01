using System.Collections;
using HarborGuard.Core;
using UnityEngine;
namespace HarborGuard
{
    /// <summary>Licensed authored models; deterministic animation, motion and hit volumes.</summary>
    public sealed class HarborEnemy : MonoBehaviour
    {
        private HarborGame game;
        private EnemyTicket ticket;
        private Vector3 home;
        private float age,attackClock;
        private Vector3 approach;
        private int armor,maxArmor,kind;
        private bool done;
        private Transform trackedHead,headHit,bodyHit,visual,warning,healthRoot,healthFill,priorityMarker;
        private GameObject animatedModel;
        private AnimationClip movement;
        private Material warningMaterial,priorityMaterial,healthBackMaterial,healthFillMaterial;
        private Vector3 visualScale;
        private Vector3 visualHome;
        private float hitPulse,barWidth,ringScale,bodyDrop,bodyPush,headDiameter;
        private HarborTripoModels.Entry generated;
        private bool shaped;
        private Renderer[] visualRenderers;
        private MaterialPropertyBlock flashBlock;
        private float flashTimer;
        private Vector3 impactSquash = Vector3.one;
        public bool Alive => !done;
        public Vector3 AimPoint => trackedHead!=null?trackedHead.position+transform.up*.12f-transform.forward*.12f:transform.position+Vector3.up*1.35f;
        public Vector3 Center => AimPoint-Vector3.up*.4f;
        public string CreatureName => kind==0?"夜翼蝙蝠":kind==1?"港区石像鬼":kind==3?"灯塔守望者":kind==4?"海雾幽灵":kind==5?"废钢巨汉":kind==6?"潮汐恐魔":"污染僵尸";
        public int Health => armor;
        public bool HasAuthoredModel => visual!=null;
        public bool IsPriority {get;private set;}
        public float DistanceToDefence
        {
            get
            {
                if(game==null)return float.PositiveInfinity;
                Vector3 player=game.PlayerGround;player.y=approach.y;
                return Mathf.Max(0,Vector3.Distance(approach,player)-2.75f);
            }
        }
        public void Initialize(HarborGame owner,EnemyTicket identity,Vector3 position,int type)
        {
            game=owner;ticket=identity;home=position;kind=type;name=CreatureName+" "+identity.Id;
            approach=position;attackClock=1.2f;
            armor=maxArmor=kind==0?3:kind==1?8:kind==3?10:kind==4?4:kind==5?12:kind==6?14:5;
            GameObject prefab;AnimationClip clip;string headPath;
            var tripo=Resources.Load<HarborTripoModels>("HarborTripoModels");
            // Wave mobs and stage elites all share the generated silhouette maths.
            shaped=kind<3||kind>=5;
            generated=tripo!=null?tripo.Find(ModelId(kind)):null;
            if(generated!=null){prefab=generated.Prefab;headPath=generated.HeadPath;clip=null;}
            else if(kind>=3)
            {
                throw new System.InvalidOperationException("Generated model missing: "+ModelId(kind));
            }
            else
            {
                // The licensed cartoony rigs only serve as a fallback if the generated catalog
                // is unavailable; every wave mob ships with a generated stand-in now.
                var library=Resources.Load<HarborCreatures>("HarborCreatures");
                if(library==null)throw new System.InvalidOperationException("Licensed creature catalog is missing.");
                var entry=library.Get(kind);prefab=entry.Prefab;headPath=entry.HeadPath;clip=entry.Movement;
            }
            visual=Instantiate(prefab,transform,false).transform;
            var posed=visual.Find("Alignment/Model");if(posed==null)posed=visual.Find("Model");
            animatedModel=posed!=null?posed.gameObject:null;movement=clip;
            trackedHead=visual.Find(headPath);
            if(trackedHead==null)throw new System.InvalidOperationException("Creature head target is missing: "+headPath);
            // Generated mobs are static meshes, so their hit volumes come from the measured
            // silhouette instead of the licensed rigs' hand-tuned numbers.
            if(shaped)
            {
                headDiameter=Mathf.Clamp(generated.Size.y*.30f,.50f,.80f);
                bodyDrop=generated.Size.y*.42f;bodyPush=generated.Size.z*.10f;
            }
            else {headDiameter=kind==3?1.84f:.58f;bodyDrop=kind==3?1.62f:.54f;bodyPush=kind==3?.42f:.08f;}
            headHit=HitVolume("Head precision zone",true,new Vector3(headDiameter,headDiameter,headDiameter));
            bodyHit=HitVolume("Creature body zone",false,shaped?new Vector3(generated.Size.x*.62f,generated.Size.y*.78f,generated.Size.z*.55f):
                kind==4?new Vector3(.86f,.95f,.78f):new Vector3(kind==2?.65f:1.5f,.80f,.65f));
            barWidth=kind==3?1.9f:shaped?Mathf.Max(1.02f,generated.Size.x*.62f):1.08f;
            ringScale=kind==3?1.5f:shaped?Mathf.Max(.62f,generated.Size.x*.30f):kind==4?.86f:.62f;
            visualHome=visual.localPosition;
            visualScale=visual.localScale;
            warningMaterial=HarborWorld.Material("Creature attack warning",new Color(3.5f,.10f,.025f),true);
            var ring=GameObject.CreatePrimitive(PrimitiveType.Cylinder);warning=ring.transform;warning.name="Attack warning disc";
            warning.SetParent(transform,false);warning.localScale=new Vector3(ringScale,.012f,ringScale);ring.layer=2;
            Destroy(ring.GetComponent<Collider>());ring.GetComponent<Renderer>().sharedMaterial=warningMaterial;ring.SetActive(false);
            priorityMaterial=HarborWorld.Material("Priority threat outline",new Color(4.2f,.22f,.025f),true);
            priorityMarker=new GameObject("Priority threat marker").transform;priorityMarker.SetParent(transform,false);
            Vector3[] markerPositions={new Vector3(.105f,.105f,0),new Vector3(.105f,-.105f,0),new Vector3(-.105f,-.105f,0),new Vector3(-.105f,.105f,0)};
            float[] markerAngles={-45,45,-45,45};
            for(int i=0;i<4;i++)
            {
                var edge=GameObject.CreatePrimitive(PrimitiveType.Cube);edge.name="Threat diamond edge";edge.layer=2;
                edge.transform.SetParent(priorityMarker,false);edge.transform.localPosition=markerPositions[i];
                edge.transform.localRotation=Quaternion.Euler(0,0,markerAngles[i]);edge.transform.localScale=new Vector3(.28f,.035f,.025f);
                Destroy(edge.GetComponent<Collider>());edge.GetComponent<Renderer>().sharedMaterial=priorityMaterial;
            }
            priorityMarker.gameObject.SetActive(false);
            if(kind==3)WardenBeam();
            visualRenderers=visual.GetComponentsInChildren<Renderer>();
            flashBlock=new MaterialPropertyBlock();
            BuildHealthBar();
            transform.position=home+(kind==0?Vector3.up*.95f:Vector3.zero);SampleModel();
        }
        // The tower beam finds the warden, so the dark machine reads against a dusk dock.
        private void WardenBeam()
        {
            var beacon=new GameObject("Warden tower beam");beacon.transform.SetParent(transform,false);
            beacon.transform.localPosition=new Vector3(0,6.4f,.45f);beacon.transform.localRotation=Quaternion.Euler(90,0,0);
            var light=beacon.AddComponent<Light>();light.type=LightType.Spot;light.range=16;light.spotAngle=62;
            light.innerSpotAngle=34;light.intensity=6.2f;light.color=new Color(.62f,.84f,1f);light.shadows=LightShadows.None;
        }
        private void BuildHealthBar()
        {
            healthBackMaterial=HarborWorld.Material("Enemy health back",new Color(.015f,.025f,.035f),true);
            healthFillMaterial=HarborWorld.Material("Enemy health",new Color(.10f,2.5f,1.35f),true);
            healthRoot=new GameObject("Enemy health bar").transform;healthRoot.SetParent(transform,false);
            var back=GameObject.CreatePrimitive(PrimitiveType.Cube);back.name="Health background";back.layer=2;
            back.transform.SetParent(healthRoot,false);back.transform.localScale=new Vector3(barWidth,.105f,.025f);
            Destroy(back.GetComponent<Collider>());back.GetComponent<Renderer>().sharedMaterial=healthBackMaterial;
            var fill=GameObject.CreatePrimitive(PrimitiveType.Cube);fill.name="Health remaining";fill.layer=2;healthFill=fill.transform;
            healthFill.SetParent(healthRoot,false);healthFill.localPosition=new Vector3(0,0,-.018f);
            Destroy(fill.GetComponent<Collider>());fill.GetComponent<Renderer>().sharedMaterial=healthFillMaterial;
            UpdateHealthBar();
        }
        private void UpdateHealthBar()
        {
            if(healthFill==null)return;
            float ratio=Mathf.Clamp01(armor/(float)maxArmor);
            healthFill.localScale=new Vector3(ratio*barWidth,.065f,.028f);
            healthFill.localPosition=new Vector3((ratio-1)*barWidth*.5f,0,-.018f);
            healthRoot.gameObject.SetActive(ratio<1||kind==1);
        }
        private Transform HitVolume(string label,bool precision,Vector3 size)
        {
            var go=new GameObject(label);go.transform.SetParent(transform,false);
            var zone=go.AddComponent<HitZone>();zone.Enemy=this;zone.Precision=precision;
            if(precision){var sphere=go.AddComponent<SphereCollider>();sphere.radius=size.x*.5f;}
            else go.AddComponent<BoxCollider>().size=size;
            return go.transform;
        }
        private void SampleModel()
        {
            if(animatedModel!=null&&movement!=null&&movement.length>0)movement.SampleAnimation(animatedModel,age%movement.length);
            headHit.position=AimPoint;
            bodyHit.position=AimPoint-transform.up*bodyDrop+transform.forward*bodyPush;
            warning.position=new Vector3(transform.position.x,.035f,transform.position.z);
            healthRoot.position=AimPoint+Vector3.up*(kind==3?.75f:.52f);
            Vector3 face=game.PlayerGround-healthRoot.position;face.y=0;
            if(face.sqrMagnitude>.01f)healthRoot.rotation=Quaternion.LookRotation(face,Vector3.up);
            priorityMarker.position=AimPoint+Vector3.up*(kind==3?1.35f:.92f);
            priorityMarker.rotation=healthRoot.rotation*Quaternion.Euler(0,0,age*95);
            priorityMarker.localScale=Vector3.one*(1+.10f*Mathf.Sin(age*8));
        }
        public void SetPriority(bool value)
        {
            IsPriority=value&&Alive&&!game.Session.IsPractice;
            if(priorityMarker!=null)priorityMarker.gameObject.SetActive(IsPriority);
        }
        public void Tick(float delta)
        {
            if(done)return;age+=delta;bool practice=game.Session.IsPractice;
            var motion=MonsterMotion.Evaluate(kind,age,ticket.Id,game.Session.Wave,practice);
            if(!practice)
            {
                Vector3 player=game.PlayerGround;player.y=home.y;
                Vector3 toPlayer=player-approach;float distance=toPlayer.magnitude;
                float speed=(kind==0?1.5f:kind==1?1.05f:kind==3?.62f:kind==4?1.34f:kind==5?.95f:kind==6?1.45f:1.2f)/game.Session.Stage.AttackScale;
                if(distance>2.75f)
                    approach=Vector3.MoveTowards(approach,player,Mathf.Min(speed*delta,distance-2.75f));
                float sway=Mathf.Clamp01((distance-2.75f)/5);
                transform.position=approach+new Vector3(motion.X*sway,kind==3?motion.Y:(kind==0?Mathf.Max(.95f,motion.Y):0),0);
                Vector3 facing=player-transform.position;facing.y=0;
                if(facing.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(-facing,Vector3.up);
                bool close=Vector3.Distance(approach,player)<=2.76f;
                warning.gameObject.SetActive(close||distance<5.5f);
                float urgency=Mathf.InverseLerp(6.5f,2.75f,distance);
                Color alert=Color.Lerp(new Color(2.8f,.75f,.08f),new Color(4.5f,.04f,.015f),urgency);
                warningMaterial.color=alert;if(warningMaterial.HasProperty("_BaseColor"))warningMaterial.SetColor("_BaseColor",alert);
                priorityMaterial.color=alert;if(priorityMaterial.HasProperty("_BaseColor"))priorityMaterial.SetColor("_BaseColor",alert);
                if(close)
                {
                    attackClock-=delta;
                    float pulse=(.68f+.10f*Mathf.Sin(age*18))*ringScale;
                    warning.localScale=new Vector3(pulse,.012f,pulse);
                    if(attackClock<=0){attackClock=1.6f;game.EnemyAttacked(ticket,Center);}
                }
                else attackClock=1.2f;
            }
            else transform.position=home+(kind==0?Vector3.up*.95f:Vector3.zero);
            hitPulse=Mathf.MoveTowards(hitPulse,0,delta*6);
            impactSquash=Vector3.MoveTowards(impactSquash,Vector3.one,delta*5f);
            visual.localScale=Vector3.Scale(visualScale*(1+hitPulse),impactSquash);
            // Flash on hit: 0.08s white overlay feedback
            if(flashTimer>0)
            {
                flashTimer-=delta;
                float flashAlpha=Mathf.Clamp01(flashTimer/0.08f);
                Color flashColor=Color.Lerp(Color.black,new Color(3f,3f,3f,1f),flashAlpha);
                if(visualRenderers!=null)
                {
                    for(int i=0;i<visualRenderers.Length;i++)
                    {
                        if(visualRenderers[i]!=null)
                        {
                            visualRenderers[i].GetPropertyBlock(flashBlock);
                            flashBlock.SetColor("_EmissionColor",flashColor);
                            visualRenderers[i].SetPropertyBlock(flashBlock);
                        }
                    }
                }
            }
            // Natural breathing oscillation and procedural motion
            float breathe=Mathf.Sin(age*(kind==4?1.8f:2.2f))*(kind==4?.075f:kind==0?.03f:.045f);
            if(shaped&&generated!=null)
            {
                float beat=age*(kind==0?6.4f:kind==1?2.1f:kind==5?1.9f:kind==6?4.2f:2.8f);
                float lean=kind==0?0:kind==1?5f:kind==5?7f:kind==6?12f:8f;
                visual.localRotation=Quaternion.Euler(kind==0?2.4f*Mathf.Sin(beat):0,0,lean*Mathf.Sin(beat));
                visual.localPosition=visualHome+Vector3.up*(kind==0?.10f*Mathf.Sin(beat*1.3f):.035f*Mathf.Abs(Mathf.Sin(beat))+breathe);
            }
            else
            {
                visual.localPosition=visualHome+Vector3.up*breathe;
            }
            SampleModel();
        }
        public bool Hit(bool precision,bool overdrive=false)
        {
            if(done)return false;
            armor-=(precision?2:1)+(overdrive?1:0);
            hitPulse=overdrive?.22f:precision?.16f:.09f;
            flashTimer=0.08f; // Trigger 0.08s Hit Flash
            impactSquash=new Vector3(1.06f,0.92f,1.06f); // Procedural squash
            UpdateHealthBar();
            bool killed=armor<=0;game.Effects.Hit(Center,killed,overdrive);
            if(killed){done=true;DisableHits();warning.gameObject.SetActive(false);priorityMarker.gameObject.SetActive(false);healthRoot.gameObject.SetActive(false);game.EnemyDefeated(ticket);if(kind>=5)game.EliteDefeated(CreatureName);StartCoroutine(Vanish());}
            return killed;
        }
        private IEnumerator Vanish()
        {
            Vector3 start=transform.localScale;float time=0;
            while(time<.18f){time+=Time.unscaledDeltaTime;transform.localScale=start*Mathf.Lerp(1,1.25f,time/.18f);yield return null;}
            Destroy(gameObject);
        }
        private void DisableHits(){foreach(var collider in GetComponentsInChildren<Collider>())collider.enabled=false;}
        private void OnDestroy()
        {
            foreach(var material in new[]{warningMaterial,priorityMaterial,healthBackMaterial,healthFillMaterial})if(material!=null)Destroy(material);
        }

        // Kind to generated-asset mapping lives in one place so spawning and art stay in sync.
        private static string ModelId(int kind)
        {
            switch(kind)
            {
                case 0:return "dock_bat";
                case 1:return "quay_gargoyle";
                case 3:return "boss_warden";
                case 4:return "fog_wraith";
                case 5:return "scrap_colossus";
                case 6:return "tide_horror";
                default:return "quay_zombie";
            }
        }
    }
}
