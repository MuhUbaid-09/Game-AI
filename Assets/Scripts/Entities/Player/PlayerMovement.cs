using UnityEngine;
using ValetNgebut.Core;
using ValetNgebut.Input;

namespace ValetNgebut.Entities
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMovement : MonoBehaviour
    {
        [Header("On-Foot Speeds (World Units/sec at 100 PPU)")]
        [SerializeField] private float baseWalkSpeed = 3.2f;
        [SerializeField] private float sprintMultiplier = 1.55f;

        [Header("Dependencies")]
        [SerializeField] private GameInputReader inputReader;
        [SerializeField] private EconomyManager economyManager;

        private Rigidbody2D _rb;
        private bool _controlEnabled = true;
        private float _knockbackTimer;
        private Vector2 _knockbackVelocity;

        public Vector2 CurrentVelocity => _rb != null ? _rb.linearVelocity : Vector2.zero;
        public Vector2 DesiredMoveInput => (_controlEnabled && inputReader != null) ? inputReader.MoveInput : Vector2.zero;
        public bool IsSprinting { get; private set; }
        public bool ControlEnabled => _controlEnabled;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        private void Start()
        {
            if (inputReader == null) inputReader = FindFirstObjectByType<GameInputReader>();
            if (economyManager == null) economyManager = FindFirstObjectByType<EconomyManager>();
            GameEvents.RaiseCameraTargetChanged(transform, _rb);
        }

        public void Configure(GameInputReader input, EconomyManager economy)
        {
            inputReader = input;
            economyManager = economy;
        }

        public void SetControlEnabled(bool enabled)
        {
            _controlEnabled = enabled;
            if (!enabled && _rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
                IsSprinting = false;
            }
        }

        public void ApplyKnockback(Vector2 velocity, float duration)
        {
            _knockbackVelocity = velocity;
            _knockbackTimer = Mathf.Max(_knockbackTimer, duration);
        }

        private void FixedUpdate()
        {
            if (_rb == null) return;

            if (_knockbackTimer > 0f)
            {
                _knockbackTimer -= Time.fixedDeltaTime;
                _rb.linearVelocity = _knockbackVelocity;
                _knockbackVelocity = Vector2.Lerp(_knockbackVelocity, Vector2.zero, Time.fixedDeltaTime * 8f);
                IsSprinting = false;
                return;
            }

            if (!_controlEnabled || inputReader == null)
            {
                _rb.linearVelocity = Vector2.zero;
                IsSprinting = false;
                return;
            }

            Vector2 move = inputReader.MoveInput;
            if (move.sqrMagnitude > 1f)
                move.Normalize();

            float upgradeMult = economyManager != null ? economyManager.Progress.GetSpeedMultiplier() : 1f;
            bool wantsSprint = inputReader.IsSprintHeld && move.sqrMagnitude > 0.01f;
            IsSprinting = wantsSprint;

            float speed = baseWalkSpeed * upgradeMult * (wantsSprint ? sprintMultiplier : 1f);
            _rb.linearVelocity = move * speed;
        }
    }
}
