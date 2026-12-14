using TMPro;
using UnityEngine;

namespace ValetNgebut.UI
{
    public class FloatingTextItem : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField] private float riseSpeed = 0.85f;
        [SerializeField] private float lifetime = 0.9f;

        private float _elapsed;
        private Color _baseColor;
        private Vector3 _baseScale = Vector3.one;

        private void Awake()
        {
            if (label == null) label = GetComponentInChildren<TextMeshProUGUI>();
            _baseScale = transform.localScale;
        }

        public void Initialize(string text, Color color)
        {
            _elapsed = 0f;
            _baseColor = color;
            transform.localScale = _baseScale * 0.65f;
            if (label != null)
            {
                label.text = text;
                label.color = color;
            }
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            transform.position += Vector3.up * (riseSpeed * Time.deltaTime);

            float popT = Mathf.Clamp01(_elapsed / 0.16f);
            float scale = popT < 0.6f
                ? Mathf.Lerp(0.65f, 1.15f, popT / 0.6f)
                : Mathf.Lerp(1.15f, 1.0f, (popT - 0.6f) / 0.4f);
            transform.localScale = _baseScale * scale;

            if (label != null)
            {
                Color c = _baseColor;
                c.a = Mathf.Clamp01(1f - (_elapsed / lifetime));
                label.color = c;
            }

            if (_elapsed >= lifetime)
            {
                Destroy(gameObject);
            }
        }
    }
}
