using UnityEngine;

namespace Snapple.Juice
{
    /// <summary>
    /// Runtime-baked UI sprites (rounded 9-slice cards, rings, dot-matrix tiles, gradients).
    /// Generated once at startup; never touched in the hot path.
    /// </summary>
    public static class ProceduralUiSprites
    {
        /// <summary>
        /// Anti-aliased rounded rectangle. ringThickness &lt;= 0 produces a filled shape,
        /// otherwise a hollow outline of that thickness. Returned sprite is 9-sliced.
        /// </summary>
        public static Sprite CreateRoundedRect(int size, float radius, float ringThickness, out Texture2D texture)
        {
            texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[size * size];
            float half = size * 0.5f;
            float inner = half - radius;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs((x + 0.5f) - half) - inner;
                    float py = Mathf.Abs((y + 0.5f) - half) - inner;
                    float outsideX = Mathf.Max(px, 0f);
                    float outsideY = Mathf.Max(py, 0f);
                    float d = Mathf.Sqrt((outsideX * outsideX) + (outsideY * outsideY))
                              + Mathf.Min(Mathf.Max(px, py), 0f) - radius;

                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (ringThickness > 0f)
                    {
                        float innerAlpha = Mathf.Clamp01(0.5f - (d + ringThickness));
                        alpha *= 1f - innerAlpha;
                    }

                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[(y * size) + x] = new Color32(255, 255, 255, a);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            float border = Mathf.Ceil(radius) + 1f;
            return Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
        }

        /// <summary>
        /// Small repeating tile with a single soft dot, for a tiled starfield / dot-matrix backdrop.
        /// </summary>
        public static Sprite CreateDotTile(int size, float dotRadius, out Texture2D texture)
        {
            texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Repeat;

            Color32[] pixels = new Color32[size * size];
            float c = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - c;
                    float dy = (y + 0.5f) - c;
                    float d = Mathf.Sqrt((dx * dx) + (dy * dy)) - dotRadius;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - d) * 255f);
                    pixels[(y * size) + x] = new Color32(255, 255, 255, a);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            return Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect);
        }

        /// <summary>
        /// Horizontal two-colour gradient strip used for the durability fill.
        /// </summary>
        public static Sprite CreateHorizontalGradient(Color left, Color right, out Texture2D texture)
        {
            const int width = 64;
            const int height = 4;

            texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[width * height];
            for (int x = 0; x < width; x++)
            {
                Color32 col = Color.Lerp(left, right, x / (float)(width - 1));
                for (int y = 0; y < height; y++)
                {
                    pixels[(y * width) + x] = col;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            return Sprite.Create(
                texture,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect);
        }

        /// <summary>
        /// Anti-aliased 8-tooth gear icon for the Settings button.
        /// </summary>
        public static Sprite CreateGearIcon(int size, out Texture2D texture)
        {
            texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[size * size];
            float half = size * 0.5f;
            float outerR = size * 0.42f;
            float innerRingR = size * 0.30f;
            float holeR = size * 0.14f;
            const int teeth = 8;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float dy = (y + 0.5f) - half;
                    float r = Mathf.Sqrt((dx * dx) + (dy * dy));
                    float angle = Mathf.Atan2(dy, dx);

                    float toothWave = Mathf.Cos(angle * teeth);
                    float toothBump = Mathf.Clamp01((toothWave + 0.15f) * 2.2f);
                    float gearOuter = Mathf.Lerp(innerRingR, outerR, toothBump);

                    float outerAlpha = Mathf.Clamp01(0.5f + (gearOuter - r));
                    float holeAlpha = Mathf.Clamp01(0.5f + (r - holeR));
                    float alpha = outerAlpha * holeAlpha;

                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[(y * size) + x] = new Color32(255, 255, 255, a);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            return Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect);
        }
    }
}

