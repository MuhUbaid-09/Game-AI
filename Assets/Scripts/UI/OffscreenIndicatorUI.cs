using System.Collections.Generic;
using UnityEngine;
using ValetNgebut.Data;
using ValetNgebut.Entities;

namespace ValetNgebut.UI
{
    /// <summary>
    /// Renders screen-edge directional markers for active Drop-Off cars & Pick-Up targets outside the zoomed camera view.
    /// </summary>
    public class OffscreenIndicatorUI : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private RectTransform indicatorContainer;
        [SerializeField] private UnityEngine.UI.Image indicatorPrefab;
        [SerializeField] private float edgePaddingPx = 48f;

        private readonly List<UnityEngine.UI.Image> _pool = new List<UnityEngine.UI.Image>();

        public void Configure(Camera cam, RectTransform container, UnityEngine.UI.Image prefab)
        {
            targetCamera = cam;
            indicatorContainer = container;
            indicatorPrefab = prefab;
        }

        private void LateUpdate()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null || indicatorContainer == null || indicatorPrefab == null) return;

            var cars = FindObjectsByType<CarStateMachine>(FindObjectsSortMode.None);
            int activeCount = 0;

            for (int i = 0; i < cars.Length; i++)
            {
                CarStateMachine car = cars[i];
                if (car == null) continue;
                if (car.CurrentState != CarState.WaitingDropOff && car.CurrentState != CarState.RequestedPickUp)
                    continue;

                Vector3 vp = targetCamera.WorldToViewportPoint(car.transform.position);
                bool onScreen = vp.z > 0f && vp.x >= 0.04f && vp.x <= 0.96f && vp.y >= 0.04f && vp.y <= 0.96f;
                if (onScreen) continue;

                UnityEngine.UI.Image marker = GetOrCreateMarker(activeCount++);
                marker.gameObject.SetActive(true);
                marker.color = car.CurrentState == CarState.WaitingDropOff
                    ? new Color(1f, 0.85f, 0.15f)
                    : car.CarColor;

                PositionMarkerAtEdge(marker.rectTransform, car.transform.position);
            }

            for (int i = activeCount; i < _pool.Count; i++)
            {
                if (_pool[i] != null)
                    _pool[i].gameObject.SetActive(false);
            }
        }

        private UnityEngine.UI.Image GetOrCreateMarker(int index)
        {
            while (_pool.Count <= index)
            {
                var inst = Instantiate(indicatorPrefab, indicatorContainer);
                inst.gameObject.SetActive(false);
                _pool.Add(inst);
            }
            return _pool[index];
        }

        private void PositionMarkerAtEdge(RectTransform rect, Vector3 worldPos)
        {
            Vector3 screenPos = targetCamera.WorldToScreenPoint(worldPos);
            if (screenPos.z < 0f) screenPos *= -1f;

            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Vector2 dir = ((Vector2)screenPos - center).normalized;
            if (dir.sqrMagnitude < 0.001f) dir = Vector2.up;

            float maxX = Screen.width * 0.5f - edgePaddingPx;
            float maxY = Screen.height * 0.5f - edgePaddingPx;

            float scaleX = Mathf.Abs(dir.x) > 0.001f ? maxX / Mathf.Abs(dir.x) : float.MaxValue;
            float scaleY = Mathf.Abs(dir.y) > 0.001f ? maxY / Mathf.Abs(dir.y) : float.MaxValue;
            float scale = Mathf.Min(scaleX, scaleY);

            Vector2 edgeScreen = center + dir * scale;
            rect.position = edgeScreen;

            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            rect.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
