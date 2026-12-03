#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public partial class NetworkManager
{
    [CustomEditor(typeof(NetworkManager))]
    public class Inspector : Editor
    {
        /// <summary>
        /// Draws the default inspector and, while playing, the overlay endpoint's connection and its Keep Connection toggle.
        /// </summary>
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var overlay = ((NetworkManager)target).Overlay;
            if ((!Application.isPlaying) || (overlay == null))
            {
                EditorGUILayout.HelpBox("Keep Connection can be turned off in play mode.", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField("Connection", (overlay.IsConnected) ? "Connected" : "Not connected");
            overlay.KeepConnection = EditorGUILayout.Toggle("Keep Connection", overlay.KeepConnection);

            if (!overlay.KeepConnection)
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
