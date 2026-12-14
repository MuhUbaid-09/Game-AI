using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ValetNgebut.Core;
using ValetNgebut.Data;
using ValetNgebut.Entities;
using ValetNgebut.Input;

namespace ValetNgebut.Tests.PlayMode
{
    public class CarPhysicsAndCollisionTests
    {
        private GameObject _inputGo;
        private GameObject _carGo;
        private GameObject _playerGo;
        private GameObject _bridgeGo;
        private CarDataSO _carData;
        private GameInputReader _input;
        private CarPhysics2D _physics;
        private CarDamageHandler _damage;
        private CarInteraction _interaction;
        private PlayerInteractor _interactor;
        private Rigidbody2D _rb;

        [SetUp]
        public void SetUp()
        {
            GameEvents.ClearAll();
            Physics2D.gravity = Vector2.zero;

            int playerCarLayer = LayerMask.NameToLayer("PlayerCar");
            int bridgeLayer = LayerMask.NameToLayer("PedestrianBridge");
            if (playerCarLayer >= 0 && bridgeLayer >= 0)
                Physics2D.IgnoreLayerCollision(playerCarLayer, bridgeLayer, false);

            _carData = ScriptableObject.CreateInstance<CarDataSO>();

            _inputGo = new GameObject("InputReader");
            _input = _inputGo.AddComponent<GameInputReader>();

            _carGo = new GameObject("TestCar");
            if (playerCarLayer >= 0) _carGo.layer = playerCarLayer;
            _rb = _carGo.AddComponent<Rigidbody2D>();
            var col = _carGo.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.6f, 1.1f);
            _carGo.AddComponent<CarStateMachine>();
            _physics = _carGo.AddComponent<CarPhysics2D>();
            _carGo.AddComponent<CarAutopilot>();
            _damage = _carGo.AddComponent<CarDamageHandler>();
            _interaction = _carGo.AddComponent<CarInteraction>();
            _physics.Configure(_carData, _input, null);

            _playerGo = new GameObject("Player");
            _playerGo.AddComponent<Rigidbody2D>();
            _playerGo.AddComponent<PlayerMovement>().Configure(_input, null);
            _interactor = _playerGo.AddComponent<PlayerInteractor>();
            _interactor.Configure(_input);

            _bridgeGo = new GameObject("PedestrianBridge");
            if (bridgeLayer >= 0) _bridgeGo.layer = bridgeLayer;
            _bridgeGo.transform.position = new Vector3(1.2f, 0f, 0f);
            var bCol = _bridgeGo.AddComponent<BoxCollider2D>();
            bCol.size = new Vector2(0.4f, 3f);
        }

        [TearDown]
        public void TearDown()
        {
            GameEvents.ClearAll();
            Object.Destroy(_inputGo);
            Object.Destroy(_carGo);
            Object.Destroy(_playerGo);
            Object.Destroy(_bridgeGo);
            Object.DestroyImmediate(_carData);
        }

        [UnityTest]
        public IEnumerator VelocityDecomposition_DampsLateralVelocity()
        {
            _physics.SetDriverInputEnabled(true);
            _rb.linearVelocity = new Vector2(4.0f, 0f); // Pure sideways drift relative to transform.up (0,1)
            yield return new WaitForFixedUpdate();

            Assert.Less(_rb.linearVelocity.x, 3.2f, "Lateral velocity must be damped by driftFactor.");
        }

        [UnityTest]
        public IEnumerator PlayerCar_IsBlockedByPedestrianBridge()
        {
            _carGo.transform.position = Vector3.zero;
            _carGo.transform.rotation = Quaternion.Euler(0f, 0f, -90f); // Facing right
            _physics.SetDriverInputEnabled(true);
            _input.SetSyntheticMove(new Vector2(0f, 1f)); // W = throttle forward

            for (int i = 0; i < 40; i++)
                yield return new WaitForFixedUpdate();

            Assert.Less(_carGo.transform.position.x, 1.1f, "PlayerCar must be blocked by PedestrianBridge.");
        }

