using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ValetNgebut.Core;
using ValetNgebut.Data;
using ValetNgebut.Entities;
using ValetNgebut.Input;
using ValetNgebut.World;

namespace ValetNgebut.Tests.PlayMode
{
    public class CoreLoopAndTrafficTests
    {
        private GameObject _root;
        private EconomyConfigSO _ecoCfg;
        private CarDataSO _carData;
        private EconomyManager _economy;
        private GameInputReader _input;
        private LobbyZone _lobby;
        private ParkingSlot _slot;
        private PickUpZone _pickUp;
        private PlayerInteractor _playerInteractor;

        [SetUp]
        public void SetUp()
        {
            GameEvents.ClearAll();
            Physics2D.gravity = Vector2.zero;

            _root = new GameObject("TestRoot");
            _ecoCfg = ScriptableObject.CreateInstance<EconomyConfigSO>();
            _carData = ScriptableObject.CreateInstance<CarDataSO>();

            _economy = _root.AddComponent<EconomyManager>();
            _economy.Configure(_ecoCfg, null);
            _economy.ResetForNewGame();

            _input = _root.AddComponent<GameInputReader>();

            // Lobby Zone with 1 slot for clean test
            var lobbyGo = new GameObject("LobbyZone");
            lobbyGo.transform.SetParent(_root.transform);
            _lobby = lobbyGo.AddComponent<LobbyZone>();
            var dropSlot = new GameObject("DropSlot0").transform;
            dropSlot.SetParent(lobbyGo.transform);
            _lobby.Configure(new[] { dropSlot }, null, null, null);

            // Parking Slot (Bonus)
            var slotGo = new GameObject("ParkingSlot");
            slotGo.transform.SetParent(_root.transform);
            slotGo.transform.position = new Vector3(4f, 0f, 0f);
            var slotCol = slotGo.AddComponent<BoxCollider2D>();
            slotCol.isTrigger = true;
            slotCol.size = new Vector2(0.96f, 1.60f);
            _slot = slotGo.AddComponent<ParkingSlot>();
            _slot.Configure(true, null);

            // PickUp Zone
            var pickUpGo = new GameObject("PickUpZone");
            pickUpGo.transform.SetParent(_root.transform);
            pickUpGo.transform.position = new Vector3(-3f, 0f, 0f);
            var pickCol = pickUpGo.AddComponent<BoxCollider2D>();
            pickCol.isTrigger = true;
            pickCol.size = new Vector2(2.0f, 2.0f);
            var waitPt = new GameObject("Wait0").transform;
            waitPt.SetParent(pickUpGo.transform);
            _pickUp = pickUpGo.AddComponent<PickUpZone>();
            _pickUp.Configure(new[] { waitPt }, null);

            // Player
            var playerGo = new GameObject("Player");
            playerGo.transform.SetParent(_root.transform);
            playerGo.AddComponent<Rigidbody2D>();
            playerGo.AddComponent<PlayerMovement>().Configure(_input, _economy);
            _playerInteractor = playerGo.AddComponent<PlayerInteractor>();
            _playerInteractor.Configure(_input);
        }

        [TearDown]
        public void TearDown()
        {
            GameEvents.ClearAll();
            Object.Destroy(_root);
            Object.DestroyImmediate(_ecoCfg);
            Object.DestroyImmediate(_carData);
        }

