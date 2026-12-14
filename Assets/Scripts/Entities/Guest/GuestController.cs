using System;
using UnityEngine;
using ValetNgebut.Core;
using ValetNgebut.Data;
using ValetNgebut.World;

namespace ValetNgebut.Entities
{
    public class GuestController : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Collider2D guestCollider;
        [SerializeField] private Animator animator;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color vipColor = Color.white;
        [SerializeField] private float dropOffSidewalkOffset = 0.72f;

        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        private Vector3 _lastAnimPos;

        private CarStateMachine _car;
        private CarAutopilot _carAutopilot;
        private EconomyManager _economy;
        private LobbyZone _lobbyZone;

        private float _dropOffDuration = 28f;
        private float _pickUpDuration = 32f;
        private float _maxPatience = 28f;
        private float _remainingPatience = 28f;
        private bool _timerActive;
        private bool _isInsideCar;
        private bool _waitingForCarAfterRageQuit;
        private bool _isDrivingToRageQuitGuest;

        public GuestMode ActiveMode { get; private set; } = GuestMode.DropOff;
        public GuestType GuestType => _car != null ? _car.GuestType : GuestType.Normal;
        public Color CarColor => _car != null ? _car.CarColor : Color.white;
        public bool IsWaitingActive => _timerActive;
        public float NormalizedPatience => _maxPatience > 0f ? Mathf.Clamp01(_remainingPatience / _maxPatience) : 1f;
        public bool IsLobbyOverflowPenaltyActive => ActiveMode == GuestMode.DropOff && _lobbyZone != null && _lobbyZone.IsOverflowActive;

