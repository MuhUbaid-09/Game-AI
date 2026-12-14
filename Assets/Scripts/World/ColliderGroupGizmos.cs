using UnityEngine;

namespace ValetNgebut.World
{
    /// <summary>
    /// Draws color-coded Scene View outlines for all child colliders so artists can tune and move
    /// individual wall, curb, median, and bridge colliders directly over the background map.
    /// </summary>
    public class ColliderGroupGizmos : MonoBehaviour
    {
        [SerializeField] private bool showAlways = true;
        [SerializeField] private Color wallColor = new Color(1f, 0.25f, 0.2f, 0.85f);
        [SerializeField] private Color bridgeColor = new Color(0.2f, 0.9f, 1f, 0.85f);
        [SerializeField] private Color triggerColor = new Color(0.3f, 1f, 0.4f, 0.7f);

        private void OnDrawGizmos()
        {
            if (!showAlways) return;
            DrawAllChildColliders();
        }

        private void OnDrawGizmosSelected()
        {
            if (showAlways) return;
            DrawAllChildColliders();
        }

        private void DrawAllChildColliders()
        {
            int bridgeLayer = LayerMask.NameToLayer("PedestrianBridge");
            var colliders = GetComponentsInChildren<Collider2D>(false);

            for (int i = 0; i < colliders.Length; i++)
            {
                var col = colliders[i];
                if (col == null || !col.enabled) continue;

                Gizmos.color = col.isTrigger
                    ? triggerColor
                    : (col.gameObject.layer == bridgeLayer ? bridgeColor : wallColor);

                Matrix4x4 prevMatrix = Gizmos.matrix;
                Gizmos.matrix = col.transform.localToWorldMatrix;

                if (col is BoxCollider2D box)
                {
                    Gizmos.DrawWireCube(box.offset, box.size);
                }
                else if (col is CircleCollider2D circle)
                {
                    Gizmos.DrawWireSphere(circle.offset, circle.radius);
                }

                Gizmos.matrix = prevMatrix;
            }
        }
    }
}
