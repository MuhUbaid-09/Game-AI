using UnityEngine;

namespace ValetNgebut.Entities
{
    [RequireComponent(typeof(PlayerMovement))]
    [RequireComponent(typeof(PlayerInteractor))]
    public class PlayerVisuals : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private Collider2D bodyCollider;
        [SerializeField] private ParticleSystem sprintDust;

        private PlayerMovement _movement;
        private PlayerInteractor _interactor;

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _interactor = GetComponent<PlayerInteractor>();
            if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<SpriteRenderer>();
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
        }

        private void OnEnable()
        {
            if (_interactor != null)
                _interactor.OnDrivingStateChanged += HandleDrivingChanged;
        }

        private void OnDisable()
        {
            if (_interactor != null)
                _interactor.OnDrivingStateChanged -= HandleDrivingChanged;
        }

        private void Update()
        {
            if (_interactor != null && _interactor.IsDriving)
            {
                ToggleDust(false);
                return;
            }

            Vector2 vel = _movement.CurrentVelocity;
            if (vel.sqrMagnitude > 0.05f && bodyRenderer != null)
            {
                float angle = Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg - 90f;
                bodyRenderer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }

            ToggleDust(_movement.IsSprinting);
        }

        private void HandleDrivingChanged(bool isDriving)
        {
            if (bodyRenderer != null) bodyRenderer.enabled = !isDriving;
            if (bodyCollider != null) bodyCollider.enabled = !isDriving;
            if (isDriving) ToggleDust(false);
        }

        private void ToggleDust(bool active)
        {
            if (sprintDust == null) return;
            if (active && !sprintDust.isPlaying) sprintDust.Play();
            else if (!active && sprintDust.isPlaying) sprintDust.Stop();
        }
    }
}
