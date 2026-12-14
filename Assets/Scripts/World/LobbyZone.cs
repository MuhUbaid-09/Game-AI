using System;
using UnityEngine;
using ValetNgebut.Core;

namespace ValetNgebut.World
{
    public class LobbyZone : MonoBehaviour
    {
        private const float DepartClearDistance = 1.05f;

        [Header("Drop-Off Queue (0 = Front/Middle, 1..2 = Behind)")]
        [SerializeField] private Transform[] dropOffSlots;
        [SerializeField] private Transform overflowWaitPoint;

        [Header("Paths")]
        [SerializeField] private WaypointPath entryPath;
        [SerializeField] private WaypointPath exitPath;

        private object[] _slotOccupants;
        private Transform[] _departingCars;

        public bool IsOverflowActive { get; private set; }
        public WaypointPath EntryPath => entryPath;
        public WaypointPath ExitPath => exitPath;
        public Transform OverflowWaitPoint => overflowWaitPoint;
        public int SlotCount => dropOffSlots != null ? dropOffSlots.Length : 0;

        public Transform GetDropOffSlot(int index)
        {
            if (dropOffSlots == null || index < 0 || index >= dropOffSlots.Length) return null;
            return dropOffSlots[index];
        }

        /// <summary>
        /// Fired when a car in the queue advances forward to a newly cleared slot (carObj, newSlotIndex, targetTransform).
        /// </summary>
        public event Action<object, int, Transform> OnCarPromotedInQueue;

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
            for (int i = 0; i < _slotOccupants.Length; i++)
            {
                if (_slotOccupants[i] == null && _departingCars[i] == null)
                    return true;
            }
            return false;
        }

        public int ReserveDropOffSlot(out Transform targetSlot)
        {
            return ReserveDropOffSlot(new object(), out targetSlot);
        }

        public int ReserveDropOffSlot(object carOccupant, out Transform targetSlot)
        {
            EnsureAllocated();
            for (int i = 0; i < _slotOccupants.Length; i++)
            {
                if (_slotOccupants[i] == null && _departingCars[i] == null)
                {
                    _slotOccupants[i] = carOccupant ?? new object();
                    targetSlot = dropOffSlots[i];
                    return i;
                }
            }

            targetSlot = null;
            return -1;
        }

        /// <summary>
        /// Marks a slot as departing; the queue behind it waits until the departing car has physically pulled away.
        /// </summary>
        public void BeginDepartFromSlot(int slotIndex, Transform departingCar)
        {
            EnsureAllocated();
            if (slotIndex < 0 || slotIndex >= _slotOccupants.Length) return;
            _slotOccupants[slotIndex] = null;
            _departingCars[slotIndex] = departingCar;
            CheckDeparturesAndPromote();
        }

        public void ReleaseDropOffSlot(int slotIndex)
        {
            EnsureAllocated();
            if (slotIndex < 0 || slotIndex >= _slotOccupants.Length) return;
            _slotOccupants[slotIndex] = null;
            _departingCars[slotIndex] = null;
            PromoteQueue();
        }

        public void ResetQueue()
        {
            EnsureAllocated();
            for (int i = 0; i < _slotOccupants.Length; i++)
            {
                _slotOccupants[i] = null;
                _departingCars[i] = null;
            }
            SetOverflowWaiting(false);
        }

        public void SetOverflowWaiting(bool waiting)
        {
            if (IsOverflowActive == waiting) return;
            IsOverflowActive = waiting;
            GameEvents.RaiseLobbyOverflowChanged(waiting);
        }

        private void Update()
        {
            CheckDeparturesAndPromote();
        }

        private void CheckDeparturesAndPromote()
        {
            if (_departingCars == null) return;
            bool anyCleared = false;

            for (int i = 0; i < _departingCars.Length; i++)
            {
                Transform car = _departingCars[i];
                if (car == null) continue;

                // Wait until departing car has actually pulled clear of the slot before advancing cars behind
                if (dropOffSlots == null || i >= dropOffSlots.Length || dropOffSlots[i] == null ||
                    Vector2.Distance(car.position, dropOffSlots[i].position) > DepartClearDistance)
                {
                    _departingCars[i] = null;
                    anyCleared = true;
                }
            }

            if (anyCleared)
            {
                PromoteQueue();
            }
        }

        private void PromoteQueue()
        {
            if (_slotOccupants == null || dropOffSlots == null) return;

            for (int target = 0; target < _slotOccupants.Length - 1; target++)
            {
                if (_slotOccupants[target] != null || _departingCars[target] != null)
                    continue;

                // Find the next occupied slot behind `target`
                for (int src = target + 1; src < _slotOccupants.Length; src++)
                {
                    if (_slotOccupants[src] != null)
                    {
                        object carObj = _slotOccupants[src];
                        _slotOccupants[src] = null;
                        _slotOccupants[target] = carObj;
                        OnCarPromotedInQueue?.Invoke(carObj, target, dropOffSlots[target]);
                        break;
                    }
                    if (_departingCars[src] != null)
                    {
                        break; // Don't jump ahead of a car that is still departing in between
                    }
                }
            }
        }

        private void EnsureAllocated()
        {
            int count = dropOffSlots != null ? dropOffSlots.Length : 0;
            if (_slotOccupants == null || _slotOccupants.Length != count)
            {
                _slotOccupants = new object[count];
                _departingCars = new Transform[count];
            }
        }
    }
}
