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

            // 2. Drive into bonus parking slot crooked/messy & exit — must NOT snap tidy
            Vector3 messyPos = _slot.transform.position + new Vector3(0.14f, -0.08f, 0f);
            float messyRot = 22f;
            carGo.transform.position = messyPos;
            carGo.transform.rotation = Quaternion.Euler(0f, 0f, messyRot);
            rb.linearVelocity = Vector2.zero;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            interact.Interact(_playerInteractor);
            Assert.IsFalse(_playerInteractor.IsDriving);

            yield return null;
            Assert.AreEqual(CarState.Parked, sm.CurrentState);
            Assert.AreEqual(messyPos.x, carGo.transform.position.x, 0.01f, "Parked car must keep its messy X offset without snapping.");
            Assert.AreEqual(messyPos.y, carGo.transform.position.y, 0.01f, "Parked car must keep its messy Y offset without snapping.");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(messyRot, carGo.transform.eulerAngles.z)), 0.5f, "Parked car must keep its messy crooked angle without snapping.");
            Assert.AreEqual(5, _economy.Money, "Bonus slot Drop-Off ($3 * 1.5 -> 5) should award $5.");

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
            Assert.GreaterOrEqual(_economy.Money, 12, "Pick-Up at 5 stars should award $7-$9 on top of $5.");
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
            NPCTrafficController.ResetGlobalStarLossCooldown();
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

        [UnityTest]
        public IEnumerator NPCTraffic_ActiveAutopilotGuestCar_WaitsWithoutStarLoss()
        {
            NPCTrafficController.ResetGlobalStarLossCooldown();
            int playerCarLayer = LayerMask.NameToLayer("PlayerCar");

            var guestCar = new GameObject("AutopilotGuestCar");
            guestCar.transform.SetParent(_root.transform);
            if (playerCarLayer >= 0) guestCar.layer = playerCarLayer;
            guestCar.transform.position = new Vector3(0f, -0.5f, 0f);
            guestCar.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            guestCar.AddComponent<BoxCollider2D>().size = new Vector2(0.6f, 1.0f);
            guestCar.AddComponent<CarStateMachine>();
            var auto = guestCar.AddComponent<CarAutopilot>();

            var target = new GameObject("SlowTarget").transform;
            target.SetParent(_root.transform);
            target.position = new Vector3(0f, -0.55f, 0f);
            auto.FollowPath(null, target, null, 180f);

            var npcGo = new GameObject("PoliteNPC");
            npcGo.transform.SetParent(_root.transform);
            npcGo.transform.position = new Vector3(0f, 0.2f, 0f);
            npcGo.AddComponent<Rigidbody2D>();
            npcGo.AddComponent<BoxCollider2D>().size = new Vector2(0.6f, 1.0f);
            var npc = npcGo.AddComponent<NPCTrafficController>();
            npc.SetAngryThresholdForTest(0.12f);
            npc.Initialize(Vector2.down, 2.5f, null, _economy);

            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(NPCState.Blocked, npc.CurrentState);
            Assert.AreEqual(5, _economy.Stars, "Active autopilot guest car must not cause unfair Star loss.");
        }

        [UnityTest]
        public IEnumerator NPCTraffic_PassesPedestrianBridge_WithoutCollision()
        {
            int npcLayer = LayerMask.NameToLayer("NPCCar");
            int bridgeLayer = LayerMask.NameToLayer("PedestrianBridge");
            if (npcLayer >= 0 && bridgeLayer >= 0)
                Physics2D.IgnoreLayerCollision(npcLayer, bridgeLayer, true);

            var bridgeGo = new GameObject("RoadCapNorth");
            bridgeGo.transform.SetParent(_root.transform);
            if (bridgeLayer >= 0) bridgeGo.layer = bridgeLayer;
            bridgeGo.transform.position = new Vector3(0f, 1.0f, 0f);
            bridgeGo.AddComponent<BoxCollider2D>().size = new Vector2(3.0f, 0.3f);

            var npcGo = new GameObject("CruisingNPC");
            npcGo.transform.SetParent(_root.transform);
            if (npcLayer >= 0) npcGo.layer = npcLayer;
            npcGo.transform.position = new Vector3(0f, 2.0f, 0f);
            npcGo.AddComponent<Rigidbody2D>();
            npcGo.AddComponent<BoxCollider2D>().size = new Vector2(0.58f, 1.04f);
            var npc = npcGo.AddComponent<NPCTrafficController>();
            npc.Initialize(Vector2.down, 3.0f, null, _economy);

            for (int i = 0; i < 35; i++)
                yield return new WaitForFixedUpdate();

            Assert.Less(npcGo.transform.position.y, 0.6f, "NPC Car must pass PedestrianBridge/RoadCap unobstructed.");
            Assert.AreEqual(NPCState.Cruising, npc.CurrentState);
        }

        [UnityTest]
        public IEnumerator Player_CollidesWithPlayerCar_DoesNotWalkThrough()
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            int carLayer = LayerMask.NameToLayer("PlayerCar");
            Assert.IsFalse(Physics2D.GetIgnoreLayerCollision(playerLayer, carLayer),
                "Player and PlayerCar layers must collide solidly.");

            var solidCar = new GameObject("ParkedCar");
            solidCar.transform.SetParent(_root.transform);
            solidCar.layer = carLayer;
            solidCar.transform.position = new Vector3(1.0f, 0f, 0f);
            var cRb = solidCar.AddComponent<Rigidbody2D>();
            cRb.bodyType = RigidbodyType2D.Kinematic;
            solidCar.AddComponent<BoxCollider2D>().size = new Vector2(0.64f, 1.10f);

            _playerInteractor.gameObject.layer = playerLayer;
            _playerInteractor.transform.position = Vector3.zero;
            var pCol = _playerInteractor.gameObject.AddComponent<CircleCollider2D>();
            pCol.radius = 0.14f;
            _input.SetSyntheticMove(Vector2.right);

            for (int i = 0; i < 35; i++)
                yield return new WaitForFixedUpdate();

            Assert.Less(_playerInteractor.transform.position.x, 0.70f,
                "Player must be stopped by solid car collider instead of walking through.");
        }

        [UnityTest]
        public IEnumerator Player_CollidesWithGuest_DoesNotWalkThrough()
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            int guestLayer = LayerMask.NameToLayer("Guest");
            Assert.GreaterOrEqual(guestLayer, 0, "Guest layer must exist in TagManager.");
            Physics2D.IgnoreLayerCollision(playerLayer, guestLayer, false);

            var carGo = new GameObject("DropOffCar");
            carGo.transform.SetParent(_root.transform);
            var carSm = carGo.AddComponent<CarStateMachine>();
            carSm.Initialize(_carData, GuestType.Normal, Color.white, _lobby, _pickUp);

            var guestGo = new GameObject("WaitingGuest");
            guestGo.transform.SetParent(_root.transform);
            guestGo.layer = guestLayer;
            guestGo.transform.position = new Vector3(0.75f, 0f, 0f);
            var guestCol = guestGo.AddComponent<CircleCollider2D>();
            guestCol.radius = 0.13f;
            guestCol.enabled = false;
            var guest = guestGo.AddComponent<GuestController>();
            guest.Initialize(carSm, _economy, _lobby, 20f, 20f);

            carSm.TransitionTo(CarState.WaitingDropOff);
            Assert.IsTrue(guestCol.enabled, "Guest collider must enable when waiting for Drop-Off.");

            _playerInteractor.gameObject.layer = playerLayer;
            _playerInteractor.transform.position = Vector3.zero;
            var pCol = _playerInteractor.gameObject.AddComponent<CircleCollider2D>();
            pCol.radius = 0.14f;
            _input.SetSyntheticMove(Vector2.right);

            for (int i = 0; i < 40; i++)
                yield return new WaitForFixedUpdate();

            Assert.Less(_playerInteractor.transform.position.x, 0.62f,
                "Player must collide with waiting Guest instead of walking through.");
        }

        [UnityTest]
        public IEnumerator LobbyQueue_WaitsUntilFrontCarMovesAway_AndBrakesForObstacle()
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            int carLayer = LayerMask.NameToLayer("PlayerCar");

            var slot0 = new GameObject("Slot0").transform;
            var slot1 = new GameObject("Slot1").transform;
            var slot2 = new GameObject("Slot2").transform;
            slot0.SetParent(_root.transform);
            slot1.SetParent(_root.transform);
            slot2.SetParent(_root.transform);
            slot0.position = new Vector3(-7.50f, -0.10f, 0f);
            slot1.position = new Vector3(-7.50f, 1.35f, 0f);
            slot2.position = new Vector3(-7.50f, 2.80f, 0f);
            _lobby.Configure(new[] { slot0, slot1, slot2 }, null, null, null);

            var promoted = new System.Collections.Generic.List<(object car, int slot)>();
            _lobby.OnCarPromotedInQueue += (obj, idx, _) => promoted.Add((obj, idx));

            var car0 = new GameObject("Car0");
            car0.transform.SetParent(_root.transform);
            car0.layer = carLayer;
            car0.transform.position = slot0.position;
            car0.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            car0.AddComponent<BoxCollider2D>().size = new Vector2(0.64f, 1.10f);

            var car1 = new GameObject("Car1");
            car1.transform.SetParent(_root.transform);
            car1.layer = carLayer;
            car1.transform.position = slot1.position;
            car1.transform.rotation = Quaternion.Euler(0f, 0f, 180f);
            car1.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            car1.AddComponent<BoxCollider2D>().size = new Vector2(0.64f, 1.10f);
            var auto1 = car1.AddComponent<CarAutopilot>();

            var car2 = new GameObject("Car2");
            car2.transform.SetParent(_root.transform);
            car2.layer = carLayer;
            car2.transform.position = slot2.position;

            Assert.AreEqual(0, _lobby.ReserveDropOffSlot(car0, out _));
            Assert.AreEqual(1, _lobby.ReserveDropOffSlot(car1, out _));
            Assert.AreEqual(2, _lobby.ReserveDropOffSlot(car2, out _));

            _lobby.BeginDepartFromSlot(0, car0.transform);
            for (int i = 0; i < 4; i++)
                yield return null;

            Assert.AreEqual(0, promoted.Count,
                "Behind cars must wait until front departing car physically moves clear.");

            // Move departing car clear (> 1.05 u) of Slot[0]
            car0.transform.position = new Vector3(-6.00f, -0.10f, 0f);
            for (int i = 0; i < 3; i++)
                yield return null;

            Assert.AreEqual(2, promoted.Count, "Both behind cars must promote one slot forward.");
            Assert.IsTrue(promoted.Exists(p => ReferenceEquals(p.car, car1) && p.slot == 0));
            Assert.IsTrue(promoted.Exists(p => ReferenceEquals(p.car, car2) && p.slot == 1));

            // Place Player directly in front of advancing Car1 and ensure autopilot brakes
            _playerInteractor.gameObject.layer = playerLayer;
            _playerInteractor.transform.position = new Vector3(-7.50f, 0.72f, 0f);
            _playerInteractor.gameObject.AddComponent<CircleCollider2D>().radius = 0.14f;

            auto1.FollowPath(null, slot0, null, 180f);
            for (int i = 0; i < 10; i++)
                yield return new WaitForFixedUpdate();

            Assert.IsTrue(auto1.IsBrakingForObstacle,
                "Advancing lobby car must brake when Player or another car is in front of it.");
        }

        [UnityTest]
        public IEnumerator RageQuitCar_OvertakesBlockedFrontCar_WithoutColliding()
        {
            int carLayer = LayerMask.NameToLayer("PlayerCar");

            var exitPathGo = new GameObject("ExitPath");
            exitPathGo.transform.SetParent(_root.transform);
            var wp0 = new GameObject("W0").transform; wp0.SetParent(exitPathGo.transform); wp0.position = new Vector3(-6.80f, -3.60f, 0f);
            var wp1 = new GameObject("W1").transform; wp1.SetParent(exitPathGo.transform); wp1.position = new Vector3(-1.00f, -3.60f, 0f);
            var wp2 = new GameObject("W2").transform; wp2.SetParent(exitPathGo.transform); wp2.position = new Vector3(-1.00f, -6.40f, 0f);
            var exitPath = exitPathGo.AddComponent<WaypointPath>();
            exitPath.SetWaypoints(new[] { wp0, wp1, wp2 });

            var blocker = new GameObject("FrontQueuedCar");
            blocker.transform.SetParent(_root.transform);
            blocker.layer = carLayer;
            blocker.transform.position = new Vector3(-7.50f, -0.10f, 0f);
            blocker.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            blocker.AddComponent<BoxCollider2D>().size = new Vector2(0.64f, 1.10f);

            var angry = new GameObject("AngryCar");
            angry.transform.SetParent(_root.transform);
            angry.layer = carLayer;
            angry.transform.position = new Vector3(-7.50f, 1.35f, 0f);
            angry.transform.rotation = Quaternion.Euler(0f, 0f, 180f);
            angry.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            angry.AddComponent<BoxCollider2D>().size = new Vector2(0.64f, 1.10f);
            var auto = angry.AddComponent<CarAutopilot>();

            bool completed = false;
            auto.FollowExitWithOvertake(exitPath, () => completed = true);

            float minDist = float.MaxValue;
            float maxPullOutX = angry.transform.position.x;

            for (int i = 0; i < 480 && !completed; i++)
            {
                yield return new WaitForFixedUpdate();
                float dist = Vector2.Distance(angry.transform.position, blocker.transform.position);
                if (dist < minDist) minDist = dist;
                if (angry.transform.position.x > maxPullOutX) maxPullOutX = angry.transform.position.x;
            }

            Assert.IsTrue(completed, "Rage-quit car should complete exit path via bypass overtake.");
            Assert.Greater(maxPullOutX, -6.65f, "Rage-quit car must steer out right to bypass queued front car.");
            Assert.Greater(minDist, 0.65f, "Rage-quit overtake car must not plow through front queued car.");
        }

        [UnityTest]
        public IEnumerator PlayerCar_CollidesWithGuest_DoesNotDriveThrough()
        {
            int carLayer = LayerMask.NameToLayer("PlayerCar");
            int guestLayer = LayerMask.NameToLayer("Guest");
            Assert.GreaterOrEqual(guestLayer, 0, "Guest layer must exist in TagManager.");
            Physics2D.IgnoreLayerCollision(carLayer, guestLayer, false);

            var waitCarGo = new GameObject("WaitCarForGuest");
            waitCarGo.transform.SetParent(_root.transform);
            waitCarGo.transform.position = new Vector3(0.50f, 0f, 0f);
            var waitCarSm = waitCarGo.AddComponent<CarStateMachine>();
            waitCarSm.Initialize(_carData, GuestType.Normal, Color.white, _lobby, _pickUp);

            var guestGo = new GameObject("BlockingGuest");
            guestGo.transform.SetParent(_root.transform);
            guestGo.layer = guestLayer;
            guestGo.transform.position = new Vector3(1.1f, 0f, 0f);
            var guestCol = guestGo.AddComponent<CircleCollider2D>();
            guestCol.radius = 0.13f;
            var guest = guestGo.AddComponent<GuestController>();
            guest.Initialize(waitCarSm, _economy, _lobby, 20f, 20f);
            waitCarSm.TransitionTo(CarState.WaitingDropOff);
            guestGo.transform.position = new Vector3(1.1f, 0f, 0f);

            var drivenCar = new GameObject("DrivenPlayerCar");
            drivenCar.transform.SetParent(_root.transform);
            drivenCar.layer = carLayer;
            drivenCar.transform.position = Vector3.zero;
            drivenCar.transform.rotation = Quaternion.Euler(0f, 0f, -90f); // Facing right toward guest
            drivenCar.AddComponent<Rigidbody2D>();
            drivenCar.AddComponent<BoxCollider2D>().size = new Vector2(0.58f, 1.04f);
            drivenCar.AddComponent<CarStateMachine>().TransitionTo(CarState.DrivenToPark);
            var physics = drivenCar.AddComponent<CarPhysics2D>();
            physics.Configure(_carData, _input, _economy);
            physics.SetDriverInputEnabled(true);
            _input.SetSyntheticMove(new Vector2(0f, 1f)); // Drive straight into guest

            for (int i = 0; i < 45; i++)
                yield return new WaitForFixedUpdate();

            Assert.Less(drivenCar.transform.position.x, 0.65f,
                "Driven PlayerCar must collide with Guest and never drive through them.");
        }

        [UnityTest]
        public IEnumerator PickUpGuest_SpawningOnPlayer_NudgesPlayerClearSoPlayerCanStillWalk()
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            int guestLayer = LayerMask.NameToLayer("Guest");
            Physics2D.IgnoreLayerCollision(playerLayer, guestLayer, false);

            var waitPt = new GameObject("PickUpWait").transform;
            waitPt.SetParent(_root.transform);
            waitPt.position = new Vector3(-2.45f, 0.20f, 0f);
            _pickUp.Configure(new[] { waitPt }, null);

            _playerInteractor.gameObject.layer = playerLayer;
            _playerInteractor.transform.position = waitPt.position; // Player stands right on PickUp spawn!
            _playerInteractor.GetComponent<Rigidbody2D>().position = waitPt.position;
            var pCol = _playerInteractor.gameObject.AddComponent<CircleCollider2D>();
            pCol.radius = 0.14f;

            var parkedCarGo = new GameObject("ParkedCarForPickUp");
            parkedCarGo.transform.SetParent(_root.transform);
            var sm = parkedCarGo.AddComponent<CarStateMachine>();
            sm.Initialize(_carData, GuestType.Normal, Color.white, _lobby, _pickUp);
            sm.SetParkedDurationForTest(0.05f);
            sm.TransitionTo(CarState.Parked);

            var guestGo = new GameObject("PickUpGuest");
            guestGo.transform.SetParent(_root.transform);
            guestGo.layer = guestLayer;
            var gCol = guestGo.AddComponent<CircleCollider2D>();
            gCol.radius = 0.13f;
            gCol.enabled = false;
            var guest = guestGo.AddComponent<GuestController>();
            guest.Initialize(sm, _economy, _lobby, 20f, 20f);

            yield return new WaitForSeconds(0.12f);
            Assert.IsTrue(gCol.enabled, "PickUp guest must spawn and enable collider.");

            // Now Player holds right/down WASD and must be able to walk freely away!
            Vector3 posRightAfterSpawn = _playerInteractor.transform.position;
            _input.SetSyntheticMove(Vector2.down);
            for (int i = 0; i < 20; i++)
                yield return new WaitForFixedUpdate();

            Assert.Less(_playerInteractor.transform.position.y, posRightAfterSpawn.y - 0.35f,
                "Player must never remain stuck when a PickUp guest spawns right where Player was standing.");
        }

        [UnityTest]
        public IEnumerator LobbyEntryPath_ConvergesSmoothlyTo180Deg_WithoutArrivalSnap()
        {
            int carLayer = LayerMask.NameToLayer("PlayerCar");

            var pathGo = new GameObject("EntryPath");
            pathGo.transform.SetParent(_root.transform);
            Vector2[] pts =
            {
                new Vector2(-1.00f, 6.40f),
                new Vector2(-1.00f, 4.90f),
                new Vector2(-1.35f, 4.00f),
                new Vector2(-2.25f, 3.65f),
                new Vector2(-3.60f, 3.70f),
                new Vector2(-5.10f, 3.75f),
                new Vector2(-6.50f, 3.55f),
                new Vector2(-7.25f, 3.15f),
                new Vector2(-7.50f, 2.75f),
                new Vector2(-7.50f, 2.40f)
            };
            var wps = new Transform[pts.Length];
            for (int i = 0; i < pts.Length; i++)
            {
                var t = new GameObject($"W{i}").transform;
                t.SetParent(pathGo.transform);
                t.position = pts[i];
                wps[i] = t;
            }
            var entryPath = pathGo.AddComponent<WaypointPath>();
            entryPath.SetWaypoints(wps);

            var slot0 = new GameObject("Slot0").transform;
            slot0.SetParent(_root.transform);
            slot0.position = new Vector3(-7.50f, -0.75f, 0f);

            var carGo = new GameObject("EntryCar");
            carGo.transform.SetParent(_root.transform);
            carGo.layer = carLayer;
            carGo.transform.position = pts[0];
            carGo.transform.rotation = Quaternion.Euler(0f, 0f, 180f);
            carGo.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            carGo.AddComponent<BoxCollider2D>().size = new Vector2(0.58f, 1.04f);
            var auto = carGo.AddComponent<CarAutopilot>();

            bool done = false;
            float maxSingleFrameRotJump = 0f;
            float prevRot = carGo.transform.eulerAngles.z;

            auto.FollowPath(entryPath, slot0, () => done = true, 180f);

            for (int i = 0; i < 420 && !done; i++)
            {
                yield return new WaitForFixedUpdate();
                float curRot = carGo.transform.eulerAngles.z;
                float jump = Mathf.Abs(Mathf.DeltaAngle(prevRot, curRot));
                if (jump > maxSingleFrameRotJump) maxSingleFrameRotJump = jump;
                prevRot = curRot;
            }

            Assert.IsTrue(done, "Lobby entry car should complete entry cleanly.");
            Assert.Less(maxSingleFrameRotJump, 5.0f, "Lobby entry car must never snap its rotation abruptly on arrival.");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(180f, carGo.transform.eulerAngles.z)), 1.5f);
        }

        [UnityTest]
        public IEnumerator PickUpExit_ParkedFacingNorth_PullsOutSmoothRoundaboutLoopWithoutSnap()
        {
            int carLayer = LayerMask.NameToLayer("PlayerCar");

            var pathGo = new GameObject("PickUpExitPath");
            pathGo.transform.SetParent(_root.transform);
            Vector2[] pts =
            {
                new Vector2(-3.55f, -1.60f),
                new Vector2(-3.45f, -3.05f),
                new Vector2(-2.55f, -3.65f),
                new Vector2(-1.45f, -3.90f),
                new Vector2(-1.02f, -4.65f),
                new Vector2(-1.00f, -6.50f)
            };
            var wps = new Transform[pts.Length];
            for (int i = 0; i < pts.Length; i++)
            {
                var t = new GameObject($"W{i}").transform;
                t.SetParent(pathGo.transform);
                t.position = pts[i];
                wps[i] = t;
            }
            var exitPath = pathGo.AddComponent<WaypointPath>();
            exitPath.SetWaypoints(wps);

            var carGo = new GameObject("PickUpExitCar");
            carGo.transform.SetParent(_root.transform);
            carGo.layer = carLayer;
            carGo.transform.position = new Vector3(-3.42f, 0.90f, 0f);
            carGo.transform.rotation = Quaternion.identity; // Parked facing North (+Y)
            carGo.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            carGo.AddComponent<BoxCollider2D>().size = new Vector2(0.58f, 1.04f);
            var auto = carGo.AddComponent<CarAutopilot>();

            bool done = false;
            float maxJump = 0f;
            float minLeftX = carGo.transform.position.x;
            float prevRot = carGo.transform.eulerAngles.z;

            auto.FollowExitSmart(exitPath, () => done = true);

            for (int i = 0; i < 480 && !done; i++)
            {
                yield return new WaitForFixedUpdate();
                float curRot = carGo.transform.eulerAngles.z;
                float jump = Mathf.Abs(Mathf.DeltaAngle(prevRot, curRot));
                if (jump > maxJump) maxJump = jump;
                if (carGo.transform.position.x < minLeftX) minLeftX = carGo.transform.position.x;
                prevRot = curRot;
            }

            Assert.IsTrue(done, "PickUp car parked facing North must complete exit smoothly.");
            Assert.Less(minLeftX, -5.0f, "PickUp car facing North should sweep forward around the roundabout rather than spinning stiffly in place.");
            Assert.Less(maxJump, 5.0f, "Customer exit steering must stay smooth with zero snap.");
        }

        [UnityTest]
        public IEnumerator PickUpGuest_RageQuit_DrivesCarOutOfParkingLotAndDestroys()
        {
            int carLayer = LayerMask.NameToLayer("PlayerCar");

            var waitPt = new GameObject("PickUpWaitForRQ").transform;
            waitPt.SetParent(_root.transform);
            waitPt.position = new Vector3(-2.45f, 0.20f, 0f);
            _pickUp.Configure(new[] { waitPt }, null);

            var carGo = new GameObject("ParkedCarRQ");
            carGo.transform.SetParent(_root.transform);
            carGo.layer = carLayer;
            carGo.transform.position = new Vector3(4.95f, -4.10f, 0f);
            carGo.transform.rotation = Quaternion.identity;
            carGo.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            carGo.AddComponent<BoxCollider2D>().size = new Vector2(0.58f, 1.04f);
            var sm = carGo.AddComponent<CarStateMachine>();
            carGo.AddComponent<CarAutopilot>();
            sm.Initialize(_carData, GuestType.Normal, Color.yellow, _lobby, _pickUp);
            _slot.Occupy(sm);
            sm.AssignedSlot = _slot;
            sm.SetParkedDurationForTest(0.05f);
            sm.TransitionTo(CarState.Parked);

            var guestGo = new GameObject("GuestRQ");
            guestGo.transform.SetParent(_root.transform);
            var guestSr = guestGo.AddComponent<SpriteRenderer>();
            var guest = guestGo.AddComponent<GuestController>();
            guest.Initialize(sm, _economy, _lobby, 20f, 0.12f);

            // Wait for parked -> RequestedPickUp -> rage-quit expiry
            yield return new WaitForSeconds(0.30f);

            Assert.IsFalse(_slot.IsOccupied, "Parking slot must be released immediately on PickUp rage-quit.");
            Assert.AreEqual(CarState.Leaving, sm.CurrentState, "Rage-quit PickUp car must leave immediately instead of getting stuck in AbandonedLocked.");
            Assert.IsTrue(guestGo != null && guestSr.enabled, "Angry PickUp guest must wait for their car to arrive before leaving.");

            // Wait for car to pick up guest, drive off the map, and destroy both cleanly
            for (int i = 0; i < 600 && carGo != null; i++)
                yield return new WaitForFixedUpdate();

            Assert.IsTrue(carGo == null, "Rage-quit PickUp car must drive off the map and destroy itself cleanly.");
            Assert.IsTrue(guestGo == null, "Rage-quit PickUp guest must board and despawn once their car arrives.");
        }

        [UnityTest]
        public IEnumerator ForceResetToSpawn_WhileDriving_RestoresPlayerAndCameraTarget()
        {
            var carGo = new GameObject("DrivenCarAtShiftEnd");
            carGo.transform.SetParent(_root.transform);
            var rb = carGo.AddComponent<Rigidbody2D>();
            var col = carGo.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.58f, 1.04f);
            carGo.AddComponent<CarStateMachine>();
            carGo.AddComponent<CarPhysics2D>().Configure(_carData, _input, _economy);
            var interact = carGo.AddComponent<CarInteraction>();
            interact.Configure(_economy, carGo.transform, carGo.transform, col);

            Transform latestCameraTarget = null;
            System.Action<Transform, Rigidbody2D> onCam = (t, _) => latestCameraTarget = t;
            GameEvents.OnCameraTargetChanged += onCam;

            try
            {
                Vector3 spawnPos = _playerInteractor.transform.position;
                _playerInteractor.EnterVehicle(carGo.transform, interact, rb);
                Assert.IsTrue(_playerInteractor.IsDriving);

                _playerInteractor.transform.position = new Vector3(5f, 3f, 0f);
                _playerInteractor.ForceResetToSpawn();
                yield return null;

                Assert.IsFalse(_playerInteractor.IsDriving, "Player must exit vehicle on shift reset.");
                Assert.AreEqual(_playerInteractor.transform, latestCameraTarget, "Camera must re-target Player on shift reset.");
                Assert.Less(Vector2.Distance(_playerInteractor.transform.position, spawnPos), 0.05f, "Player must return to spawn position.");
            }
            finally
            {
                GameEvents.OnCameraTargetChanged -= onCam;
            }
        }

        [UnityTest]
        public IEnumerator PlayerBumpingCar_DoesNotFlingCar()
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            int carLayer = LayerMask.NameToLayer("PlayerCar");

            var carGo = new GameObject("HeavyCar");
            carGo.transform.SetParent(_root.transform);
            carGo.layer = carLayer;
            carGo.transform.position = new Vector3(0.75f, 0f, 0f);
            var cRb = carGo.AddComponent<Rigidbody2D>();
            carGo.AddComponent<BoxCollider2D>().size = new Vector2(0.58f, 1.04f);
            carGo.AddComponent<CarStateMachine>();
            carGo.AddComponent<CarPhysics2D>().Configure(_carData, _input, _economy);

            _playerInteractor.gameObject.layer = playerLayer;
            _playerInteractor.transform.position = Vector3.zero;
            _playerInteractor.gameObject.AddComponent<CircleCollider2D>().radius = 0.14f;
            _input.SetSyntheticMove(Vector2.right);

            for (int i = 0; i < 40; i++)
                yield return new WaitForFixedUpdate();

            Assert.GreaterOrEqual(cRb.mass, 20f, "Car Rigidbody2D mass must stay heavy so Player cannot fling it.");
            Assert.Less(Mathf.Abs(carGo.transform.position.x - 0.75f), 0.12f, "Player bumping a car must not fling it across the map.");
        }

        [UnityTest]
        public IEnumerator DropOffGuest_GoesInsideCar_WhileAdvancingInQueue_AndExitsWhenStopped()
        {
            int carLayer = LayerMask.NameToLayer("PlayerCar");

            var slot0 = new GameObject("QueueSlot0").transform;
            slot0.SetParent(_root.transform);
            slot0.position = new Vector3(-6.78f, -1.35f, 0f);

            var carGo = new GameObject("QueueCar");
            carGo.transform.SetParent(_root.transform);
            if (carLayer >= 0) carGo.layer = carLayer;
            carGo.transform.position = new Vector3(-6.91f, 0.45f, 0f);
            carGo.transform.rotation = Quaternion.Euler(0f, 0f, 180f);
            carGo.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            carGo.AddComponent<BoxCollider2D>().size = new Vector2(0.58f, 1.04f);
            var sm = carGo.AddComponent<CarStateMachine>();
            var auto = carGo.AddComponent<CarAutopilot>();
            sm.Initialize(_carData, GuestType.Normal, Color.cyan, _lobby, _pickUp);

            var guestGo = new GameObject("QueueGuest");
            guestGo.transform.SetParent(_root.transform);
            var sr = guestGo.AddComponent<SpriteRenderer>();
            var col = guestGo.AddComponent<CircleCollider2D>();
            col.enabled = false;
            var guest = guestGo.AddComponent<GuestController>();
            guest.Initialize(sm, _economy, _lobby, 20f, 20f);

            sm.TransitionTo(CarState.WaitingDropOff);
            yield return null;
            Assert.IsTrue(sr.enabled, "Guest should be visible beside stopped Drop-Off car.");
            Assert.IsTrue(col.enabled, "Guest collider should be enabled beside stopped Drop-Off car.");

            bool arrived = false;
            auto.FollowPath(null, slot0, () => arrived = true, 180f);
            yield return null;

            Assert.IsTrue(auto.IsActive, "Car autopilot should be active while advancing in queue.");
            Assert.IsFalse(sr.enabled, "Guest sprite must hide (inside car) while advancing in queue.");
            Assert.IsFalse(col.enabled, "Guest collider must disable while inside advancing car.");
            Assert.Less(Vector2.Distance(guestGo.transform.position, carGo.transform.position), 0.05f,
                "Guest transform should stay centered on car while inside.");

            for (int i = 0; i < 180 && !arrived; i++)
                yield return new WaitForFixedUpdate();
            yield return null;

            Assert.IsTrue(arrived, "Queue car must arrive at front slot.");
            Assert.IsTrue(sr.enabled, "Guest must step back out beside car once stopped.");
            Assert.IsTrue(col.enabled, "Guest collider must re-enable once stopped.");
            Assert.Greater(Vector2.Distance(guestGo.transform.position, carGo.transform.position), 0.50f,
                "Guest should stand beside the car again after arriving.");
        }

        [UnityTest]
        public IEnumerator ParkingSlot_HighlightOnlyVisibleWhenReadyToPark_HiddenWhenIdleOrOccupied()
        {
            var hlGo = new GameObject("Highlight");
            hlGo.transform.SetParent(_slot.transform);
            var hlSr = hlGo.AddComponent<SpriteRenderer>();
            _slot.Configure(false, hlSr);
            yield return null;

            Assert.IsFalse(hlSr.enabled, "Highlight must be hidden when slot is idle.");

            _slot.SetHighlight(true);
            Assert.IsTrue(hlSr.enabled, "Highlight must show when a car can park in this slot.");

            _slot.Occupy(new object());
            Assert.IsFalse(hlSr.enabled, "Highlight must disappear once a car is parked in this slot.");

            _slot.Release();
            Assert.IsFalse(hlSr.enabled, "Highlight must stay hidden after car leaves until another car is ready.");
        }
    }
}
