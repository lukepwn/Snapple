using UnityEngine;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Procedural UGUI graphic that splits its rect along a diagonal into a primary and a
    /// secondary color region with a crisp divider seam. Needs no texture, is resolution
    /// independent, and the split line can be slid across the rect via SetSplitOffset for wipe effects.
    /// Geometry is clipped exactly to the rect using static scratch buffers (no per-rebuild allocations).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class DiagonalSplitGraphic : MaskableGraphic
    {
        [SerializeField] private Color primaryColor = new Color(0.25f, 0.85f, 0.75f, 1f);
        [SerializeField] private Color secondaryColor = new Color(1f, 0.85f, 0.25f, 1f);
        [SerializeField] private Color dividerColor = new Color(0.06f, 0.08f, 0.11f, 1f);
        [SerializeField] private float dividerThickness = 6f;
        [SerializeField, Range(-1f, 1f)] private float splitOffset = 0f;
        [SerializeField] private bool flipDirection = false;

        private const int BufferSize = 16;
        private static readonly Vector2[] RectBuffer = new Vector2[4];
        private static readonly Vector2[] BufferA = new Vector2[BufferSize];
        private static readonly Vector2[] BufferB = new Vector2[BufferSize];

        public Color PrimaryColor => primaryColor;
        public Color SecondaryColor => secondaryColor;

        public void SetColors(Color primary, Color secondary, Color divider)
        {
            primaryColor = primary;
            secondaryColor = secondary;
            dividerColor = divider;
            SetVerticesDirty();
        }

        /// <summary>Slides the split line. 0 = centered diagonal, +1 = fully secondary, -1 = fully primary.</summary>
        public void SetSplitOffset(float offset)
        {
            float clamped = Mathf.Clamp(offset, -1.5f, 1.5f);
            if (Mathf.Approximately(clamped, splitOffset)) return;
            splitOffset = clamped;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            Rect r = GetPixelAdjustedRect();
            float w = r.width;
            float h = r.height;
            if (w <= 0f || h <= 0f) return;

            Vector2 center = r.center;
            Vector2 normal = flipDirection ? new Vector2(h, w) : new Vector2(-h, w);
            normal.Normalize();

            float halfExtent = (Mathf.Abs(normal.x) * w + Mathf.Abs(normal.y) * h) * 0.5f;
            float offset = splitOffset * halfExtent;
            float halfSeam = Mathf.Max(0f, dividerThickness * 0.5f);

            RectBuffer[0] = new Vector2(r.xMin, r.yMin);
            RectBuffer[1] = new Vector2(r.xMax, r.yMin);
            RectBuffer[2] = new Vector2(r.xMax, r.yMax);
            RectBuffer[3] = new Vector2(r.xMin, r.yMax);

            // Primary: signed distance >= offset + halfSeam
            int count = Clip(RectBuffer, 4, BufferA, center, normal, offset + halfSeam, true);
            EmitPolygon(vh, BufferA, count, primaryColor);

            // Secondary: signed distance <= offset - halfSeam
            count = Clip(RectBuffer, 4, BufferA, center, normal, offset - halfSeam, false);
            EmitPolygon(vh, BufferA, count, secondaryColor);

            // Divider seam: between the two thresholds
            if (halfSeam > 0f)
            {
                count = Clip(RectBuffer, 4, BufferA, center, normal, offset - halfSeam, true);
                count = Clip(BufferA, count, BufferB, center, normal, offset + halfSeam, false);
                EmitPolygon(vh, BufferB, count, dividerColor);
            }
        }

        /// <summary>Sutherland-Hodgman clip of a convex polygon against one half-plane.</summary>
        private static int Clip(Vector2[] src, int srcCount, Vector2[] dst, Vector2 center, Vector2 normal, float threshold, bool keepGreater)
        {
            int outCount = 0;
            if (srcCount < 3) return 0;

            Vector2 prev = src[srcCount - 1];
            float prevDist = SignedDistance(prev, center, normal, threshold, keepGreater);

            for (int i = 0; i < srcCount; i++)
            {
                Vector2 cur = src[i];
                float curDist = SignedDistance(cur, center, normal, threshold, keepGreater);

                bool curInside = curDist >= 0f;
                bool prevInside = prevDist >= 0f;

                if (curInside != prevInside && outCount < BufferSize)
                {
                    float t = prevDist / (prevDist - curDist);
                    dst[outCount++] = Vector2.LerpUnclamped(prev, cur, t);
                }

                if (curInside && outCount < BufferSize)
                {
                    dst[outCount++] = cur;
                }

                prev = cur;
                prevDist = curDist;
            }

            return outCount;
        }

        private static float SignedDistance(Vector2 p, Vector2 center, Vector2 normal, float threshold, bool keepGreater)
        {
            float d = Vector2.Dot(p - center, normal) - threshold;
            return keepGreater ? d : -d;
        }

        private void EmitPolygon(VertexHelper vh, Vector2[] poly, int count, Color polyColor)
        {
            if (count < 3) return;

            Color32 tinted = polyColor * color;
            int startIndex = vh.currentVertCount;

            UIVertex vert = UIVertex.simpleVert;
            vert.color = tinted;
            for (int i = 0; i < count; i++)
            {
                vert.position = poly[i];
                vh.AddVert(vert);
            }

            for (int i = 1; i < count - 1; i++)
            {
                vh.AddTriangle(startIndex, startIndex + i, startIndex + i + 1);
            }
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            SetVerticesDirty();
        }
#endif
    }
}

