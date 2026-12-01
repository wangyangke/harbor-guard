using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HarborGuard.Editor
{
    // Tripo exports every model with its longest side normalized to exactly one metre,
    // so the real size has to be restored here instead of being trusted from the file.
    public static class HarborTripoArt
    {
        public const string Root = "Assets/HarborGuard/Art/Tripo";
        private const string Prefabs = Root + "/Prefabs";
        private const string Materials = Root + "/Materials";

        private sealed class Plan
        {
            public readonly string Id;
            public readonly float Meters, Yaw, Metallic, Smoothness, Emission;
            // Bottom-centring follows the bounding box, so a prop dangling below the feet
            // (crowbar, knuckles) would leave the body hovering; Sink drops it back down.
            public readonly float Sink;
            // Thin open surfaces (bat wing membranes) vanish under back-face culling.
            public readonly bool DoubleSided;
            public Plan(string id, float meters, float yaw, float metallic, float smoothness, float emission, float sink = 0f, bool doubleSided = false)
            { Id = id; Meters = meters; Yaw = yaw; Metallic = metallic; Smoothness = smoothness; Emission = emission; Sink = sink; DoubleSided = doubleSided; }
        }

        // Yaw faces the model's authored +X forward along the engine's -Z so enemies look at the player;
        // the weapon is the exception because its muzzle must follow the +Z aiming ray.
        private static readonly Plan[] Plans =
        {
            new Plan("boss_warden", 4f, 90f, .18f, .42f, .16f),
            new Plan("core_pylon", 1.6f, 0f, .30f, .46f, .34f),
            new Plan("fog_wraith", 1.8f, 90f, .05f, .30f, .22f),
            new Plan("beacon_lighthouse", 25f, -25f, .10f, .38f, .42f),
            new Plan("harpoon_gun", .35f, -90f, .82f, .58f, .04f),
            new Plan("victory_medal", .12f, 0f, .72f, .52f, .12f),
            // Wave mobs. Yaw 270 because these three were authored facing away from the
            // camera-relative +X that the props use; Sink puts their feet on the dock.
            new Plan("quay_zombie", 1.85f, 270f, .04f, .26f, .16f, .30f),
            new Plan("dock_bat", 1.15f, 270f, .05f, .34f, .18f, 0f, true),
            new Plan("quay_gargoyle", 2.1f, 270f, .26f, .30f, .20f, .22f),
            // Stage elites: one per late stage, both authored away from the props like the mobs.
            new Plan("scrap_colossus", 2.9f, 270f, .34f, .30f, .18f),
            new Plan("tide_horror", 2.4f, 270f, .06f, .34f, .16f)
        };

        [MenuItem("Harbor Guard/Import Tripo models")]
        public static void Prepare()
        {
            Directory.CreateDirectory(Prefabs);
            Directory.CreateDirectory(Materials);
            AssetDatabase.Refresh();
            ImportTextures();
            var entries = new List<HarborTripoModels.Entry>();
            foreach (var plan in Plans)
            {
                string path = Root + "/" + plan.Id + ".fbx";
                if (!File.Exists(path)) throw new FileNotFoundException("Missing Tripo source", path);
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                if (importer == null) throw new InvalidOperationException("Tripo model is not imported yet: " + path);
                bool changed = importer.animationType != ModelImporterAnimationType.None || importer.importAnimation ||
                    importer.importBlendShapes || importer.materialImportMode != ModelImporterMaterialImportMode.ImportStandard ||
                    importer.materialLocation != ModelImporterMaterialLocation.InPrefab || !importer.isReadable;
                importer.animationType = ModelImporterAnimationType.None;
                importer.importAnimation = false;
                importer.importBlendShapes = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                importer.isReadable = true; // CPU geometry is needed once for the scene's material batches.
                if (changed) importer.SaveAndReimport();
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (source == null) throw new InvalidOperationException("Tripo import failed: " + path);
                var wrapper = new GameObject(plan.Id);
                try
                {
                    var model = (GameObject)PrefabUtility.InstantiatePrefab(source);
                    model.name = "Model";
                    model.transform.SetParent(wrapper.transform, false);
                    model.transform.localPosition = Vector3.zero;
                    model.transform.localRotation = Quaternion.Euler(-90f, plan.Yaw, 0f);
                    model.transform.localScale = Vector3.one;
                    int triangles = 0;
                    foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                    {
                        triangles += Triangles(renderer);
                        Convert(renderer, plan);
                    }
                    var bounds = Bounds(model);
                    float longest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                    if (longest <= 0) throw new InvalidOperationException("Empty Tripo bounds: " + plan.Id);
                    float scale = plan.Meters / longest;
                    // Rotation is applied before measuring, so bottom-centring holds for yawed props too.
                    model.transform.localScale = Vector3.one * scale;
                    model.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y - plan.Sink, -bounds.center.z) * scale;
                    var head = new GameObject("Head").transform;
                    head.SetParent(wrapper.transform, false);
                    head.localPosition = new Vector3(0, plan.Meters * .86f, 0);
                    foreach (var child in wrapper.GetComponentsInChildren<Transform>()) child.gameObject.layer = 2;
                    var prefab = PrefabUtility.SaveAsPrefabAsset(wrapper, Prefabs + "/" + plan.Id + ".prefab");
                    entries.Add(new HarborTripoModels.Entry
                    {
                        Id = plan.Id, Prefab = prefab, Meters = plan.Meters, Size = bounds.size * scale,
                        Triangles = triangles, HeadPath = "Head"
                    });
                    Debug.Log($"[TripoArt] {plan.Id}: triangles={triangles}, size={bounds.size * scale}, prefab={prefab.name}");
                }
                finally { UnityEngine.Object.DestroyImmediate(wrapper); }
            }
            const string catalogPath = "Assets/HarborGuard/Resources/HarborTripoModels.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<HarborTripoModels>(catalogPath);
            if (catalog == null) { catalog = ScriptableObject.CreateInstance<HarborTripoModels>(); AssetDatabase.CreateAsset(catalog, catalogPath); }
            catalog.Models = entries.ToArray();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("[TripoArt] Prepared " + entries.Count + " generated models.");
        }

        // Textures are pulled from the source glTF because the FBX keeps them in an opaque media blob.
        private static void ImportTextures()
        {
            string textures = Root + "/Textures";
            if (!Directory.Exists(textures)) return;
            foreach (string file in Directory.GetFiles(textures))
            {
                string path = file.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                bool normal = path.Contains("_normal");
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !normal;
                importer.maxTextureSize = 1024;
                importer.mipmapEnabled = true;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        }

        private static Texture2D Texture(string id, string slot)
        {
            foreach (string extension in new[] { "png", "jpg" })
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/" + id + "_" + slot + "." + extension);
                if (texture != null) return texture;
            }
            return null;
        }

        private static void Convert(Renderer renderer, Plan plan)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit is unavailable.");
            var slots = renderer.sharedMaterials;
            var converted = new Material[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                string name = plan.Id + "-" + i;
                string path = Materials + "/" + name + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
                material.shader = shader;
                material.name = name;
                var baseMap = Texture(plan.Id, "basecolor");
                if (baseMap != null) material.SetTexture("_BaseMap", baseMap);
                material.SetColor("_BaseColor", Color.white);
                material.SetFloat("_Metallic", plan.Metallic);
                material.SetFloat("_Smoothness", plan.Smoothness);
                var normalMap = Texture(plan.Id, "normal");
                if (normalMap != null)
                {
                    material.SetTexture("_BumpMap", normalMap);
                    material.SetFloat("_BumpScale", .55f);
                    material.EnableKeyword("_NORMALMAP");
                }
                // The harbour is lit at dusk, so a faint self-lit base keeps dark metal readable.
                if (plan.Id == "fog_wraith")
                {
                    // Transparent spectral appearance for the fog ghost with cool cyan-blue rim glow
                    material.SetFloat("_Surface", 1f); // 1 = Transparent
                    material.SetFloat("_Blend", 0f);   // 0 = Alpha Blend
                    material.SetOverrideTag("RenderType", "Transparent");
                    material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    material.SetInt("_ZWrite", 0);
                    material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                    material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    material.EnableKeyword("_ALPHABLEND_ON");
                    material.SetColor("_BaseColor", new Color(.72f, .88f, 1f, .55f));
                    material.SetColor("_Color", new Color(.72f, .88f, 1f, .55f));
                    if (baseMap != null) material.SetTexture("_EmissionMap", baseMap);
                    material.SetColor("_EmissionColor", new Color(.45f, 1.25f, 2.0f, 1f));
                    material.EnableKeyword("_EMISSION");
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                }
                else if (plan.Id == "boss_warden")
                {
                    // Boss Warden core reactor lens: intense cyan-blue HDR emission (2.5x)
                    if (baseMap != null) material.SetTexture("_EmissionMap", baseMap);
                    material.SetColor("_EmissionColor", new Color(.25f, 1.8f, 2.5f, 1f));
                    material.EnableKeyword("_EMISSION");
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                }
                else if (plan.Emission > 0 && baseMap != null)
                {
                    material.SetTexture("_EmissionMap", baseMap);
                    material.SetColor("_EmissionColor", Color.white * plan.Emission);
                    material.EnableKeyword("_EMISSION");
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                }
                material.SetFloat("_Cull", plan.DoubleSided ? 0f : 2f);
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
                converted[i] = material;
            }
            renderer.sharedMaterials = converted;
        }

        private static int Triangles(Renderer renderer)
        {
            int triangles = 0;
            var skin = renderer as SkinnedMeshRenderer;
            if (skin != null)
            {
                for (int sub = 0; sub < skin.sharedMesh.subMeshCount; sub++) triangles += (int)skin.sharedMesh.GetIndexCount(sub) / 3;
                return triangles;
            }
            var filter = renderer.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null)
                for (int sub = 0; sub < filter.sharedMesh.subMeshCount; sub++) triangles += (int)filter.sharedMesh.GetIndexCount(sub) / 3;
            return triangles;
        }

        private static Bounds Bounds(GameObject model)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) throw new InvalidOperationException("No Tripo geometry in " + model.name);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }
    }
}
