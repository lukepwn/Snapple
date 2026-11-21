using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Master pool for high-frequency vertical tractor beam flashes.
    /// Eliminates all runtime allocations when the player spams clicks on the main tapper button.
    /// </summary>
    public class TractorBeamPool : MonoBehaviour
    {
        public static TractorBeamPool Instance { get; private set; }

        [SerializeField] private RectTransform poolContainer;
        [SerializeField] private TractorBeamColumn prefab;
        [SerializeField] private int initialCapacity = 16;
        [SerializeField] private int maxCapacity = 32;

        private ObjectPool<TractorBeamColumn> pool;
        private readonly List<TractorBeamColumn> activeBeams = new List<TractorBeamColumn>(32);
        private Texture2D proceduralGridTexture;
        private Color themeColor = new Color(0.22f, 0.94f, 0.49f, 1f);

        private bool isInitialized = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            EnsureInitialized();
        }

        public void EnsureInitialized()
        {
            if (isInitialized) return;
            isInitialized = true;

            if (poolContainer == null) poolContainer = GetComponent<RectTransform>();

            if (SkinManager.Instance != null)
            {
                themeColor = SkinManager.Instance.ActivePreset.primary;
            }

            GenerateBeatGridTexture();
            InitializePool();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (proceduralGridTexture != null) Destroy(proceduralGridTexture);
        }

        /// <summary>
        /// Updates the tractor beam palette to match the currently equipped skin.
        /// </summary>
        public void SetThemeColor(Color primaryColor)
        {
            themeColor = primaryColor;
            for (int i = 0; i < activeBeams.Count; i++)
            {
                activeBeams[i].SetTintColor(themeColor);
            }
        }

        private void InitializePool()
        {
            pool = new ObjectPool<TractorBeamColumn>(
                createFunc: () =>
                {
                    GameObject obj;
                    TractorBeamColumn beam;

                    if (prefab != null)
                    {
                        beam = Instantiate(prefab, poolContainer != null ? poolContainer : transform);
                    }
                    else
                    {
                        obj = new GameObject(
                            "TractorBeam",
                            typeof(RectTransform),
                            typeof(RawImage),
                            typeof(VerticalAlphaFadeEffect),
                            typeof(TractorBeamColumn));
                        obj.transform.SetParent(poolContainer != null ? poolContainer : transform, false);
                        beam = obj.GetComponent<TractorBeamColumn>();
                    }

                    beam.gameObject.SetActive(false);
                    return beam;
                },
                actionOnGet: beam => { },
                actionOnRelease: beam =>
                {
                    beam.gameObject.SetActive(false);
                },
                actionOnDestroy: beam =>
                {
                    if (beam != null) Destroy(beam.gameObject);
                },
                collectionCheck: false,
                defaultCapacity: initialCapacity,
                maxSize: maxCapacity
            );
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);

            for (int i = activeBeams.Count - 1; i >= 0; i--)
            {
                activeBeams[i].UpdateBeam(dt);
            }
        }

        /// <summary>
        /// Spawns a vertical glowing tractor beam column flashing upward from the tapper into the chamber.
        /// </summary>
        public void SpawnBeam(float xAnchoredPos, float bottomY, float topY, Color beamColor)
        {
            EnsureInitialized();
            if (pool == null) return;

            Color tinted = new Color(themeColor.r, themeColor.g, themeColor.b, beamColor.a);
            TractorBeamColumn beam = pool.Get();
            beam.Initialize(xAnchoredPos, bottomY, topY, proceduralGridTexture, tinted, HandleBeamFinished);
            activeBeams.Add(beam);
        }

        private void HandleBeamFinished(TractorBeamColumn beam)
        {
            activeBeams.Remove(beam);
            pool.Release(beam);
        }

        /// <summary>
        /// Bakes a repeatable 64x64 rhythm-game "Beat Blocks" tile (Medium density: 4 columns,
        /// 4 rows per tile, crisp gaps, and bright 2px outer side rails) once at startup.
        /// </summary>
        private void GenerateBeatGridTexture()
        {
            const int size = 64;
            const int cols = 4;
            const int rows = 4;
            const float railWidth = 2f;
            const float outerGap = 2f;
            const float cellGapX = 2f;
            const float cellGapY = 3f;

            proceduralGridTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            proceduralGridTexture.filterMode = FilterMode.Bilinear;
            proceduralGridTexture.wrapMode = TextureWrapMode.Repeat;

            Color32[] pixels = new Color32[size * size];

            float innerStart = railWidth + outerGap;
            float innerEnd = size - railWidth - outerGap;
            float innerWidth = innerEnd - innerStart;
            float colWidth = innerWidth / cols;
            float rowHeight = (float)size / rows;

            for (int y = 0; y < size; y++)
            {
                float py = y + 0.5f;
                float rowLocalY = py % rowHeight;
                float rowCenterY = rowHeight * 0.5f;
                float halfBlockY = (rowHeight - cellGapY) * 0.5f;
                float distY = Mathf.Abs(rowLocalY - rowCenterY) - halfBlockY;
                float alphaY = Mathf.Clamp01(0.5f - distY);

                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f;

                    // Bright continuous outer edge rails
                    if (px <= railWidth || px >= (size - railWidth))
                    {
                        pixels[(y * size) + x] = new Color32(255, 255, 255, 245);
                        continue;
                    }

                    // Outer margin between rail and beat-block columns
                    if (px < innerStart || px > innerEnd)
                    {
                        pixels[(y * size) + x] = new Color32(255, 255, 255, 0);
                        continue;
                    }

                    // 4-column segmented beat blocks
                    float localX = (px - innerStart) % colWidth;
                    float colCenterX = colWidth * 0.5f;
                    float halfBlockX = (colWidth - cellGapX) * 0.5f;
                    float distX = Mathf.Abs(localX - colCenterX) - halfBlockX;
                    float alphaX = Mathf.Clamp01(0.5f - distX);

                    // Subtle equalizer-style luminance variation across columns/rows
                    int colIdx = Mathf.Clamp(Mathf.FloorToInt((px - innerStart) / colWidth), 0, cols - 1);
                    int rowIdx = Mathf.Clamp(Mathf.FloorToInt(py / rowHeight), 0, rows - 1);
                    float cellBoost = 0.72f + 0.18f * Mathf.Sin((colIdx * 1.4f) + (rowIdx * 1.9f));

                    float alpha = alphaX * alphaY * cellBoost;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f);
                    pixels[(y * size) + x] = new Color32(255, 255, 255, a);
                }
            }

            proceduralGridTexture.SetPixels32(pixels);
            proceduralGridTexture.Apply(false, true);
        }
    }
}
