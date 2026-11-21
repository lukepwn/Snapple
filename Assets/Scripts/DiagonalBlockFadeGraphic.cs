using UnityEngine;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Zero-allocation procedural UGUI graphic that renders a diagonal grid of fading,
    /// scaling blocks across its rect for crisp tab transitions in a single draw call.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class DiagonalBlockFadeGraphic : MaskableGraphic
    {
        [Header("Grid")]
        [SerializeField, Min(1)] private int columns = 8;
        [SerializeField, Min(1)] private int rows = 12;

        [Header("Colors")]
        [SerializeField] private Color blockColor = new Color(0.10f, 0.13f, 0.18f, 1f);
        [SerializeField] private Color checkerColor = new Color(0.08f, 0.10f, 0.14f, 1f);
        [SerializeField] private Color accentColor = new Color(0.25f, 0.85f, 0.75f, 1f);
        [SerializeField, Range(0f, 1f)] private float edgeAccentStrength = 0.75f;

        [Header("Motion")]
        [SerializeField, Range(0.1f, 0.85f)] private float staggerWeight = 0.55f;
        [SerializeField, Range(0f, 1f)] private float minBlockScale = 0.0f;
        [SerializeField, Min(0f)] private float cellOverlapPixels = 0.75f;

        private float progress; // 0..1 = cover, 1..2 = reveal
        private bool reverseDirection;

        public void SetColors(Color baseColor, Color accent)
        {
            SetColors(baseColor, Color.Lerp(baseColor, Color.black, 0.25f), accent);
        }

        public void SetColors(Color baseColor, Color checker, Color accent)
        {
            baseColor.a = 1f;
            checker.a = 1f;
            accent.a = 1f;
            blockColor = baseColor;
            checkerColor = checker;
            accentColor = accent;
            SetVerticesDirty();
        }

        /// <summary>
        /// Sets transition progress in [0, 2] where [0, 1] covers the rect and [1, 2] reveals it.
        /// </summary>
        public void SetProgress(float value, bool reverse)
        {
            float clamped = Mathf.Clamp(value, 0f, 2f);
            if (Mathf.Approximately(clamped, progress) && reverseDirection == reverse)
            {
                return;
            }

            progress = clamped;
            reverseDirection = reverse;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            if (progress <= 0.001f || progress >= 1.999f)
            {
                return;
            }

            Rect r = GetPixelAdjustedRect();
            float w = r.width;
            float h = r.height;
            if (w <= 0f || h <= 0f)
            {
                return;
            }

            int cols = Mathf.Max(1, columns);
            int rowCount = Mathf.Max(1, rows);
            float cellW = w / cols;
            float cellH = h / rowCount;
            float maxDiag = Mathf.Max(1f, (cols - 1) + (rowCount - 1));

            bool isReveal = progress > 1f;
            float phaseT = isReveal ? progress - 1f : progress;
            float stagger = Mathf.Clamp(staggerWeight, 0.05f, 0.9f);
            float window = Mathf.Max(0.05f, 1f - stagger);

            UIVertex vert = UIVertex.simpleVert;

            for (int row = 0; row < rowCount; row++)
            {
                // UI rect Y goes bottom-to-top; invert row so diag=0 starts at top-left.
                int topDownRow = (rowCount - 1) - row;
                float cy = r.yMin + (row + 0.5f) * cellH;

                for (int col = 0; col < cols; col++)
                {
                    float diag = (col + topDownRow) / maxDiag;
                    if (reverseDirection)
                    {
                        diag = 1f - diag;
                    }

                    float local = Mathf.Clamp01((phaseT - diag * stagger) / window);
                    float inv = 1f - local;
                    float eased = 1f - inv * inv * inv;
                    float amount = isReveal ? 1f - eased : eased;

                    if (amount <= 0.005f)
                    {
                        continue;
                    }

                    float scale = minBlockScale + (1f - minBlockScale) * amount;
                    float halfW = (cellW * scale + cellOverlapPixels) * 0.5f;
                    float halfH = (cellH * scale + cellOverlapPixels) * 0.5f;
                    float cx = r.xMin + (col + 0.5f) * cellW;

                    float edgeTint = edgeAccentStrength > 0f ? Mathf.Sin(amount * Mathf.PI) * edgeAccentStrength : 0f;
                    Color baseCellColor = ((col + topDownRow) & 1) == 0 ? blockColor : checkerColor;
                    Color c = Color.Lerp(baseCellColor, accentColor, edgeTint);
                    c.a = amount * color.a;
                    Color32 c32 = c;

                    int startIdx = vh.currentVertCount;
                    vert.color = c32;

                    vert.position = new Vector3(cx - halfW, cy - halfH, 0f);
                    vh.AddVert(vert);
                    vert.position = new Vector3(cx - halfW, cy + halfH, 0f);
                    vh.AddVert(vert);
                    vert.position = new Vector3(cx + halfW, cy + halfH, 0f);
                    vh.AddVert(vert);
                    vert.position = new Vector3(cx + halfW, cy - halfH, 0f);
                    vh.AddVert(vert);

                    vh.AddTriangle(startIdx, startIdx + 1, startIdx + 2);
                    vh.AddTriangle(startIdx, startIdx + 2, startIdx + 3);
                }
            }
        }
    }
}
