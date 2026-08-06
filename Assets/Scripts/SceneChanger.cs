using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public static class SceneChanger
{
    public static UnityEvent<Scene, Scene> onSceneChange = new UnityEvent<Scene, Scene>();

    static SceneChanger()
    {
    }

    public static void SceneChange(string sceneDstName, Action<Scene, Scene> onSceneUnload = null)
    {
        var sceneSrc = SceneManager.GetActiveScene();

        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.LoadScene(sceneDstName, LoadSceneMode.Additive);

        void OnSceneLoaded(Scene sceneDst, LoadSceneMode loadSceneMode)
        {
            onSceneChange.Invoke(sceneSrc, sceneDst);

            if (onSceneUnload != null)
                onSceneUnload(sceneSrc, sceneDst);

            SceneManager.SetActiveScene(sceneDst);

            SceneManager.UnloadSceneAsync(sceneSrc.buildIndex);
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        return;
    }

    public static async Task AsyncSceneChange(string sceneDstName, Action<Scene, Scene> onSceneUnload = null)
    {
        var sceneSrc = SceneManager.GetActiveScene();
        
        await SceneManager.LoadSceneAsync(sceneDstName, LoadSceneMode.Additive);

        var sceneDst = SceneManager.GetSceneByName(sceneDstName);

        onSceneChange.Invoke(sceneSrc, sceneDst);

        if (onSceneUnload != null)
            onSceneUnload(sceneSrc, sceneDst);

        SceneManager.SetActiveScene(sceneDst);

        await SceneManager.UnloadSceneAsync(sceneSrc.buildIndex);

        return;
    }

}