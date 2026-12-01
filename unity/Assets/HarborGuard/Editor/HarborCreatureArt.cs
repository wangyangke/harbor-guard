using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HarborGuard.Editor
{
    public static class HarborCreatureArt
    {
        public const string Root="Assets/HarborGuard/Art/Quaternius";
        public static void Prepare()
        {
            Directory.CreateDirectory(Root+"/Materials");Directory.CreateDirectory(Root+"/Prefabs");
            AssetDatabase.Refresh();
            var entries=new List<HarborCreatures.Entry>();
            string[] ids={"Bat","Gargoyle","Zombie"};
            foreach(string id in ids)
            {
                string path=Root+"/"+id+".fbx";
                if(!File.Exists(path))throw new FileNotFoundException("Missing licensed creature source",path);
                var importer=(ModelImporter)AssetImporter.GetAtPath(path);
                importer.animationType=ModelImporterAnimationType.Legacy;importer.importAnimation=true;
                importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
                importer.materialLocation=ModelImporterMaterialLocation.InPrefab;importer.isReadable=false;
                importer.SaveAndReimport();
                var clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToArray();
                string desired=id=="Bat"?"flying":id=="Gargoyle"?"flight":"walk";
                var clip=clips.FirstOrDefault(c=>c.name.ToLowerInvariant().Contains(desired)) ?? (clips.Length==1?clips[0]:null);
                if(clip==null)throw new InvalidOperationException("Missing locomotion animation: "+id+" ["+string.Join(",",clips.Select(c=>c.name))+"]");
                var wrapper=new GameObject(id+" licensed creature");
                try
                {
                    var alignment=new GameObject("Alignment").transform;alignment.SetParent(wrapper.transform,false);alignment.localRotation=Quaternion.Euler(0,180,0);
                    var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                    model.name="Model";model.transform.SetParent(alignment,false);
                    foreach(var animation in model.GetComponentsInChildren<Animation>())animation.enabled=false;
                    foreach(var animator in model.GetComponentsInChildren<Animator>())animator.enabled=false;
                    if(clip!=null)clip.SampleAnimation(model,clip.length*.2f);
                    int triangles=0;
                    foreach(var renderer in model.GetComponentsInChildren<Renderer>())
                    {
                        var converted=new Material[renderer.sharedMaterials.Length];
                        for(int i=0;i<converted.Length;i++)
                        {
                            Material old=renderer.sharedMaterials[i];string name=id+"-"+old.name.Replace('/','_');string materialPath=Root+"/Materials/"+name+".mat";
                            var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                            if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,materialPath);}
                            material.name=name;material.color=old.HasProperty("_Color")?old.color.gamma:Color.white;
                            material.SetColor("_BaseColor",material.color);material.SetFloat("_Smoothness",.18f);material.SetFloat("_Metallic",0);
                            if(old.mainTexture!=null){material.SetTexture("_BaseMap",old.mainTexture);material.color=Color.white;material.SetColor("_BaseColor",Color.white);}
                            EditorUtility.SetDirty(material);converted[i]=material;
                        }
                        renderer.sharedMaterials=converted;
                        var skin=renderer as SkinnedMeshRenderer;
                        if(skin!=null){skin.updateWhenOffscreen=true;for(int sub=0;sub<skin.sharedMesh.subMeshCount;sub++)triangles+=(int)skin.sharedMesh.GetIndexCount(sub)/3;}
                        var mesh=renderer.GetComponent<MeshFilter>();if(mesh!=null)for(int sub=0;sub<mesh.sharedMesh.subMeshCount;sub++)triangles+=(int)mesh.sharedMesh.GetIndexCount(sub)/3;
                    }
                    var bounds=GeometryBounds(model);
                    float scale=id=="Bat"?3.0f/Mathf.Max(bounds.size.x,bounds.size.z):1.85f/bounds.size.y;
                    alignment.localScale*=scale;
                    bounds=GeometryBounds(model);
                    var head=model.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name.Equals("Head",StringComparison.OrdinalIgnoreCase)||t.name.EndsWith(":Head",StringComparison.OrdinalIgnoreCase)||t.name.Equals("kopf",StringComparison.OrdinalIgnoreCase));
                    var eyeRig=model.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name=="EyeArmature");
                    if(id=="Bat"&&eyeRig!=null&&head!=null)eyeRig.SetParent(head,true);
                    Vector3 aim=head!=null?head.position:bounds.center+Vector3.up*bounds.size.y*.30f;
                    alignment.localPosition+=new Vector3(0,1.23f,0)-aim;
                    if(head==null){head=new GameObject("Head marker").transform;head.SetParent(wrapper.transform,false);head.localPosition=new Vector3(0,1.23f,0);}
                    foreach(var child in wrapper.GetComponentsInChildren<Transform>())child.gameObject.layer=2;
                    string headPath=AnimationUtility.CalculateTransformPath(head,wrapper.transform);
                    var prefab=PrefabUtility.SaveAsPrefabAsset(wrapper,Root+"/Prefabs/"+id+".prefab");
                    entries.Add(new HarborCreatures.Entry{Name=id,Prefab=prefab,Movement=clip,HeadPath=headPath,Triangles=triangles});
                    Debug.Log($"[CreatureArt] Prepared {id}: triangles={triangles}, head={headPath}, clip={(clip!=null?clip.name:"stone glide")}, bounds={GeometryBounds(model)}");
                }
                finally{UnityEngine.Object.DestroyImmediate(wrapper);}
            }
            const string catalogPath="Assets/HarborGuard/Resources/HarborCreatures.asset";
            var catalog=AssetDatabase.LoadAssetAtPath<HarborCreatures>(catalogPath);
            if(catalog==null){catalog=ScriptableObject.CreateInstance<HarborCreatures>();AssetDatabase.CreateAsset(catalog,catalogPath);}
            catalog.Creatures=entries.ToArray();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
        }
        private static Bounds GeometryBounds(GameObject model)
        {
            var renderers=model.GetComponentsInChildren<Renderer>();
            if(renderers.Length==0)throw new InvalidOperationException("No creature geometry");
            Bounds bounds=renderers[0].bounds;
            foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
            return bounds;
        }
        public static void Inspect()
        {
            var report=new List<object>();
            foreach(var file in Directory.GetFiles(Root,"*.fbx"))
            {
                var importer=(ModelImporter)AssetImporter.GetAtPath(file);
                importer.animationType=ModelImporterAnimationType.Legacy;importer.importAnimation=true;
                importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
                importer.materialLocation=ModelImporterMaterialLocation.InPrefab;importer.isReadable=false;importer.SaveAndReimport();
                var model=AssetDatabase.LoadAssetAtPath<GameObject>(file);
                var instance=UnityEngine.Object.Instantiate(model);
                try
                {
                    var renderers=instance.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;
                    foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                    var clips=AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToArray();
                    string[] mats=renderers.SelectMany(x=>x.sharedMaterials).Distinct().Select(m=>m.name+"="+m.color+"/"+(m.mainTexture!=null?m.mainTexture.name:"none")).ToArray();
                    Debug.Log("[CreatureArt] "+file+" bounds="+bounds+" clips="+string.Join(",",clips.Select(c=>c.name+":"+c.length))+" mats="+string.Join(",",mats));
                    File.WriteAllText("/private/tmp/"+Path.GetFileNameWithoutExtension(file)+"-bones.txt",string.Join("\n",instance.GetComponentsInChildren<Transform>().Select(t=>t.name)));
                }
                finally{UnityEngine.Object.DestroyImmediate(instance);}
            }
        }
    }
}
