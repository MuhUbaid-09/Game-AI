using UnityEngine;

namespace ValetNgebut.World
{
    public class ParkingSlot : MonoBehaviour
    {
        public const float MaxSnapDistance = 0.28f; // 28 px at 100 PPU
        public const float MaxSnapAngleDeg = 20f;
        public const float MaxSnapSpeed = 0.40f;    // 40 px/s at 100 PPU

        [SerializeField] private bool isBonusSlot;
        [SerializeField] private SpriteRenderer highlightRenderer;
        [SerializeField] private Color idleColor = new Color(1f, 1f, 1f, 0f);
        [SerializeField] private Color readyColor = new Color(0.25f, 1f, 0.4f, 0.55f);
        [SerializeField] private Color occupiedColor = new Color(1f, 0.75f, 0.2f, 0f);

        public bool IsBonusSlot => isBonusSlot;
        public bool IsOccupied => OccupiedCar != null;
        public object OccupiedCar { get; private set; }

        private void Awake()
        {
            RefreshVisual(false);
        }

        public void Configure(bool bonus, SpriteRenderer highlight)
        {
            isBonusSlot = bonus;
            highlightRenderer = highlight;
            RefreshVisual(false);
        }

        public static bool EvaluateSnapCriteria(
            Vector2 slotPos,
            float slotRotZ,
            Vector2 carPos,
            float carRotZ,
            float carSpeed,
            out float targetSnapRotZ,
            float maxDistance = MaxSnapDistance,
            float maxAngleDeg = MaxSnapAngleDeg,
            float maxSpeed = MaxSnapSpeed)
        {
            targetSnapRotZ = slotRotZ;

            if (carSpeed >= maxSpeed)
                return false;

            if (Vector2.Distance(slotPos, carPos) > maxDistance)
                return false;

            float forwardDelta = Mathf.Abs(Mathf.DeltaAngle(carRotZ, slotRotZ));
            float reverseRotZ = Mathf.Repeat(slotRotZ + 180f, 360f);
            float reverseDelta = Mathf.Abs(Mathf.DeltaAngle(carRotZ, reverseRotZ));

            if (forwardDelta <= reverseDelta)
            {
                targetSnapRotZ = slotRotZ;
                return forwardDelta <= maxAngleDeg;
            }

            targetSnapRotZ = reverseRotZ;
            return reverseDelta <= maxAngleDeg;
        }

        public bool CanAutoSnap(Vector2 carPos, float carRotZ, float carSpeed, out float targetSnapRotZ)
        {
            if (IsOccupied)
            {
                targetSnapRotZ = transform.eulerAngles.z;
                return false;
            }

            return EvaluateSnapCriteria(
                transform.position,
                transform.eulerAngles.z,
                carPos,
                carRotZ,
                carSpeed,
                out targetSnapRotZ);
        }

        /// <summary>
        /// Checks whether a stopped car is parked inside this slot (allows natural messy angles/offsets without snapping).
        /// </summary>
        public bool CanParkHere(Vector2 carPos, float carRotZ, float carSpeed)
        {
            if (IsOccupied) return false;

            return EvaluateSnapCriteria(
                transform.position,
                transform.eulerAngles.z,
                carPos,
                carRotZ,
                carSpeed,
                out _,
                maxDistance: 0.42f,
                maxAngleDeg: 45f,
                maxSpeed: 0.50f);
        }

        public void Occupy(object car)
        {
            OccupiedCar = car;
            RefreshVisual(false);
        }

        public void Release()
        {
            OccupiedCar = null;
            RefreshVisual(false);
        }

        public void SetHighlight(bool readyToSnap)
        {
            RefreshVisual(readyToSnap);
        }

        private void RefreshVisual(bool readyToSnap)
        {
            if (highlightRenderer == null) return;
            if (IsOccupied)
            {
                highlightRenderer.color = occupiedColor;
                highlightRenderer.enabled = false;
                return;
            }

            Color target = readyToSnap ? readyColor : idleColor;
            highlightRenderer.color = target;
            highlightRenderer.enabled = readyToSnap || target.a > 0.001f;
        }
    }
}
