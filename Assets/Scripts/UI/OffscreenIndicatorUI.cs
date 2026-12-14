using System.Collections.Generic;
using UnityEngine;
using ValetNgebut.Core;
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
        [SerializeField] private float edgePaddingPx = 56f;

        private readonly List<UnityEngine.UI.Image> _pool = new List<UnityEngine.UI.Image>();
        private GameManager _gameManager;
        private Canvas _rootCanvas;

        public void Configure(Camera cam, RectTransform container, UnityEngine.UI.Image prefab)
        {
            targetCamera = cam;
            indicatorContainer = container;
            indicatorPrefab = prefab;
        }

        private void Awake()
        {
            _rootCanvas = GetComponentInParent<Canvas>();
        }

        private void Start()
        {
            _gameManager = FindFirstObjectByType<GameManager>();
        }

        private void LateUpdate()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (_gameManager == null) _gameManager = FindFirstObjectByType<GameManager>();
            if (targetCamera == null || indicatorContainer == null || indicatorPrefab == null) return;

            if (_gameManager != null && _gameManager.CurrentState != GameState.ShiftActive)
            {
                HideUnusedFrom(0);
                return;
            }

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

            HideUnusedFrom(activeCount);
        }

        private void HideUnusedFrom(int startIndex)
        {
            for (int i = startIndex; i < _pool.Count; i++)
            {
                if (_pool[i] != null && _pool[i].gameObject.activeSelf)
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

            float scaleFactor = _rootCanvas != null ? _rootCanvas.scaleFactor : 1f;
            float pad = edgePaddingPx * scaleFactor;

            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Vector2 dir = ((Vector2)screenPos - center).normalized;
            if (dir.sqrMagnitude < 0.001f) dir = Vector2.up;

            float maxX = Mathf.Max(20f, Screen.width * 0.5f - pad);
            float maxY = Mathf.Max(20f, Screen.height * 0.5f - pad);

            float scaleX = Mathf.Abs(dir.x) > 0.001f ? maxX / Mathf.Abs(dir.x) : float.MaxValue;
            float scaleY = Mathf.Abs(dir.y) > 0.001f ? maxY / Mathf.Abs(dir.y) : float.MaxValue;
            float scale = Mathf.Min(scaleX, scaleY);

            rect.position = center + dir * scale;

            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            rect.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
