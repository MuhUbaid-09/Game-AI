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
        [SerializeField] private Animator animator;
        [SerializeField] private float spriteFacingOffsetDeg = 90f;

        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");

        private PlayerMovement _movement;
        private PlayerInteractor _interactor;
        private SpriteRenderer[] _allRenderers;

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _interactor = GetComponent<PlayerInteractor>();
            _allRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            if (bodyRenderer == null && _allRenderers.Length > 0) bodyRenderer = _allRenderers[0];
            if (bodyCollider == null) bodyCollider = GetComponent<Collider2D>();
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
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
                if (animator != null) animator.SetBool(IsMovingHash, false);
                return;
            }

            Vector2 dir = _movement.DesiredMoveInput;
            if (dir.sqrMagnitude < 0.01f)
                dir = _movement.CurrentVelocity;

            bool isMoving = dir.sqrMagnitude > 0.01f;
            if (isMoving && bodyRenderer != null)
            {
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + spriteFacingOffsetDeg;
                bodyRenderer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (animator != null)
            {
                animator.SetBool(IsMovingHash, isMoving);
                animator.speed = (_movement.IsSprinting && isMoving) ? 1.45f : 1.0f;
            }

            ToggleDust(_movement.IsSprinting);
        }

        private void HandleDrivingChanged(bool isDriving)
        {
            if (_allRenderers == null || _allRenderers.Length == 0)
                _allRenderers = GetComponentsInChildren<SpriteRenderer>(true);

            for (int i = 0; i < _allRenderers.Length; i++)
            {
                if (_allRenderers[i] != null)
                    _allRenderers[i].enabled = !isDriving;
            }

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
