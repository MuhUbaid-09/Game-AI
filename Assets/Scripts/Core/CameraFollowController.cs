using UnityEngine;

namespace ValetNgebut.Core
{
    /// <summary>
    /// Top-down player-centered camera follow with velocity look-ahead, shake, and arena clamping.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollowController : MonoBehaviour
    {
        [Header("Follow Settings")]
        [SerializeField] private float targetOrthoSize = 3.2f;
        [SerializeField] private float smoothTime = 0.14f;
        [SerializeField] private float lookAheadFactor = 0.22f;
        [SerializeField] private float maxLookAheadDistance = 1.1f;

        [Header("Arena Bounds (100 PPU for 1920x1080)")]
        [SerializeField] private Rect arenaBounds = new Rect(-9.6f, -5.4f, 19.2f, 10.8f);

        private Camera _cam;
        private Transform _target;
        private Rigidbody2D _targetBody;
        private Vector3 _velocity;
        private float _shakeTimer;
        private float _shakeIntensity;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.orthographic = true;
            _cam.orthographicSize = targetOrthoSize;
        }

        private void OnEnable()
        {
            GameEvents.OnCameraTargetChanged += SetTarget;
            GameEvents.OnCameraShakeRequested += TriggerShake;
        }

        private void OnDisable()
        {
            GameEvents.OnCameraTargetChanged -= SetTarget;
            GameEvents.OnCameraShakeRequested -= TriggerShake;
        }

        public void SetTarget(Transform target, Rigidbody2D body = null)
        {
            _target = target;
            _targetBody = body;
        }

        public void SetBounds(Rect bounds)
        {
            arenaBounds = bounds;
        }

        public void TriggerShake(float intensity, float duration)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        private void LateUpdate()
        {
            if (_target == null) return;

            Vector2 lookAhead = Vector2.zero;
            if (_targetBody != null)
            {
                lookAhead = Vector2.ClampMagnitude(_targetBody.linearVelocity * lookAheadFactor, maxLookAheadDistance);
            }

            Vector3 desired = new Vector3(_target.position.x + lookAhead.x, _target.position.y + lookAhead.y, transform.position.z);
            Vector3 smoothed = Vector3.SmoothDamp(transform.position, desired, ref _velocity, smoothTime, Mathf.Infinity, Time.unscaledDeltaTime);

            smoothed = ClampToArena(smoothed);

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                Vector2 offset = Random.insideUnitCircle * _shakeIntensity;
                smoothed.x += offset.x;
                smoothed.y += offset.y;
                if (_shakeTimer <= 0f) _shakeIntensity = 0f;
            }

            transform.position = smoothed;
        }

        private Vector3 ClampToArena(Vector3 pos)
        {
            float halfHeight = _cam.orthographicSize;
            float halfWidth = halfHeight * _cam.aspect;

            float minX = arenaBounds.xMin + halfWidth;
            float maxX = arenaBounds.xMax - halfWidth;
            float minY = arenaBounds.yMin + halfHeight;
            float maxY = arenaBounds.yMax - halfHeight;

            pos.x = minX <= maxX ? Mathf.Clamp(pos.x, minX, maxX) : arenaBounds.center.x;
            pos.y = minY <= maxY ? Mathf.Clamp(pos.y, minY, maxY) : arenaBounds.center.y;
            return pos;
        }
    }
}
