using UnityEngine;

namespace ValetNgebut.Data
{
    [CreateAssetMenu(fileName = "EconomyConfig", menuName = "ValetNgebut/Economy Config")]
    public class EconomyConfigSO : ScriptableObject
    {
        [Header("Drop-Off Tip")]
        public int baseDropOffNormal = 3;
        public int baseDropOffVip = 6;
        public float bonusSlotMultiplier = 1.5f;

        [Header("Pick-Up Tip")]
        public int basePickUpNormal = 7;
        public int basePickUpVip = 14;
        public float critMultiplier = 1.5f;

        [Header("Star Repair")]
        public int starRepairBasePrice = 18;
        public int starRepairPriceStep = 8;

        [Header("Car Damage & Lobby Penalty")]
        public float damagePerHit = 25f;
        public float lobbyFullTimerMultiplier = 1.5f;

        [Header("Star Rating Multipliers (Index = 0..5 Stars)")]
        public float[] starMinMultipliers = { 0f, 0.50f, 0.65f, 0.80f, 0.90f, 1.00f };
        public float[] starMaxMultipliers = { 0f, 0.65f, 0.80f, 0.95f, 1.10f, 1.25f };

        public void GetStarMultiplierRange(int stars, out float minMult, out float maxMult)
        {
            int clamped = Mathf.Clamp(stars, 0, 5);
            minMult = clamped < starMinMultipliers.Length ? starMinMultipliers[clamped] : 1f;
            maxMult = clamped < starMaxMultipliers.Length ? starMaxMultipliers[clamped] : 1f;
        }
    }
}
