using UnityEngine;

namespace ValetNgebut.Data
{
    [CreateAssetMenu(fileName = "ShiftConfig", menuName = "ValetNgebut/Shift Config")]
    public class ShiftConfigSO : ScriptableObject
    {
        [Header("Identity")]
        public int shiftId = 1;
        public string shiftName = "Shift Pagi Cerah";
        public float durationSec = 150f;
        public float rushHourRemainingSec = 35f;

        [Header("Wave Quota & Pacing")]
        public int totalGuests = 5;
        [Range(0.05f, 0.9f)] public float rushHourTriggerRatio = 0.35f;

        [Header("Guest Car Spawning")]
        public float spawnIntervalMin = 10f;
        public float spawnIntervalMax = 14f;
        public CarType[] allowedCarTypes = { CarType.CityCar };
        [Range(0f, 1f)] public float vipChance = 0f;
        public float dropOffPatienceSec = 28f;
        public float pickUpPatienceSec = 32f;

        [Header("NPC Traffic")]
        public bool npcTrafficActive = false;
        public float npcSpawnIntervalMin = 5f;
        public float npcSpawnIntervalMax = 8f;
        public float npcSpeedMin = 2.0f;
        public float npcSpeedMax = 2.5f;

        [Header("Weather & Friction")]
        [Range(0f, 0.3f)] public float rainFrictionPenalty = 0f;
    }
}
