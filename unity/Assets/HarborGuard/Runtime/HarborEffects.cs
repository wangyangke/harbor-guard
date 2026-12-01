using System.Collections.Generic;
using UnityEngine;

namespace HarborGuard
{
    public sealed class HarborEffects : MonoBehaviour
    {
        private readonly List<Flash> flashes = new List<Flash>();
        private Material beamMaterial,enemyBeamMaterial,impactMaterial,defeatMaterial,muzzleMaterial,overdriveMaterial;
        private AudioClip shot, impact, defeat, reload, warning;
        private AudioSource localAudio;
        private struct Flash { public GameObject Object; public float Remaining,Lifetime; public Vector3 Scale,Velocity; }

        public void Initialize()
        {
            beamMaterial = HarborWorld.Material("Beam", new Color(.45f, .95f, 1f), true);
            enemyBeamMaterial = HarborWorld.Material("Enemy beam", new Color(1f, .18f, .08f), true);
            impactMaterial=HarborWorld.Material("Impact sparks",new Color(.16f,3.2f,2.4f),true);
            defeatMaterial=HarborWorld.Material("Defeat burst",new Color(4.2f,1.2f,.18f),true);
            muzzleMaterial=HarborWorld.Material("Muzzle flash",new Color(4.5f,2.0f,.28f),true);
            overdriveMaterial=HarborWorld.Material("Overdrive burst",new Color(5.2f,.34f,.08f),true);
            shot = Tone("Pulse", 150, .1f, .24f, true);
            impact = Tone("Impact", 720, .07f, .12f);
            defeat = Tone("Defeat", 260, .22f, .22f, true);
            reload = Tone("Reload", 900, .13f, .12f);
            warning = Tone("Warning", 420, .23f, .1f);
            localAudio = gameObject.AddComponent<AudioSource>();
            localAudio.playOnAwake = false; localAudio.spatialBlend = 0;
        }

        public void Shot(Vector3 muzzle, Vector3 end)
        {
            localAudio.PlayOneShot(shot);
            var lineObject = new GameObject("Pulse trail"); lineObject.transform.SetParent(transform, false);
            var line = lineObject.AddComponent<LineRenderer>();
            line.sharedMaterial = beamMaterial; line.positionCount = 2;
            line.startWidth = .026f; line.endWidth = .004f;
            line.SetPosition(0, muzzle); line.SetPosition(1, end);
            flashes.Add(new Flash { Object = lineObject, Remaining = .085f, Lifetime = .085f, Scale = Vector3.one });
            Burst(muzzle,.075f,muzzleMaterial,.075f,4);
        }

