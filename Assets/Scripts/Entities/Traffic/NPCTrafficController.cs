using UnityEngine;
using ValetNgebut.Core;
using ValetNgebut.Data;
using ValetNgebut.World;

namespace ValetNgebut.Entities
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class NPCTrafficController : MonoBehaviour
    {
        private const float GlobalStarLossCooldownSec = 3.5f;
        private static float s_lastGlobalStarLossTime = -999f;

        [Header("Traffic Movement (World Units/sec at 100 PPU)")]
        [SerializeField] private float cruiseSpeed = 2.5f;
        [SerializeField] private float rayDistance = 0.85f;
        [SerializeField] private float angryBlockThresholdSec = 5.0f;
        [SerializeField] private float honkIntervalSec = 1.8f;
        [SerializeField] private float playerKnockbackSpeed = 4.2f;

        private Rigidbody2D _rb;
        private Collider2D _selfCollider;
        private ArenaBounds _arenaBounds;
        private EconomyManager _economy;

        private Vector2 _moveDirection = Vector2.down;
        private float _laneX;
        private float _blockedByPlayerTimer;
        private float _blockedByNonPlayerTimer;
        private float _honkTimer;
        private bool _angryTriggeredForCurrentBlock;

        public NPCState CurrentState { get; private set; } = NPCState.Cruising;
        public float BlockedByPlayerTimer => _blockedByPlayerTimer;

        public void SetAngryThresholdForTest(float seconds)
        {
            angryBlockThresholdSec = seconds;
        }

        public static void ResetGlobalStarLossCooldown()
        {
            s_lastGlobalStarLossTime = -999f;
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _selfCollider = GetComponent<Collider2D>();
            _rb.gravityScale = 0f;
            _rb.mass = 25f;
            _rb.freezeRotation = true;
        }

        public void Initialize(Vector2 direction, float speed, ArenaBounds bounds, EconomyManager economy)
        {
            _moveDirection = direction.normalized;
            _laneX = transform.position.x;
            cruiseSpeed = speed;
            _arenaBounds = bounds;
            _economy = economy;

            float angle = Mathf.Atan2(_moveDirection.y, _moveDirection.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void FixedUpdate()
        {
            if (_rb == null) return;

            CheckForwardObstruction(out bool blockedByAny, out bool blockedByPlayerCar);

            if (blockedByAny)
            {
                CurrentState = NPCState.Blocked;
                _rb.linearVelocity = Vector2.zero;

                if (blockedByPlayerCar)
                {
                    _blockedByNonPlayerTimer = 0f;
                    _blockedByPlayerTimer += Time.fixedDeltaTime;
                    _honkTimer -= Time.fixedDeltaTime;
                    if (_honkTimer <= 0f)
                    {
                        _honkTimer = honkIntervalSec;
                        GameEvents.RaiseAudioSfx("NPCHonk");
                    }

                    if (_blockedByPlayerTimer > angryBlockThresholdSec && !_angryTriggeredForCurrentBlock)
                    {
                        if (Time.time - s_lastGlobalStarLossTime >= GlobalStarLossCooldownSec)
                        {
                            s_lastGlobalStarLossTime = Time.time;
                            _angryTriggeredForCurrentBlock = true;
                            _economy?.DeductStar("Memblokir Jalan Utama!", transform.position);
                            GameEvents.RaiseNPCAngry(transform.position);
                        }
                    }
                }
                else
                {
                    // If stuck behind another NPC or AI car for too long (> 4s), glide forward to clear road jam
                    _blockedByNonPlayerTimer += Time.fixedDeltaTime;
                    if (_blockedByNonPlayerTimer > 4.0f)
                    {
                        _rb.linearVelocity = _moveDirection * (cruiseSpeed * 0.6f);
                    }
                }
            }
            else
            {
                CurrentState = NPCState.Cruising;
                _blockedByPlayerTimer = 0f;
                _blockedByNonPlayerTimer = 0f;
                _honkTimer = 0f;
                _angryTriggeredForCurrentBlock = false;
                float xCorrection = Mathf.Clamp((_laneX - _rb.position.x) * 3.0f, -1.2f, 1.2f);
                _rb.linearVelocity = new Vector2(xCorrection, _moveDirection.y * cruiseSpeed);
            }

            if (_arenaBounds != null && _arenaBounds.IsOutsideBounds(transform.position, 2.2f))
            {
                Destroy(gameObject);
            }
        }

        private void CheckForwardObstruction(out bool blockedByAny, out bool blockedByPlayerCar)
        {
            blockedByAny = false;
            blockedByPlayerCar = false;

            int playerCarLayer = LayerMask.NameToLayer("PlayerCar");
            int npcCarLayer = LayerMask.NameToLayer("NPCCar");
            int mask = 0;
            if (playerCarLayer >= 0) mask |= (1 << playerCarLayer);
            if (npcCarLayer >= 0) mask |= (1 << npcCarLayer);
            if (mask == 0) mask = ~0;

            Vector2 origin = (Vector2)transform.position + _moveDirection * 0.30f;
            float angle = Mathf.Atan2(_moveDirection.y, _moveDirection.x) * Mathf.Rad2Deg - 90f;
            RaycastHit2D[] hits = Physics2D.BoxCastAll(origin, new Vector2(0.54f, 0.24f), angle, _moveDirection, rayDistance, mask);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hitCol = hits[i].collider;
                if (hitCol == null || hitCol == _selfCollider || hitCol.isTrigger) continue;

                blockedByAny = true;
                var carSm = hitCol.GetComponentInParent<CarStateMachine>();
                if (hitCol.gameObject.layer == playerCarLayer || carSm != null)
                {
                    var autopilot = carSm != null
                        ? carSm.GetComponent<CarAutopilot>()
                        : hitCol.GetComponentInParent<CarAutopilot>();
                    if (autopilot != null && autopilot.IsActive)
                    {
                        // AI guest car entering or leaving cleanly: stop without penalizing player Stars
                        continue;
                    }

                    blockedByPlayerCar = true;
                    return;
                }
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            var playerMove = collision.gameObject.GetComponent<PlayerMovement>();
            if (playerMove != null)
            {
                Vector2 pushDir = ((Vector2)playerMove.transform.position - (Vector2)transform.position).normalized;
                if (pushDir.sqrMagnitude < 0.01f) pushDir = Vector2.right;
                playerMove.ApplyKnockback(pushDir * playerKnockbackSpeed, 0.35f);
                GameEvents.RaiseAudioSfx("CrashLight");
            }
        }
    }
}
