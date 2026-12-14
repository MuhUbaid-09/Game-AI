using UnityEngine;

namespace ValetNgebut.Data
{
    [CreateAssetMenu(fileName = "CarData", menuName = "ValetNgebut/Car Data")]
    public class CarDataSO : ScriptableObject
    {
        [Header("Identity")]
        public CarType carType = CarType.CityCar;
        public string displayName = "City Car";

        [Header("Visuals")]
        public Sprite carSprite;

        [Header("Dimensions (Pixels at 100 PPU)")]
        public float widthPx = 64f;
        public float heightPx = 110f;
        public Vector2 colliderSizeWorld = new Vector2(0.58f, 1.04f);

        [Header("Arcade Driving Physics (World Units/sec)")]
        public float maxForwardSpeed = 5.5f;
        public float maxReverseSpeed = 2.6f;
        public float acceleration = 8.5f;
        public float brakeDeceleration = 11.0f;
        public float turnSpeedDeg = 210f;
        [Range(0.05f, 0.95f)] public float baseDriftFactor = 0.20f;
        [Range(0.50f, 0.99f)] public float handbrakeDriftFactor = 0.94f;

        [Header("Visual Palette")]
        public Color[] colorPalette = new Color[]
        {
            new Color(0.92f, 0.28f, 0.25f),
            new Color(0.22f, 0.56f, 0.92f),
            new Color(0.96f, 0.76f, 0.18f),
            new Color(0.26f, 0.78f, 0.45f),
            new Color(0.95f, 0.52f, 0.18f),
            new Color(0.64f, 0.35f, 0.85f),
            new Color(0.92f, 0.94f, 0.96f)
        };

        public Vector2 SizeWorld => new Vector2(widthPx / 100f, heightPx / 100f);
    }
}
