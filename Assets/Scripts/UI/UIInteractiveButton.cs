using UnityEngine;
using UnityEngine.EventSystems;
using ValetNgebut.Core;

namespace ValetNgebut.UI
{
    /// <summary>
    /// Adds unscaled-time visual hover (scale + lift + warm highlight) and click (squash + elastic bounce)
    /// animations to any uGUI Button without emitting hover audio.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UnityEngine.UI.Button))]
    public class UIInteractiveButton : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler,
        IPointerClickHandler,
        ISelectHandler,
        IDeselectHandler
    {
        [Header("Scale & Lift")]
        [SerializeField] private float hoverScale = 1.07f;
        [SerializeField] private float pressScale = 0.93f;
        [SerializeField] private float hoverLiftY = 3.5f;
        [SerializeField] private float scaleLerpSpeed = 18f;

        [Header("Highlight Tint")]
        [SerializeField] private UnityEngine.UI.Graphic targetGraphic;
        [SerializeField] private Color hoverTintMultiplier = new Color(1.09f, 1.05f, 0.96f, 1f);
        [SerializeField] private Color disabledTintMultiplier = new Color(0.62f, 0.62f, 0.66f, 0.78f);

        [Header("Audio")]
        [SerializeField] private bool playErrorSoundWhenDisabled;

        private UnityEngine.UI.Button _button;
        private RectTransform _rectTransform;
        private Vector3 _baseScale = Vector3.one;
        private Vector2 _baseAnchoredPos;
        private Color _baseColor = Color.white;
        private bool _initialized;
        private bool _isHovered;
        private bool _isPressed;
        private float _bounceVelocity;
        private float _currentScale = 1f;
        private float _currentLiftY;

        private void Awake()
        {
            CacheBaseState();
        }

        private void OnEnable()
        {
            CacheBaseState();
            _isHovered = false;
            _isPressed = false;
            _bounceVelocity = 0f;
            _currentScale = 1f;
            _currentLiftY = 0f;
            ApplyVisualStateImmediate();
        }

        private void OnDisable()
        {
            if (_initialized && _rectTransform != null)
            {
                _rectTransform.localScale = _baseScale;
                _rectTransform.anchoredPosition = _baseAnchoredPos;
            }
            if (_initialized && targetGraphic != null)
            {
                targetGraphic.color = _baseColor;
            }
        }

        private void CacheBaseState()
        {
            if (_initialized) return;
            _button = GetComponent<UnityEngine.UI.Button>();
            _rectTransform = GetComponent<RectTransform>();
            if (targetGraphic == null)
                targetGraphic = _button != null ? _button.targetGraphic : GetComponent<UnityEngine.UI.Graphic>();

            if (_rectTransform != null)
            {
                _baseScale = _rectTransform.localScale;
                _baseAnchoredPos = _rectTransform.anchoredPosition;
            }
            if (targetGraphic != null)
                _baseColor = targetGraphic.color;

            _initialized = true;
        }

        public void RefreshBaseAnchor()
        {
            if (_rectTransform != null)
                _baseAnchoredPos = _rectTransform.anchoredPosition - new Vector2(0f, _currentLiftY);
        }

        public void SetPlayErrorWhenDisabled(bool enabled)
        {
            playErrorSoundWhenDisabled = enabled;
        }

        private void Update()
        {
            if (!_initialized) return;

            bool interactable = _button == null || _button.interactable;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            float targetScale = 1f;
            float targetLift = 0f;
            Color targetColor = _baseColor;

            if (!interactable)
            {
                _isPressed = false;
                targetColor = MultiplyColor(_baseColor, disabledTintMultiplier);
            }
            else if (_isPressed)
            {
                targetScale = pressScale;
                targetLift = -1f;
                targetColor = MultiplyColor(_baseColor, hoverTintMultiplier);
            }
            else if (_isHovered)
            {
                targetScale = hoverScale;
                targetLift = hoverLiftY;
                targetColor = MultiplyColor(_baseColor, hoverTintMultiplier);
            }

            // Spring-like smooth approach
            float t = 1f - Mathf.Exp(-scaleLerpSpeed * dt);
            float springForce = (targetScale - _currentScale) * 140f;
            _bounceVelocity = (_bounceVelocity + springForce * dt) * Mathf.Exp(-14f * dt);
            _currentScale += _bounceVelocity * dt;
            if (Mathf.Abs(targetScale - _currentScale) < 0.002f && Mathf.Abs(_bounceVelocity) < 0.01f)
                _currentScale = targetScale;

            _currentLiftY = Mathf.Lerp(_currentLiftY, targetLift, t);

            if (_rectTransform != null)
            {
                _rectTransform.localScale = _baseScale * _currentScale;
                _rectTransform.anchoredPosition = _baseAnchoredPos + new Vector2(0f, _currentLiftY);
            }

            if (targetGraphic != null)
                targetGraphic.color = Color.Lerp(targetGraphic.color, targetColor, t);
        }

        private void ApplyVisualStateImmediate()
        {
            if (_rectTransform != null)
            {
                _rectTransform.localScale = _baseScale;
                _rectTransform.anchoredPosition = _baseAnchoredPos;
            }
            if (targetGraphic != null)
            {
                bool interactable = _button == null || _button.interactable;
                targetGraphic.color = interactable ? _baseColor : MultiplyColor(_baseColor, disabledTintMultiplier);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_button != null && !_button.interactable) return;
            _isHovered = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            _isPressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_button != null && !_button.interactable) return;
            _isPressed = true;
            _bounceVelocity = -1.2f;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_isPressed)
            {
                _isPressed = false;
                if (_button != null && _button.interactable)
                    _bounceVelocity = 2.4f;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (playErrorSoundWhenDisabled && _button != null && !_button.interactable)
            {
                GameEvents.RaiseAudioSfx("UIError");
            }
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (_button != null && !_button.interactable) return;
            _isHovered = true;
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _isHovered = false;
            _isPressed = false;
        }

        private static Color MultiplyColor(Color a, Color b)
        {
            return new Color(
                Mathf.Clamp01(a.r * b.r),
                Mathf.Clamp01(a.g * b.g),
                Mathf.Clamp01(a.b * b.b),
                Mathf.Clamp01(a.a * b.a));
        }
    }
}
