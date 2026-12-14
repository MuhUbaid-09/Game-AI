using System.Collections.Generic;
using UnityEngine;

namespace ValetNgebut.World
{
    public class WaypointPath : MonoBehaviour
    {
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private int gizmoSubdivisions = 16;
        [SerializeField] private Color splineColor = new Color(0.15f, 0.95f, 1f, 0.95f);

        public int Count => waypoints != null ? waypoints.Length : 0;
        public IReadOnlyList<Transform> Waypoints => waypoints;

        public void SetWaypoints(Transform[] points)
        {
            waypoints = points;
        }

        public void SyncFromChildren()
        {
            var list = new List<Transform>(transform.childCount);
            for (int i = 0; i < transform.childCount; i++)
            {
                list.Add(transform.GetChild(i));
            }
            waypoints = list.ToArray();
        }

        public Vector2 GetPoint(int index)
        {
            if (waypoints == null || index < 0 || index >= waypoints.Length || waypoints[index] == null)
                return transform.position;
            return waypoints[index].position;
        }

        public static List<Vector2> BuildCatmullRomPoints(IReadOnlyList<Vector2> control, int subdivisionsPerSegment = 16)
        {
            var result = new List<Vector2>();
            if (control == null || control.Count == 0) return result;
            if (control.Count <= 2)
            {
                for (int i = 0; i < control.Count; i++) result.Add(control[i]);
                return result;
            }

            int steps = Mathf.Max(2, subdivisionsPerSegment);
            for (int i = 0; i < control.Count - 1; i++)
            {
                Vector2 p0 = i > 0 ? control[i - 1] : control[0];
                Vector2 p1 = control[i];
                Vector2 p2 = control[i + 1];
                Vector2 p3 = i + 2 < control.Count ? control[i + 2] : control[control.Count - 1];

                for (int s = 0; s < steps; s++)
                {
                    float u = s / (float)steps;
                    result.Add(EvaluateCentripetalCatmullRom(p0, p1, p2, p3, u));
                }
            }
            result.Add(control[control.Count - 1]);
            return result;
        }

        public static Vector2 EvaluateCentripetalCatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float u)
        {
            if (Vector2.Distance(p1, p2) < 0.001f) return p1;

            if (Vector2.Distance(p0, p1) < 0.001f) p0 = p1 - (p2 - p1);
            if (Vector2.Distance(p2, p3) < 0.001f) p3 = p2 + (p2 - p1);

            const float alpha = 0.5f;
            float t0 = 0f;
            float t1 = t0 + Mathf.Max(0.01f, Mathf.Pow(Vector2.Distance(p0, p1), alpha));
            float t2 = t1 + Mathf.Max(0.01f, Mathf.Pow(Vector2.Distance(p1, p2), alpha));
            float t3 = t2 + Mathf.Max(0.01f, Mathf.Pow(Vector2.Distance(p2, p3), alpha));

            float t = Mathf.Lerp(t1, t2, u);
            Vector2 a1 = (t1 - t) / (t1 - t0) * p0 + (t - t0) / (t1 - t0) * p1;
            Vector2 a2 = (t2 - t) / (t2 - t1) * p1 + (t - t1) / (t2 - t1) * p2;
            Vector2 a3 = (t3 - t) / (t3 - t2) * p2 + (t - t2) / (t3 - t2) * p3;

            Vector2 b1 = (t2 - t) / (t2 - t0) * a1 + (t - t0) / (t2 - t0) * a2;
            Vector2 b2 = (t3 - t) / (t3 - t1) * a2 + (t - t1) / (t3 - t1) * a3;

            return (t2 - t) / (t2 - t1) * b1 + (t - t1) / (t2 - t1) * b2;
        }

        private void OnDrawGizmos()
        {
            if (waypoints == null || waypoints.Length < 2) return;

            var control = new List<Vector2>(waypoints.Length);
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] != null) control.Add(waypoints[i].position);
            }
            if (control.Count < 2) return;

            var samples = BuildCatmullRomPoints(control, gizmoSubdivisions);
            Gizmos.color = splineColor;
            for (int i = 0; i < samples.Count - 1; i++)
            {
                Gizmos.DrawLine(samples[i], samples[i + 1]);
            }

            Gizmos.color = Color.yellow;
            for (int i = 0; i < control.Count; i++)
            {
                Gizmos.DrawSphere(control[i], 0.08f);
            }
        }
    }
}
