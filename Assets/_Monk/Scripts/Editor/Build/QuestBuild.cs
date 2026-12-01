using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

namespace Monk.EditorTools
{
    /// <summary>
    /// Quest setup and APK build. Menu: Monk > Quest > ..., or headless:
    /// Unity -batchmode -quit -projectPath . -executeMethod Monk.EditorTools.QuestBuild.BuildFromCommandLine
    /// </summary>
    public static class QuestBuild
    {
        public const string ScenePath = "Assets/_Monk/Scenes/Backrooms.unity";
        public const string ApkPath = "Builds/MonkSync.apk";
        private const string SettingsDir = "Assets/_Monk/Settings";
        private const string XrDir = "Assets/XR";

        [MenuItem("Monk/Quest/1. Configure Project for Quest")]
        public static void Configure()
        {
            SwitchToAndroid();
            ConfigurePlayer();
            ConfigureUrp();
            ConfigureXr();
            Time.fixedDeltaTime = 0.01111f;
            AssetDatabase.SaveAssets();
            Debug.Log("[QuestBuild] Project configured for Quest (Android, IL2CPP, ARM64, Vulkan, URP, OpenXR).");
        }

        [MenuItem("Monk/Quest/2. Generate and Save Backrooms Scene")]
        public static void GenerateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MapBuilder.BuildDefault();
            EnsureFolder(Path.GetDirectoryName(ScenePath)!.Replace('\\', '/'));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new Exception("Could not save " + ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[QuestBuild] Scene saved to " + ScenePath);
        }

        [MenuItem("Monk/Quest/3. Build APK")]
        public static void BuildApk()
        {
            if (!File.Exists(ScenePath)) GenerateScene();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorUserBuildSettings.buildAppBundle = false;
            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath)!);

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            });
            var s = report.summary;
            if (s.result != BuildResult.Succeeded)
                throw new Exception($"[QuestBuild] Build {s.result}: {s.totalErrors} errors");
            Debug.Log($"[QuestBuild] Built {ApkPath} ({s.totalSize / (1024 * 1024)} MB) in {s.totalTime}");
        }

        /// <summary>Configure, regenerate the scene and build. Exits with 1 on failure.</summary>
        public static void BuildFromCommandLine()
        {
            try
            {
                Configure();
                GenerateScene();
                BuildApk();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        // ------------------------------------------------------------------ steps

        /// <summary>Create an Assets/ folder through the AssetDatabase. Creating it on disk first makes
        /// packages that call AssetDatabase.CreateFolder add a duplicate "Name 1" folder.</summary>
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void SwitchToAndroid()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                throw new Exception("Could not switch to Android. Is Android Build Support installed?");
        }

        private static void ConfigurePlayer()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.companyName = "MONK-SYNC";
            PlayerSettings.productName = "MONK-SYNC";
            PlayerSettings.SetApplicationIdentifier(android, "com.monksync.game");
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        }

        private static void ConfigureUrp()
        {
            EnsureFolder(SettingsDir);
            string assetPath = SettingsDir + "/QuestURP.asset";
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (urp == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, SettingsDir + "/QuestURP_Renderer.asset");
                urp = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(urp, assetPath);
            }
            // Mobile VR defaults: 4x MSAA, no HDR, short shadows.
            urp.msaaSampleCount = 4;
            urp.supportsHDR = false;
            urp.renderScale = 1f;
            urp.shadowDistance = 20f;
            urp.supportsCameraDepthTexture = false;
            urp.supportsCameraOpaqueTexture = false;
            EditorUtility.SetDirty(urp);

            GraphicsSettings.defaultRenderPipeline = urp;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        private static void ConfigureXr()
        {
            EnsureFolder(XrDir);
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget);
            if (perTarget == null)
            {
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perTarget, XrDir + "/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
            }

            var general = perTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
            if (general == null)
            {
                general = ScriptableObject.CreateInstance<XRGeneralSettings>();
                general.name = "Android Settings";
                AssetDatabase.AddObjectToAsset(general, perTarget);
                perTarget.SetSettingsForBuildTarget(BuildTargetGroup.Android, general);
            }
            if (general.Manager == null)
            {
                var manager = ScriptableObject.CreateInstance<XRManagerSettings>();
                manager.name = "Android Providers";
                AssetDatabase.AddObjectToAsset(manager, perTarget);
                general.Manager = manager;
            }
            general.InitManagerOnStart = true;
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(perTarget);
            AssetDatabase.SaveAssets();

            if (!general.Manager.activeLoaders.Any(l => l is OpenXRLoader))
                XRPackageMetadataStore.AssignLoader(general.Manager, typeof(OpenXRLoader).FullName, BuildTargetGroup.Android);

            FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android);
            var openxr = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            if (openxr == null) throw new Exception("OpenXR settings for Android were not created.");
            openxr.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;

            bool quest = false, touch = false;
            foreach (var f in openxr.GetFeatures<OpenXRFeature>())
            {
                string n = f.GetType().Name;
                if (n == "MetaQuestFeature") { f.enabled = true; quest = true; }
                else if (n == "OculusTouchControllerProfile") { f.enabled = true; touch = true; }
                else continue;
                EditorUtility.SetDirty(f);
            }
            EditorUtility.SetDirty(openxr);
            if (!quest || !touch)
                throw new Exception($"OpenXR features missing (Meta Quest support: {quest}, Oculus Touch profile: {touch}).");
        }
    }
}
