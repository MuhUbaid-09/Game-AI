using System;
using UnityEngine;
using ValetNgebut.Core;
using ValetNgebut.Data;

namespace ValetNgebut.Entities
{
    [RequireComponent(typeof(CarStateMachine))]
    public class CarDamageHandler : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float baseHitDamage = 25f;
        [SerializeField] private float hitCooldownSeconds = 0.5f;
        [SerializeField] private float minImpactSpeed = 0.45f;
        [SerializeField] private ParticleSystem crashParticles;

        private CarStateMachine _stateMachine;
        private EconomyManager _economy;
        private float _cooldownTimer;
        private bool _totaledPenaltyApplied;

        public float CurrentHealth { get; private set; }
        public float HitCooldownSeconds => hitCooldownSeconds;

        public event Action<float> OnDamaged;
        public event Action OnTotaled;

        private void Awake()
        {
            _stateMachine = GetComponent<CarStateMachine>();
            CurrentHealth = maxHealth;
        }

        private void Start()
        {
            _economy = FindFirstObjectByType<EconomyManager>();
        }

        public void Configure(EconomyManager economy)
        {
            _economy = economy;
        }

        public void ResetHealth()
        {
            CurrentHealth = maxHealth;
            _cooldownTimer = 0f;
            _totaledPenaltyApplied = false;
        }

        private void Update()
        {
            if (_cooldownTimer > 0f)
                _cooldownTimer -= Time.deltaTime;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (_stateMachine == null) return;
            var s = _stateMachine.CurrentState;
            if (s != CarState.DrivenToPark && s != CarState.DrivenToPickUp) return;

            if (collision.relativeVelocity.magnitude < minImpactSpeed) return;

            ApplyCollisionHit(collision.gameObject.layer);
        }

        public bool ApplyCollisionHit(int otherLayer)
        {
            if (_cooldownTimer > 0f) return false;

            int playerLayer = LayerMask.NameToLayer("Player");
            int triggerLayer = LayerMask.NameToLayer("TriggerZone");
            if (otherLayer == playerLayer || otherLayer == triggerLayer) return false;

            _cooldownTimer = hitCooldownSeconds;

            float baseDmg = _economy != null && _economy.Config != null ? _economy.Config.damagePerHit : baseHitDamage;
            float handlingBonus = _economy != null ? _economy.Progress.GetHandlingBonusRatio() : 0f;
            float actualDamage = TipCalculator.CalculateCollisionDamage(baseDmg, handlingBonus);

            CurrentHealth = Mathf.Max(0f, CurrentHealth - actualDamage);
            OnDamaged?.Invoke(CurrentHealth);

            GameEvents.RaiseCarDamaged(CurrentHealth, actualDamage, transform.position);
            GameEvents.RaiseCameraShake(0.12f, 0.18f);
            GameEvents.RaiseAudioSfx("Crash");
            if (crashParticles != null) crashParticles.Play();

            if (CurrentHealth <= 0f && !_totaledPenaltyApplied)
            {
                _totaledPenaltyApplied = true;
                _economy?.DeductStar("Mobil Rusak Parah!", transform.position);
                OnTotaled?.Invoke();
            }

            return true;
        }
    }
}
