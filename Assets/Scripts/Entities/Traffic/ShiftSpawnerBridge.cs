using System.Collections.Generic;
using UnityEngine;
using ValetNgebut.Core;
using ValetNgebut.Data;
using ValetNgebut.Input;
using ValetNgebut.World;

namespace ValetNgebut.Entities
{
    /// <summary>
    /// Bridges ShiftManager spawn events to concrete Entity prefabs & World paths without circular asmdef dependencies.
    /// </summary>
    public class ShiftSpawnerBridge : MonoBehaviour
    {
        [Header("Managers & World")]
        [SerializeField] private ShiftManager shiftManager;
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private GameInputReader inputReader;
        [SerializeField] private LobbyZone lobbyZone;
        [SerializeField] private PickUpZone pickUpZone;
        [SerializeField] private ArenaBounds arenaBounds;

        [Header("Prefabs & Data")]
        [SerializeField] private CarStateMachine[] carPrefabs;
        [SerializeField] private GuestController guestPrefab;
        [SerializeField] private NPCTrafficController npcPrefab;

        [Header("NPC Lane Spawns")]
        [SerializeField] private Transform npcNorthSpawn; // Left lane moving down
        [SerializeField] private Transform npcSouthSpawn; // Right lane moving up

        private readonly List<CarStateMachine> _overflowQueue = new List<CarStateMachine>();
        private readonly HashSet<CarStateMachine> _trackedWaveCars = new HashSet<CarStateMachine>();
        private readonly List<CarStateMachine> _destroyedCache = new List<CarStateMachine>();
        private int _lastNormalColorIndex = -1;

        private void Awake()
        {
            if (shiftManager == null) shiftManager = FindFirstObjectByType<ShiftManager>();
            if (economyManager == null) economyManager = FindFirstObjectByType<EconomyManager>();
            if (inputReader == null) inputReader = FindFirstObjectByType<GameInputReader>();
            if (lobbyZone == null) lobbyZone = FindFirstObjectByType<LobbyZone>();
            if (pickUpZone == null) pickUpZone = FindFirstObjectByType<PickUpZone>();
            if (arenaBounds == null) arenaBounds = FindFirstObjectByType<ArenaBounds>();
        }

        private void OnEnable()
        {
            if (shiftManager != null)
            {
                shiftManager.OnSpawnGuestCarRequested += HandleSpawnGuestCar;
                shiftManager.OnSpawnNPCTrafficRequested += HandleSpawnNPC;
            }
            if (lobbyZone != null)
            {
                lobbyZone.OnCarPromotedInQueue += HandleCarPromotedInQueue;
            }
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            if (shiftManager != null)
            {
                shiftManager.OnSpawnGuestCarRequested -= HandleSpawnGuestCar;
                shiftManager.OnSpawnNPCTrafficRequested -= HandleSpawnNPC;
            }
            if (lobbyZone != null)
            {
                lobbyZone.OnCarPromotedInQueue -= HandleCarPromotedInQueue;
            }
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        }

        public void Configure(
            ShiftManager shift,
            EconomyManager eco,
            GameInputReader input,
            LobbyZone lobby,
            PickUpZone pickUp,
            ArenaBounds bounds,
            CarStateMachine[] cars,
            GuestController guest,
            NPCTrafficController npc,
            Transform northSpawn,
            Transform southSpawn)
        {
            if (lobbyZone != null)
            {
                lobbyZone.OnCarPromotedInQueue -= HandleCarPromotedInQueue;
            }

            shiftManager = shift;
            economyManager = eco;
            inputReader = input;
            lobbyZone = lobby;
            pickUpZone = pickUp;
            arenaBounds = bounds;
            carPrefabs = cars;
            guestPrefab = guest;
            npcPrefab = npc;
            npcNorthSpawn = northSpawn;
            npcSouthSpawn = southSpawn;

            if (isActiveAndEnabled && lobbyZone != null)
            {
                lobbyZone.OnCarPromotedInQueue += HandleCarPromotedInQueue;
            }
        }

        private void Update()
        {
            if (_trackedWaveCars.Count > 0)
            {
                _destroyedCache.Clear();
                foreach (var tracked in _trackedWaveCars)
                {
                    if (tracked == null)
                        _destroyedCache.Add(tracked);
                }
                for (int i = 0; i < _destroyedCache.Count; i++)
                {
                    _trackedWaveCars.Remove(_destroyedCache[i]);
                    shiftManager?.NotifyGuestResolved();
                }
            }

            if (lobbyZone == null) return;

            for (int i = _overflowQueue.Count - 1; i >= 0; i--)
            {
                if (_overflowQueue[i] == null)
                {
                    _overflowQueue.RemoveAt(i);
                    continue;
                }

                if (lobbyZone.HasFreeSlot())
                {
                    CarStateMachine waitingCar = _overflowQueue[i];
                    _overflowQueue.RemoveAt(i);
                    waitingCar.IsWaitingInOverflow = false;
                    SendCarToLobbySlot(waitingCar);
                    break;
                }
            }

            lobbyZone.SetOverflowWaiting(_overflowQueue.Count > 0);
        }

