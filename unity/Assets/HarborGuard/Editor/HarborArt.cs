using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HarborGuard.Editor
{
    public static class HarborArt
    {
        private const string Root = "Assets/HarborGuard/Art/Kenney";
        private const string Prefabs = "Assets/HarborGuard/Art/Prefabs";
        public static void Prepare()
        {
            Directory.CreateDirectory(Prefabs);
            AssetDatabase.Refresh();
            var entries = new List<HarborScenery.Entry>();
            foreach (string pack in new[] { "industrial", "watercraft", "blaster" })
            {
                string palettePath = Root + "/" + pack + "/Models/Textures/colormap.png";
                var textureImporter = (TextureImporter)AssetImporter.GetAtPath(palettePath);
                // Palette UVs sit inside flat color cells. Point filtering prevents color bleeding.
                if (textureImporter.filterMode != FilterMode.Point || textureImporter.mipmapEnabled)
                {
                    textureImporter.filterMode = FilterMode.Point;
                    textureImporter.mipmapEnabled = false;
                    textureImporter.textureCompression = TextureImporterCompression.Uncompressed;
                    textureImporter.SaveAndReimport();
                }
                string materialPath = Prefabs + "/" + pack + "-palette.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) throw new InvalidOperationException("URP Lit is unavailable.");
                if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, materialPath); }
                material.shader = shader;
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(palettePath));
                material.SetColor("_BaseColor", Color.white);
                material.SetFloat("_Smoothness", .24f);
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
                var sources = Directory.GetFiles(Root + "/" + pack + "/Models", "*.obj");
                Array.Sort(sources, StringComparer.Ordinal);
                foreach (string file in sources)
                {
                    string assetPath = file.Replace('\\', '/');
                    var importer = (ModelImporter)AssetImporter.GetAtPath(assetPath);
                    if (!importer.isReadable || importer.importAnimation || importer.materialImportMode != ModelImporterMaterialImportMode.None)
                    {
                        importer.isReadable = true; // CPU geometry is needed once for the scene's material batches.
                        importer.importAnimation = false;
                        importer.materialImportMode = ModelImporterMaterialImportMode.None;
                        importer.SaveAndReimport();
                    }
                    var source = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                    if (source == null) throw new InvalidOperationException("Model import failed: " + assetPath);
                    var wrapper = new GameObject(Path.GetFileNameWithoutExtension(file));
                    try
                    {
                        var model = (GameObject)PrefabUtility.InstantiatePrefab(source);
                        model.transform.SetParent(wrapper.transform, false);
                        var renderers = model.GetComponentsInChildren<MeshRenderer>();
                        if (renderers.Length == 0) throw new InvalidOperationException("No mesh in " + assetPath);
                        var bounds = renderers[0].bounds;
                        foreach (var renderer in renderers)
                        {
                            bounds.Encapsulate(renderer.bounds);
                            var slots = new Material[renderer.sharedMaterials.Length];
                            for (int i = 0; i < slots.Length; i++) slots[i] = material;
                            renderer.sharedMaterials = slots;
                        }
                        float longest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                        if (longest <= 0) throw new InvalidOperationException("Empty model bounds: " + assetPath);
                        model.transform.localPosition = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) / longest;
                        model.transform.localScale = Vector3.one / longest;
                        foreach (var child in wrapper.GetComponentsInChildren<Transform>()) child.gameObject.layer = 2;
                        var prefab = PrefabUtility.SaveAsPrefabAsset(wrapper, Prefabs + "/" + pack + "-" + wrapper.name + ".prefab");
                        entries.Add(new HarborScenery.Entry { Id = pack + "/" + wrapper.name, Prefab = prefab, Size = bounds.size / longest });
                    }
                    finally { UnityEngine.Object.DestroyImmediate(wrapper); }
                }
            }
            const string catalogPath = "Assets/HarborGuard/Resources/HarborScenery.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<HarborScenery>(catalogPath);
            if (catalog == null) { catalog = ScriptableObject.CreateInstance<HarborScenery>(); AssetDatabase.CreateAsset(catalog, catalogPath); }
            catalog.Models = entries.ToArray();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("[HarborGuard] Prepared " + entries.Count + " licensed scenery models.");
        }
    }
}
