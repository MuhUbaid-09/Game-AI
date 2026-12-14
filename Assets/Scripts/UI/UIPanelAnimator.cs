using UnityEngine;

namespace ValetNgebut.UI
{
    /// <summary>
    /// Unscaled-time UI panel pop-in & badge pulse animator so animations remain smooth even while paused.
    /// </summary>
    [DisallowMultipleComponent]
    public class UIPanelAnimator : MonoBehaviour
    {
        public enum AnimationMode
        {
            PopInOnEnable,
            ContinuousPulse
        }

        [SerializeField] private AnimationMode mode = AnimationMode.PopInOnEnable;
        [SerializeField] private RectTransform targetRect;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("PopIn Settings")]
        [SerializeField] private float popDuration = 0.22f;
        [SerializeField] private float startScale = 0.88f;
        [SerializeField] private float overshootScale = 1.03f;

        [Header("Pulse Settings")]
        [SerializeField] private float pulseSpeed = 4.2f;
        [SerializeField] private float pulseAmplitude = 0.05f;

        private Vector3 _baseScale = Vector3.one;
        private bool _cached;
        private float _elapsed;

        public void Configure(AnimationMode animMode, RectTransform target = null, CanvasGroup group = null)
        {
            mode = animMode;
            targetRect = target != null ? target : GetComponent<RectTransform>();
            canvasGroup = group;
            CacheDefaults();
        }

        private void Awake()
        {
            CacheDefaults();
        }

        private void OnEnable()
        {
            CacheDefaults();
            _elapsed = 0f;
            if (mode == AnimationMode.PopInOnEnable)
            {
                if (targetRect != null) targetRect.localScale = _baseScale * startScale;
                if (canvasGroup != null) canvasGroup.alpha = 0f;
            }
        }

        private void OnDisable()
        {
            if (_cached && targetRect != null)
                targetRect.localScale = _baseScale;
            if (canvasGroup != null)
                canvasGroup.alpha = 1f;
        }

        private void CacheDefaults()
        {
            if (_cached) return;
            if (targetRect == null) targetRect = GetComponent<RectTransform>();
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (targetRect != null) _baseScale = targetRect.localScale;
            _cached = true;
        }

        private void Update()
        {
            if (!_cached || targetRect == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _elapsed += dt;

            if (mode == AnimationMode.PopInOnEnable)
            {
                float t = popDuration > 0.001f ? Mathf.Clamp01(_elapsed / popDuration) : 1f;
                float scale;
                if (t < 0.7f)
                {
                    float p = t / 0.7f;
                    float ease = 1f - Mathf.Pow(1f - p, 3f);
                    scale = Mathf.Lerp(startScale, overshootScale, ease);
                }
                else
                {
                    float p = (t - 0.7f) / 0.3f;
                    scale = Mathf.Lerp(overshootScale, 1f, p);
                }

                targetRect.localScale = _baseScale * scale;
                if (canvasGroup != null)
                    canvasGroup.alpha = Mathf.Clamp01(t * 1.4f);
            }
            else
            {
                float s = 1f + Mathf.Sin(_elapsed * pulseSpeed) * pulseAmplitude;
                targetRect.localScale = _baseScale * s;
            }
        }
    }
}