        public void Hit(Vector3 position, bool killed,bool overdrive=false)
        {
            Sound(killed ? defeat : impact, position);
            Material material=overdrive?overdriveMaterial:killed?defeatMaterial:impactMaterial;
            Burst(position,killed?.46f:overdrive?.24f:.15f,material,killed?.28f:overdrive?.19f:.13f,killed?12:overdrive?10:7);
            if(overdrive&&!killed)Burst(position,.11f,impactMaterial,.10f,5);
        }
        public void Reload() => localAudio.PlayOneShot(reload);
        public void Warning(Vector3 position) => Sound(warning, position);
        public void EnemyShot(Vector3 origin, Vector3 end)
        {
            Burst(origin,.15f,enemyBeamMaterial,.18f,6);
            var lineObject=new GameObject("Enemy pulse trail");lineObject.transform.SetParent(transform,false);
            var line=lineObject.AddComponent<LineRenderer>();line.sharedMaterial=enemyBeamMaterial;line.positionCount=2;
            line.startWidth=.032f;line.endWidth=.012f;line.SetPosition(0,origin);line.SetPosition(1,end);
            flashes.Add(new Flash{Object=lineObject,Remaining=.11f,Lifetime=.11f,Scale=Vector3.one});
        }
        public void Tick(float delta)
        {
            for (int i = flashes.Count - 1; i >= 0; i--)
            {
                Flash f = flashes[i]; f.Remaining -= delta;
                if (f.Object == null || f.Remaining <= 0)
                {
                    if (f.Object != null) Destroy(f.Object);
                    flashes.RemoveAt(i); continue;
                }
                float age=1-f.Remaining/f.Lifetime;
                f.Object.transform.position+=f.Velocity*delta;
                f.Velocity+=Vector3.down*delta*.7f;
                f.Object.transform.localScale=f.Scale*Mathf.Max(.04f,(1-age)*(1+age*.8f));
                flashes[i] = f;
            }
        }
        public void Clear()
        {
            foreach (var f in flashes) if (f.Object != null) Destroy(f.Object);
            flashes.Clear();
        }
        private void Burst(Vector3 position,float size,Material material,float duration,int sparkCount)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = "Impact light";
            go.transform.SetParent(transform); go.transform.position = position; go.transform.localScale = Vector3.one * size;
            go.layer = 2; Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = material;
            flashes.Add(new Flash { Object = go, Remaining = duration, Lifetime = duration, Scale = go.transform.localScale });
            for(int i=0;i<sparkCount;i++)
            {
                float angle=i*Mathf.PI*2/sparkCount;
                Vector3 direction=new Vector3(Mathf.Cos(angle),.28f+(i%3)*.14f,Mathf.Sin(angle)).normalized;
                var spark=GameObject.CreatePrimitive(PrimitiveType.Cube);spark.name="Impact spark";spark.layer=2;
                spark.transform.SetParent(transform);spark.transform.position=position+direction*size*.2f;
                spark.transform.rotation=Quaternion.LookRotation(direction,Vector3.up);
                spark.transform.localScale=new Vector3(size*.07f,size*.07f,size*(i%2==0?.75f:.48f));
                Destroy(spark.GetComponent<Collider>());spark.GetComponent<Renderer>().sharedMaterial=material;
                flashes.Add(new Flash{Object=spark,Remaining=duration*(.75f+(i%3)*.08f),Lifetime=duration,
                    Scale=spark.transform.localScale,Velocity=direction*(killedVelocity(size)+i*.018f)});
            }
        }
        private static float killedVelocity(float size)=>Mathf.Lerp(1.5f,4.8f,Mathf.Clamp01(size/.46f));
        private void Sound(AudioClip clip, Vector3 position)
        {
            var go = new GameObject("Spatial impact");go.transform.SetParent(transform);go.transform.position = position;
            var source = go.AddComponent<AudioSource>(); source.clip = clip; source.spatialBlend = 1;
            source.rolloffMode = AudioRolloffMode.Linear; source.minDistance = 2; source.maxDistance = 32;
            source.Play(); Destroy(go, clip.length + .1f);
        }
        private static AudioClip Tone(string name, float hz, float length, float gain, bool sweep = false)
        {
            const int rate = 24000; int count = Mathf.CeilToInt(length * rate); float[] data = new float[count];
            uint noise = 7231;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float envelope = Mathf.Sin(Mathf.PI * i / count) * Mathf.Exp(-t * 13);
                noise = noise * 1664525u + 1013904223u;
                float click = ((noise >> 8) / 16777216f * 2 - 1) * (sweep ? .22f : .03f);
                data[i] = (Mathf.Sin(2 * Mathf.PI * hz * t * (sweep ? 1 - t * 2 : 1)) + click) * envelope * gain;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, rate, false); clip.SetData(data, 0); return clip;
        }
        private void OnDestroy()
        {
            Clear();
            foreach (var clip in new[] { shot, impact, defeat, reload, warning }) if (clip != null) Destroy(clip);
            foreach(var material in new[]{beamMaterial,enemyBeamMaterial,impactMaterial,defeatMaterial,muzzleMaterial,overdriveMaterial})
                if(material!=null)Destroy(material);
        }
    }
}
