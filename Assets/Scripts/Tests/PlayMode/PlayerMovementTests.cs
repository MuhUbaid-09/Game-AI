using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ValetNgebut.Entities;
using ValetNgebut.Input;

namespace ValetNgebut.Tests.PlayMode
{
    public class PlayerMovementTests
    {
        private GameObject _inputGo;
        private GameObject _playerGo;
        private GameObject _bridgeGo;
        private GameInputReader _input;
        private PlayerMovement _movement;
        private Rigidbody2D _rb;

        [SetUp]
        public void SetUp()
        {
            Physics2D.gravity = Vector2.zero;
            int playerLayer = LayerMask.NameToLayer("Player");
            int bridgeLayer = LayerMask.NameToLayer("PedestrianBridge");
            if (playerLayer >= 0 && bridgeLayer >= 0)
                Physics2D.IgnoreLayerCollision(playerLayer, bridgeLayer, true);

            _inputGo = new GameObject("InputReader");
            _input = _inputGo.AddComponent<GameInputReader>();

            _playerGo = new GameObject("Player");
            if (playerLayer >= 0) _playerGo.layer = playerLayer;
            _rb = _playerGo.AddComponent<Rigidbody2D>();
            var col = _playerGo.AddComponent<CircleCollider2D>();
            col.radius = 0.14f;
            _movement = _playerGo.AddComponent<PlayerMovement>();
            _movement.Configure(_input, null);

            _bridgeGo = new GameObject("PedestrianBridgeWall");
            if (bridgeLayer >= 0) _bridgeGo.layer = bridgeLayer;
            _bridgeGo.transform.position = new Vector3(1.0f, 0f, 0f);
            var bCol = _bridgeGo.AddComponent<BoxCollider2D>();
            bCol.size = new Vector2(0.4f, 2.0f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_inputGo);
            Object.Destroy(_playerGo);
            Object.Destroy(_bridgeGo);
        }

        [UnityTest]
        public IEnumerator DiagonalInput_NormalizesSpeed_AndPassesPedestrianBridge()
        {
            _input.SetSyntheticMove(new Vector2(1f, 1f));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(3.2f, _rb.linearVelocity.magnitude, 0.05f, "Diagonal movement must be normalized.");

            // Walk straight right through the PedestrianBridge collider
            _playerGo.transform.position = Vector3.zero;
            _input.SetSyntheticMove(Vector2.right);
            for (int i = 0; i < 30; i++)
                yield return new WaitForFixedUpdate();

            Assert.Greater(_playerGo.transform.position.x, 1.3f, "Player on foot must pass through PedestrianBridge.");
        }
    }
}
