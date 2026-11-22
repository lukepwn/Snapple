using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Master controller for the Zero-G Observation Sanctuary on Tab 1.
    /// Manages the floating creature herd, procedural sprite generation,
    /// normalized 1/N durability herd slicing, click shockwaves, and loop prestige progression.
    /// Strictly zero-GC in hot path: uses pre-allocated buffers and ObjectPool.
    /// </summary>
    public class ZeroGCreatureChamberController : MonoBehaviour
    {
        public static ZeroGCreatureChamberController Instance { get; private set; }

        public struct SpeciesConfig
        {
            public string speciesName;
            public string chamberTitle;
            public Color baseTint;
        }

        private static readonly SpeciesConfig[] SpeciesRoster = new SpeciesConfig[]
        {
            new SpeciesConfig { speciesName = "Bovine Cow", chamberTitle = "ZERO-G BOVINE SANCTUARY", baseTint = Color.white },
            new SpeciesConfig { speciesName = "Cosmic Piglet", chamberTitle = "COSMIC PIGLET ORBIT", baseTint = new Color(1f, 0.85f, 0.92f, 1f) },
            new SpeciesConfig { speciesName = "Golden Goose", chamberTitle = "ASTRAL WATERFOWL TANK", baseTint = new Color(1f, 0.96f, 0.70f, 1f) },
            new SpeciesConfig { speciesName = "Starlight Sheep", chamberTitle = "NEBULA FLOCK CHAMBER", baseTint = new Color(0.94f, 0.96f, 1f, 1f) }
        };

        [Header("UI Hierarchy References")]
        [SerializeField] private RectTransform chamberContainer;
        [SerializeField] private TextMeshProUGUI chamberTitleText;
        [SerializeField] private TextMeshProUGUI herdStatusText;
        [SerializeField] private Image chamberBorderGlow;

        [Header("Prefab / Template Reference")]
        [SerializeField] private FloatingCreatureItem creaturePrefab;

        [Header("Herd Configuration")]
        [Range(10, 40)]
        [SerializeField] private int herdCapacity = 20;
        [SerializeField] private float creatureVisualScale = 1.0f;
        [SerializeField] private float clickShockwaveForce = 160f;

        // Object Pool & Active Registry
        private ObjectPool<FloatingCreatureItem> creaturePool;
        private readonly List<FloatingCreatureItem> activeHerd = new List<FloatingCreatureItem>(36);
        private readonly List<FloatingCreatureItem> beamingHerd = new List<FloatingCreatureItem>(16);

        // Procedural Sprite Cache
        private Sprite[] proceduralSprites;

        // Current Progression State
        private int currentLoopCount = 0;
        private int currentTierIndex = 0;
        private int currentSpeciesIndex = 0;
        private double currentIntegrity = 60.0;
        private double maxIntegrity = 60.0;

        // Staggered Cascade Beam Queue (for massive hits/crits)
        private int pendingBeams = 0;
        private float cascadeTimer = 0f;
        private const float CascadeInterval = 0.032f;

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

            if (chamberContainer == null)
            {
                Transform found = transform.Find("CreaturesContainer");
                if (found != null) chamberContainer = found.GetComponent<RectTransform>();
                if (chamberContainer == null) chamberContainer = GetComponent<RectTransform>();
            }

            GenerateProceduralSprites();
            InitializeObjectPool();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void InitializeObjectPool()
        {
            creaturePool = new ObjectPool<FloatingCreatureItem>(
                createFunc: () =>
                {
                    GameObject itemObj;
                    FloatingCreatureItem item;

                    if (creaturePrefab != null)
                    {
                        item = Instantiate(creaturePrefab, chamberContainer != null ? chamberContainer : transform);
                    }
                    else
                    {
                        itemObj = new GameObject("FloatingCreature", typeof(RectTransform), typeof(Image), typeof(FloatingCreatureItem));
                        itemObj.transform.SetParent(chamberContainer != null ? chamberContainer : transform, false);
                        item = itemObj.GetComponent<FloatingCreatureItem>();
                    }

                    item.gameObject.SetActive(false);
                    return item;
                },
                actionOnGet: item =>
                {
                    // Managed in Initialize()
                },
                actionOnRelease: item =>
                {
                    item.gameObject.SetActive(false);
                },
                actionOnDestroy: item =>
                {
                    if (item != null) Destroy(item.gameObject);
                },
                collectionCheck: false,
                defaultCapacity: 24,
                maxSize: 48
            );
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);

            // 1. Process staggered cascade beam-outs
            if (pendingBeams > 0 && activeHerd.Count > 0)
            {
                cascadeTimer += dt;
                if (cascadeTimer >= CascadeInterval)
                {
                    cascadeTimer = 0f;
                    ExecuteNextBeamOut();
                }
            }

            // 2. Pairwise personal space repulsion across active herd (prevents clumping)
            int count = activeHerd.Count;
            for (int i = 0; i < count; i++)
            {
                FloatingCreatureItem a = activeHerd[i];
                Vector2 posA = a.Position;
                for (int j = i + 1; j < count; j++)
                {
                    FloatingCreatureItem b = activeHerd[j];
                    Vector2 posB = b.Position;
                    a.ApplyRepulsion(posB, 38f, 40f);
                    b.ApplyRepulsion(posA, 38f, 40f);
                }
            }

            // 3. Update low-gravity simulation for all active creatures
            for (int i = 0; i < count; i++)
            {
                activeHerd[i].UpdatePhysics(dt);
            }

            // 4. Update beaming creatures
            for (int i = beamingHerd.Count - 1; i >= 0; i--)
            {
                beamingHerd[i].UpdatePhysics(dt);
            }
        }

        /// <summary>
        /// Sets up a newly spawned or advancing tier herd.
        /// When initialIntegrity is provided (e.g. loading a partially damaged saved target),
        /// spawns the exact proportional remaining creature count so the first hit does not trigger a catch-up cascade.
        /// </summary>
        public void SetupTierHerd(int tierIdx, int loop, double targetMaxHp, double initialIntegrity = -1.0)
        {
            EnsureInitialized();

            currentTierIndex = tierIdx;
            currentLoopCount = loop;
            currentSpeciesIndex = currentLoopCount % SpeciesRoster.Length;
            maxIntegrity = targetMaxHp;
            currentIntegrity = (initialIntegrity > 0.0 && initialIntegrity < maxIntegrity) ? initialIntegrity : maxIntegrity;
            pendingBeams = 0;
            cascadeTimer = 0f;

            // Release all active & beaming items back to pool
            for (int i = 0; i < activeHerd.Count; i++)
            {
                creaturePool.Release(activeHerd[i]);
            }
            activeHerd.Clear();

            for (int i = 0; i < beamingHerd.Count; i++)
            {
                creaturePool.Release(beamingHerd[i]);
            }
            beamingHerd.Clear();

            // Sizing bounds inside container with safe fallbacks
            float halfW = (chamberContainer != null && chamberContainer.rect.width > 200f) ? chamberContainer.rect.width * 0.5f : 430f;
            float halfH = (chamberContainer != null && chamberContainer.rect.height > 60f) ? chamberContainer.rect.height * 0.5f : 145f;
            Vector2 minB = new Vector2(-halfW + 32f, -halfH + 20f);
            Vector2 maxB = new Vector2(halfW - 32f, halfH - 20f);

            Sprite currentSprite = proceduralSprites != null && proceduralSprites.Length > currentSpeciesIndex
                ? proceduralSprites[currentSpeciesIndex]
                : null;

            Color tint = SpeciesRoster[currentSpeciesIndex].baseTint;

            // Spawn creatures proportional to remaining integrity
            float scale = creatureVisualScale;
            if (herdCapacity >= 30) scale *= 0.82f;

            float remainingRatio = maxIntegrity > 0.0 ? Mathf.Clamp01((float)(currentIntegrity / maxIntegrity)) : 1f;
            int spawnCount = Mathf.Clamp(Mathf.CeilToInt(remainingRatio * herdCapacity), 1, herdCapacity);

            for (int i = 0; i < spawnCount; i++)
            {
                FloatingCreatureItem creature = creaturePool.Get();

                Vector2 spawnPos = new Vector2(
                    UnityEngine.Random.Range(minB.x + 20f, maxB.x - 20f),
                    UnityEngine.Random.Range(minB.y + 15f, maxB.y - 15f)
                );

                creature.Initialize(spawnPos, minB, maxB, currentSprite, tint, scale, currentSpeciesIndex);
                activeHerd.Add(creature);
            }

            UpdateHeaderLabels();
        }

        /// <summary>
        /// Called when damage is dealt to the destructible target.
        /// Normalizes current integrity to herd slices and handles beam-outs.
        /// </summary>
        public void OnDamageApplied(long damage, double newIntegrity, double totalMaxHp, Vector3 clickScreenPos)
        {
            currentIntegrity = Math.Max(0.0, newIntegrity);
            maxIntegrity = totalMaxHp;

            // 1. Calculate shockwave impulse from click
            Vector2 localClickPos = Vector2.zero;
            if (chamberContainer != null)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    chamberContainer,
                    clickScreenPos,
                    null,
                    out localClickPos
                );
            }

            // 2. Lock the beam onto a specific creature near the tap's horizontal position
            float probeX = localClickPos.x + UnityEngine.Random.Range(-260f, 260f);
            FloatingCreatureItem target = FindBeamTarget(probeX);

            if (target != null)
            {
                Vector2 hitPos = target.Position;

                // Beam strike: kick the target, shove neighbours out of the column, ripple the rest of the herd
                target.OnBeamContact(1f);
                for (int i = 0; i < activeHerd.Count; i++)
                {
                    FloatingCreatureItem other = activeHerd[i];
                    if (other == target) continue;
                    other.OnBeamPassNearby(hitPos.x, BeamCollisionRadius, BeamCollisionPush);
                    other.ApplyImpulse(hitPos, clickShockwaveForce * 0.45f);
                }

                SpawnBeamAt(hitPos);
                lastBeamTarget = target;
            }

            // 3. Normalized 1/N herd slice calculation
            float ratio = Mathf.Clamp01((float)(currentIntegrity / maxIntegrity));
            int targetActiveCount = Mathf.CeilToInt(ratio * herdCapacity);

            int currentLiveCount = activeHerd.Count - pendingBeams;
            if (currentLiveCount > targetActiveCount)
            {
                int excess = currentLiveCount - targetActiveCount;

                // The creature the beam just struck is the first one rescued
                if (target != null && activeHerd.Remove(target))
                {
                    BeginRescue(target, false);
                    excess--;
                }

                if (excess > 0) pendingBeams += excess;
            }

            UpdateHeaderLabels();
        }

        private const float BeamCollisionRadius = 70f;
        private const float BeamCollisionPush = 150f;
        private FloatingCreatureItem lastBeamTarget;

        /// <summary>
        /// Picks the floating creature horizontally closest to the probe x, avoiding the previous target.
        /// </summary>
        private FloatingCreatureItem FindBeamTarget(float probeX)
        {
            FloatingCreatureItem best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < activeHerd.Count; i++)
            {
                FloatingCreatureItem c = activeHerd[i];
                if (c.CurrentState != FloatingCreatureItem.State.Floating) continue;

                float score = Mathf.Abs(c.Position.x - probeX);
                if (c == lastBeamTarget && activeHerd.Count > 1) score += 90f;

                if (score < bestScore)
                {
                    bestScore = score;
                    best = c;
                }
            }

            return best;
        }

        /// <summary>
        /// Spawns a full-height vertical bar beam anchored at the bottom footer and fading toward the chamber ceiling.
        /// </summary>
        private void SpawnBeamAt(Vector2 hitPos)
        {
            if (TractorBeamPool.Instance == null || chamberContainer == null) return;

            float halfH = chamberContainer.rect.height > 60f ? chamberContainer.rect.height * 0.5f : 160f;
            Color primary = SkinManager.Instance != null
                ? SkinManager.Instance.ActivePreset.primary
                : new Color(0.22f, 0.94f, 0.49f, 1f);
            Color beamColor = new Color(primary.r, primary.g, primary.b, 0.68f);
            TractorBeamPool.Instance.SpawnBeam(hitPos.x, -halfH, halfH, beamColor);
        }

        private void BeginRescue(FloatingCreatureItem creature, bool spawnBeam)
        {
            if (spawnBeam) SpawnBeamAt(creature.Position);

            beamingHerd.Add(creature);
            creature.TriggerBeamOut(HandleCreatureBeamComplete);

            if (JuicyParticleController.Instance != null)
            {
                JuicyParticleController.Instance.PlayBurst(creature.transform.position);
            }
        }

        private void ExecuteNextBeamOut()
        {
            if (activeHerd.Count == 0)
            {
                pendingBeams = 0;
                return;
            }

            pendingBeams--;

            int lastIdx = activeHerd.Count - 1;
            FloatingCreatureItem creature = activeHerd[lastIdx];
            activeHerd.RemoveAt(lastIdx);

            BeginRescue(creature, true);
        }

        private void HandleCreatureBeamComplete(FloatingCreatureItem creature)
        {
            beamingHerd.Remove(creature);
            creaturePool.Release(creature);
            UpdateHeaderLabels();
        }

        /// <summary>
        /// Called when the destructible target shatters.
        /// Triggers rapid warp stampede celebration for any remaining entities.
        /// </summary>
        public void OnTargetShattered()
        {
            pendingBeams = 0;

            for (int i = activeHerd.Count - 1; i >= 0; i--)
            {
                FloatingCreatureItem creature = activeHerd[i];
                activeHerd.RemoveAt(i);
                beamingHerd.Add(creature);
                creature.TriggerWarpStampede(HandleCreatureBeamComplete);
            }

            UpdateHeaderLabels();
        }

        private void UpdateHeaderLabels()
        {
            if (chamberTitleText != null)
            {
                chamberTitleText.text = SpeciesRoster[currentSpeciesIndex].chamberTitle;
            }

            if (herdStatusText != null)
            {
                int live = activeHerd.Count;
                herdStatusText.SetText("{0} / {1} IN ORBIT", (float)live, (float)herdCapacity);
            }
        }

        /// <summary>
        /// Generates 4 crisp, pixel-perfect procedural creature sprites at runtime.
        /// Zero external dependencies, baked once during Awake into memory.
        /// </summary>
        private void GenerateProceduralSprites()
        {
            proceduralSprites = new Sprite[4];
            proceduralSprites[0] = GenerateCowSprite();
            proceduralSprites[1] = GeneratePigletSprite();
            proceduralSprites[2] = GenerateGooseSprite();
            proceduralSprites[3] = GenerateSheepSprite();
        }

        private static Sprite GenerateCowSprite()
        {
            int size = 128;
            Texture2D tex = CreateBaseTexture(size);
            Color[] p = tex.GetPixels();

            Color white = new Color(0.98f, 0.98f, 1f, 1f);
            Color spot = new Color(0.48f, 0.24f, 0.08f, 1f);
            Color outline = new Color(0.12f, 0.14f, 0.18f, 1f);
            Color pink = new Color(0.96f, 0.52f, 0.72f, 1f);

            // Body
            DrawFilledEllipse(p, size, 64, 58, 38, 26, white, outline, 2);
            // Spots
            DrawFilledEllipse(p, size, 56, 52, 12, 10, spot, Color.clear, 0);
            DrawFilledEllipse(p, size, 78, 64, 10, 8, spot, Color.clear, 0);
            // Head
            DrawFilledEllipse(p, size, 42, 60, 16, 16, white, outline, 2);
            // Ears
            DrawFilledEllipse(p, size, 36, 74, 6, 10, pink, outline, 1);
            DrawFilledEllipse(p, size, 50, 72, 6, 10, pink, outline, 1);
            // Snout
            DrawFilledEllipse(p, size, 34, 56, 10, 8, pink, outline, 1);
            // Nostrils
            SetPixelSafe(p, size, 32, 56, outline);
            SetPixelSafe(p, size, 36, 56, outline);
            // Eye
            DrawFilledEllipse(p, size, 44, 66, 3, 3, outline, Color.clear, 0);

            tex.SetPixels(p);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite GeneratePigletSprite()
        {
            int size = 128;
            Texture2D tex = CreateBaseTexture(size);
            Color[] p = tex.GetPixels();

            Color pink = new Color(0.98f, 0.78f, 0.88f, 1f);
            Color deepPink = new Color(0.92f, 0.44f, 0.68f, 1f);
            Color outline = new Color(0.65f, 0.15f, 0.42f, 1f);
            Color eye = new Color(0.12f, 0.12f, 0.18f, 1f);

            // Body
            DrawFilledEllipse(p, size, 64, 58, 36, 26, pink, outline, 2);
            // Curly tail
            DrawCurlyTail(p, size, 98, 56, deepPink);
            // Head
            DrawFilledEllipse(p, size, 44, 60, 18, 18, pink, outline, 2);
            // Pointy Ears
            DrawTriangleEar(p, size, 38, 76, deepPink, outline);
            DrawTriangleEar(p, size, 52, 74, deepPink, outline);
            // Snout
            DrawFilledEllipse(p, size, 34, 58, 12, 9, deepPink, outline, 1);
            SetPixelSafe(p, size, 32, 58, eye);
            SetPixelSafe(p, size, 36, 58, eye);
            // Eye
            DrawFilledEllipse(p, size, 46, 68, 3, 3, eye, Color.clear, 0);

            tex.SetPixels(p);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite GenerateGooseSprite()
        {
            int size = 128;
            Texture2D tex = CreateBaseTexture(size);
            Color[] p = tex.GetPixels();

            Color yellow = new Color(1f, 0.94f, 0.52f, 1f);
            Color wing = new Color(0.96f, 0.85f, 0.28f, 1f);
            Color orange = new Color(0.98f, 0.48f, 0.10f, 1f);
            Color outline = new Color(0.55f, 0.35f, 0.05f, 1f);
            Color eye = new Color(0.12f, 0.12f, 0.18f, 1f);

            // Body
            DrawFilledEllipse(p, size, 68, 56, 34, 22, yellow, outline, 2);
            // Wing
            DrawFilledEllipse(p, size, 72, 54, 18, 12, wing, outline, 1);
            // Long neck
            DrawFilledEllipse(p, size, 46, 68, 10, 18, yellow, outline, 1);
            // Head
            DrawFilledEllipse(p, size, 42, 80, 12, 12, yellow, outline, 1);
            // Beak (pointing left)
            for (int y = 77; y <= 81; y++)
            {
                int len = 10 - Math.Abs(y - 79) * 3;
                for (int x = 40 - len; x <= 40; x++)
                {
                    SetPixelSafe(p, size, x, y, orange);
                }
            }
            // Eye
            DrawFilledEllipse(p, size, 44, 82, 2, 2, eye, Color.clear, 0);

            tex.SetPixels(p);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite GenerateSheepSprite()
        {
            int size = 128;
            Texture2D tex = CreateBaseTexture(size);
            Color[] p = tex.GetPixels();

            Color wool = new Color(0.96f, 0.97f, 1f, 1f);
            Color face = new Color(0.22f, 0.26f, 0.35f, 1f);
            Color outline = new Color(0.58f, 0.65f, 0.75f, 1f);
            Color eye = Color.white;

            // Fluffy cloud puffs for wool body
            DrawFilledEllipse(p, size, 56, 56, 20, 20, wool, outline, 1);
            DrawFilledEllipse(p, size, 76, 56, 20, 20, wool, outline, 1);
            DrawFilledEllipse(p, size, 66, 68, 20, 18, wool, outline, 1);
            DrawFilledEllipse(p, size, 66, 46, 20, 18, wool, outline, 1);

            // Slate Face
            DrawFilledEllipse(p, size, 42, 60, 14, 12, face, Color.clear, 0);
            // Floppy Ears
            DrawFilledEllipse(p, size, 36, 68, 6, 10, face, Color.clear, 0);
            // Eye
            DrawFilledEllipse(p, size, 40, 62, 2, 2, eye, Color.clear, 0);

            tex.SetPixels(p);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Texture2D CreateBaseTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] c = new Color[size * size];
            for (int i = 0; i < c.Length; i++) c[i] = Color.clear;
            tex.SetPixels(c);
            return tex;
        }

        private static void DrawFilledEllipse(Color[] p, int size, int cx, int cy, int rx, int ry, Color fill, Color border, int borderWidth)
        {
            for (int y = cy - ry - borderWidth; y <= cy + ry + borderWidth; y++)
            {
                for (int x = cx - rx - borderWidth; x <= cx + rx + borderWidth; x++)
                {
                    if (x < 0 || x >= size || y < 0 || y >= size) continue;

                    float dx = (float)(x - cx) / rx;
                    float dy = (float)(y - cy) / ry;
                    float dist = dx * dx + dy * dy;

                    if (dist <= 1.0f)
                    {
                        p[y * size + x] = fill;
                    }
                    else if (borderWidth > 0)
                    {
                        float obx = (float)(x - cx) / (rx + borderWidth);
                        float oby = (float)(y - cy) / (ry + borderWidth);
                        if (obx * obx + oby * oby <= 1.0f)
                        {
                            p[y * size + x] = border;
                        }
                    }
                }
            }
        }

        private static void DrawCurlyTail(Color[] p, int size, int startX, int startY, Color col)
        {
            for (int i = 0; i < 12; i++)
            {
                float a = i * 0.5f;
                int tx = startX + (int)(Mathf.Cos(a) * (i * 0.8f));
                int ty = startY + (int)(Mathf.Sin(a) * (i * 0.8f));
                SetPixelSafe(p, size, tx, ty, col);
                SetPixelSafe(p, size, tx + 1, ty, col);
            }
        }

        private static void DrawTriangleEar(Color[] p, int size, int bx, int by, Color fill, Color outline)
        {
            for (int y = 0; y < 10; y++)
            {
                int halfW = (10 - y) / 2;
                for (int x = -halfW; x <= halfW; x++)
                {
                    int px = bx + x;
                    int py = by + y;
                    SetPixelSafe(p, size, px, py, fill);
                }
            }
        }

        private static void SetPixelSafe(Color[] p, int size, int x, int y, Color c)
        {
            if (x >= 0 && x < size && y >= 0 && y < size)
            {
                p[y * size + x] = c;
            }
        }

        public int CurrentLoopCount => currentLoopCount;
        public int CurrentSpeciesIndex => currentSpeciesIndex;
        public int ActiveCreatureCount => activeHerd.Count;
    }
}