        [UnityTest]
        public IEnumerator FullCoreLoop_DropOff_AutoSnap_PickUp_Leaving_AwardsTips()
        {
            var carGo = new GameObject("GuestCar");
            carGo.transform.SetParent(_root.transform);
            var rb = carGo.AddComponent<Rigidbody2D>();
            var carCol = carGo.AddComponent<BoxCollider2D>();
            carCol.size = new Vector2(0.64f, 1.10f);

            var sm = carGo.AddComponent<CarStateMachine>();
            sm.SetParkedDurationForTest(0.15f);
            var phys = carGo.AddComponent<CarPhysics2D>();
            phys.Configure(_carData, _input, _economy);
            carGo.AddComponent<CarAutopilot>();
            var dmg = carGo.AddComponent<CarDamageHandler>();
            dmg.Configure(_economy);
            var interact = carGo.AddComponent<CarInteraction>();
            interact.Configure(_economy, carGo.transform, carGo.transform, carCol);

            sm.Initialize(_carData, GuestType.Normal, Color.red, _lobby, _pickUp);
            sm.TransitionTo(CarState.WaitingDropOff);

            // 1. Collect key / enter car
            Assert.IsTrue(interact.CanInteract(_playerInteractor));
            interact.Interact(_playerInteractor);
            Assert.AreEqual(CarState.DrivenToPark, sm.CurrentState);
            Assert.IsTrue(_playerInteractor.IsDriving);

            // 2. Drive into bonus parking slot & exit to trigger AutoSnap
            carGo.transform.position = _slot.transform.position + new Vector3(0.05f, 0f, 0f);
            rb.linearVelocity = Vector2.zero;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            interact.Interact(_playerInteractor);
            Assert.IsFalse(_playerInteractor.IsDriving);

            yield return new WaitForSeconds(0.25f); // Wait for 0.15s AutoSnap
            Assert.AreEqual(CarState.Parked, sm.CurrentState);
            Assert.AreEqual(13, _economy.Money, "Bonus slot Drop-Off should award $13.");

            // 3. Wait for parked duration -> RequestedPickUp
            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(CarState.RequestedPickUp, sm.CurrentState);

            // 4. Enter car & drive to PickUpZone handover
            interact.Interact(_playerInteractor);
            Assert.AreEqual(CarState.DrivenToPickUp, sm.CurrentState);

            carGo.transform.position = _pickUp.transform.position;
            rb.linearVelocity = Vector2.zero;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            interact.Interact(_playerInteractor);
            Assert.AreEqual(CarState.Leaving, sm.CurrentState);
            Assert.GreaterOrEqual(_economy.Money, 53, "Pick-Up at 5 stars should award $40-$48 on top of $13.");
        }

        [UnityTest]
        public IEnumerator LobbyOverflow_AcceleratesGuestPatienceAt1Point5x()
        {
            var lobbyNormal = new GameObject("LobbyNormal").AddComponent<LobbyZone>();
            lobbyNormal.transform.SetParent(_root.transform);
            lobbyNormal.SetOverflowWaiting(false);

            var lobbyOverflow = new GameObject("LobbyOverflow").AddComponent<LobbyZone>();
            lobbyOverflow.transform.SetParent(_root.transform);
            lobbyOverflow.SetOverflowWaiting(true);

            var g1 = new GameObject("GuestNormal").AddComponent<GuestController>();
            g1.transform.SetParent(_root.transform);
            g1.Initialize(null, _economy, lobbyNormal, 10f, 10f);

            var g2 = new GameObject("GuestOverflow").AddComponent<GuestController>();
            g2.transform.SetParent(_root.transform);
            g2.Initialize(null, _economy, lobbyOverflow, 10f, 10f);

            // Start both simultaneously so they accumulate the exact same Time.deltaTime frames
            g1.StartPatienceForTest(GuestMode.DropOff, 10f);
            g2.StartPatienceForTest(GuestMode.DropOff, 10f);

            yield return new WaitForSeconds(0.3f);

            float normalDrain = 1f - g1.NormalizedPatience;
            float overflowDrain = 1f - g2.NormalizedPatience;

            Assert.AreEqual(1.5f, overflowDrain / normalDrain, 0.05f, "Overflow lobby must accelerate patience drain by 1.5x.");
        }

        [UnityTest]
        public IEnumerator NPCTraffic_BlockedTriggersStarLoss_AndResetsWhenCleared()
        {
            int playerCarLayer = LayerMask.NameToLayer("PlayerCar");
            var blocker = new GameObject("BlockerPlayerCar");
            blocker.transform.SetParent(_root.transform);
            if (playerCarLayer >= 0) blocker.layer = playerCarLayer;
            blocker.transform.position = new Vector3(0f, -0.5f, 0f);
            blocker.AddComponent<BoxCollider2D>().size = new Vector2(0.7f, 1.1f);
            blocker.AddComponent<CarStateMachine>();

            var npcGo = new GameObject("NPC");
            npcGo.transform.SetParent(_root.transform);
            npcGo.transform.position = new Vector3(0f, 0.2f, 0f);
            npcGo.AddComponent<Rigidbody2D>();
            npcGo.AddComponent<BoxCollider2D>().size = new Vector2(0.6f, 1.0f);
            var npc = npcGo.AddComponent<NPCTrafficController>();
            npc.SetAngryThresholdForTest(0.25f);
            npc.Initialize(Vector2.down, 2.5f, null, _economy);

            // Block for > 0.25s -> triggers -1 star
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(NPCState.Blocked, npc.CurrentState);
            Assert.AreEqual(4, _economy.Stars, "Blocking NPC past threshold must deduct 1 star.");

            // Move blocker away -> state returns to Cruising and timer resets to 0
            blocker.transform.position = new Vector3(10f, 10f, 0f);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.AreEqual(NPCState.Cruising, npc.CurrentState);
            Assert.AreEqual(0f, npc.BlockedByPlayerTimer, 0.001f);
        }
    }
}
