using System.Collections.Generic;
using UnityEngine;

namespace ValetNgebut.World
{
    public class PickUpZone : MonoBehaviour
    {
        [SerializeField] private Transform[] queueWaitPoints;
        [SerializeField] private WaypointPath exitPath;

        private bool[] _queueOccupied;
        private readonly HashSet<Collider2D> _carsInHandoverZone = new HashSet<Collider2D>();

        public WaypointPath ExitPath => exitPath;
        public int QueueCapacity => queueWaitPoints != null ? queueWaitPoints.Length : 0;

        private void Awake()
        {
            EnsureAllocated();
        }

        public void Configure(Transform[] waitPoints, WaypointPath exit)
        {
            queueWaitPoints = waitPoints;
            exitPath = exit;
            EnsureAllocated();
        }

        public bool TryReserveWaitPoint(out int index, out Transform point)
        {
            EnsureAllocated();
            for (int i = 0; i < _queueOccupied.Length; i++)
            {
                if (!_queueOccupied[i])
                {
                    _queueOccupied[i] = true;
                    index = i;
                    point = queueWaitPoints[i];
                    return true;
                }
            }

            index = -1;
            point = null;
            return false;
        }

        public void ReleaseWaitPoint(int index)
        {
            EnsureAllocated();
            if (index < 0 || index >= _queueOccupied.Length) return;
            _queueOccupied[index] = false;
        }

        public void ResetQueue()
        {
            EnsureAllocated();
            for (int i = 0; i < _queueOccupied.Length; i++)
                _queueOccupied[i] = false;
            _carsInHandoverZone.Clear();
        }

        public bool IsCarInHandoverZone(Collider2D carBodyCollider)
        {
            if (carBodyCollider == null) return false;
            return _carsInHandoverZone.Contains(carBodyCollider);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            _carsInHandoverZone.Add(other);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            _carsInHandoverZone.Remove(other);
        }

        private void EnsureAllocated()
        {
            int count = queueWaitPoints != null ? queueWaitPoints.Length : 0;
            if (_queueOccupied == null || _queueOccupied.Length != count)
            {
                _queueOccupied = new bool[count];
            }
        }
    }
}
