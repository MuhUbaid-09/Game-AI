using UnityEngine;
using ValetNgebut.Core;

namespace ValetNgebut.UI
{
    public class FloatingTextSpawner : MonoBehaviour
    {
        [SerializeField] private FloatingTextItem itemPrefab;

        public void Configure(FloatingTextItem prefab)
        {
            itemPrefab = prefab;
        }

        private void OnEnable()
        {
            GameEvents.OnFloatingTextRequested += Spawn;
        }

        private void OnDisable()
        {
            GameEvents.OnFloatingTextRequested -= Spawn;
        }

        private void Spawn(string text, Color color, Vector3 worldPos)
        {
            if (itemPrefab == null) return;
            var inst = Instantiate(itemPrefab, worldPos + Vector3.up * 0.35f, Quaternion.identity, transform);
            inst.Initialize(text, color);
        }
    }
}
