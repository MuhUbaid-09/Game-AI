using Unity.Cinemachine;
using UnityEngine;

namespace ValetNgebut.Core
{
    /// <summary>
    /// Controls the Cinemachine 3.1.8 virtual camera: switches tracking target between Player and driven Car,
    /// smoothly adapts orthographic zoom, confines view to arena bounds, and triggers collision impulses.
    /// </summary>
    public class CameraFollowController : MonoBehaviour
    {
        [Header("Cinemachine References")]
        [SerializeField] private CinemachineCamera cinemachineCamera;
        [SerializeField] private CinemachinePositionComposer positionComposer;
        [SerializeField] private CinemachineConfiner2D confiner2D;
        [SerializeField] private CinemachineImpulseSource impulseSource;
        [SerializeField] private PolygonCollider2D confinerPolygon;

        [Header("Zoom Settings")]
        [SerializeField] private float onFootOrthoSize = 3.4f;
        [SerializeField] private float drivingOrthoSize = 3.4f;
        [SerializeField] private float zoomLerpSpeed = 5f;

        private float _desiredOrthoSize;
        private float _lastConfinerOrtho;

        private void Awake()
        {
            if (cinemachineCamera == null) cinemachineCamera = GetComponent<CinemachineCamera>();
            if (positionComposer == null) positionComposer = GetComponent<CinemachinePositionComposer>();
            if (confiner2D == null) confiner2D = GetComponent<CinemachineConfiner2D>();
            if (impulseSource == null) impulseSource = GetComponent<CinemachineImpulseSource>();

            _desiredOrthoSize = onFootOrthoSize;
            _lastConfinerOrtho = onFootOrthoSize;
            if (cinemachineCamera != null)
            {
                var lens = cinemachineCamera.Lens;
                lens.OrthographicSize = onFootOrthoSize;
                cinemachineCamera.Lens = lens;
            }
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

        public void Configure(
            CinemachineCamera vcam,
            CinemachinePositionComposer composer,
            CinemachineConfiner2D confiner,
            CinemachineImpulseSource impulse,
            PolygonCollider2D boundsPolygon)
        {
            cinemachineCamera = vcam;
            positionComposer = composer;
            confiner2D = confiner;
            impulseSource = impulse;
            confinerPolygon = boundsPolygon;
        }

        public void SetTarget(Transform target, Rigidbody2D body = null)
        {
            if (cinemachineCamera == null) return;

            var camTarget = cinemachineCamera.Target;
            camTarget.TrackingTarget = target;
            cinemachineCamera.Target = camTarget;

            int carLayer = LayerMask.NameToLayer("PlayerCar");
            bool isDriving = target != null && carLayer >= 0 && target.gameObject.layer == carLayer;
            _desiredOrthoSize = isDriving ? drivingOrthoSize : onFootOrthoSize;
        }

        public void SetBounds(Rect bounds)
        {
            if (confinerPolygon == null) return;

            confinerPolygon.points = new[]
            {
                new Vector2(bounds.xMin, bounds.yMin),
                new Vector2(bounds.xMax, bounds.yMin),
                new Vector2(bounds.xMax, bounds.yMax),
                new Vector2(bounds.xMin, bounds.yMax)
            };

            if (confiner2D != null)
            {
                confiner2D.BoundingShape2D = confinerPolygon;
                confiner2D.InvalidateBoundingShapeCache();
            }
        }

        public void TriggerShake(float intensity, float duration)
        {
            if (impulseSource != null)
            {
                impulseSource.GenerateImpulseWithForce(Mathf.Max(0.05f, intensity));
            }
        }

        private void LateUpdate()
        {
            if (cinemachineCamera == null) return;

            float current = cinemachineCamera.Lens.OrthographicSize;
            if (!Mathf.Approximately(current, _desiredOrthoSize))
            {
                float next = Mathf.Lerp(current, _desiredOrthoSize, Time.unscaledDeltaTime * zoomLerpSpeed);
                if (Mathf.Abs(next - _desiredOrthoSize) < 0.005f) next = _desiredOrthoSize;

                var lens = cinemachineCamera.Lens;
                lens.OrthographicSize = next;
                cinemachineCamera.Lens = lens;

                if (confiner2D != null)
                {
                    _lastConfinerOrtho = next;
                    confiner2D.InvalidateLensCache();
                }
            }
        }
    }
}
