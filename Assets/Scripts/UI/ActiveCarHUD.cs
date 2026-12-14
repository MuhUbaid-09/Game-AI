using TMPro;
using UnityEngine;
using ValetNgebut.Core;
using ValetNgebut.Data;
using ValetNgebut.Entities;

namespace ValetNgebut.UI
{
    /// <summary>
    /// Displays the active driven vehicle's type, VIP status, mission cue, and live HP bar in the HUD.
    /// </summary>
    public class ActiveCarHUD : MonoBehaviour
    {
        [SerializeField] private GameObject widgetRoot;
        [SerializeField] private TextMeshProUGUI carTypeText;
        [SerializeField] private TextMeshProUGUI missionText;
        [SerializeField] private GameObject vipTagObject;
        [SerializeField] private UnityEngine.UI.Image hpFillImage;
        [SerializeField] private TextMeshProUGUI hpValueText;

        [Header("HP Colors")]
        [SerializeField] private Color healthyColor = new Color(0.22f, 0.72f, 0.39f, 1f);
        [SerializeField] private Color warningColor = new Color(0.92f, 0.55f, 0.14f, 1f);
        [SerializeField] private Color criticalColor = new Color(0.88f, 0.24f, 0.21f, 1f);

        private PlayerInteractor _interactor;
        private CarStateMachine _currentCarState;
        private CarDamageHandler _currentCarDamage;
        private float _flashTimer;
        private Vector3 _baseScale = Vector3.one;

        public void Configure(
            GameObject root,
            TextMeshProUGUI carType,
            TextMeshProUGUI mission,
            GameObject vipTag,
            UnityEngine.UI.Image hpFill,
            TextMeshProUGUI hpValue)
        {
            widgetRoot = root;
            carTypeText = carType;
            missionText = mission;
            vipTagObject = vipTag;
            hpFillImage = hpFill;
            hpValueText = hpValue;
            if (widgetRoot != null)
                _baseScale = widgetRoot.transform.localScale;
        }

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            TryBindInteractor();
            RefreshVisibility();
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            UnbindInteractor();
            UnbindVehicle();
        }

        private void Update()
        {
            if (_interactor == null)
                TryBindInteractor();

            if (_interactor == null || !_interactor.IsDriving)
            {
                if (widgetRoot != null && widgetRoot.activeSelf)
                    widgetRoot.SetActive(false);
                return;
            }

            Component vehicleComp = _interactor.CurrentVehicle as Component;
            if (vehicleComp == null)
            {
                if (widgetRoot != null && widgetRoot.activeSelf)
                    widgetRoot.SetActive(false);
                return;
            }

            CarStateMachine sm = vehicleComp.GetComponent<CarStateMachine>();
            if (!ReferenceEquals(sm, _currentCarState))
                BindVehicle(sm, vehicleComp.GetComponent<CarDamageHandler>());

            if (widgetRoot != null && _flashTimer > 0f)
            {
                _flashTimer = Mathf.Max(0f, _flashTimer - Time.unscaledDeltaTime);
                float p = _flashTimer / 0.2f;
                float punch = 1f + Mathf.Sin(p * Mathf.PI) * 0.08f;
                widgetRoot.transform.localScale = _baseScale * punch;
            }
            else if (widgetRoot != null)
            {
                widgetRoot.transform.localScale = _baseScale;
            }
        }

        private void TryBindInteractor()
        {
            if (_interactor != null) return;
            _interactor = FindFirstObjectByType<PlayerInteractor>();
            if (_interactor != null)
                _interactor.OnDrivingStateChanged += HandleDrivingStateChanged;
        }

        private void UnbindInteractor()
        {
            if (_interactor != null)
            {
                _interactor.OnDrivingStateChanged -= HandleDrivingStateChanged;
                _interactor = null;
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state != GameState.ShiftActive && state != GameState.Paused)
            {
                UnbindVehicle();
                if (widgetRoot != null) widgetRoot.SetActive(false);
                return;
            }
            RefreshVisibility();
        }

        private void HandleDrivingStateChanged(bool isDriving)
        {
            if (!isDriving)
                UnbindVehicle();
            RefreshVisibility();
        }

        private void RefreshVisibility()
        {
            bool show = _interactor != null && _interactor.IsDriving && _interactor.CurrentVehicle != null;
            if (widgetRoot != null)
                widgetRoot.SetActive(show);

            if (show && _interactor.CurrentVehicle is Component comp)
                BindVehicle(comp.GetComponent<CarStateMachine>(), comp.GetComponent<CarDamageHandler>());
        }

        private void BindVehicle(CarStateMachine sm, CarDamageHandler dmg)
        {
            UnbindVehicle();
            _currentCarState = sm;
            _currentCarDamage = dmg;

            if (_currentCarState != null)
                _currentCarState.OnStateChanged += HandleCarStateChanged;
            if (_currentCarDamage != null)
                _currentCarDamage.OnDamaged += HandleCarDamaged;

            UpdateVehicleTexts();
            UpdateHealthBar(_currentCarDamage != null ? _currentCarDamage.CurrentHealth : 100f);
        }

        private void UnbindVehicle()
        {
            if (_currentCarState != null)
            {
                _currentCarState.OnStateChanged -= HandleCarStateChanged;
                _currentCarState = null;
            }
            if (_currentCarDamage != null)
            {
                _currentCarDamage.OnDamaged -= HandleCarDamaged;
                _currentCarDamage = null;
            }
        }

        private void HandleCarStateChanged(CarState prev, CarState next)
        {
            UpdateVehicleTexts();
        }

        private void HandleCarDamaged(float newHealth)
        {
            _flashTimer = 0.2f;
            UpdateHealthBar(newHealth);
        }

        private void UpdateVehicleTexts()
        {
            if (_currentCarState == null) return;

            if (carTypeText != null)
            {
                string label = _currentCarState.CarData != null
                    ? _currentCarState.CarData.displayName
                    : _currentCarState.CarData?.carType.ToString() ?? "Mobil Tamu";
                carTypeText.text = label;
            }

            if (vipTagObject != null)
                vipTagObject.SetActive(_currentCarState.GuestType == GuestType.VIP);

            if (missionText != null)
            {
                missionText.text = _currentCarState.CurrentState switch
                {
                    CarState.DrivenToPark => "Misi: Parkir di Slot Kosong",
                    CarState.DrivenToPickUp => "Misi: Antar ke Zona Pick-Up",
                    _ => "Mengemudi"
                };
            }
        }

        private void UpdateHealthBar(float health)
        {
            float clamped = Mathf.Clamp(health, 0f, 100f);
            float norm = clamped / 100f;

            if (hpFillImage != null)
            {
                hpFillImage.fillAmount = norm;
                hpFillImage.color = norm > 0.6f ? healthyColor : (norm > 0.3f ? warningColor : criticalColor);
            }

            if (hpValueText != null)
                hpValueText.text = $"{Mathf.CeilToInt(clamped)}%";
        }
    }
}
