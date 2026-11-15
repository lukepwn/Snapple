using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// High-performance floating rarity badge instance for the spammable perk dispenser.
    /// Features cubic ease-out upward drift, scale punch, alpha fadeout,
    /// and zero-allocation recycling into FloatingBadgePool.
    /// </summary>
    public class FloatingBadgeItem : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField] private Image background;
        [SerializeField] private RectTransform rectTransform;

        private Action<FloatingBadgeItem> returnToPool;
        private Vector2 startPos;
        private Vector2 targetOffset;
        private float duration = 0.65f;
        private float elapsed = 0f;
        private bool isAnimating = false;

        private void Awake()
        {
            EnsureReferences();
        }

        private void EnsureReferences()
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            if (label == null) label = GetComponentInChildren<TextMeshProUGUI>();
            if (background == null) background = GetComponent<Image>();
        }

        private void OnDisable()
        {
            isAnimating = false;
        }

        public void Initialize(Action<FloatingBadgeItem> onComplete)
        {
            returnToPool = onComplete;
        }

        public void Spawn(Vector2 screenPosition, string badgeText, Color bgColor, Color textColor)
        {
            EnsureReferences();

            if (rectTransform == null) return;

            rectTransform.position = screenPosition;
            startPos = rectTransform.anchoredPosition;

            float driftX = UnityEngine.Random.Range(-55f, 55f);
            float driftY = UnityEngine.Random.Range(100f, 160f);
            targetOffset = new Vector2(driftX, driftY);

            if (label != null)
            {
                label.text = badgeText;
                label.color = textColor;
            }

            if (background != null)
            {
                background.color = bgColor;
            }

            elapsed = 0f;
            isAnimating = true;
            gameObject.SetActive(true);
            UpdateAnimation(0f);
        }

        private void Update()
        {
            if (!isAnimating) return;

            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / duration;

            if (t >= 1f)
            {
                isAnimating = false;
                returnToPool?.Invoke(this);
            }
            else
            {
                UpdateAnimation(t);
            }
        }

        private void UpdateAnimation(float t)
        {
            if (rectTransform == null) return;

            // Position: Smooth cubic ease-out upward
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);
            rectTransform.anchoredPosition = startPos + targetOffset * easeOut;

            // Scale: Elastic pop at start
            float scale = t < 0.2f 
                ? Mathf.Lerp(0.6f, 1.2f, t / 0.2f) 
                : Mathf.Lerp(1.2f, 0.95f, (t - 0.2f) / 0.8f);
            rectTransform.localScale = new Vector3(scale, scale, 1f);

            // Alpha fade
            float alpha = t < 0.45f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.45f) / 0.55f);

            if (label != null)
            {
                Color c = label.color;
                c.a = alpha;
                label.color = c;
            }

            if (background != null)
            {
                Color bc = background.color;
                bc.a = alpha * 0.9f;
                background.color = bc;
            }
        }
    }
}
