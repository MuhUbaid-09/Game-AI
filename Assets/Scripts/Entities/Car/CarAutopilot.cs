using System;
using UnityEngine;
using ValetNgebut.World;

namespace ValetNgebut.Entities
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class CarAutopilot : MonoBehaviour
    {
        [SerializeField] private float autopilotSpeed = 2.8f;
        [SerializeField] private float waypointReachRadius = 0.22f;
        [SerializeField] private float turnLerpSpeed = 8f;

        private Rigidbody2D _rb;
        private WaypointPath _path;
        private Transform _finalTarget;
        private int _currentIndex;
        private bool _isActive;
        private Action _onCompleted;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
        }

        public void FollowPath(WaypointPath path, Transform finalTarget, Action onCompleted)
        {
            _path = path;
            _finalTarget = finalTarget;
            _currentIndex = 0;
            _onCompleted = onCompleted;
            _isActive = true;
            if (_rb != null) _rb.bodyType = RigidbodyType2D.Kinematic;
        }

        public void StopAutopilot()
        {
            _isActive = false;
            _onCompleted = null;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
        }

        private void FixedUpdate()
        {
            if (!_isActive || _rb == null) return;

            if (!TryGetCurrentDestination(out Vector2 dest))
            {
                _isActive = false;
                _rb.linearVelocity = Vector2.zero;
                var cb = _onCompleted;
                _onCompleted = null;
                cb?.Invoke();
                return;
            }

            Vector2 toDest = dest - _rb.position;
            float dist = toDest.magnitude;

            if (dist <= waypointReachRadius)
            {
                AdvanceTarget();
                return;
            }

            Vector2 dir = toDest / dist;
            _rb.MovePosition(_rb.position + dir * (autopilotSpeed * Time.fixedDeltaTime));

            float targetAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            float newAngle = Mathf.LerpAngle(_rb.rotation, targetAngle, turnLerpSpeed * Time.fixedDeltaTime);
            _rb.MoveRotation(newAngle);
        }

        private bool TryGetCurrentDestination(out Vector2 dest)
        {
            if (_path != null && _currentIndex < _path.Count)
            {
                dest = _path.GetPoint(_currentIndex);
                return true;
            }

            if (_finalTarget != null)
            {
                dest = _finalTarget.position;
                return true;
            }

            dest = _rb.position;
            return false;
        }

        private void AdvanceTarget()
        {
            if (_path != null && _currentIndex < _path.Count)
            {
                _currentIndex++;
            }
            else
            {
                _finalTarget = null;
            }
        }
    }
}
