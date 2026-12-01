using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarborGuard;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;

namespace HarborGuard.Editor
{
    public static class HarborBuild
    {
        public const string ScenePath="Assets/Scenes/HarborGuard.unity";
        [MenuItem("Harbor Guard/Prepare playable scene")]
        public static void Prepare()
        {
            HarborArt.Prepare();
            HarborCreatureArt.Prepare();
            HarborTripoArt.Prepare();
            const string path="Assets/HarborGuard/Resources/HarborShaders.asset";
            var shaders=AssetDatabase.LoadAssetAtPath<ShaderBank>(path);
            if(shaders==null){shaders=ScriptableObject.CreateInstance<ShaderBank>();AssetDatabase.CreateAsset(shaders,path);}
            shaders.Lit=Shader.Find("Universal Render Pipeline/Lit");
            shaders.Unlit=Shader.Find("Universal Render Pipeline/Unlit");
            shaders.Sky=Shader.Find("HarborGuard/Sunset Sky");
            shaders.Scope=Shader.Find("HarborGuard/Gaze Scope");
            shaders.Water=Shader.Find("HarborGuard/Harbor Water");
            if(shaders.Lit==null||shaders.Unlit==null||shaders.Sky==null||shaders.Water==null||shaders.Scope==null)throw new InvalidOperationException("Harbor shaders are not imported yet.");
            EditorUtility.SetDirty(shaders);
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Harbor Guard").AddComponent<HarborGame>().PrepareSceneView();
            EditorSceneManager.SaveScene(scene,ScenePath);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            PlayerSettings.companyName="Spatial Studio";PlayerSettings.productName="码头守卫";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.spatial.harborguard");
            PlayerSettings.bundleVersion="0.5.0";PlayerSettings.Android.bundleVersionCode=50;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.applicationEntry=AndroidApplicationEntry.Activity;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevel35;
            EditorUserBuildSettings.androidBuildSubtarget=MobileTextureSubtarget.ASTC;
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
            PlayerSettings.runInBackground=false;
            var picoSettings=AssetDatabase.LoadMainAssetAtPath("Assets/Resources/PXR_ProjectSetting.asset");
            if(picoSettings!=null)
            {
                var serialized=new SerializedObject(picoSettings);
                var mrc=serialized.FindProperty("openMRC");
                if(mrc!=null){mrc.boolValue=false;serialized.ApplyModifiedPropertiesWithoutUndo();}
                serialized.FindProperty("eyeTracking").boolValue=true;
                serialized.FindProperty("handTracking").boolValue=true;
                serialized.FindProperty("bodyTracking").boolValue=false;
                serialized.FindProperty("handTrackingSupportType").intValue=(int)ByteDance.PICO.XR.HandTrackingSupport.HandsOnly;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            ApplyDevelopmentSigning();
            AssetDatabase.SaveAssets();
            Debug.Log("[HarborGuard] Playable scene saved: "+ScenePath);
        }
        [Serializable] private class DevelopmentSigning
        {
            public string keystorePath,alias,password;
        }
        private static void ApplyDevelopmentSigning()
        {
            const string path="UserSettings/HarborGuard/development-signing.json";
            if(!File.Exists(path))return;
            var signing=JsonUtility.FromJson<DevelopmentSigning>(File.ReadAllText(path));
            if(signing==null||string.IsNullOrEmpty(signing.password)||!File.Exists(signing.keystorePath))
                throw new InvalidOperationException("The local development signing configuration is incomplete.");
            if(PlayerSettings.Android.useCustomKeystore&&!string.IsNullOrEmpty(PlayerSettings.Android.keystoreName)&&
                Path.GetFullPath(PlayerSettings.Android.keystoreName)!=Path.GetFullPath(signing.keystorePath))return;
            PlayerSettings.Android.useCustomKeystore=true;
            PlayerSettings.Android.keystoreName=Path.GetFullPath(signing.keystorePath);
            PlayerSettings.Android.keyaliasName=signing.alias;
            PlayerSettings.Android.keystorePass=signing.password;
            PlayerSettings.Android.keyaliasPass=signing.password;
        }
        [Serializable] private class ValidationEntry { public string category,message;public bool error; }
        [Serializable] private class ValidationReport { public int registeredRules,errors;public ValidationEntry[] issues; }
        [MenuItem("Harbor Guard/Build Android flat preview")]
        public static void AndroidFlat()
        {
            Prepare();
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))
                throw new InvalidOperationException("Unity Android Build Support is missing.");
            string output=Path.GetFullPath("Builds/Android/harbor-guard-"+PlayerSettings.bundleVersion+"-flat.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var perTarget=AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>("Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            if(perTarget==null)throw new InvalidOperationException("XR settings asset is missing.");
            var settings=perTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
            if(settings==null)throw new InvalidOperationException("Android XR settings are missing.");
            // With the vendor loader assigned the native player brings up an XR display provider,
            // which no phone or desktop-class emulator can host. The loader list is swapped through
            // serialized properties and always written back, so the XR build keeps its wiring.
            var loaders=new List<XRLoader>();
            foreach(var loader in settings.Manager.activeLoaders)loaders.Add(loader);
            bool initOnStart=settings.InitManagerOnStart;
            string defines=PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android);
            try
            {
                WriteLoaders(settings.Manager,new List<XRLoader>());
                settings.InitManagerOnStart=false;
                PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android,string.IsNullOrEmpty(defines)?"HARBOR_FLAT":defines+";HARBOR_FLAT");
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                    scenes=new[]{ScenePath},locationPathName=output,target=BuildTarget.Android,options=BuildOptions.None
                });
                if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Flat preview build failed: "+report.summary.result);
                Debug.Log("[HarborGuard] Flat preview APK: "+output);
            }
            finally
            {
                PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android,defines);
                settings.InitManagerOnStart=initOnStart;
                WriteLoaders(settings.Manager,loaders);
                EditorUtility.SetDirty(perTarget);
                AssetDatabase.SaveAssets();
                Debug.Log("[HarborGuard] XR loaders restored: "+loaders.Count);
            }
        }
        private static void WriteLoaders(XRManagerSettings manager,List<XRLoader> loaders)
        {
            var serialized=new SerializedObject(manager);
            var list=serialized.FindProperty("m_Loaders");
            if(list==null)throw new InvalidOperationException("XR loader list property is missing.");
            list.arraySize=loaders.Count;
            for(int i=0;i<loaders.Count;i++)list.GetArrayElementAtIndex(i).objectReferenceValue=loaders[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(manager);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Harbor Guard/Validate project")]
        public static void ValidateProject()
        {
            // Read-only bridge to the installed Core Utils 2.6 validation registry; fail explicitly if its API changes.
            var validator=Type.GetType("Unity.XR.CoreUtils.Editor.BuildValidator, Unity.XR.CoreUtils.Editor",true);
            var rule=Type.GetType("Unity.XR.CoreUtils.Editor.BuildValidationRule, Unity.XR.CoreUtils.Editor",true);
            var flags=BindingFlags.Static|BindingFlags.NonPublic;
            var registry=(IDictionary)validator.GetProperty("PlatformRules",flags).GetValue(null);
            var rules=registry[BuildTargetGroup.Android] as ICollection;
            if(rules==null||rules.Count==0)throw new InvalidOperationException("Android project validation rules are not initialized.");
            var failures=Activator.CreateInstance(typeof(HashSet<>).MakeGenericType(rule));
            validator.GetMethod("GetCurrentValidationIssues",flags).Invoke(null,new[]{failures,(object)BuildTargetGroup.Android});
            var issues=new List<ValidationEntry>();int errors=0;
            foreach(var item in (IEnumerable)failures)
            {
                bool error=(bool)rule.GetProperty("Error").GetValue(item);if(error)errors++;
                issues.Add(new ValidationEntry{category=(string)rule.GetProperty("Category").GetValue(item),message=(string)rule.GetProperty("Message").GetValue(item),error=error});
            }
            Directory.CreateDirectory("Tests/Results");
            File.WriteAllText("Tests/Results/project-validation.json",JsonUtility.ToJson(new ValidationReport{registeredRules=rules.Count,errors=errors,issues=issues.ToArray()},true));
            if(errors>0)throw new InvalidOperationException("Project validation has "+errors+" errors; see Tests/Results/project-validation.json.");
            Debug.Log("[HarborGuard] Project validation: "+rules.Count+" registered rules, 0 errors, "+issues.Count+" recommendations.");
        }
        [MenuItem("Harbor Guard/Build Android first edition")]
        public static void Android()
        {
            Prepare();
            ValidateProject();
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))
                throw new InvalidOperationException("Unity Android Build Support is missing.");
            string output=Path.GetFullPath("Builds/Android/harbor-guard-"+PlayerSettings.bundleVersion+".apk");Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{ScenePath},locationPathName=output,target=BuildTarget.Android,
                // A non-development player avoids the SDK's runtime log-level broadcast,
                // which can call Unity Time APIs while Android is resuming the process.
                options=BuildOptions.None
            });
            if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Android build failed: "+report.summary.result);
            Debug.Log("[HarborGuard] APK: "+output);
        }

    }
}
