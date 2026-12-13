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

        private void Awake()
        {
            if (label == null) label = GetComponentInChildren<TextMeshProUGUI>();
        }

        public void Initialize(string text, Color color)
        {
            _elapsed = 0f;
            _baseColor = color;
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
