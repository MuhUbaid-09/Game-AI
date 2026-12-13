using UnityEngine;
using ValetNgebut.Core;

namespace ValetNgebut.World
{
    public class ArenaBounds : MonoBehaviour
    {
        [SerializeField] private Rect worldBounds = new Rect(-9.6f, -5.4f, 19.2f, 10.8f);

        public Rect WorldBounds => worldBounds;

        private void Start()
        {
            var cam = FindFirstObjectByType<CameraFollowController>();
            if (cam != null)
            {
                cam.SetBounds(worldBounds);
            }
        }

        public void SetWorldBounds(Rect bounds)
        {
            worldBounds = bounds;
        }

        public bool IsOutsideBounds(Vector2 position, float margin = 1.0f)
        {
            return position.x < worldBounds.xMin - margin ||
                   position.x > worldBounds.xMax + margin ||
                   position.y < worldBounds.yMin - margin ||
                   position.y > worldBounds.yMax + margin;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.6f);
            Gizmos.DrawWireCube(worldBounds.center, worldBounds.size);
        }
    }
}
