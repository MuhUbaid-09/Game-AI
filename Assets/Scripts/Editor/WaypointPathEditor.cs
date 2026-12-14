using UnityEditor;
using UnityEngine;
using ValetNgebut.World;

namespace ValetNgebut.Editor
{
    [CustomEditor(typeof(WaypointPath))]
    public class WaypointPathEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var path = (WaypointPath)target;
            EditorGUILayout.Space(6);
            if (GUILayout.Button("Sync Child Waypoints (WP_0..N)"))
            {
                Undo.RecordObject(path, "Sync WaypointPath From Children");
                path.SyncFromChildren();
                EditorUtility.SetDirty(path);
            }

            EditorGUILayout.HelpBox(
                "Geser titik WP_0..WP_N langsung di Scene View untuk melengkungkan garis spline mobil. " +
                "Jika menambah/menghapus child WP, klik 'Sync Child Waypoints'.",
                MessageType.Info);
        }

        private void OnSceneGUI()
        {
            var path = (WaypointPath)target;
            var wps = path.Waypoints;
            if (wps == null) return;

            for (int i = 0; i < wps.Count; i++)
            {
                Transform wp = wps[i];
                if (wp == null) continue;

                EditorGUI.BeginChangeCheck();
                Vector3 nextPos = Handles.PositionHandle(wp.position, Quaternion.identity);
                Handles.Label(wp.position + Vector3.up * 0.14f, wp.name);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(wp, $"Move {wp.name}");
                    wp.position = new Vector3(nextPos.x, nextPos.y, 0f);
                }
            }
        }
    }
}