        private void HandleSpawnGuestCar(CarType carType, GuestType guestType)
        {
            if (lobbyZone == null || carPrefabs == null || carPrefabs.Length == 0) return;

            // Avoid spawning stacked cars if spawn area is still occupied
            if (lobbyZone.EntryPath != null && lobbyZone.EntryPath.Count > 0)
            {
                Vector2 checkPos = lobbyZone.EntryPath.GetPoint(0);
                int carLayer = LayerMask.NameToLayer("PlayerCar");
                if (carLayer >= 0 && Physics2D.OverlapCircle(checkPos, 1.35f, 1 << carLayer) != null)
                {
                    shiftManager?.DeferGuestSpawn(1.0f);
                    return;
                }
            }

            // Avoid piling more than one overflow car at the entrance
            if (!lobbyZone.HasFreeSlot() && _overflowQueue.Count >= 1)
            {
                shiftManager?.DeferGuestSpawn(1.0f);
                return;
            }

            CarStateMachine prefab = FindCarPrefab(carType);
            if (prefab == null) prefab = carPrefabs[0];

            Vector3 spawnPos = lobbyZone.EntryPath != null && lobbyZone.EntryPath.Count > 0
                ? (Vector3)lobbyZone.EntryPath.GetPoint(0)
                : lobbyZone.transform.position;

            Quaternion spawnRot = Quaternion.identity;
            if (lobbyZone.EntryPath != null && lobbyZone.EntryPath.Count >= 2)
            {
                Vector2 dir = lobbyZone.EntryPath.GetPoint(1) - lobbyZone.EntryPath.GetPoint(0);
                if (dir.sqrMagnitude > 0.001f)
                {
                    float angleZ = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                    spawnRot = Quaternion.Euler(0f, 0f, angleZ);
                }
            }

            CarStateMachine car = Instantiate(prefab, spawnPos, spawnRot);
            CarDataSO data = car.GetComponent<CarPhysics2D>()?.CarData;
            Color color = PickCarColor(data, guestType);

            car.Initialize(data, guestType, color, lobbyZone, pickUpZone);
            if (shiftManager != null && shiftManager.ActiveShift != null)
            {
                car.SetParkedDurationRange(
                    shiftManager.ActiveShift.parkedDurationMin,
                    shiftManager.ActiveShift.parkedDurationMax);
            }

            var physics = car.GetComponent<CarPhysics2D>();
            if (physics != null)
            {
                float rain = shiftManager != null && shiftManager.ActiveShift != null
                    ? shiftManager.ActiveShift.rainFrictionPenalty
                    : 0f;
                physics.Configure(data, inputReader, economyManager, rain);
            }

            var damage = car.GetComponent<CarDamageHandler>();
            damage?.Configure(economyManager);

            var visuals = car.GetComponent<CarVisuals>();
            visuals?.ApplyColor();

            RegisterWaveCar(car);
            shiftManager?.NotifyGuestSpawned();

            if (guestPrefab != null && shiftManager != null && shiftManager.ActiveShift != null)
            {
                GuestController guest = Instantiate(guestPrefab, spawnPos, Quaternion.identity);
                guest.Initialize(
                    car,
                    economyManager,
                    lobbyZone,
                    shiftManager.ActiveShift.dropOffPatienceSec,
                    shiftManager.ActiveShift.pickUpPatienceSec);
            }

            if (lobbyZone.HasFreeSlot())
            {
                SendCarToLobbySlot(car);
            }
            else
            {
                car.IsWaitingInOverflow = true;
                _overflowQueue.Add(car);
                lobbyZone.SetOverflowWaiting(true);
                GameEvents.RaiseAudioSfx("NPCHonk");

                var autopilot = car.GetComponent<CarAutopilot>();
                if (autopilot != null)
                {
                    var overflowCtrl = BuildOverflowSplinePoints(lobbyZone.EntryPath, lobbyZone.OverflowWaitPoint);
                    autopilot.FollowControlPoints(overflowCtrl, lobbyZone.OverflowWaitPoint, null, 90f, brakeOnArrival: true);
                }
            }
        }

        private static List<Vector2> BuildOverflowSplinePoints(WaypointPath entryPath, Transform overflowWait)
        {
            var pts = new List<Vector2>();
            Vector2 waitPos = overflowWait != null ? (Vector2)overflowWait.position : new Vector2(-3.50f, 3.30f);
            if (entryPath != null)
            {
                for (int i = 0; i < entryPath.Count; i++)
                {
                    Vector2 p = entryPath.GetPoint(i);
                    pts.Add(p);
                    if (p.x <= waitPos.x + 0.5f && p.y <= 3.55f)
                        break;
                }
            }
            if (pts.Count == 0 || Vector2.Distance(pts[pts.Count - 1], waitPos) > 0.15f)
                pts.Add(waitPos);
            return pts;
        }

