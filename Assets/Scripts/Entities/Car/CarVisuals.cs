using UnityEngine;
using ValetNgebut.Data;

namespace ValetNgebut.Entities
{
    [RequireComponent(typeof(CarStateMachine))]
    [RequireComponent(typeof(CarPhysics2D))]
    public class CarVisuals : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private GameObject hazardLightsObj;
        [SerializeField] private GameObject headlightsObj;
        [SerializeField] private GameObject roofTargetArrowObj;
        [SerializeField] private TrailRenderer[] skidTrails;

        private CarStateMachine _state;
        private CarPhysics2D _physics;
        private CarDamageHandler _damage;
        private float _blinkTimer;

        private void Awake()
        {
            _state = GetComponent<CarStateMachine>();
            _physics = GetComponent<CarPhysics2D>();
            _damage = GetComponent<CarDamageHandler>();
            if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void OnEnable()
        {
            if (_state != null) _state.OnStateChanged += HandleStateChanged;
        }

        private void OnDisable()
        {
            if (_state != null) _state.OnStateChanged -= HandleStateChanged;
        }

        public void Configure(SpriteRenderer body, GameObject hazard, GameObject headlights, GameObject roofArrow, TrailRenderer[] trails)
        {
            bodyRenderer = body;
            hazardLightsObj = hazard;
            headlightsObj = headlights;
            roofTargetArrowObj = roofArrow;
            skidTrails = trails;
            ApplyColor();
        }

        public void ApplyColor()
        {
            if (bodyRenderer != null && _state != null)
            {
                if (_state.CarData != null && _state.CarData.carSprite != null)
                    bodyRenderer.sprite = _state.CarData.carSprite;
                bodyRenderer.color = _state.CarColor;
            }
        }

        private void Update()
        {
            if (_state == null) return;

            if (hazardLightsObj != null)
            {
                if (_state.CurrentState == CarState.WaitingDropOff)
                {
                    _blinkTimer += Time.deltaTime * 4f;
                    hazardLightsObj.SetActive(Mathf.FloorToInt(_blinkTimer) % 2 == 0);
                }
                else if (_physics != null && _physics.IsBraking &&
                         (_state.CurrentState == CarState.DrivenToPark || _state.CurrentState == CarState.DrivenToPickUp))
                {
                    hazardLightsObj.SetActive(true);
                }
                else
                {
                    hazardLightsObj.SetActive(false);
                }
            }

            if (roofTargetArrowObj != null && roofTargetArrowObj.activeSelf)
            {
                float bob = Mathf.Sin(Time.time * 6f) * 0.08f;
                roofTargetArrowObj.transform.localPosition = new Vector3(0f, bob, 0f);
            }

            if (skidTrails != null && _physics != null)
            {
                bool emit = _physics.IsDrifting;
                for (int i = 0; i < skidTrails.Length; i++)
                {
                    if (skidTrails[i] != null)
                        skidTrails[i].emitting = emit;
                }
            }

            if (bodyRenderer != null && _state != null)
            {
                Color c = _state.CarColor;
                if (_damage != null && _damage.IsCollisionImmune)
                    c.a = Mathf.Lerp(0.55f, 1.0f, 0.5f + 0.5f * Mathf.Sin(Time.time * 24f));
                else
                    c.a = 1f;
                bodyRenderer.color = c;
            }
        }

        private void HandleStateChanged(CarState prev, CarState next)
        {
            ApplyColor();

            if (headlightsObj != null)
            {
                bool driving = next == CarState.DrivenToPark || next == CarState.DrivenToPickUp ||
                               next == CarState.IncomingLobby || next == CarState.Leaving;
                headlightsObj.SetActive(driving);
            }

            if (roofTargetArrowObj != null)
            {
                roofTargetArrowObj.SetActive(next == CarState.RequestedPickUp);
            }
        }
    }
}
