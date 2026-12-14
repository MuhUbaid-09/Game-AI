using System.Collections.Generic;
using UnityEngine;
using ValetNgebut.Core;
using ValetNgebut.Data;
using ValetNgebut.World;

namespace ValetNgebut.Entities
{
    [RequireComponent(typeof(CarStateMachine))]
    [RequireComponent(typeof(CarPhysics2D))]
    public class CarInteraction : MonoBehaviour, IInteractable
    {
        public const float MaxExitSpeed = 0.50f; // 50 px/s at 100 PPU

        [SerializeField] private Transform seatAnchor;
        [SerializeField] private Transform exitOffsetAnchor;
        [SerializeField] private Collider2D bodyCollider;

        private CarStateMachine _state;
        private CarPhysics2D _physics;
        private CarAutopilot _autopilot;
        private CarDamageHandler _damage;
        private Rigidbody2D _rb;
        private EconomyManager _economy;

        private readonly List<ParkingSlot> _overlappingSlots = new List<ParkingSlot>();
        private ParkingSlot _highlightedSlot;

        public Transform Transform => transform;

        private void Awake()
        {
            _state = GetComponent<CarStateMachine>();
            _physics = GetComponent<CarPhysics2D>();
            _autopilot = GetComponent<CarAutopilot>();
            _damage = GetComponent<CarDamageHandler>();
            _rb = GetComponent<Rigidbody2D>();
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
        }

        private void Start()
        {
            _economy = FindFirstObjectByType<EconomyManager>();
        }

        public void Configure(EconomyManager economy, Transform seat, Transform exitOffset, Collider2D solidBodyCollider)
        {
            _economy = economy;
            seatAnchor = seat;
            exitOffsetAnchor = exitOffset;
            bodyCollider = solidBodyCollider;
        }

        private void Update()
        {
            UpdateSlotHighlight();
        }

        public bool CanInteract(PlayerInteractor interactor)
        {
            if (interactor == null || _state == null) return false;

            if (interactor.IsDriving)
            {
                if (!ReferenceEquals(interactor.CurrentVehicle, this)) return false;
                return _physics.CurrentSpeed < MaxExitSpeed;
            }

            var s = _state.CurrentState;
            return s == CarState.WaitingDropOff ||
                   s == CarState.RequestedPickUp ||
                   s == CarState.DrivenToPark ||
                   s == CarState.DrivenToPickUp;
        }

        public string GetPromptText()
        {
            return _state.CurrentState switch
            {
                CarState.WaitingDropOff => "[E] Ambil Kunci",
                CarState.RequestedPickUp => "[E] Masuk Mobil",
                CarState.DrivenToPark => FindBestParkSlot() != null ? "[E] Parkir Mobil" : "[E] Keluar",
                CarState.DrivenToPickUp => IsInPickUpHandover() ? "[E] Serahkan Mobil" : "[E] Keluar",
                _ => "[E]"
            };
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (interactor.IsDriving)
            {
                HandleExitCar(interactor);
            }
            else
            {
                HandleEnterCar(interactor);
            }
        }

        private void HandleEnterCar(PlayerInteractor interactor)
        {
            var s = _state.CurrentState;
            if (s == CarState.WaitingDropOff)
            {
                _autopilot?.StopAutopilot();
                if (_state.LobbyZone != null && _state.ReservedLobbySlotIndex >= 0)
                {
                    _state.LobbyZone.BeginDepartFromSlot(_state.ReservedLobbySlotIndex, transform);
                    _state.ReservedLobbySlotIndex = -1;
                }
                GameEvents.RaiseAudioSfx("KeyPickup");
                _state.TransitionTo(CarState.DrivenToPark);
            }
            else if (s == CarState.RequestedPickUp)
            {
                if (_state.AssignedSlot != null)
                {
                    _state.AssignedSlot.Release();
                    _state.AssignedSlot = null;
                }
                _state.TransitionTo(CarState.DrivenToPickUp);
            }

            interactor.EnterVehicle(seatAnchor != null ? seatAnchor : transform, this, _rb);
            _physics.SetKinematicParked(false);
            _physics.SetDriverInputEnabled(true);
            _damage?.GrantCollisionImmunity(1.0f);
        }

