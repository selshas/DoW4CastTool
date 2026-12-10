using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds the mod's asset bundle: {repository}/Mod/Bundle/dow4casttool.bundle. The mod loads its assets by their project paths.
///   OverlayUI.prefab : the Canvas of the IngameOverlay scene, as saved, without this project's scripts (the game cannot run them).
///   OverlayUI.json   : what those scripts' Inspectors hold (see ModUIBindings), for the mod's classes of the same names.
/// </summary>
public static class ModBundleExporter
{
    private const string BundleName = "dow4casttool.bundle";
    private const string ScenePath = "Assets/Scenes/IngameOverlay.unity";
    private const string UIRootName = "Canvas";

    private const string ExportFolder = "Assets/ModExport"; // Exists during the export only.
    private const string UIPrefabPath = ExportFolder + "/OverlayUI.prefab";
    private const string UIBindingsPath = ExportFolder + "/OverlayUI.json";

    // The scene's objects the mod does without.
    private static readonly string[] excludedObjects =
    {
        "OverlayCloseButton", // Quits the app: the game, in the mod.
    };

    // The assets the mod loads by itself, beside those the UI refers to.
    private static readonly string[] modAssets =
    {
        "Assets/Resources/Prefabs/IngameOverlay/MinimapCanvas/StrategyPoint_VictoryPoint.prefab",
    };

    /// <summary>
    /// Exports the UI and builds the bundle.
    /// </summary>
    [MenuItem("Tools/Export Mod Bundle")]
    public static void Export()
    {
        Directory.CreateDirectory(ExportFolder);
        try
        {
            var scriptAssets = ExportUI();
            var assetPaths = modAssets
                .Concat(scriptAssets)
                .Append(UIPrefabPath)
                .Append(UIBindingsPath)
                .Distinct()
                .ToArray();
            BuildBundle(assetPaths);
        }
        finally
        {
            AssetDatabase.DeleteAsset(ExportFolder);
        }

        return;
    }

    /// <summary>
    /// Saves the scene's UI as a prefab, and its scripts' bindings. The scene is opened aside as a preview: the open ones are untouched.
    /// Returns the paths of the assets the scripts refer to.
    /// </summary>
    private static string[] ExportUI()
    {
        var scene = EditorSceneManager.OpenPreviewScene(ScenePath);
        try
        {
            var root = scene.GetRootGameObjects().Single(rootObject => rootObject.name == UIRootName);
            UnpackPrefabs(root);
            foreach (var excludedObject in excludedObjects)
                Object.DestroyImmediate(root.transform.Find(excludedObject).gameObject);

            var scripts = root.GetComponentsInChildren<MonoBehaviour>(true)
                .Where(component => component.GetType().Assembly == typeof(UtilityAppBase).Assembly)
                .ToList();
            var bindings = new ModUIBindings(root.transform, scripts);
            scripts.ForEach(Object.DestroyImmediate);

            root.SetActive(false); // Nothing runs until the mod has set it up.
            AssetDatabase.ImportAsset(ExportFolder);
            PrefabUtility.SaveAsPrefabAsset(root, UIPrefabPath);
            File.WriteAllText(UIBindingsPath, bindings.ToJson());
            AssetDatabase.ImportAsset(UIBindingsPath);

            return bindings.AssetPaths.ToArray();
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    /// <summary>
    /// Makes every prefab instance plain objects, so their scripts can be removed.
    /// </summary>
    private static void UnpackPrefabs(GameObject root)
    {
        foreach (var transform in root.GetComponentsInChildren<Transform>(true))
        {
            if (PrefabUtility.IsOutermostPrefabInstanceRoot(transform.gameObject))
                PrefabUtility.UnpackPrefabInstance(transform.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        }

        return;
    }

    /// <summary>
    /// Builds the bundle for Windows, as the game's.
    /// </summary>
    private static void BuildBundle(string[] assetPaths)
    {
        var outputDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Mod", "Bundle"));
        Directory.CreateDirectory(outputDirectory);

        var build = new AssetBundleBuild
        {
            assetBundleName = BundleName,
            assetNames = assetPaths,
        };
        var options = BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode;
        var manifest = BuildPipeline.BuildAssetBundles(outputDirectory, new[] { build }, options, BuildTarget.StandaloneWindows64);
        if (manifest == null)
            throw new BuildFailedException($"Failed to build '{BundleName}'.");

        Debug.Log($"[{nameof(ModBundleExporter)}] Exported: '{Path.Combine(outputDirectory, BundleName)}'.");

        return;
    }
}