        public event Action<GuestMode, bool> OnWaitingStateChanged;
        public event Action<float, bool> OnPatienceUpdated;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (guestCollider == null) guestCollider = GetComponent<Collider2D>();
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            _lastAnimPos = transform.position;
        }

        private void OnDestroy()
        {
            if (_car != null)
            {
                _car.OnStateChanged -= HandleCarStateChanged;
                _car.OnPickUpRequested -= HandlePickUpRequested;
            }
        }

        public void Initialize(CarStateMachine car, EconomyManager economy, LobbyZone lobby, float dropOffSec, float pickUpSec)
        {
            _car = car;
            _carAutopilot = car != null ? car.GetComponent<CarAutopilot>() : null;
            _economy = economy;
            _lobbyZone = lobby;
            _dropOffDuration = dropOffSec;
            _pickUpDuration = pickUpSec;

            if (spriteRenderer != null)
                spriteRenderer.color = GuestType == GuestType.VIP ? vipColor : normalColor;

            SetVisualVisible(false);

            if (_car != null)
            {
                _car.OnStateChanged += HandleCarStateChanged;
                _car.OnPickUpRequested += HandlePickUpRequested;
            }
        }

        public void StartPatienceForTest(GuestMode mode, float duration)
        {
            ActiveMode = mode;
            _maxPatience = duration;
            _remainingPatience = duration;
            _timerActive = true;
            SetVisualVisible(true);
            OnWaitingStateChanged?.Invoke(mode, true);
        }

        private void Update()
        {
            if (_waitingForCarAfterRageQuit)
            {
                if (_car == null)
                {
                    Destroy(gameObject);
                }
                return;
            }

            if (!_timerActive) return;

            if (ActiveMode == GuestMode.DropOff && _car != null)
            {
                bool carMovingInQueue = _carAutopilot != null && _carAutopilot.IsActive;
                if (carMovingInQueue)
                {
                    if (!_isInsideCar)
                    {
                        _isInsideCar = true;
                        SetVisualVisible(false);
                    }
                    transform.position = _car.transform.position;
                    _lastAnimPos = transform.position;
                    if (animator != null) animator.SetBool(IsMovingHash, false);
                }
                else
                {
                    Vector3 standPos = GetDropOffStandPosition();
                    if (_isInsideCar)
                    {
                        _isInsideCar = false;
                        transform.position = standPos;
                        _lastAnimPos = standPos;
                        SetVisualVisible(true);
                    }
                    else
                    {
                        transform.position = standPos;
                    }
                }
            }

            if (animator != null && !_isInsideCar)
            {
                Vector3 delta = transform.position - _lastAnimPos;
                bool isMoving = Time.deltaTime > 0f && (delta.sqrMagnitude / (Time.deltaTime * Time.deltaTime)) > 0.04f;
                animator.SetBool(IsMovingHash, isMoving);
                _lastAnimPos = transform.position;
            }

            float moodMult = _economy != null ? _economy.Progress.GetMoodDrainMultiplier() : 1f;
            float overflowMult = 1f;
            if (ActiveMode == GuestMode.DropOff && _lobbyZone != null && _lobbyZone.IsOverflowActive)
            {
                overflowMult = _economy != null && _economy.Config != null ? _economy.Config.lobbyFullTimerMultiplier : 1.5f;
            }

            _remainingPatience = Mathf.Max(0f, _remainingPatience - Time.deltaTime * moodMult * overflowMult);
            OnPatienceUpdated?.Invoke(NormalizedPatience, overflowMult > 1.01f);

            if (_remainingPatience <= 0f)
            {
                TriggerRageQuit();
            }
        }

        private void HandleCarStateChanged(CarState prev, CarState next)
        {
            switch (next)
            {
                case CarState.WaitingDropOff:
                    _isInsideCar = _carAutopilot != null && _carAutopilot.IsActive;
                    if (_car != null)
                    {
                        transform.position = _isInsideCar
                            ? _car.transform.position
                            : GetDropOffStandPosition();
                        _lastAnimPos = transform.position;
                    }
                    ActiveMode = GuestMode.DropOff;
                    _maxPatience = _dropOffDuration;
                    _remainingPatience = _dropOffDuration;
                    _timerActive = true;
                    SetVisualVisible(!_isInsideCar);
                    OnWaitingStateChanged?.Invoke(GuestMode.DropOff, true);
                    break;

                case CarState.DrivenToPark:
                case CarState.Parked:
                case CarState.Leaving:
                    if (_isDrivingToRageQuitGuest)
                        break;
                    _isInsideCar = false;
                    _timerActive = false;
                    SetVisualVisible(false);
                    OnWaitingStateChanged?.Invoke(ActiveMode, false);
                    if (next == CarState.Leaving)
                    {
                        if (_waitingForCarAfterRageQuit)
                            ReleasePickUpWaitPointIfReserved();
                        Destroy(gameObject);
                    }
                    break;
            }
        }

        private void HandlePickUpRequested(Transform waitPoint)
        {
            _isInsideCar = false;
            if (waitPoint != null)
                transform.position = waitPoint.position;

            ActiveMode = GuestMode.PickUp;
            _maxPatience = _pickUpDuration;
            _remainingPatience = _pickUpDuration;
            _timerActive = true;
            SetVisualVisible(true);
            OnWaitingStateChanged?.Invoke(GuestMode.PickUp, true);
        }

        private void TriggerRageQuit()
        {
            _isInsideCar = false;
            _timerActive = false;
            OnWaitingStateChanged?.Invoke(ActiveMode, false);

            _economy?.DeductStar("Tamu Marah (Rage Quit)!", transform.position);
            GameEvents.RaiseGuestRageQuit(ActiveMode, "Patience Expired", transform.position);

            if (_car == null)
            {
                SetVisualVisible(false);
                Destroy(gameObject);
                return;
            }

            if (ActiveMode == GuestMode.DropOff)
            {
                SetVisualVisible(false);
                if (_lobbyZone != null && _car.ReservedLobbySlotIndex >= 0)
                {
                    _lobbyZone.BeginDepartFromSlot(_car.ReservedLobbySlotIndex, _car.transform);
                    _car.ReservedLobbySlotIndex = -1;
                }

                _car.TransitionTo(CarState.Leaving);
                if (_carAutopilot != null && _lobbyZone != null && _lobbyZone.ExitPath != null)
                {
                    _carAutopilot.FollowExitWithOvertake(_lobbyZone.ExitPath, () => Destroy(_car.gameObject));
                }
                else
                {
                    Destroy(_car.gameObject);
                }
                Destroy(gameObject);
            }
            else
            {
                // Pick-Up rage-quit: guest stays visible waiting for their car before leaving
                _waitingForCarAfterRageQuit = true;
                SetVisualVisible(true);
                if (spriteRenderer != null)
                    spriteRenderer.color = new Color(1f, 0.45f, 0.45f, 1f);

                if (_car.CurrentState == CarState.DrivenToPickUp)
                {
                    _car.TransitionTo(CarState.AbandonedLocked);
                }
                else
                {
                    if (_car.AssignedSlot != null)
                    {
                        _car.AssignedSlot.Release();
                        _car.AssignedSlot = null;
                    }

                    if (_carAutopilot != null)
                    {
                        _isDrivingToRageQuitGuest = true;
                        _car.TransitionTo(CarState.Leaving);
                        var exitPath = _car.PickUpZone != null ? _car.PickUpZone.ExitPath : null;
                        _carAutopilot.FollowParkingLotToGuestAndExit(
                            transform.position,
                            exitPath,
                            onArrivedAtGuest: () =>
                            {
                                _isDrivingToRageQuitGuest = false;
                                ReleasePickUpWaitPointIfReserved();
                                if (this != null && gameObject != null)
                                    Destroy(gameObject);
                            },
                            onCompleted: () =>
                            {
                                if (_car != null)
                                    Destroy(_car.gameObject);
                            });
                    }
                    else
                    {
                        _car.TransitionTo(CarState.Leaving);
                        ReleasePickUpWaitPointIfReserved();
                        Destroy(_car.gameObject);
                        Destroy(gameObject);
                    }
                }
            }
        }

        private void ReleasePickUpWaitPointIfReserved()
        {
            if (_car != null && _car.PickUpZone != null && _car.ReservedPickUpQueueIndex >= 0)
            {
                _car.PickUpZone.ReleaseWaitPoint(_car.ReservedPickUpQueueIndex);
                _car.ReservedPickUpQueueIndex = -1;
            }
        }

        private Vector3 GetDropOffStandPosition()
        {
            return _car.transform.position + _car.transform.right * dropOffSidewalkOffset;
        }

        private void SetVisualVisible(bool visible)
        {
            if (spriteRenderer != null)
                spriteRenderer.enabled = visible;
            if (guestCollider != null)
            {
                if (visible)
                    NudgeOverlappingPlayerClear();
                guestCollider.enabled = visible;
            }
        }

        private void NudgeOverlappingPlayerClear()
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer < 0) return;

            Collider2D hit = Physics2D.OverlapCircle(transform.position, 0.29f, 1 << playerLayer);
            if (hit == null || hit.isTrigger) return;

            Vector2[] offsets =
            {
                new Vector2(-0.34f, 0f),
                new Vector2(0f, -0.34f),
                new Vector2(0f, 0.34f),
                new Vector2(0.34f, 0f)
            };

            int wallLayer = LayerMask.NameToLayer("WallPillar");
            int blockMask = wallLayer >= 0 ? (1 << wallLayer) : 0;

            Vector2 chosen = (Vector2)transform.position + offsets[0];
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector2 candidate = (Vector2)transform.position + offsets[i];
                if (blockMask == 0 || Physics2D.OverlapCircle(candidate, 0.14f, blockMask) == null)
                {
                    chosen = candidate;
                    break;
                }
            }

            if (hit.attachedRigidbody != null)
            {
                hit.attachedRigidbody.position = chosen;
            }
            hit.transform.position = chosen;
        }
    }
}
