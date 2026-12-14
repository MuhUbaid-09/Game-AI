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
        private const float MinSteerSpeed = 0.35f;          // Must genuinely be rolling (> 35 px/s) to steer
        private const float MinTurningRadius = 0.72f;       // Nimble ~0.72 u turning radius for tighter parking aisles
        private const float HighSpeedUndersteerStart = 3.0f;
        private const float HighSpeedMinTurnFactor = 0.78f;

        [SerializeField] private CarDataSO carData;
        [SerializeField] private GameInputReader inputReader;
        [SerializeField] private EconomyManager economyManager;

        private Rigidbody2D _rb;
        private bool _driverInputEnabled;
        private bool _isAutoSnapping;
        private float _rainFrictionPenalty;

        public float CurrentSpeed => _rb != null ? _rb.linearVelocity.magnitude : 0f;
        public bool IsDrifting { get; private set; }
        public bool IsBraking { get; private set; }
        public CarDataSO CarData => carData;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.mass = 30f; // Heavy car mass so a running Player (mass = 1) can never fling a car
            _rb.linearDamping = 0.45f;
            _rb.angularDamping = 8f;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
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
                IsBraking = false;
            }
            if (!enabled)
            {
                GameEvents.RaiseVehicleAudioUpdated(false, 0f, false, carData != null ? carData.carType : CarType.CityCar);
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

        /// <summary>
        /// Ackermann-style turn rate (deg/s): strictly proportional to distance rolled (omega = v / R_min),
        /// zero when stopped or creeping below MinSteerSpeed, and softened by understeer at high speed.
        /// </summary>
        public float ComputeEffectiveTurnRate(float forwardSpeed, bool handbrake)
        {
            if (carData == null) return 0f;

            float absForward = Mathf.Abs(forwardSpeed);
            if (absForward <= MinSteerSpeed) return 0f;

            float handlingBonus = economyManager != null ? economyManager.Progress.GetHandlingBonusRatio() : 0f;
            float effectiveRadius = MinTurningRadius / (1f + handlingBonus * 0.40f);
            if (handbrake) effectiveRadius *= 0.80f;

            // Physical Ackermann angular velocity: deg/s = (v / R) * Rad2Deg
            float ackermannDegPerSec = (absForward / effectiveRadius) * Mathf.Rad2Deg;

            // High-speed understeer: wider turning radius when driving fast
            float understeer = Mathf.Lerp(
                1.0f,
                HighSpeedMinTurnFactor,
                Mathf.InverseLerp(HighSpeedUndersteerStart, carData.maxForwardSpeed, absForward));

            float maxSteerCap = carData.turnSpeedDeg * (1f + handlingBonus * 0.35f) * (handbrake ? 1.25f : 1.0f);
            return Mathf.Min(ackermannDegPerSec * understeer, maxSteerCap * understeer);
        }

        private IEnumerator AutoSnapCoroutine(Vector2 targetPos, float targetRotZ, float duration, Action onComplete)
        {
            _isAutoSnapping = true;
            _driverInputEnabled = false;
            IsDrifting = false;
            IsBraking = false;
            GameEvents.RaiseVehicleAudioUpdated(false, 0f, false, carData != null ? carData.carType : CarType.CityCar);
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
                IsBraking = false;
                ApplyVelocityDecomposition(false, 0f);
                return;
            }

            _rb.angularVelocity = 0f;

            Vector2 move = inputReader.MoveInput;
            float throttle = move.y;
            float steer = move.x;
            bool handbrake = inputReader.IsSprintHeld;

            Vector2 forwardDir = transform.up;
            Vector2 rightDir = transform.right;
            float forwardSpeed = Vector2.Dot(_rb.linearVelocity, forwardDir);
            float rightSpeed = Vector2.Dot(_rb.linearVelocity, rightDir);

            bool hasThrottle = Mathf.Abs(throttle) > 0.05f;
            float speedMult = economyManager != null ? economyManager.Progress.GetCarSpeedMultiplier() : 1f;
            float maxFwd = carData.maxForwardSpeed * speedMult;
            float maxRev = carData.maxReverseSpeed * speedMult;
            float accelRate = carData.acceleration * speedMult;

            if (throttle > 0.05f)
            {
                float accel = forwardSpeed < -0.05f ? carData.brakeDeceleration : accelRate;
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, maxFwd * throttle, accel * Time.fixedDeltaTime);
                IsBraking = forwardSpeed < -0.05f;
            }
            else if (throttle < -0.05f)
            {
                float accel = forwardSpeed > 0.05f ? carData.brakeDeceleration : accelRate * 0.90f;
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, maxRev * throttle, accel * Time.fixedDeltaTime);
                IsBraking = true;
            }
            else
            {
                IsBraking = handbrake && Mathf.Abs(forwardSpeed) > 0.1f;
                float coastDecel = handbrake ? carData.brakeDeceleration * 1.25f : accelRate * 0.80f;
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, coastDecel * Time.fixedDeltaTime);
            }

            _rb.linearVelocity = forwardDir * forwardSpeed + rightDir * rightSpeed;

            // Only steer when genuinely rolling; if gas is not held, require slightly more momentum (> 0.55 u/s) so creeping stops stay straight
            float minRequiredSpeed = hasThrottle ? MinSteerSpeed : 0.55f;
            if (Mathf.Abs(steer) > 0.01f && Mathf.Abs(forwardSpeed) > minRequiredSpeed)
            {
                float turnRate = ComputeEffectiveTurnRate(forwardSpeed, handbrake);
                float dirSign = forwardSpeed >= 0f ? 1f : -1f;
                float deltaAngle = -steer * dirSign * turnRate * Time.fixedDeltaTime;
                _rb.MoveRotation(_rb.rotation + deltaAngle);
            }

            ApplyVelocityDecomposition(handbrake, _rainFrictionPenalty);

            float speedRatio = Mathf.Clamp01(CurrentSpeed / Mathf.Max(0.1f, carData.maxForwardSpeed));
            GameEvents.RaiseVehicleAudioUpdated(true, speedRatio, IsDrifting, carData.carType);
        }

        private void ApplyVelocityDecomposition(bool handbrake, float rainPenalty)
        {
            Vector2 forwardVel = transform.up * Vector2.Dot(_rb.linearVelocity, transform.up);
            Vector2 rightVel = transform.right * Vector2.Dot(_rb.linearVelocity, transform.right);

            float handlingBonus = economyManager != null ? economyManager.Progress.GetHandlingBonusRatio() : 0f;
            float effectiveRain = Mathf.Max(0f, rainPenalty - handlingBonus * 0.35f);
            float targetDrift = handbrake ? carData.handbrakeDriftFactor : carData.baseDriftFactor;
            targetDrift = Mathf.Clamp(targetDrift + effectiveRain - handlingBonus * 0.15f, 0.05f, 0.97f);

            float lateralRetention = Mathf.Pow(targetDrift, Time.fixedDeltaTime * 50f);
            _rb.linearVelocity = forwardVel + rightVel * lateralRetention;
            IsDrifting = _driverInputEnabled &&
                         ((handbrake && rightVel.magnitude > 0.45f) || rightVel.magnitude > 1.15f) &&
                         _rb.linearVelocity.magnitude > 1.2f;
        }
    }
}
