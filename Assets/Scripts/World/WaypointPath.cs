using UnityEngine;

namespace ValetNgebut.World
{
    public class WaypointPath : MonoBehaviour
    {
        [SerializeField] private Transform[] waypoints;

        public int Count => waypoints != null ? waypoints.Length : 0;

        public void SetWaypoints(Transform[] points)
        {
            waypoints = points;
        }

        public Vector2 GetPoint(int index)
        {
            if (waypoints == null || index < 0 || index >= waypoints.Length || waypoints[index] == null)
                return transform.position;
            return waypoints[index].position;
        }

        private void OnDrawGizmos()
        {
            if (waypoints == null || waypoints.Length < 2) return;
            Gizmos.color = Color.yellow;
            for (int i = 0; i < waypoints.Length - 1; i++)
            {
                if (waypoints[i] != null && waypoints[i + 1] != null)
                    Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
            }
        }
    }
}