        private void HandleExitCar(PlayerInteractor interactor)
        {
            if (_physics.CurrentSpeed >= MaxExitSpeed) return;

            Vector2 exitPos = FindSafeExitPosition();

            if (_state.CurrentState == CarState.DrivenToPark)
            {
                ParkingSlot slot = FindBestParkSlot();
                if (slot != null)
                {
                    ClearSlotHighlight();
                    _physics.SetDriverInputEnabled(false);
                    _physics.SetKinematicParked(true);
                    interactor.ExitVehicle(exitPos);
                    slot.Occupy(_state);
                    _state.AssignedSlot = slot;
                    _state.TransitionTo(CarState.Parked);
                    _economy?.AwardDropOffTip(_state.GuestType, slot.IsBonusSlot, slot.transform.position);
                    return;
                }
            }
            else if (_state.CurrentState == CarState.DrivenToPickUp && IsInPickUpHandover())
            {
                _physics.SetDriverInputEnabled(false);
                interactor.ExitVehicle(exitPos);

                if (_state.PickUpZone != null && _state.ReservedPickUpQueueIndex >= 0)
                {
                    _state.PickUpZone.ReleaseWaitPoint(_state.ReservedPickUpQueueIndex);
                    _state.ReservedPickUpQueueIndex = -1;
                }

                float hp = _damage != null ? _damage.CurrentHealth : 100f;
                _economy?.AwardPickUpTip(_state.GuestType, hp, transform.position);
                _state.TransitionTo(CarState.Leaving);

                if (_autopilot != null && _state.PickUpZone != null && _state.PickUpZone.ExitPath != null)
                {
                    _autopilot.FollowExitSmart(_state.PickUpZone.ExitPath, () => Destroy(gameObject));
                }
                return;
            }

            _physics.SetDriverInputEnabled(false);
            _physics.SetKinematicParked(true);
            interactor.ExitVehicle(exitPos);

            if (_state.CurrentState == CarState.AbandonedLocked)
            {
                _state.TransitionTo(CarState.Leaving);
                if (_autopilot != null)
                {
                    if (_state.transform.position.x > 1.5f)
                        _autopilot.FollowParkingLotExit(() => Destroy(gameObject));
                    else if (_state.PickUpZone != null && _state.PickUpZone.ExitPath != null)
                        _autopilot.FollowExitSmart(_state.PickUpZone.ExitPath, () => Destroy(gameObject));
                    else
                        Destroy(gameObject);
                }
                else
                {
                    Destroy(gameObject);
                }
            }
        }

        private Vector2 FindSafeExitPosition()
        {
            Vector2 preferred = exitOffsetAnchor != null
                ? (Vector2)exitOffsetAnchor.position
                : (Vector2)transform.position - (Vector2)transform.right * 0.74f;

            Vector2[] candidates =
            {
                preferred,
                (Vector2)transform.position - (Vector2)transform.right * 0.74f,
                (Vector2)transform.position + (Vector2)transform.right * 0.74f,
                (Vector2)transform.position - (Vector2)transform.up * 0.95f,
                (Vector2)transform.position + (Vector2)transform.up * 0.95f
            };

            int wallLayer = LayerMask.NameToLayer("WallPillar");
            int npcLayer = LayerMask.NameToLayer("NPCCar");
            int playerCarLayer = LayerMask.NameToLayer("PlayerCar");
            int guestLayer = LayerMask.NameToLayer("Guest");
            int mask = 0;
            if (wallLayer >= 0) mask |= (1 << wallLayer);
            if (npcLayer >= 0) mask |= (1 << npcLayer);
            if (playerCarLayer >= 0) mask |= (1 << playerCarLayer);
            if (guestLayer >= 0) mask |= (1 << guestLayer);

            if (mask != 0)
            {
                for (int i = 0; i < candidates.Length; i++)
                {
                    var hit = Physics2D.OverlapCircle(candidates[i], 0.16f, mask);
                    if (hit == null || hit == bodyCollider)
                        return candidates[i];
                }
            }

            return preferred;
        }

        private bool IsInPickUpHandover()
        {
            return _state.PickUpZone != null && _state.PickUpZone.IsCarInHandoverZone(bodyCollider);
        }

        private ParkingSlot FindBestParkSlot()
        {
            ParkingSlot best = null;
            float bestDist = float.MaxValue;

            for (int i = _overlappingSlots.Count - 1; i >= 0; i--)
            {
                ParkingSlot slot = _overlappingSlots[i];
                if (slot == null)
                {
                    _overlappingSlots.RemoveAt(i);
                    continue;
                }

                if (slot.CanParkHere(transform.position, transform.eulerAngles.z, _physics.CurrentSpeed))
                {
                    float d = Vector2.Distance(transform.position, slot.transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        best = slot;
                    }
                }
            }

            return best;
        }

        private void UpdateSlotHighlight()
        {
            if (_state.CurrentState != CarState.DrivenToPark)
            {
                ClearSlotHighlight();
                return;
            }

            ParkingSlot ready = FindBestParkSlot();
            if (_highlightedSlot != ready)
            {
                if (_highlightedSlot != null) _highlightedSlot.SetHighlight(false);
                _highlightedSlot = ready;
                if (_highlightedSlot != null) _highlightedSlot.SetHighlight(true);
            }
        }

        private void ClearSlotHighlight()
        {
            if (_highlightedSlot != null)
            {
                _highlightedSlot.SetHighlight(false);
                _highlightedSlot = null;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var slot = other.GetComponent<ParkingSlot>();
            if (slot != null && !_overlappingSlots.Contains(slot))
                _overlappingSlots.Add(slot);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            var slot = other.GetComponent<ParkingSlot>();
            if (slot != null)
                _overlappingSlots.Remove(slot);
        }
    }
}
