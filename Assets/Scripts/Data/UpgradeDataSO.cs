using UnityEngine;

namespace ValetNgebut.Data
{
    [CreateAssetMenu(fileName = "UpgradeData", menuName = "ValetNgebut/Upgrade Data")]
    public class UpgradeDataSO : ScriptableObject
    {
        public UpgradeType upgradeType;
        public string upgradeId = "UPG_SPEED";
        public string title = "Sepatu Lari";
        [TextArea] public string description = "Tambah kecepatan lari & sprint valet";
        public Sprite icon;

        [Tooltip("Cumulative effect ratio for Lv 1, Lv 2, Lv 3 (e.g., 0.15, 0.30, 0.45)")]
        public float[] levelBonuses = { 0.15f, 0.30f, 0.45f };

        [Tooltip("Prices in dollars for Lv 1, Lv 2, Lv 3")]
        public int[] levelPrices = { 60, 120, 200 };

        public int MaxLevel => Mathf.Min(levelBonuses.Length, levelPrices.Length);

        public float GetBonusAtLevel(int level)
        {
            if (level <= 0 || levelBonuses == null || levelBonuses.Length == 0)
                return 0f;
            int idx = Mathf.Clamp(level - 1, 0, levelBonuses.Length - 1);
            return levelBonuses[idx];
        }

        public int GetPriceForNextLevel(int currentLevel)
        {
            if (currentLevel < 0 || currentLevel >= MaxLevel)
                return 0;
            return levelPrices[currentLevel];
        }
    }
}
