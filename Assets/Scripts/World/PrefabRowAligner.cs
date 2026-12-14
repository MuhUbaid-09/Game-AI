using UnityEngine;

namespace ValetNgebut.World
{
    public enum RowAlignment
    {
        Center,
        Left,
        Right
    }

    public enum RowAxis
    {
        Horizontal,
        Vertical
    }

    /// <summary>
    /// Attach to a root slot folder (e.g. TopRow, BottomRow, LeftColumn) to spawn and align prefabs in the Editor.
    /// </summary>
    public class PrefabRowAligner : MonoBehaviour
    {
        [Header("Prefab & Count")]
        public GameObject prefab;
        [Min(1)] public int totalCount = 4;

        [Header("Alignment & Spacing")]
        public RowAlignment alignFrom = RowAlignment.Center;
        public RowAxis axis = RowAxis.Horizontal;
        public Vector2 positionOffset = Vector2.zero;
        public float spacing = 0.70f;
        public float rotationZ = 0f;

        [Header("Naming & Options")]
        public string namePrefix = "ParkingSlot_";
        public bool autoAlignOnValidate = false;

        public Vector3 GetAxisDirection()
        {
            return axis == RowAxis.Horizontal ? Vector3.right : Vector3.up;
        }

        public Vector3 ComputeLocalPosition(int index)
        {
            int count = Mathf.Max(1, totalCount);
            float startOffset = alignFrom switch
            {
                RowAlignment.Center => -((count - 1) * spacing) * 0.5f,
                RowAlignment.Left => 0f,
                RowAlignment.Right => -(count - 1) * spacing,
                _ => 0f
            };
            return (Vector3)positionOffset + GetAxisDirection() * (startOffset + index * spacing);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.25f, 0.95f, 0.55f, 0.85f);
            int count = Mathf.Max(1, totalCount);
            Quaternion rot = Quaternion.Euler(0f, 0f, rotationZ);

            for (int i = 0; i < count; i++)
            {
                Vector3 pos = ComputeLocalPosition(i);
                Gizmos.DrawWireCube(pos, rot * new Vector3(0.54f, 0.90f, 0.05f));
                Gizmos.DrawSphere(pos, 0.05f);
            }
        }
    }
}
