using UnityEngine;
using ValetNgebut.Data;

namespace ValetNgebut.Core
{
    public class RainOverlayController : MonoBehaviour
    {
        [SerializeField] private ParticleSystem rainParticles;
        [SerializeField] private GameObject rainTintOverlay;

        private bool _isRainingShift;

        public void Configure(ParticleSystem particles, GameObject tintOverlay)
        {
            rainParticles = particles;
            rainTintOverlay = tintOverlay;
            SetRainActive(false);
        }

        private void OnEnable()
        {
            GameEvents.OnShiftStarted += HandleShiftStarted;
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnShiftStarted -= HandleShiftStarted;
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        }

        private void HandleShiftStarted(ShiftConfigSO cfg)
        {
            _isRainingShift = cfg != null && cfg.rainFrictionPenalty > 0f;
            SetRainActive(_isRainingShift);
        }

        private void HandleGameStateChanged(GameState state)
        {
            bool show = _isRainingShift && (state == GameState.ShiftActive || state == GameState.Paused);
            SetRainActive(show);
        }

        private void SetRainActive(bool active)
        {
            if (rainTintOverlay != null) rainTintOverlay.SetActive(active);
            if (rainParticles != null)
            {
                if (active && !rainParticles.isPlaying) rainParticles.Play();
                else if (!active && rainParticles.isPlaying) rainParticles.Stop();
            }
        }
    }
}
