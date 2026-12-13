using UnityEngine;

namespace ValetNgebut.Data
{
    [CreateAssetMenu(fileName = "EconomyConfig", menuName = "ValetNgebut/Economy Config")]
    public class EconomyConfigSO : ScriptableObject
    {
        [Header("Drop-Off Tip")]
        public int baseDropOffNormal = 10;
        public int baseDropOffVip = 20;
        public float bonusSlotMultiplier = 1.25f;

        [Header("Pick-Up Tip")]
        public int basePickUpNormal = 40;
        public int basePickUpVip = 80;
        public float critMultiplier = 1.5f;

        [Header("Car Damage & Lobby Penalty")]
        public float damagePerHit = 25f;
        public float lobbyFullTimerMultiplier = 1.5f;

        [Header("Star Rating Multipliers (Index = 0..5 Stars)")]
        public float[] starMinMultipliers = { 0f, 0.25f, 0.45f, 0.65f, 0.85f, 1.00f };
        public float[] starMaxMultipliers = { 0f, 0.45f, 0.65f, 0.85f, 1.00f, 1.20f };

        public void GetStarMultiplierRange(int stars, out float minMult, out float maxMult)
        {
            int clamped = Mathf.Clamp(stars, 0, 5);
            minMult = clamped < starMinMultipliers.Length ? starMinMultipliers[clamped] : 1f;
            maxMult = clamped < starMaxMultipliers.Length ? starMaxMultipliers[clamped] : 1f;
        }
    }
}
