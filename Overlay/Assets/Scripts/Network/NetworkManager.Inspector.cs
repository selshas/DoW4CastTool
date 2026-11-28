#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public partial class NetworkManager
{
    // Editor only: off, the overlay acts as frozen (no heartbeat, no reconnecting), to test the web app's heartbeat timeouts.
    private volatile bool keepConnection = true; // Set on the main thread, read by the background connection loop.

    [CustomEditor(typeof(NetworkManager))]
    public class Inspector : Editor
    {
        /// <summary>
        /// Draws the default inspector and, while playing, the connection and the Keep Connection toggle.
        /// </summary>
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Keep Connection can be turned off in play mode.", MessageType.Info);
                return;
            }

            var manager = (NetworkManager)target;
            EditorGUILayout.LabelField("Connection", (manager.IsConnected) ? "Connected" : "Not connected");
            manager.keepConnection = EditorGUILayout.Toggle("Keep Connection", manager.keepConnection);

            if (!manager.keepConnection)
                EditorGUILayout.HelpBox("No heartbeat is sent, and no reconnecting: the overlay acts as frozen. The web app drops the connection after 15 s of silence (2.5 + 5 + 7.5 s timeouts). Turn it on to send heartbeats again, and reconnect if dropped.", MessageType.Warning);

            return;
        }

        /// <summary>
        /// Repaints every frame while playing, so the connection shown follows it.
        /// </summary>
        public override bool RequiresConstantRepaint() => Application.isPlaying;
    }
}
#endif
