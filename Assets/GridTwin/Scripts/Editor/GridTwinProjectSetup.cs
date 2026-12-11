using System;
using System.IO;
using System.Reflection;
using GridTwin.Runtime.Config;
using GridTwin.Runtime.Core;
using GridTwin.Runtime.Interaction;
using GridTwin.Runtime.Platform;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace GridTwin.Editor
{
    public static class GridTwinProjectSetup
    {
        #region Constants

        public const string Root = "Assets/GridTwin";
        public const string MaterialsFolder = Root + "/Materials";
        public const string SettingsFolder = Root + "/Settings";
        public const string ScenesFolder = Root + "/Scenes";
        public const string ScenePath = ScenesFolder + "/GridTwin.unity";
        public const string SettingsAssetPath = SettingsFolder + "/GridTwinSettings.asset";
        public const string CatalogAssetPath = SettingsFolder + "/EquipmentVisualCatalog.asset";
        public const string PipelineAssetPath = SettingsFolder + "/URP_GridTwin.asset";
        public const string RendererAssetPath = SettingsFolder + "/URP_GridTwin_Renderer.asset";
        public const string XrSettingsFolder = "Assets/XR";
        public const string XrOriginPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.3.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        public const string XrSimulatorPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.3.1/XR Interaction Simulator/XR Interaction Simulator.prefab";
        private const string LitShader = "Universal Render Pipeline/Lit";
        private const int TeleportLayerIndex = 31;

        #endregion

        #region Menu

        [MenuItem("GridTwin/Run Project Setup", priority = 0)]
        public static void RunFromMenu()
        {
            Run();
            EditorUtility.DisplayDialog("GridTwin", "Project setup finished. The GridTwin scene is open.", "OK");
        }

        public static void RunInBatchMode()
        {
            try
            {
                Run();
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        #endregion

        #region Public API

        public static void Run()
        {
            EnsureFolder(MaterialsFolder);
            EnsureFolder(SettingsFolder);
            EnsureFolder(ScenesFolder);
            EnsureFolder(XrSettingsFolder);

            ConfigureRenderPipeline();
            var catalog = CreateCatalog();
            var settings = LoadOrCreate<GridTwinSettings>(SettingsAssetPath);
            ConfigurePlayer();
            ConfigureInteractionLayers();
            ConfigureXr();
            BuildScene(settings, catalog);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[GridTwin] Project setup complete.");
        }

        #endregion

        #region Render Pipeline

        private static void ConfigureRenderPipeline()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelineAssetPath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create();
                AssetDatabase.CreateAsset(pipeline, PipelineAssetPath);
                pipeline.LoadBuiltinRendererData();
                AssetDatabase.SaveAssets();
                const string generatedRenderer = "Assets/UniversalRenderer.asset";
                if (AssetDatabase.LoadAssetAtPath<ScriptableObject>(generatedRenderer) != null)
                    AssetDatabase.MoveAsset(generatedRenderer, RendererAssetPath);
            }

            pipeline.msaaSampleCount = 4;
            pipeline.shadowDistance = 140f;
            pipeline.supportsHDR = true;
            EditorUtility.SetDirty(pipeline);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            var current = QualitySettings.GetQualityLevel();
            for (var level = 0; level < QualitySettings.names.Length; level++)
            {
                QualitySettings.SetQualityLevel(level, false);
                QualitySettings.renderPipeline = pipeline;
            }

            QualitySettings.SetQualityLevel(current, false);
        }

        #endregion

        #region Materials

        private static EquipmentVisualCatalog CreateCatalog()
        {
            var catalog = LoadOrCreate<EquipmentVisualCatalog>(CatalogAssetPath);
            catalog.Configure(
                Lit("Steel", new Color(0.64f, 0.66f, 0.68f), 0.75f, 0.45f),
                Lit("Insulator", new Color(0.46f, 0.24f, 0.14f), 0f, 0.85f),
                Lit("Concrete", new Color(0.6f, 0.6f, 0.58f), 0f, 0.1f),
                Lit("TransformerTank", new Color(0.47f, 0.52f, 0.5f), 0.35f, 0.4f),
                Lit("Cabinet", new Color(0.74f, 0.76f, 0.78f), 0.2f, 0.35f),
                Lit("Gravel", new Color(0.5f, 0.48f, 0.45f), 0f, 0.05f),
                Transparent("Fence", new Color(0.3f, 0.34f, 0.36f, 0.28f)),
                Lit("Building", new Color(0.83f, 0.8f, 0.72f), 0f, 0.2f),
                Lit("Conductor", new Color(0.6f, 0.6f, 0.62f), 0.8f, 0.6f),
                Lit("Indicator", Color.white, 0f, 0.9f));
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static Material Lit(string name, Color color, float metallic, float smoothness)
        {
            var material = LoadOrCreateMaterial(name);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Transparent(string name, Color color)
        {
            var material = Lit(name, color, 0.2f, 0.3f);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material LoadOrCreateMaterial(string name)
        {
            var path = $"{MaterialsFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            var shader = Shader.Find(LitShader);
            if (shader == null)
                throw new InvalidOperationException($"Shader '{LitShader}' was not found. Is URP installed?");

            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        #endregion

        #region Player, Input and XR

        private static void ConfigurePlayer()
        {
            PlayerSettings.productName = "GridTwin";
            PlayerSettings.companyName = "GridTwin";
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "1.0" || PlayerSettings.bundleVersion == "0.1")
                PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        }

        private static void ConfigureInteractionLayers()
        {
            try
            {
                var settingsType = typeof(InteractionLayerMask).Assembly.GetType("UnityEngine.XR.Interaction.Toolkit.InteractionLayerSettings");
                var instance = settingsType?.GetProperty("Instance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
                var setName = settingsType?.GetMethod("SetLayerNameAt", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (instance == null || setName == null)
                {
                    Debug.LogWarning("[GridTwin] Could not name interaction layer 31 'Teleport'. Teleporting still works; name it in Project Settings > XR Interaction Toolkit.");
                    return;
                }

                setName.Invoke(instance, new object[] { TeleportLayerIndex, "Teleport" });
                EditorUtility.SetDirty((UnityEngine.Object)instance);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[GridTwin] Interaction layer setup skipped: {exception.Message}");
            }
        }

        private static void ConfigureXr()
        {
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget);
            if (perTarget == null)
            {
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perTarget, $"{XrSettingsFolder}/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
            }

            const BuildTargetGroup group = BuildTargetGroup.Standalone;
            if (!perTarget.HasSettingsForBuildTarget(group))
                perTarget.CreateDefaultSettingsForBuildTarget(group);
            if (!perTarget.HasManagerSettingsForBuildTarget(group))
                perTarget.CreateDefaultManagerSettingsForBuildTarget(group);

            var general = perTarget.SettingsForBuildTarget(group);
            general.InitManagerOnStart = true;
            XRPackageMetadataStore.AssignLoader(general.Manager, typeof(OpenXRLoader).FullName, group);
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(perTarget);

            FeatureHelpers.RefreshFeatures(group);
            var openXr = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            if (openXr == null)
            {
                Debug.LogWarning("[GridTwin] OpenXR settings not found. Enable controller profiles in Project Settings > XR Plug-in Management > OpenXR.");
                return;
            }

            EnableFeature<OculusTouchControllerProfile>(openXr);
            EnableFeature<ValveIndexControllerProfile>(openXr);
            EnableFeature<HTCViveControllerProfile>(openXr);
            EnableFeature<KHRSimpleControllerProfile>(openXr);
            EditorUtility.SetDirty(openXr);
        }

        private static void EnableFeature<T>(OpenXRSettings settings) where T : UnityEngine.XR.OpenXR.Features.OpenXRFeature
        {
            var feature = settings.GetFeature<T>();
            if (feature == null)
            {
                Debug.LogWarning($"[GridTwin] OpenXR feature {typeof(T).Name} not found.");
                return;
            }

            feature.enabled = true;
            EditorUtility.SetDirty(feature);
        }

        #endregion

        #region Scene

        private static void BuildScene(GridTwinSettings settings, EquipmentVisualCatalog catalog)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.64f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.47f, 0.45f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.23f, 0.21f);
            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.7f, 0.76f, 0.82f);
            RenderSettings.fogStartDistance = 160f;
            RenderSettings.fogEndDistance = 420f;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.5f;
            sun.color = new Color(1f, 0.96f, 0.9f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            RenderSettings.sun = sun;

            var desktopRig = new GameObject("Desktop Camera");
            desktopRig.tag = "MainCamera";
            var camera = desktopRig.AddComponent<Camera>();
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 1500f;
            camera.fieldOfView = 50f;
            desktopRig.AddComponent<AudioListener>();
            var desktopCamera = desktopRig.AddComponent<DesktopCameraController>();
            var picker = desktopRig.AddComponent<DesktopPicker>();

            var xrOriginPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(XrOriginPrefabPath);
            GameObject xrRig = null;
            Camera xrCamera = null;
            if (xrOriginPrefab != null)
            {
                xrRig = (GameObject)PrefabUtility.InstantiatePrefab(xrOriginPrefab);
                xrRig.name = "XR Origin (XR Rig)";
                xrCamera = xrRig.GetComponentInChildren<Camera>(true);
                xrRig.SetActive(false);
            }
            else
            {
                Debug.LogWarning($"[GridTwin] XR Origin prefab missing at {XrOriginPrefabPath}. VR mode is disabled.");
            }

            new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<XRUIInputModule>();

            var twin = new GameObject("GridTwin");
            var modeController = twin.AddComponent<XrModeController>();
            modeController.Configure(desktopRig, xrRig, xrCamera, AssetDatabase.LoadAssetAtPath<GameObject>(XrSimulatorPrefabPath));
            var xrInteraction = twin.AddComponent<XrEquipmentInteraction>();
            twin.AddComponent<CommandLineScreenshot>();
            var bootstrap = twin.AddComponent<GridTwinBootstrap>();
            bootstrap.Configure(settings, catalog, modeController, desktopCamera, picker, xrInteraction);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        #endregion

        #region Helpers

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);

            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        #endregion
    }
}
