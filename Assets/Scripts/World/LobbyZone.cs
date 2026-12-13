using UnityEngine;
using ValetNgebut.Core;

namespace ValetNgebut.World
{
    public class LobbyZone : MonoBehaviour
    {
        [Header("Drop-Off Queue (3 Red Carpet Slots)")]
        [SerializeField] private Transform[] dropOffSlots;
        [SerializeField] private Transform overflowWaitPoint;

        [Header("Paths")]
        [SerializeField] private WaypointPath entryPath;
        [SerializeField] private WaypointPath exitPath;

        private bool[] _slotOccupied;

        public bool IsOverflowActive { get; private set; }
        public WaypointPath EntryPath => entryPath;
        public WaypointPath ExitPath => exitPath;
        public Transform OverflowWaitPoint => overflowWaitPoint;
        public int SlotCount => dropOffSlots != null ? dropOffSlots.Length : 0;

        private void Awake()
        {
            EnsureAllocated();
        }

        public void Configure(Transform[] slots, Transform overflowPoint, WaypointPath entry, WaypointPath exit)
        {
            dropOffSlots = slots;
            overflowWaitPoint = overflowPoint;
            entryPath = entry;
            exitPath = exit;
            EnsureAllocated();
        }

        public bool HasFreeSlot()
        {
            EnsureAllocated();
            for (int i = 0; i < _slotOccupied.Length; i++)
            {
                if (!_slotOccupied[i]) return true;
            }
            return false;
        }

        public int ReserveDropOffSlot(out Transform targetSlot)
        {
            EnsureAllocated();
            for (int i = 0; i < _slotOccupied.Length; i++)
            {
                if (!_slotOccupied[i])
                {
                    _slotOccupied[i] = true;
                    targetSlot = dropOffSlots[i];
                    return i;
                }
            }

            targetSlot = null;
            return -1;
        }

        public void ReleaseDropOffSlot(int slotIndex)
        {
            EnsureAllocated();
            if (slotIndex < 0 || slotIndex >= _slotOccupied.Length) return;
            _slotOccupied[slotIndex] = false;
        }

        public void SetOverflowWaiting(bool waiting)
        {
            if (IsOverflowActive == waiting) return;
            IsOverflowActive = waiting;
            GameEvents.RaiseLobbyOverflowChanged(waiting);
        }

        private void EnsureAllocated()
        {
            int count = dropOffSlots != null ? dropOffSlots.Length : 0;
            if (_slotOccupied == null || _slotOccupied.Length != count)
            {
                _slotOccupied = new bool[count];
            }
        }
    }
}