        private void SendCarToLobbySlot(CarStateMachine car)
        {
            int slotIdx = lobbyZone.ReserveDropOffSlot(car, out Transform slotTransform);
            car.ReservedLobbySlotIndex = slotIdx;

            var autopilot = car.GetComponent<CarAutopilot>();
            if (autopilot != null)
            {
                var control = BuildLobbySplinePoints(lobbyZone.EntryPath, slotIdx);
                // Follow exact spline tangent (unless entryPath was not provided)
                float? targetRot = (lobbyZone.EntryPath != null && lobbyZone.EntryPath.Count >= 2)
                    ? (float?)null
                    : (slotTransform != null ? slotTransform.eulerAngles.z : 180f);
                autopilot.FollowControlPoints(control, null, () =>
                {
                    if (car != null && car.CurrentState == CarState.IncomingLobby)
                    {
                        car.TransitionTo(CarState.WaitingDropOff);
                    }
                }, targetRot, brakeOnArrival: true);
            }
            else
            {
                car.TransitionTo(CarState.WaitingDropOff);
            }
        }

        private List<Vector2> BuildLobbySplinePoints(WaypointPath entryPath, int targetSlotIdx)
        {
            var pts = new List<Vector2>();
            Transform targetSlot = lobbyZone.GetDropOffSlot(targetSlotIdx);
            Vector2 targetPos = targetSlot != null ? (Vector2)targetSlot.position : Vector2.zero;

            if (entryPath != null && entryPath.Count > 0)
            {
                // Find the closest waypoint on entryPath to targetSlot so cars always follow the user's edited spline
                int stopIdx = entryPath.Count - 1;
                if (targetSlot != null)
                {
                    float bestDistSq = float.MaxValue;
                    for (int i = 0; i < entryPath.Count; i++)
                    {
                        float dSq = ((Vector2)entryPath.GetPoint(i) - targetPos).sqrMagnitude;
                        if (dSq < bestDistSq)
                        {
                            bestDistSq = dSq;
                            stopIdx = i;
                        }
                    }
                }

                for (int i = 0; i <= stopIdx; i++)
                    pts.Add(entryPath.GetPoint(i));

                // Only append targetSlot if it is intentionally placed well beyond the end of entryPath
                if (targetSlot != null && stopIdx == entryPath.Count - 1 &&
                    Vector2.Distance(pts[pts.Count - 1], targetPos) > 0.85f)
                {
                    pts.Add(targetPos);
                }
            }
            else if (targetSlot != null)
            {
                pts.Add(targetPos);
            }

            return pts;
        }

        private void HandleCarPromotedInQueue(object carObj, int newSlotIndex, Transform newTarget)
        {
            if (!(carObj is CarStateMachine car) || car == null || newTarget == null) return;
            car.ReservedLobbySlotIndex = newSlotIndex;

            var autopilot = car.GetComponent<CarAutopilot>();
            if (autopilot == null) return;

            var entryPath = lobbyZone.EntryPath;
            if (car.CurrentState == CarState.IncomingLobby && autopilot.IsActive)
            {
                var updated = BuildLobbySplinePoints(entryPath, newSlotIndex);
                var remaining = new List<Vector2> { car.transform.position };
                int closest = 0;
                float bestSq = float.MaxValue;
                for (int i = 0; i < updated.Count; i++)
                {
                    float dSq = ((Vector2)car.transform.position - updated[i]).sqrMagnitude;
                    if (dSq < bestSq) { bestSq = dSq; closest = i; }
                }
                for (int i = closest + 1; i < updated.Count; i++)
                    remaining.Add(updated[i]);
                if (Vector2.Distance(remaining[remaining.Count - 1], newTarget.position) > 0.15f)
                    remaining.Add(newTarget.position);

                autopilot.FollowControlPoints(remaining, newTarget, () =>
                {
                    if (car != null && car.CurrentState == CarState.IncomingLobby)
                    {
                        car.TransitionTo(CarState.WaitingDropOff);
                    }
                }, null, brakeOnArrival: true);
            }
            else if (car.CurrentState == CarState.WaitingDropOff)
            {
                var stepPts = new List<Vector2> { car.transform.position };
                if (entryPath != null && entryPath.Count > 0)
                {
                    int startIdx = 0;
                    int endIdx = entryPath.Count - 1;
                    float bestStartSq = float.MaxValue;
                    float bestEndSq = float.MaxValue;
                    for (int i = 0; i < entryPath.Count; i++)
                    {
                        Vector2 p = entryPath.GetPoint(i);
                        float ds = ((Vector2)car.transform.position - p).sqrMagnitude;
                        if (ds < bestStartSq) { bestStartSq = ds; startIdx = i; }
                        float de = ((Vector2)newTarget.position - p).sqrMagnitude;
                        if (de < bestEndSq) { bestEndSq = de; endIdx = i; }
                    }
                    for (int i = startIdx + 1; i <= endIdx; i++)
                        stepPts.Add(entryPath.GetPoint(i));
                }
                if (stepPts.Count < 2 || Vector2.Distance(stepPts[stepPts.Count - 1], newTarget.position) > 0.15f)
                    stepPts.Add(newTarget.position);

                autopilot.FollowControlPoints(stepPts, newTarget, null, null);
            }
        }

