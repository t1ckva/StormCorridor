using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;

public static class FuturiftVrSetup
{
    [MenuItem("Futurift/Настроить Windows OpenXR")]
    public static void Configure()
    {
        const string key = "com.unity.xr.management.loader_settings";
        const string path = "Assets/XR/Futurift XR Settings.asset";
        const BuildTargetGroup platform = BuildTargetGroup.Standalone;

        if (!EditorBuildSettings.TryGetConfigObject(key, out XRGeneralSettingsPerBuildTarget settings))
        {
            settings = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(path);
            if (settings == null)
            {
                Directory.CreateDirectory("Assets/XR");
                AssetDatabase.Refresh();
                settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(settings, path);
            }

            EditorBuildSettings.AddConfigObject(key, settings, true);
        }

        if (!settings.HasSettingsForBuildTarget(platform))
            settings.CreateDefaultSettingsForBuildTarget(platform);
        if (!settings.HasManagerSettingsForBuildTarget(platform))
            settings.CreateDefaultManagerSettingsForBuildTarget(platform);

        XRGeneralSettings general = settings.SettingsForBuildTarget(platform);
        // OpenXR включаю по F5, чтобы дома работал обычный режим.
        general.InitManagerOnStart = false;
        XRManagerSettings manager = settings.ManagerSettingsForBuildTarget(platform);
        if (!manager.activeLoaders.Any(loader => loader is OpenXRLoader) &&
            !XRPackageMetadataStore.AssignLoader(manager, "UnityEngine.XR.OpenXR.OpenXRLoader", platform))
            throw new System.InvalidOperationException("Не удалось назначить загрузчик OpenXR.");

        FeatureHelpers.RefreshFeatures(platform);
        OpenXRSettings openXr = OpenXRSettings.GetSettingsForBuildTargetGroup(platform);
        var touch = openXr.GetFeature<OculusTouchControllerProfile>();
        if (touch == null)
            throw new System.InvalidOperationException("Профиль Oculus Touch недоступен.");

        touch.enabled = true;
        openXr.renderMode = OpenXRSettings.RenderMode.MultiPass;
        EditorUtility.SetDirty(openXr);
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,
            new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });
        EditorUtility.SetDirty(settings);
        EditorUtility.SetDirty(general);
        EditorUtility.SetDirty(manager);
        EditorUtility.SetDirty(touch);
        AssetDatabase.SaveAssets();
        Debug.Log("Futurift: Windows OpenXR и профиль Oculus Touch настроены.");
    }

    [MenuItem("Futurift/Собрать для Windows")]
    public static void BuildWindows()
    {
        Configure();
        KeepRuntimeShaders();
        Directory.CreateDirectory("Builds/Windows");
        var result = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/Canyon.unity" },
            "Builds/Windows/StormCorridor.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (result.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            throw new System.InvalidOperationException("Сборка Windows не удалась: " + result.summary.result);
    }
    private static void KeepRuntimeShaders()
    {
        // Эти материалы создаются в коде, шейдеры нужны и в сборке.
        var graphics = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
        SerializedProperty shaders = graphics.FindProperty("m_AlwaysIncludedShaders");
        foreach (string name in new[] { "Standard", "Unlit/Color" })
        {
            Shader shader = Shader.Find(name);
            bool alreadyIncluded = false;
            for (int i = 0; i < shaders.arraySize; i++)
                alreadyIncluded |= shaders.GetArrayElementAtIndex(i).objectReferenceValue == shader;

            if (!alreadyIncluded)
                shaders.GetArrayElementAtIndex(shaders.arraySize++).objectReferenceValue = shader;
        }

        graphics.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }
}
