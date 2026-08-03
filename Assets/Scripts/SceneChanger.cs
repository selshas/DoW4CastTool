using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public static class SceneChanger
{
    public static UnityEvent<Scene, Scene> onSceneChange = new UnityEvent<Scene, Scene>();

    public static async void AsyncChange(string sceneName, Action<Scene, Scene> onSceneUnload = null)
    {
        var scene = SceneManager.GetSceneByName(sceneName);

        await AsyncChange(scene.buildIndex, onSceneUnload);

        return;
    }

    public static async Task AsyncChange(int buildIndex, Action<Scene, Scene> onSceneUnload = null)
    {
        var sceneSrc = SceneManager.GetActiveScene();
        var sceneDst = SceneManager.GetSceneByBuildIndex(buildIndex);
        
        await SceneManager.LoadSceneAsync(buildIndex, LoadSceneMode.Additive);

        onSceneChange.Invoke(sceneSrc, sceneDst);

        if (onSceneUnload != null)
            onSceneUnload(sceneSrc, sceneDst);

        SceneManager.SetActiveScene(sceneDst);

        await SceneManager.UnloadSceneAsync(sceneSrc.buildIndex);

        return;
    }

}