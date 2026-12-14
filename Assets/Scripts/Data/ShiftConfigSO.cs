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
        public float spawnIntervalMin = 14f;
        public float spawnIntervalMax = 18f;
        public CarType[] allowedCarTypes = { CarType.CityCar };
        [Tooltip("Optional relative weights matching allowedCarTypes (e.g., 0.8, 0.2).")]
        public float[] allowedCarWeights;
        [Range(0f, 1f)] public float vipChance = 0f;
        public float parkedDurationMin = 28f;
        public float parkedDurationMax = 46f;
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