        private void HandleSpawnNPC()
        {
            if (npcPrefab == null) return;
            bool spawnNorth = Random.value < 0.5f;
            Transform spawnPoint = spawnNorth ? npcNorthSpawn : npcSouthSpawn;
            if (spawnPoint == null) return;

            int npcLayer = LayerMask.NameToLayer("NPCCar");
            int playerCarLayer = LayerMask.NameToLayer("PlayerCar");
            int overlapMask = 0;
            if (npcLayer >= 0) overlapMask |= (1 << npcLayer);
            if (playerCarLayer >= 0) overlapMask |= (1 << playerCarLayer);
            if (overlapMask != 0 && Physics2D.OverlapCircle(spawnPoint.position, 1.35f, overlapMask) != null)
                return;

            Vector2 dir = spawnNorth ? Vector2.down : Vector2.up;
            float speedMin = shiftManager != null && shiftManager.ActiveShift != null ? shiftManager.ActiveShift.npcSpeedMin : 2.2f;
            float speedMax = shiftManager != null && shiftManager.ActiveShift != null ? shiftManager.ActiveShift.npcSpeedMax : 2.8f;
            float speed = Random.Range(speedMin, Mathf.Max(speedMin, speedMax));

            NPCTrafficController npc = Instantiate(npcPrefab, spawnPoint.position, Quaternion.identity);
            npc.Initialize(dir, speed, arenaBounds, economyManager);
        }

        private void RegisterWaveCar(CarStateMachine car)
        {
            if (car == null) return;
            _trackedWaveCars.Add(car);
            car.OnStateChanged += (_, next) =>
            {
                if (next == CarState.Leaving)
                    MarkWaveCarResolved(car);
            };
        }

        private void MarkWaveCarResolved(CarStateMachine car)
        {
            if (car != null && _trackedWaveCars.Remove(car))
            {
                shiftManager?.NotifyGuestResolved();
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.MainMenu || state == GameState.ShiftIntro || state == GameState.GameOver || state == GameState.Victory)
            {
                ClearActiveEntities();
            }
        }

        private void ClearActiveEntities()
        {
            _overflowQueue.Clear();
            _trackedWaveCars.Clear();
            NPCTrafficController.ResetGlobalStarLossCooldown();
            lobbyZone?.ResetQueue();
            lobbyZone?.SetOverflowWaiting(false);
            pickUpZone?.ResetQueue();

            var player = FindFirstObjectByType<PlayerInteractor>();
            player?.ForceResetToSpawn();

            foreach (var car in FindObjectsByType<CarStateMachine>(FindObjectsSortMode.None))
            {
                if (car.AssignedSlot != null) car.AssignedSlot.Release();
                Destroy(car.gameObject);
            }
            foreach (var guest in FindObjectsByType<GuestController>(FindObjectsSortMode.None))
            {
                Destroy(guest.gameObject);
            }
            foreach (var npc in FindObjectsByType<NPCTrafficController>(FindObjectsSortMode.None))
            {
                Destroy(npc.gameObject);
            }
        }

        private CarStateMachine FindCarPrefab(CarType carType)
        {
            for (int i = 0; i < carPrefabs.Length; i++)
            {
                var p = carPrefabs[i];
                if (p == null) continue;
                var phys = p.GetComponent<CarPhysics2D>();
                if (phys != null && phys.CarData != null && phys.CarData.carType == carType)
                    return p;
            }
            return null;
        }

        private Color PickCarColor(CarDataSO data, GuestType guestType)
        {
            if (guestType == GuestType.VIP)
                return new Color(0.98f, 0.82f, 0.22f);

            if (data != null && data.colorPalette != null && data.colorPalette.Length > 0)
            {
                int len = data.colorPalette.Length;
                int idx = Random.Range(0, len);
                if (len > 1 && idx == _lastNormalColorIndex)
                    idx = (idx + 1 + Random.Range(0, len - 1)) % len;
                _lastNormalColorIndex = idx;
                return data.colorPalette[idx];
            }

            return Color.white;
        }
    }
}
