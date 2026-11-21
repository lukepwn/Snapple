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
        private bool currentIsCrit = false;
        private float startTilt = 0f;

        private readonly char[] textBuffer = new char[64];
        private readonly char[] numBuffer = new char[32];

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

        public void Spawn(Vector2 screenPosition, double amount)
        {
            Spawn(screenPosition, amount, baseColor, false);
        }

        public void Spawn(Vector2 screenPosition, double amount, Color color)
        {
            Spawn(screenPosition, amount, color, false);
        }

        public void Spawn(Vector2 screenPosition, double amount, Color color, bool isCrit)
        {
            EnsureReferences();

            if (rectTransform == null || label == null) return;

            baseColor = color;
            currentIsCrit = isCrit;

            label.enableVertexGradient = false;
            label.color = color;

            rectTransform.position = screenPosition;
            startPos = rectTransform.anchoredPosition;

            float driftX = UnityEngine.Random.Range(-45f, 45f);
            float driftY = isCrit ? UnityEngine.Random.Range(120f, 175f) : UnityEngine.Random.Range(90f, 145f);
            targetOffset = new Vector2(driftX, driftY);

            duration = isCrit ? 0.78f : 0.65f;
            startTilt = isCrit ? UnityEngine.Random.Range(-4f, 4f) : 0f;

            int written = 0;
            if (isCrit)
            {
                label.fontSize = 48;
                written = WriteLiteral("CRIT! +", 0);
            }
            else
            {
                label.fontSize = 44;
                written = WriteLiteral("+", 0);
            }

            int numLen = IdleNumberFormatter.FormatCompact(amount, numBuffer);
            for (int i = 0; i < numLen && written < textBuffer.Length; i++)
            {
                textBuffer[written++] = numBuffer[i];
            }

            label.SetCharArray(textBuffer, 0, written);

            elapsed = 0f;
            isAnimating = true;
            gameObject.SetActive(true);
            UpdateAnimation(0f);
        }

        private int WriteLiteral(string literal, int offset)
        {
            for (int i = 0; i < literal.Length && offset < textBuffer.Length; i++)
            {
                textBuffer[offset++] = literal[i];
            }
            return offset;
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

            // Scale: Overshoot pop-in via EaseOutBack, then smooth settle
            float maxPop = currentIsCrit ? 1.24f : 1.12f;
            float scale;

            if (t < 0.24f)
            {
                float p = t / 0.24f;
                float overshoot = 1.70158f;
                float pm1 = p - 1f;
                float back = 1f + (overshoot + 1f) * pm1 * pm1 * pm1 + overshoot * pm1 * pm1;
                scale = Mathf.LerpUnclamped(0.60f, maxPop, back);
            }
            else if (t < 0.60f)
            {
                float p = (t - 0.24f) / 0.36f;
                float settleEase = 1f - (1f - p) * (1f - p);
                scale = Mathf.Lerp(maxPop, 0.96f, settleEase);
            }
            else
            {
                scale = 0.96f;
            }
            rectTransform.localScale = new Vector3(scale, scale, 1f);

            // Subtle arcade tilt settle
            float tilt = startTilt * (1f - easeOut);
            rectTransform.localRotation = Quaternion.Euler(0f, 0f, tilt);

            // Alpha: Solid during peak readability, then smooth fade out
            float fadeStart = 0.50f;
            float alpha = 1f;
            if (t > fadeStart)
            {
                float ft = (t - fadeStart) / (1f - fadeStart);
                alpha = 1f - ft * ft;
            }

            Color c = baseColor;
            c.a = alpha;
            label.color = c;
        }
    }
}
