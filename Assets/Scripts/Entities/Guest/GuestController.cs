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
        [SerializeField] private Color normalColor = new Color(0.95f, 0.75f, 0.55f);
        [SerializeField] private Color vipColor = new Color(1f, 0.85f, 0.2f);

        private CarStateMachine _car;
        private CarAutopilot _carAutopilot;
        private EconomyManager _economy;
        private LobbyZone _lobbyZone;

        private float _dropOffDuration = 28f;
        private float _pickUpDuration = 32f;
        private float _maxPatience = 28f;
        private float _remainingPatience = 28f;
        private bool _timerActive;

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
            if (!_timerActive) return;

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
                    if (_car != null)
                        transform.position = _car.transform.position + Vector3.right * 0.45f;
                    ActiveMode = GuestMode.DropOff;
                    _maxPatience = _dropOffDuration;
                    _remainingPatience = _dropOffDuration;
                    _timerActive = true;
                    SetVisualVisible(true);
                    OnWaitingStateChanged?.Invoke(GuestMode.DropOff, true);
                    break;

                case CarState.DrivenToPark:
                case CarState.Parked:
                case CarState.Leaving:
                    _timerActive = false;
                    SetVisualVisible(false);
                    OnWaitingStateChanged?.Invoke(ActiveMode, false);
                    if (next == CarState.Leaving)
                        Destroy(gameObject);
                    break;
            }
        }

        private void HandlePickUpRequested(Transform waitPoint)
        {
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
            _timerActive = false;
            SetVisualVisible(false);
            OnWaitingStateChanged?.Invoke(ActiveMode, false);

            _economy?.DeductStar("Tamu Marah (Rage Quit)!", transform.position);
            GameEvents.RaiseGuestRageQuit(ActiveMode, "Patience Expired", transform.position);

            if (_car == null)
            {
                Destroy(gameObject);
                return;
            }

            if (ActiveMode == GuestMode.DropOff)
            {
                if (_lobbyZone != null && _car.ReservedLobbySlotIndex >= 0)
                {
                    _lobbyZone.ReleaseDropOffSlot(_car.ReservedLobbySlotIndex);
                    _car.ReservedLobbySlotIndex = -1;
                }

                _car.TransitionTo(CarState.Leaving);
                if (_carAutopilot != null && _lobbyZone != null && _lobbyZone.ExitPath != null)
                {
                    _carAutopilot.FollowPath(_lobbyZone.ExitPath, null, () => Destroy(_car.gameObject));
                }
                else
                {
                    Destroy(_car.gameObject);
                }
            }
            else
            {
                if (_car.PickUpZone != null && _car.ReservedPickUpQueueIndex >= 0)
                {
                    _car.PickUpZone.ReleaseWaitPoint(_car.ReservedPickUpQueueIndex);
                    _car.ReservedPickUpQueueIndex = -1;
                }
                _car.TransitionTo(CarState.AbandonedLocked);
            }

            Destroy(gameObject);
        }

        private void SetVisualVisible(bool visible)
        {
            if (spriteRenderer != null)
                spriteRenderer.enabled = visible;
        }
    }
}
