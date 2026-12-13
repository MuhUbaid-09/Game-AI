using System;
using System.Collections;
using UnityEngine;
using ValetNgebut.Core;
using ValetNgebut.Data;
using ValetNgebut.Input;

namespace ValetNgebut.Entities
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class CarPhysics2D : MonoBehaviour
    {
        [SerializeField] private CarDataSO carData;
        [SerializeField] private GameInputReader inputReader;
        [SerializeField] private EconomyManager economyManager;

        private Rigidbody2D _rb;
        private bool _driverInputEnabled;
        private bool _isAutoSnapping;
        private float _rainFrictionPenalty;

        public float CurrentSpeed => _rb != null ? _rb.linearVelocity.magnitude : 0f;
        public bool IsDrifting { get; private set; }
        public CarDataSO CarData => carData;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.linearDamping = 1.6f;
            _rb.angularDamping = 4f;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        private void Start()
        {
            if (inputReader == null) inputReader = FindFirstObjectByType<GameInputReader>();
            if (economyManager == null) economyManager = FindFirstObjectByType<EconomyManager>();
        }

        public void Configure(CarDataSO data, GameInputReader input, EconomyManager economy, float rainPenalty = 0f)
        {
            carData = data;
            inputReader = input;
            economyManager = economy;
            _rainFrictionPenalty = rainPenalty;
        }

        public void SetRainPenalty(float penalty)
        {
            _rainFrictionPenalty = Mathf.Clamp(penalty, 0f, 0.3f);
        }

        public void SetDriverInputEnabled(bool enabled)
        {
            _driverInputEnabled = enabled;
            if (!enabled && !_isAutoSnapping && _rb != null)
            {
                IsDrifting = false;
            }
        }

        public void SetKinematicParked(bool parked)
        {
            if (_rb == null) return;
            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
            _rb.bodyType = parked ? RigidbodyType2D.Kinematic : RigidbodyType2D.Dynamic;
        }

        public Coroutine StartAutoSnap(Vector2 targetPos, float targetRotZ, float duration = 0.15f, Action onComplete = null)
        {
            return StartCoroutine(AutoSnapCoroutine(targetPos, targetRotZ, duration, onComplete));
        }

        private IEnumerator AutoSnapCoroutine(Vector2 targetPos, float targetRotZ, float duration, Action onComplete)
        {
            _isAutoSnapping = true;
            _driverInputEnabled = false;
            IsDrifting = false;
            SetKinematicParked(true);

            Vector2 startPos = _rb.position;
            float startRot = _rb.rotation;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.fixedDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                _rb.MovePosition(Vector2.Lerp(startPos, targetPos, t));
                _rb.MoveRotation(Mathf.LerpAngle(startRot, targetRotZ, t));
                yield return new WaitForFixedUpdate();
            }

            _rb.position = targetPos;
            _rb.rotation = targetRotZ;
            _isAutoSnapping = false;
            onComplete?.Invoke();
        }

        private void FixedUpdate()
        {
            if (_rb == null || carData == null || _isAutoSnapping) return;
            if (!_driverInputEnabled || inputReader == null)
            {
                ApplyVelocityDecomposition(false, 0f);
                return;
            }

            Vector2 move = inputReader.MoveInput;
            float throttle = move.y;
            float steer = move.x;
            bool handbrake = inputReader.IsSprintHeld;

            // Forward acceleration / reverse
            Vector2 forwardDir = transform.up;
            float forwardSpeed = Vector2.Dot(_rb.linearVelocity, forwardDir);

            if (throttle > 0.05f)
            {
                _rb.AddForce(forwardDir * (throttle * carData.acceleration * _rb.mass));
            }
            else if (throttle < -0.05f)
            {
                float accel = forwardSpeed > 0.1f ? carData.brakeDeceleration : carData.acceleration * 0.7f;
                _rb.AddForce(forwardDir * (throttle * accel * _rb.mass));
            }

            // Clamp forward / reverse speed
            forwardSpeed = Vector2.Dot(_rb.linearVelocity, forwardDir);
            float clampedForward = Mathf.Clamp(forwardSpeed, -carData.maxReverseSpeed, carData.maxForwardSpeed);
            if (!Mathf.Approximately(clampedForward, forwardSpeed))
            {
                Vector2 rightVel = transform.right * Vector2.Dot(_rb.linearVelocity, transform.right);
                _rb.linearVelocity = forwardDir * clampedForward + rightVel;
            }

            // Rotation only when moving (> 0.10 u/s = 10 px/s); inverted in reverse
            float speed = _rb.linearVelocity.magnitude;
            if (speed > 0.10f && Mathf.Abs(steer) > 0.01f)
            {
                float handlingBonus = economyManager != null ? economyManager.Progress.GetHandlingBonusRatio() : 0f;
                float turnSpeed = carData.turnSpeedDeg * (1f + handlingBonus * 0.6f);
                float dirSign = forwardSpeed >= -0.05f ? 1f : -1f;
                float deltaAngle = -steer * dirSign * turnSpeed * Time.fixedDeltaTime;
                _rb.MoveRotation(_rb.rotation + deltaAngle);
            }

            ApplyVelocityDecomposition(handbrake, _rainFrictionPenalty);
        }

        private void ApplyVelocityDecomposition(bool handbrake, float rainPenalty)
        {
            Vector2 forwardVel = transform.up * Vector2.Dot(_rb.linearVelocity, transform.up);
            Vector2 rightVel = transform.right * Vector2.Dot(_rb.linearVelocity, transform.right);

            float handlingBonus = economyManager != null ? economyManager.Progress.GetHandlingBonusRatio() : 0f;
            float targetDrift = handbrake ? carData.handbrakeDriftFactor : carData.baseDriftFactor;
            targetDrift = Mathf.Clamp(targetDrift + rainPenalty - handlingBonus * 0.15f, 0.50f, 0.98f);

            _rb.linearVelocity = forwardVel + rightVel * targetDrift;
            IsDrifting = _driverInputEnabled && rightVel.magnitude > 0.65f && _rb.linearVelocity.magnitude > 1.0f;
        }
    }
}
