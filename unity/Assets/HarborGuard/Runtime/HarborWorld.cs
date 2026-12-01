using System.Collections.Generic;
using HarborGuard.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HarborGuard
{
    /// <summary>Performance-conscious harbor stage built from the licensed asset catalog.</summary>
    public sealed class HarborWorld : MonoBehaviour
    {
        public static readonly Vector3[] Slots = {
            new Vector3(-4.2f,0,8),new Vector3(-1.4f,0,9),new Vector3(1.4f,0,9),new Vector3(4.2f,0,8),
            new Vector3(-5.4f,0,12),new Vector3(-2,0,13),new Vector3(2,0,13),new Vector3(5.4f,0,12),
            new Vector3(-6.2f,0,16),new Vector3(-2.6f,0,17),new Vector3(2.6f,0,17),new Vector3(6.2f,0,16)};

        private readonly List<Material> materials=new List<Material>();
        private readonly List<Mesh> batches=new List<Mesh>();
        private readonly List<GameObject> stageSets=new List<GameObject>();
        private readonly List<Light> searchLights=new List<Light>();
        private Transform architecture;
        private HarborScenery scenery;
        private HarborTripoModels generated;
        private Material sky,previousSky,water,deck,road,concrete,steel,orange,navy,lamp,warning;
        private Light keyLight;
        private Volume postVolume;
        private VolumeProfile postProfile;
        public int CurrentStage {get;private set;}

        public static Material Material(string name,Color color,bool unlit=false)
        {
            var bank=Resources.Load<ShaderBank>("HarborShaders");
            Shader shader=bank!=null?(unlit?bank.Unlit:bank.Lit):null;
            if(shader==null)shader=Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit");
            if(shader==null)shader=Shader.Find("Standard");
            var material=new Material(shader){name=name,color=color,enableInstancing=true};
            if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",color);
            if(material.HasProperty("_Smoothness"))material.SetFloat("_Smoothness",.28f);
            return material;
        }

        public static Material Finish(Material material,float metallic,float smoothness)
        {
            if(material==null)return null;
            if(material.HasProperty("_Metallic"))material.SetFloat("_Metallic",metallic);
            if(material.HasProperty("_Smoothness"))material.SetFloat("_Smoothness",smoothness);
            return material;
        }

        private Material Own(string name,Color color,float metallic=0,float smoothness=.24f)
        {
            var material=Finish(Material(name,color),metallic,smoothness);materials.Add(material);return material;
        }

        private Material Glow(string name,Color color)
        {
            var material=Material(name,color,true);materials.Add(material);return material;
        }

        public void Build()
        {
            scenery=Resources.Load<HarborScenery>("HarborScenery");
            if(scenery==null)throw new System.InvalidOperationException("Harbor scenery catalog is missing.");
            architecture=new GameObject("Harbor environment").transform;architecture.SetParent(transform,false);
            deck=Own("Warm dock timber",new Color(.30f,.20f,.15f),0,.36f);
            road=Own("Wet quay asphalt",new Color(.065f,.105f,.125f),.06f,.43f);
            concrete=Own("Salted concrete",new Color(.30f,.36f,.37f),0,.18f);
            steel=Own("Painted harbor steel",new Color(.10f,.19f,.23f),.5f,.47f);
            orange=Own("Safety orange",new Color(.92f,.23f,.075f),.1f,.32f);
            navy=Own("Deep navy",new Color(.025f,.065f,.105f),.2f,.44f);
            lamp=Glow("Amber harbor lamps",new Color(4.4f,1.55f,.28f));
            warning=Glow("Defence line",new Color(.1f,2.8f,2.5f));

            previousSky=RenderSettings.skybox;
            var bank=Resources.Load<ShaderBank>("HarborShaders");
            if(bank!=null&&bank.Sky!=null){sky=new Material(bank.Sky);materials.Add(sky);RenderSettings.skybox=sky;}
            if(bank!=null&&bank.Water!=null){water=new Material(bank.Water){name="Animated harbor water"};materials.Add(water);}
            else water=Own("Fallback harbor water",new Color(.02f,.14f,.20f),.1f,.65f);

            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            keyLight=new GameObject("Harbor moonlight").AddComponent<Light>();keyLight.transform.SetParent(transform,false);
            keyLight.type=LightType.Directional;keyLight.shadows=LightShadows.Soft;keyLight.shadowBias=.055f;
            keyLight.shadowNormalBias=.35f;RenderSettings.sun=keyLight;
            SetupPostProcessing();

            // Broad water plane and a strong central shooting corridor.
            Box("Harbor basin",new Vector3(0,-.68f,28),new Vector3(130,.18f,105),water,false);
            Box("Main quay",new Vector3(0,-.34f,14),new Vector3(15,.55f,42),road);
            Box("Left service pier",new Vector3(-18,-.31f,18),new Vector3(17,.48f,54),deck);
            Box("Right service pier",new Vector3(18,-.31f,18),new Vector3(17,.48f,54),deck);
            Box("Quay lip left",new Vector3(-7.55f,.02f,14),new Vector3(.35f,.55f,42),orange,false);
            Box("Quay lip right",new Vector3(7.55f,.02f,14),new Vector3(.35f,.55f,42),orange,false);
            for(int z=-5;z<34;z+=4)
            {
                Box("Quay lane left",new Vector3(-3.25f,-.045f,z),new Vector3(.11f,.025f,2.15f),warning,false);
                Box("Quay lane right",new Vector3(3.25f,-.045f,z),new Vector3(.11f,.025f,2.15f),warning,false);
            }

            // A cargo ship closes the vanishing point without turning the horizon into a flat wall.
            Model("watercraft/ship-cargo-a",new Vector3(12,-.42f,42),new Vector3(24,24,24),-55);
            Model("watercraft/boat-tug-a",new Vector3(-13,-.35f,17),new Vector3(7,7,7),24);
            Model("industrial/water-tower",new Vector3(-24,-.05f,31),new Vector3(10,10,10),0);
            Model("industrial/detail-tank-large",new Vector3(24,-.05f,13),new Vector3(9,9,9),0);
            for(int side=-1;side<=1;side+=2)
            {
                Crane(new Vector3(side*12,0,7),side);
                Crane(new Vector3(side*15,0,27),side);
                for(int i=0;i<4;i++)
                {
                    string id=new[]{"industrial/building-a","industrial/building-c","industrial/building-h","industrial/building-t"}[i];
                    Model(id,new Vector3(side*(22+i*4),-.05f,3+i*10),new Vector3(9+i*1.4f,9+i*1.4f,9+i*1.4f),side<0?18:-18);
                }
            }
            for(int side=-1;side<=1;side+=2)
                for(int i=0;i<3;i++)
                    Model(i%2==0?"industrial/building-n":"industrial/building-o",
                        new Vector3(side*(24+i*6),-.08f,45+(i%2)*7),Vector3.one*(11+i*1.5f),180);

            // Cargo creates parallax at the edges without covering the central targets.
            for(int side=-1;side<=1;side+=2)
                for(int row=0;row<4;row++)
                    for(int level=0;level<(row%2==0?2:1);level++)
                    {
                        string id="industrial/shipping-container-"+(char)('a'+(row+level)%3);
                        Model(id,new Vector3(side*(9.4f+level*.15f),level*1.55f,4+row*7),
                            new Vector3(6.2f,6.2f,6.2f),side>0?90:-90);
                    }
            for(int side=-1;side<=1;side+=2)
                for(int z=1;z<=33;z+=4)HarborLamp(new Vector3(side*6.85f,0,z),side);
            for(int side=-1;side<=1;side+=2)
            {
                Model("watercraft/cargo-pile-a",new Vector3(side*12.2f,-.02f,23),Vector3.one*7.2f,side>0?90:-90);
                Model("watercraft/buoy",new Vector3(side*8.55f,-.48f,8),Vector3.one*1.65f,0);
                Model("watercraft/buoy",new Vector3(side*8.55f,-.48f,27),Vector3.one*1.65f,0);
                SearchLight(new Vector3(side*6.55f,3.8f,.8f),new Vector3(side*.7f,.4f,14),side);
            }

            // Cyan perimeter is a legible no-go boundary for approaching creatures.
            for(int i=0;i<30;i++)
            {
                float angle=(-78+i*156/29f)*Mathf.Deg2Rad;
                var mark=Box("Defence perimeter",new Vector3(Mathf.Sin(angle)*2.75f,.015f,Mathf.Cos(angle)*2.75f),
                    new Vector3(.11f,.025f,.36f),warning,false);
                mark.transform.localRotation=Quaternion.Euler(0,-78+i*156/29f,0);
            }

            // Generated props: two pylons generate the cyan defence line, the lighthouse anchors the horizon.
            Tripo("core_pylon",new Vector3(-5.8f,-.02f,6.6f),38);
            Tripo("core_pylon",new Vector3(5.8f,-.02f,6.6f),-38);
            Tripo("beacon_lighthouse",new Vector3(-40,-.6f,64),-22);

            BatchArchitecture();
            Transform shared=architecture;
            for(int wave=1;wave<=CampaignStage.Count;wave++)
            {
                architecture=new GameObject("Stage set "+wave+" - "+CampaignStage.Get(wave).Name).transform;
                architecture.SetParent(transform,false);stageSets.Add(architecture.gameObject);
                int stacks=1+wave/2;
                for(int side=-1;side<=1;side+=2)
                    for(int i=0;i<stacks;i++)
                    {
                        float z=10+i*5.3f;
                        Model("blaster/crate-medium",new Vector3(side*(7.9f+i%2*.5f),.05f,z),
                            Vector3.one*(2.1f+.12f*wave),wave*13+i*19);
                        if(wave>=5)Box("Emergency beacon",new Vector3(side*7.55f,1.05f,z),new Vector3(.12f,1.9f,.12f),lamp,false);
                    }
                BatchArchitecture();architecture.gameObject.SetActive(false);
            }
            architecture=shared;ApplyStage(1);
        }

        private void SetupPostProcessing()
        {
            var go=new GameObject("Harbor color and bloom");go.transform.SetParent(transform,false);
            postVolume=go.AddComponent<Volume>();postVolume.isGlobal=true;postVolume.priority=20;
            postProfile=ScriptableObject.CreateInstance<VolumeProfile>();postVolume.profile=postProfile;
            var tone=postProfile.Add<Tonemapping>(true);tone.mode.Override(TonemappingMode.ACES);
            var bloom=postProfile.Add<Bloom>(true);bloom.threshold.Override(1.05f);bloom.intensity.Override(.42f);bloom.scatter.Override(.58f);
            var grade=postProfile.Add<ColorAdjustments>(true);grade.postExposure.Override(.16f);grade.contrast.Override(18);grade.saturation.Override(-5);
            var vignette=postProfile.Add<Vignette>(true);vignette.intensity.Override(.16f);vignette.smoothness.Override(.7f);
            var camera=Camera.main;
            if(camera!=null)
            {
                camera.allowHDR=true;
                var data=camera.GetComponent<UniversalAdditionalCameraData>();
                if(data==null)data=camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing=true;
                data.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
            }
        }

        private void Crane(Vector3 p,int side)
        {
            Box("Crane tower",p+Vector3.up*4,new Vector3(.75f,8,.75f),steel,false);
            Box("Crane cabin",p+new Vector3(0,6.3f,0),new Vector3(2.2f,1.7f,1.9f),orange,false);
            Box("Crane boom",p+new Vector3(-side*3.7f,7.9f,0),new Vector3(8,.38f,.46f),orange,false);
            Box("Crane counterweight",p+new Vector3(side*1.2f,7.75f,0),new Vector3(1.5f,1.1f,1.3f),concrete,false);
            Box("Crane cable",p+new Vector3(-side*6.8f,4.3f,0),new Vector3(.055f,7,.055f),steel,false);
            Box("Crane hook",p+new Vector3(-side*6.8f,.85f,0),new Vector3(.32f,.38f,.32f),lamp,false);
        }

        private void HarborLamp(Vector3 p,int side)
        {
            Box("Lamp mast",p+Vector3.up*1.7f,new Vector3(.075f,3.4f,.075f),steel,false);
            Box("Lamp arm",p+new Vector3(-side*.28f,3.35f,0),new Vector3(.62f,.08f,.08f),steel,false);
            Box("Amber lamp",p+new Vector3(-side*.57f,3.25f,0),new Vector3(.28f,.12f,.34f),lamp,false);
        }

        private void SearchLight(Vector3 position,Vector3 target,int side)
        {
            var go=new GameObject(side<0?"Port searchlight":"Starboard searchlight");go.transform.SetParent(transform,false);
            go.transform.position=position;go.transform.rotation=Quaternion.LookRotation(target-position,Vector3.up);
            var light=go.AddComponent<Light>();light.type=LightType.Spot;light.color=new Color(1f,.72f,.42f);
            light.range=25;light.spotAngle=28;light.innerSpotAngle=15;light.intensity=7.5f;light.shadows=LightShadows.None;
            searchLights.Add(light);
        }

        private GameObject Model(string id,Vector3 position,Vector3 scale,float yaw)        {
            var instance=Instantiate(scenery.Find(id).Prefab,architecture,false);instance.name=id;
            instance.transform.localPosition=position;instance.transform.localScale=scale;
            instance.transform.localRotation=Quaternion.Euler(0,yaw,0);
            foreach(var child in instance.GetComponentsInChildren<Transform>())child.gameObject.layer=2;
            foreach(var collider in instance.GetComponentsInChildren<Collider>())Destroy(collider);
            Material themed=id.EndsWith("container-a")?navy:id.EndsWith("container-b")?steel:
                id.EndsWith("container-c")?orange:id=="blaster/crate-medium"?(yaw%2==0?steel:orange):null;
            if(themed!=null)foreach(var renderer in instance.GetComponentsInChildren<Renderer>())
            {
                var slots=renderer.sharedMaterials;for(int i=0;i<slots.Length;i++)slots[i]=themed;renderer.sharedMaterials=slots;
            }
            return instance;
        }

        // Generated models already carry their real metre size, so only placement is applied here.
        private GameObject Tripo(string id,Vector3 position,float yaw)
        {
            if(generated==null)generated=Resources.Load<HarborTripoModels>("HarborTripoModels");
            if(generated==null)return null;
            var entry=generated.Find(id);
            if(entry==null)return null;
            var instance=Instantiate(entry.Prefab,architecture,false);instance.name=id;
            instance.transform.localPosition=position;
            instance.transform.localRotation=Quaternion.Euler(0,yaw,0);
            foreach(var child in instance.GetComponentsInChildren<Transform>())child.gameObject.layer=2;
            foreach(var collider in instance.GetComponentsInChildren<Collider>())Destroy(collider);
            return instance;
        }

        private void Update()
        {
            for(int i=0;i<searchLights.Count;i++)if(searchLights[i]!=null)
                searchLights[i].intensity=7.1f+Mathf.Sin(Time.time*(.72f+i*.11f)+i*2.3f)*.9f;
        }

        public void ApplyStage(int wave)
        {
            var stage=CampaignStage.Get(wave);CurrentStage=wave;
            for(int i=0;i<stageSets.Count;i++)stageSets[i].SetActive(i==wave-1);
            Color[] horizon={
                new Color(.19f,.48f,.60f),new Color(.25f,.43f,.58f),new Color(.32f,.49f,.55f),new Color(.83f,.39f,.19f),
                new Color(.76f,.22f,.15f),new Color(.34f,.19f,.45f),new Color(.08f,.20f,.38f),new Color(.18f,.08f,.32f)};
            Color h=horizon[wave-1];
            if(sky!=null)
            {
                sky.SetColor("_Horizon",h);sky.SetColor("_Zenith",Color.Lerp(h,new Color(.008f,.025f,.075f),.78f));
                sky.SetFloat("_SunStrength",wave>=7?.05f:wave>=6?.28f:.9f);
                if(sky.HasProperty("_Night"))sky.SetFloat("_Night",Mathf.InverseLerp(5,8,wave));
            }
            if(water!=null&&water.HasProperty("_StageTint"))water.SetColor("_StageTint",Color.Lerp(Color.white,h,.22f));
            RenderSettings.fogColor=Color.Lerp(h,new Color(.035f,.07f,.10f),.48f);RenderSettings.fogDensity=.0105f;
            RenderSettings.ambientSkyColor=Color.Lerp(h,Color.white,.30f);
            RenderSettings.ambientEquatorColor=Color.Lerp(h,new Color(.13f,.20f,.24f),.46f);
            RenderSettings.ambientGroundColor=new Color(.055f,.075f,.075f);
            keyLight.color=Color.Lerp(h,Color.white,.42f);keyLight.intensity=wave>=7?1.1f:1.65f;
            keyLight.transform.rotation=Quaternion.Euler(36+wave*1.5f,-42+wave*9,0);
        }

        private GameObject Box(string name,Vector3 position,Vector3 size,Material material,bool collision=true)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(architecture,false);
            go.transform.localPosition=position;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;
            if(!collision){go.layer=2;Destroy(go.GetComponent<Collider>());}
            return go;
        }

        private void BatchArchitecture()
        {
            var groups=new Dictionary<Material,List<CombineInstance>>();
            var sources=architecture.GetComponentsInChildren<MeshFilter>();
            foreach(var filter in sources)
            {
                var renderer=filter.GetComponent<MeshRenderer>();
                if(renderer==null||filter.sharedMesh==null||!renderer.enabled||filter.GetComponent<TextMesh>()!=null)continue;
                var shared=renderer.sharedMaterials;
                for(int sub=0;sub<filter.sharedMesh.subMeshCount;sub++)
                {
                    var material=shared[Mathf.Min(sub,shared.Length-1)];
                    if(!groups.TryGetValue(material,out var list)){list=new List<CombineInstance>();groups.Add(material,list);}
                    list.Add(new CombineInstance{mesh=filter.sharedMesh,subMeshIndex=sub,transform=architecture.worldToLocalMatrix*filter.transform.localToWorldMatrix});
                }
                renderer.enabled=false;
            }
            int triangles=0;
            foreach(var group in groups)
            {
                var mesh=new Mesh{name="Harbor static "+group.Key.name,indexFormat=IndexFormat.UInt32};
                mesh.CombineMeshes(group.Value.ToArray(),true,true);batches.Add(mesh);triangles+=mesh.triangles.Length/3;mesh.UploadMeshData(true);
                var go=new GameObject(mesh.name);go.layer=2;go.transform.SetParent(architecture,false);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=group.Key;
                if(group.Key==lamp||group.Key==warning||group.Key==water)renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
            Debug.Log("[HarborGuard] Scenery: "+groups.Count+" shared-material geometry batches, "+triangles+" triangles.");
        }

        private void OnDestroy()
        {
            if(RenderSettings.skybox==sky)RenderSettings.skybox=previousSky;
            foreach(var mesh in batches)if(mesh!=null)Destroy(mesh);
            foreach(var material in materials)if(material!=null)Destroy(material);
            if(postProfile!=null)Destroy(postProfile);
        }
    }
}
