using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the mod's asset bundle: {repository}/Mod/Bundle/dow4casttool.bundle. The mod loads its assets by their project paths.
/// A UI is exported as two assets:
///   {name}.prefab : its objects, without this project's scripts (the game cannot run them).
///   {name}.json   : what those scripts' Inspectors hold (see ModUIBindings), for the mod's classes of the same names.
/// </summary>
public static class ModBundleExporter
{
    private const string BundleName = "dow4casttool.bundle";
    private const string ScenePath = "Assets/Scenes/IngameOverlay.unity";
    private const string UIRootName = "Canvas";
    private const string PointPrefabFolder = "Assets/Resources/Prefabs/IngameOverlay/MinimapCanvas";

    private const string ExportFolder = "Assets/ModExport"; // Exists during the export only.

    // The scene's objects the mod does without.
    private static readonly string[] excludedObjects =
    {
        "OverlayCloseButton", // Quits the app: the game, in the mod.
        "UtilityApps/MinimapCanvas/Root/RotationButtons", // The mod takes the rotation of the game's minimap.
    };

    // The assets the mod loads by itself, beside those the UI refers to.
    private static readonly string[] modAssets =
    {
        PointPrefabFolder + "/StrategyPoint_Requisition.prefab",
        PointPrefabFolder + "/StrategyPoint_Power.prefab",
        PointPrefabFolder + "/StrategyPoint_VictoryPoint.prefab",
        "Assets/Resources/Textures/StartPoint.png", // The start points' labels.
        "Assets/Resources/Shaders/Canvas/shd_minimap.shader",
    };

    /// <summary>
    /// Exports the UIs and builds the bundle.
    /// </summary>
    [MenuItem("Tools/Export Mod Bundle")]
    public static void Export()
    {
        Directory.CreateDirectory(ExportFolder);
        AssetDatabase.ImportAsset(ExportFolder);
        try
        {
            var assetPaths = modAssets
                .Concat(ExportSceneUI())
                .Concat(ExportPrefabUI(PointPrefabFolder + "/StartPoint.prefab"))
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
    /// Exports the scene's UI. The scene is opened aside as a preview: the open ones are untouched. Returns the assets to build.
    /// </summary>
    private static string[] ExportSceneUI()
    {
        var scene = EditorSceneManager.OpenPreviewScene(ScenePath);
        try
        {
            var root = scene.GetRootGameObjects().Single(rootObject => rootObject.name == UIRootName);
            UnpackPrefabs(root);
            foreach (var excludedObject in excludedObjects)
                Object.DestroyImmediate(root.transform.Find(excludedObject).gameObject);

            return ExportUI(root, "OverlayUI");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    /// <summary>
    /// Exports the UI of a prefab, under the prefab's name. Returns the assets to build.
    /// </summary>
    private static string[] ExportPrefabUI(string prefabPath)
    {
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            return ExportUI(root, Path.GetFileNameWithoutExtension(prefabPath));
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>
    /// Saves the UI's objects as a prefab, and its scripts' bindings. Returns both, and the assets the scripts refer to.
    /// </summary>
    private static string[] ExportUI(GameObject root, string name)
    {
        var scripts = root.GetComponentsInChildren<MonoBehaviour>(true)
            .Where(component => component.GetType().Assembly == typeof(UtilityAppBase).Assembly)
            .ToList();
        var bindings = new ModUIBindings(root.transform, scripts);
        scripts.ForEach(RemoveScript);

        root.SetActive(false); // Nothing runs until the mod has set it up.
        var prefabPath = $"{ExportFolder}/{name}.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

        var bindingsPath = $"{ExportFolder}/{name}.json";
        File.WriteAllText(bindingsPath, bindings.ToJson());
        AssetDatabase.ImportAsset(bindingsPath);

        return bindings.AssetPaths
            .Append(prefabPath)
            .Append(bindingsPath)
            .ToArray();
    }

    /// <summary>
    /// Removes the script. A GridLayoutGroupExt leaves a GridLayoutGroup of the same settings (the mod distributes its cells).
    /// </summary>
    private static void RemoveScript(MonoBehaviour script)
    {
        if (script is not GridLayoutGroupExt gridExt)
        {
            Object.DestroyImmediate(script);
            return;
        }

        var settings = new GameObject().AddComponent<GridLayoutGroup>(); // Keeps them in between: an object takes one layout group.
        CopySettings(gridExt, settings);

        var gameObject = gridExt.gameObject;
        Object.DestroyImmediate(gridExt);
        CopySettings(settings, gameObject.AddComponent<GridLayoutGroup>());
        Object.DestroyImmediate(settings.gameObject);

        return;
    }

    /// <summary>
    /// Copies the grid's settings to another one.
    /// </summary>
    private static void CopySettings(GridLayoutGroup source, GridLayoutGroup target)
    {
        target.padding = source.padding;
        target.childAlignment = source.childAlignment;
        target.startCorner = source.startCorner;
        target.startAxis = source.startAxis;
        target.cellSize = source.cellSize;
        target.spacing = source.spacing;
        target.constraint = source.constraint;
        target.constraintCount = source.constraintCount;

        return;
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