        [UnityTest]
        public IEnumerator CarInteraction_RejectsExitWhenSpeedAboveThreshold()
        {
            var sm = _carGo.GetComponent<CarStateMachine>();
            sm.TransitionTo(CarState.DrivenToPark);
            _interactor.EnterVehicle(_carGo.transform, _interaction, _rb);

            _rb.linearVelocity = new Vector2(0f, 1.0f); // > 0.50 u/s
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(_interaction.CanInteract(_interactor));

            _rb.linearVelocity = new Vector2(0f, 0.2f); // < 0.50 u/s
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(_interaction.CanInteract(_interactor));
        }

        [UnityTest]
        public IEnumerator CarDamageHandler_EnforcesHalfSecondCooldown()
        {
            int wallLayer = LayerMask.NameToLayer("WallPillar");
            if (wallLayer < 0) wallLayer = 0;

            Assert.IsTrue(_damage.ApplyCollisionHit(wallLayer));
            Assert.AreEqual(75f, _damage.CurrentHealth, 0.01f);

            // Second hit within cooldown must be ignored
            Assert.IsFalse(_damage.ApplyCollisionHit(wallLayer));
            Assert.AreEqual(75f, _damage.CurrentHealth, 0.01f);

            yield return new WaitForSeconds(0.55f);
            Assert.IsTrue(_damage.ApplyCollisionHit(wallLayer));
            Assert.AreEqual(50f, _damage.CurrentHealth, 0.01f);
        }

        [UnityTest]
        public IEnumerator GrantCollisionImmunity_ProtectsCarAndPlayerKnockbackDuringGraceWindow()
        {
            int wallLayer = LayerMask.NameToLayer("WallPillar");
            if (wallLayer < 0) wallLayer = 0;

            _damage.GrantCollisionImmunity(0.45f);
            Assert.IsTrue(_damage.IsCollisionImmune);
            Assert.IsFalse(_damage.ApplyCollisionHit(wallLayer), "Car must ignore hits while collision immunity is active.");
            Assert.AreEqual(100f, _damage.CurrentHealth, 0.01f);

            yield return new WaitForSeconds(0.50f);
            Assert.IsFalse(_damage.IsCollisionImmune);
            Assert.IsTrue(_damage.ApplyCollisionHit(wallLayer));
            Assert.AreEqual(75f, _damage.CurrentHealth, 0.01f);

            // Player on-foot knockback immunity prevents immediate stun-lock
            var pMove = _playerGo.GetComponent<PlayerMovement>();
            Assert.IsTrue(pMove.ApplyKnockback(Vector2.right * 3f, 0.1f));
            Assert.IsTrue(pMove.IsKnockbackImmune);
            Assert.IsFalse(pMove.ApplyKnockback(Vector2.left * 3f, 0.1f), "Repeat knockback must be ignored during immunity window.");
        }

