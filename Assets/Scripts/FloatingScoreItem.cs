using System;
using TMPro;
using UnityEngine;

namespace Snapple.Juice
{
    /// <summary>
    /// Individual floating score number instance managed by FloatingScorePool.
    /// Animates upward along a smooth ease-out curve with pop scaling and alpha fade.
    /// </summary>
    public class FloatingScoreItem : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI label;
        [SerializeField] private RectTransform rectTransform;

        private Action<FloatingScoreItem> returnToPool;
        private Vector2 startPos;
        private Vector2 targetOffset;
        private float duration = 0.65f;
        private float elapsed = 0f;
        private bool isAnimating = false;

        private Color baseColor = new Color(1f, 0.85f, 0.25f, 1f);

        private void Awake()
        {
            EnsureReferences();
        }

        private void EnsureReferences()
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            if (label == null) label = GetComponent<TextMeshProUGUI>();
        }

        private void OnDisable()
        {
            isAnimating = false;
        }

        public void Initialize(Action<FloatingScoreItem> onComplete)
        {
            returnToPool = onComplete;
        }

        public void Spawn(Vector2 screenPosition, int amount)
        {
            Spawn(screenPosition, amount, baseColor);
        }

        public void Spawn(Vector2 screenPosition, int amount, Color color)
        {
            EnsureReferences();

            if (rectTransform == null || label == null) return;

            baseColor = color;
            label.color = color;

            rectTransform.position = screenPosition;
            startPos = rectTransform.anchoredPosition;
            
            // Random horizontal drift for dynamic tactile feel
            float driftX = UnityEngine.Random.Range(-45f, 45f);
            float driftY = UnityEngine.Random.Range(90f, 150f);
            targetOffset = new Vector2(driftX, driftY);

            // Zero-allocation formatted text
            label.SetText("+{0}", amount);
            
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
            if (rectTransform == null || label == null) return;

            // Position: Smooth cubic ease-out upward
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);
            rectTransform.anchoredPosition = startPos + targetOffset * easeOut;

            // Scale: Elastic pop at start (1.0 -> 1.25 -> 0.95)
            float scale;
            if (t < 0.2f)
            {
                scale = Mathf.Lerp(0.6f, 1.25f, t / 0.2f);
            }
            else
            {
                scale = Mathf.Lerp(1.25f, 0.95f, (t - 0.2f) / 0.8f);
            }
            rectTransform.localScale = new Vector3(scale, scale, 1f);

            // Alpha: Solid during pop, then clean fade to transparent
            float alpha = t < 0.5f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.5f) / 0.5f);
            Color c = baseColor;
            c.a = alpha;
            label.color = c;
        }
    }
}
