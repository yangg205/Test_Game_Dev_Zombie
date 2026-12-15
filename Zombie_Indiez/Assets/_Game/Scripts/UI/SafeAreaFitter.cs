using UnityEngine;

namespace ZombieWar
{
    /// <summary>
    /// Adapts a HUD RectTransform cleanly to Screen.safeArea across phones, notches, and multi-resolution screens.
    /// Safely clamps and guards against Editor / HiDPI capture safe-area mismatches.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rect;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
            Apply();
        }

        private void Update()
        {
            if (_lastSafeArea != Screen.safeArea || _lastScreenSize.x != Screen.width || _lastScreenSize.y != Screen.height)
                Apply();
        }

        public void Apply()
        {
            if (_rect == null)
                _rect = GetComponent<RectTransform>();

            Rect safe = Screen.safeArea;
            int w = Screen.width;
            int h = Screen.height;
            _lastSafeArea = safe;
            _lastScreenSize = new Vector2Int(w, h);

            if (w <= 0 || h <= 0)
                return;

            // Guard against Editor offscreen / HiDPI capture returning a safeArea outside current render dimensions
            bool invalidBounds = safe.width <= 0f || safe.height <= 0f
                              || safe.x < -1f || safe.y < -1f
                              || safe.xMax > w + 2f || safe.yMax > h + 2f;

            Vector2 anchorMin;
            Vector2 anchorMax;

            if (invalidBounds)
            {
                anchorMin = Vector2.zero;
                anchorMax = Vector2.one;
            }
            else
            {
                anchorMin = new Vector2(Mathf.Clamp01(safe.xMin / w), Mathf.Clamp01(safe.yMin / h));
                anchorMax = new Vector2(Mathf.Clamp01(safe.xMax / w), Mathf.Clamp01(safe.yMax / h));
                if (anchorMax.x - anchorMin.x < 0.6f || anchorMax.y - anchorMin.y < 0.6f)
                {
                    anchorMin = Vector2.zero;
                    anchorMax = Vector2.one;
                }
            }

            _rect.anchorMin = anchorMin;
            _rect.anchorMax = anchorMax;
            _rect.offsetMin = Vector2.zero;
            _rect.offsetMax = Vector2.zero;
        }
    }
}