        [UnityTest]
        public IEnumerator CarRelativeDriving_HasRealMomentumAndNoSpinInPlace()
        {
            // 1. Zero turn rate when stationary or creeping below MinSteerSpeed (0.40 u/s)
            Assert.AreEqual(0f, _physics.ComputeEffectiveTurnRate(0f, false), 0.001f);
            Assert.AreEqual(0f, _physics.ComputeEffectiveTurnRate(0.35f, false), 0.001f);

            // At top speed, turn rate per unit speed (1 / radius) is smaller than at moderate maneuvering speed (understeer momentum)
            float moderateRatePerSpeed = _physics.ComputeEffectiveTurnRate(2.0f, false) / 2.0f;
            float highSpeedRatePerSpeed = _physics.ComputeEffectiveTurnRate(_carData.maxForwardSpeed, false) / _carData.maxForwardSpeed;
            Assert.Greater(moderateRatePerSpeed, highSpeedRatePerSpeed,
                "High speed must widen turning radius (less rotation per unit distance).");

            // 2. Steering A/D while stationary OR slow-creeping without W must NOT turn in place
            _bridgeGo.SetActive(false);
            _carGo.transform.position = Vector3.zero;
            _carGo.transform.rotation = Quaternion.identity;
            _physics.SetDriverInputEnabled(true);
            _rb.linearVelocity = new Vector2(0f, 0.5f); // Slow roll without pressing W
            _input.SetSyntheticMove(new Vector2(1f, 0f)); // Steer only, no gas

            for (int i = 0; i < 10; i++)
                yield return new WaitForFixedUpdate();

            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(0f, _carGo.transform.eulerAngles.z)), 0.5f,
                "Car must not steer when coasting slowly without pressing forward/reverse.");

            // 3. Holding W + D accelerates forward and curves gently (realistic radius, not spinning 180 in 0.5s)
            _rb.linearVelocity = Vector2.zero;
            _input.SetSyntheticMove(new Vector2(1f, 1f));
            for (int i = 0; i < 30; i++)
                yield return new WaitForFixedUpdate();

            float angleDelta = Mathf.DeltaAngle(0f, _carGo.transform.eulerAngles.z);
            Assert.Greater(_carGo.transform.position.x, 0.15f);
            Assert.Less(angleDelta, -10f);
            Assert.Greater(angleDelta, -115f, "Turn must stay proportional to distance rolled, not an instant stationary spin.");

            // 4. Releasing input carries rolling momentum briefly then coasts to a stop
            _input.SetSyntheticMove(Vector2.zero);
            yield return new WaitForFixedUpdate();
            Assert.Greater(_rb.linearVelocity.magnitude, 1.0f);

            for (int i = 0; i < 80; i++)
                yield return new WaitForFixedUpdate();

            Assert.Less(_rb.linearVelocity.magnitude, 0.25f);
        }

        [UnityTest]
        public IEnumerator NormalTurning_WithWAndA_DoesNotTriggerDriftOrSkid()
        {
            _bridgeGo.SetActive(false);
            _carGo.transform.position = Vector3.zero;
            _carGo.transform.rotation = Quaternion.identity;
            _physics.SetDriverInputEnabled(true);

            // Hold W + A normally without handbrake
            _input.SetSyntheticMove(new Vector2(-1f, 1f));
            for (int i = 0; i < 35; i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.IsFalse(_physics.IsDrifting, "Normal W+A turning without handbrake must NOT drift.");
            }
        }

        [UnityTest]
        public IEnumerator RigidbodyInterpolation_IsEnabledOnPlayerAndCar()
        {
            yield return null;
            Assert.AreEqual(RigidbodyInterpolation2D.Interpolate, _rb.interpolation);
            Assert.AreEqual(RigidbodyInterpolation2D.Interpolate, _playerGo.GetComponent<Rigidbody2D>().interpolation);
        }

        [UnityTest]
        public IEnumerator EnteringCar_DisablesPlayerCollider_AndDoesNotTriggerShake()
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            var driverGo = new GameObject("Driver");
            if (playerLayer >= 0) driverGo.layer = playerLayer;
            var pCol = driverGo.AddComponent<CircleCollider2D>();
            pCol.radius = 0.14f;
            var pRb = driverGo.AddComponent<Rigidbody2D>();
            driverGo.AddComponent<PlayerMovement>().Configure(_input, null);
            var interactor = driverGo.AddComponent<PlayerInteractor>();
            interactor.Configure(_input);

            int shakeCount = 0;
            System.Action<float, float> onShake = (_, _) => shakeCount++;
            GameEvents.OnCameraShakeRequested += onShake;

            try
            {
                _carGo.transform.position = Vector3.zero;
                driverGo.transform.position = new Vector3(0.45f, 0f, 0f);
                var sm = _carGo.GetComponent<CarStateMachine>();
                sm.TransitionTo(CarState.WaitingDropOff);
                _physics.SetKinematicParked(true);

                _interaction.Interact(interactor);

                for (int i = 0; i < 10; i++)
                    yield return new WaitForFixedUpdate();

                Assert.IsFalse(pCol.enabled, "Player solid collider must be disabled while driving inside car.");
                Assert.IsFalse(pRb.simulated, "Player Rigidbody2D simulation must pause while inside car.");
                Assert.AreEqual(0, shakeCount, "Entering a car must never cause a spurious camera shake.");
                Assert.Less(_rb.linearVelocity.magnitude, 0.05f, "Stationary car must not jerk/launch when player mounts.");
            }
            finally
            {
                GameEvents.OnCameraShakeRequested -= onShake;
                Object.Destroy(driverGo);
            }
        }
    }
}
