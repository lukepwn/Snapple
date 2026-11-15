using UnityEngine;

namespace Snapple.Juice
{
    /// <summary>
    /// Adjusts RectTransform anchors to strictly match the device's Screen.safeArea,
    /// preventing UI occlusion from notches, cutouts, Dynamic Islands, and navigation/gesture bars.
    /// Runs with zero GC allocations in the update loop by checking cached screen and safe area dimensions.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [ExecuteAlways]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform targetRect;
        private Rect lastSafeArea = Rect.zero;
        private Vector2Int lastScreenSize = Vector2Int.zero;
        private ScreenOrientation lastOrientation = ScreenOrientation.Unknown;

        private void Awake()
        {
            targetRect = GetComponent<RectTransform>();
            ApplySafeArea();
        }

        private void OnEnable()
        {
            ApplySafeArea();
        }

        private void Update()
        {
            if (HasScreenOrSafeAreaChanged())
            {
                ApplySafeArea();
            }
        }

        private bool HasScreenOrSafeAreaChanged()
        {
            Rect currentSafeArea = Screen.safeArea;
            Vector2Int currentScreen = new Vector2Int(Screen.width, Screen.height);
            ScreenOrientation currentOrientation = Screen.orientation;

            return currentSafeArea != lastSafeArea ||
                   currentScreen != lastScreenSize ||
                   currentOrientation != lastOrientation;
        }

        public void ApplySafeArea()
        {
            if (targetRect == null)
            {
                targetRect = GetComponent<RectTransform>();
                if (targetRect == null) return;
            }

            Rect safeArea = Screen.safeArea;
            int screenWidth = Screen.width;
            int screenHeight = Screen.height;

            if (screenWidth <= 0 || screenHeight <= 0) return;

            // Cache current state
            lastSafeArea = safeArea;
            lastScreenSize = new Vector2Int(screenWidth, screenHeight);
            lastOrientation = Screen.orientation;

            // Convert safe area rectangle from pixel coordinates to normalized anchors (0.0 to 1.0)
            Vector2 minAnchor = safeArea.position;
            Vector2 maxAnchor = safeArea.position + safeArea.size;

            minAnchor.x /= screenWidth;
            minAnchor.y /= screenHeight;
            maxAnchor.x /= screenWidth;
            maxAnchor.y /= screenHeight;

            // Clamp anchors to prevent invalid bounds
            minAnchor.x = Mathf.Clamp01(minAnchor.x);
            minAnchor.y = Mathf.Clamp01(minAnchor.y);
            maxAnchor.x = Mathf.Clamp01(maxAnchor.x);
            maxAnchor.y = Mathf.Clamp01(maxAnchor.y);

            targetRect.anchorMin = minAnchor;
            targetRect.anchorMax = maxAnchor;
            targetRect.offsetMin = Vector2.zero;
            targetRect.offsetMax = Vector2.zero;
        }
    }
}

