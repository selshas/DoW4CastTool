using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AppInitializer : MonoBehaviour
{
    private const float ConnectionTimeoutSeconds = 5.0f; // No connection to the web app within it at startup: the app quits.

    /// <summary>
    /// Waits for subsystems to load and the connection to the web app, then transitions to the ingame overlay, which starts in its own
    /// standby state. Without a connection after ConnectionTimeoutSeconds, quits.
    /// </summary>
    IEnumerator Start()
    {
        var startTime = Time.realtimeSinceStartup;
        while (
            !ApplicationSetup.Instance!.IsLoaded
            || !FactionDataLoader.Instance!.IsLoaded
            || !NetworkManager.Instance!.IsConnected
        )
        {
            var timedOut = (!NetworkManager.Instance.IsConnected) && (Time.realtimeSinceStartup - startTime > ConnectionTimeoutSeconds);
            if (timedOut)
            {
                Debug.LogError($"[{nameof(AppInitializer)}] No connection to the web app within {ConnectionTimeoutSeconds} seconds. Quitting: start the web app first.");
                Quit();
                yield break;
            }

            yield return null;
        }

        SceneManager.LoadScene(SceneName.IngameOverlay);
    }

    /// <summary>
    /// Quits the app; in the editor, stops playing.
    /// </summary>
    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif

        return;
    }

} // end of class
