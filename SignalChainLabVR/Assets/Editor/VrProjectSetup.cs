using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace SignalChainLabVR.Editor
{
    [InitializeOnLoad]
    public static class VrProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Studio.unity";

        static VrProjectSetup()
        {
            EditorApplication.delayCall += ConfigureOnce;
        }

        [MenuItem("Signal Chain Lab VR/Configure OpenXR + Vive")]
        public static void ConfigureOnce()
        {
            try
            {
                ConfigurePlayer();
                ConfigureXr();
                ConfigureBuildScenes();
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("Signal Chain Lab VR setup: " + ex.Message);
            }
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Signal Chain Lab";
            PlayerSettings.productName = "Signal Chain Lab VR";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.signalchainlab.vr");
            try
            {
                var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
                var prop = so.FindProperty("activeInputHandler");
                if (prop != null)
                {
                    prop.intValue = 2; // Both
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            catch
            {
                // ProjectSettings may not exist until the first import finishes.
            }
        }

        static void ConfigureXr()
        {
            var perTarget = GetOrCreateXrSettings();
            if (perTarget == null) return;

            XRGeneralSettings settings = perTarget.SettingsForBuildTarget(BuildTargetGroup.Standalone);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<XRGeneralSettings>();
                perTarget.SetSettingsForBuildTarget(BuildTargetGroup.Standalone, settings);
                AssetDatabase.AddObjectToAsset(settings, perTarget);
            }

            if (settings.Manager == null)
            {
                var manager = ScriptableObject.CreateInstance<XRManagerSettings>();
                settings.Manager = manager;
                AssetDatabase.AddObjectToAsset(manager, perTarget);
            }

            XRPackageMetadataStore.AssignLoader(settings.Manager, "UnityEngine.XR.OpenXR.OpenXRLoader", BuildTargetGroup.Standalone);

            var openXr = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Standalone);
            if (openXr != null)
            {
                EnableFeature<HTCViveControllerProfile>(openXr);
            }

            EditorUtility.SetDirty(perTarget);
            AssetDatabase.SaveAssets();
        }

        static void EnableFeature<T>(OpenXRSettings settings) where T : OpenXRFeature
        {
            var feature = settings.GetFeature<T>();
            if (feature != null) feature.enabled = true;
        }

        static XRGeneralSettingsPerBuildTarget GetOrCreateXrSettings()
        {
            XRGeneralSettingsPerBuildTarget perTarget = null;
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out perTarget);
            if (perTarget != null) return perTarget;

            if (!AssetDatabase.IsValidFolder("Assets/XR"))
            {
                AssetDatabase.CreateFolder("Assets", "XR");
            }

            perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettings.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
            return perTarget;
        }

        static void ConfigureBuildScenes()
        {
            var scenes = EditorBuildSettings.scenes;
            bool found = false;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].path == ScenePath) found = true;
            }
            if (!found)
            {
                var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes)
                {
                    new EditorBuildSettingsScene(ScenePath, true)
                };
                EditorBuildSettings.scenes = list.ToArray();
            }
        }
    }
}
