using UnityEngine;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEditor.Build.Content;


[InitializeOnLoad]
public static class SceneDropdownToolbar
{
    public const string PATH = "Scenes";

    [MainToolbarElement(PATH, defaultDockIndex = 10, defaultDockPosition = MainToolbarDockPosition.Middle)]
    static MainToolbarDropdown CreateDropdown()
    {
        var openedScene = EditorSceneManager.GetActiveScene();

        var toolbarContent = new MainToolbarContent(openedScene.name, (Texture2D)EditorGUIUtility.IconContent("d_SceneAsset Icon").image, "Switch currently opened scene.");
        var dropdown = new MainToolbarDropdown(toolbarContent, OnClick);

        return dropdown;
    }

    static void OnClick(Rect rect)
    {
        var menu = new GenericMenu();

        var buildSettingScenes = EditorBuildSettings.globalScenes;
        var activeScene = EditorSceneManager.GetActiveScene();
        foreach (var buildSettingScene in buildSettingScenes)
        {
            /*
                Path could be used for better pathing for complex asset hierarchy.
             */
            var sceneName = System.IO.Path.GetFileNameWithoutExtension(buildSettingScene.path);
            menu.AddItem(new GUIContent(sceneName), (buildSettingScene.path == activeScene.path), () =>
            {
                EditorSceneManager.OpenScene(buildSettingScene.path);
            });
        }
        menu.DropDown(rect);

        return;
    }

}