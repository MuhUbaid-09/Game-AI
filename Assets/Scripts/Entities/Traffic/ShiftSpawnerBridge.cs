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
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            if (shiftManager != null)
            {
                shiftManager.OnSpawnGuestCarRequested -= HandleSpawnGuestCar;
                shiftManager.OnSpawnNPCTrafficRequested -= HandleSpawnNPC;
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
        }

        private void Update()
        {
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

            // Avoid piling more than one overflow car at the entrance
            if (!lobbyZone.HasFreeSlot() && _overflowQueue.Count >= 1) return;

            CarStateMachine prefab = FindCarPrefab(carType);
            if (prefab == null) prefab = carPrefabs[0];

            Vector3 spawnPos = lobbyZone.EntryPath != null && lobbyZone.EntryPath.Count > 0
                ? (Vector3)lobbyZone.EntryPath.GetPoint(0)
                : lobbyZone.transform.position;

            CarStateMachine car = Instantiate(prefab, spawnPos, Quaternion.identity);
            CarDataSO data = car.GetComponent<CarPhysics2D>()?.CarData;
            Color color = PickCarColor(data, guestType);

            car.Initialize(data, guestType, color, lobbyZone, pickUpZone);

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
                autopilot?.FollowPath(null, lobbyZone.OverflowWaitPoint, null);
            }
        }

        private void SendCarToLobbySlot(CarStateMachine car)
        {
            int slotIdx = lobbyZone.ReserveDropOffSlot(out Transform slotTransform);
            car.ReservedLobbySlotIndex = slotIdx;

            var autopilot = car.GetComponent<CarAutopilot>();
            if (autopilot != null)
            {
                autopilot.FollowPath(lobbyZone.EntryPath, slotTransform, () =>
                {
                    car.TransitionTo(CarState.WaitingDropOff);
                });
            }
            else
            {
                car.TransitionTo(CarState.WaitingDropOff);
            }
        }

        private void HandleSpawnNPC()
        {
            if (npcPrefab == null) return;
            bool spawnNorth = Random.value < 0.5f;
            Transform spawnPoint = spawnNorth ? npcNorthSpawn : npcSouthSpawn;
            if (spawnPoint == null) return;

            Vector2 dir = spawnNorth ? Vector2.down : Vector2.up;
            float speed = Random.Range(2.2f, 2.8f);

            NPCTrafficController npc = Instantiate(npcPrefab, spawnPoint.position, Quaternion.identity);
            npc.Initialize(dir, speed, arenaBounds, economyManager);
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
            lobbyZone?.SetOverflowWaiting(false);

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

        private static Color PickCarColor(CarDataSO data, GuestType guestType)
        {
            if (guestType == GuestType.VIP)
                return new Color(0.98f, 0.82f, 0.22f);

            if (data != null && data.colorPalette != null && data.colorPalette.Length > 0)
                return data.colorPalette[Random.Range(0, data.colorPalette.Length)];

            return Color.white;
        }
    }
}
