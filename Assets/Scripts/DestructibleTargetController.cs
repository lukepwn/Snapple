using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Coordinates the destructible target gameplay on Tab 1.
    /// Manages target integrity, progressive crack visualization, pitch tension,
    /// shatter jackpot payouts, infinite tier looping, and elastic spring drop-ins.
    /// Strictly non-blocking: Never interrupts or disables player clicking.
    /// </summary>
    public class DestructibleTargetController : MonoBehaviour
    {
        public static DestructibleTargetController Instance { get; private set; }

        public event Action OnTargetShattered;
        public event Action OnTargetDamaged;

        [System.Serializable]
        public struct TargetTierDefinition
        {
            public string tierName;
            public double baseHp;
            public double baseBounty;
            public int baseGoldenCharges;
            public Color bodyColor;
            public Color shadowColor;
            public Color glowColor;
        }

        [Header("UI Text & Bar References (Non-Blocking)")]
        [SerializeField] private TextMeshProUGUI tierLabelText;
        [SerializeField] private TextMeshProUGUI durabilityText;
        [SerializeField] private Image durabilityFillImage;
        [SerializeField] private RectTransform targetBodyTransform;
        [SerializeField] private Image targetBodyGraphic;
        [SerializeField] private JuicyButton targetJuicyButton;
        [SerializeField] private Image targetHighlightGraphic;
        [SerializeField] private TextMeshProUGUI buttonCenterLabel;
        [SerializeField] private ZeroGCreatureChamberController creatureChamber;

        [Header("Reward Banner (chamber top-left, non-blocking)")]
        [SerializeField] private CanvasGroup rewardToastGroup;
        [SerializeField] private Image rewardToastBg;
        [SerializeField] private TextMeshProUGUI rewardToastText;
        [SerializeField] private float toastHoldSeconds = 3.0f;
        [SerializeField] private float toastFadeSeconds = 0.6f;

        [Header("Crack & Glow Overlays")]
        [SerializeField] private Image crackStage1;
        [SerializeField] private Image crackStage2;
        [SerializeField] private Image crackStage3;
        [SerializeField] private Image crackStage4;

        [Header("Spring Physics")]
        [SerializeField] private float springStiffness = 380f;
        [SerializeField] private float springDamping = 18f;

        private Color activeCrackColor = new Color(0.25f, 0.85f, 0.75f, 0.95f);

        [Header("Tier Definitions")]
        [SerializeField] private TargetTierDefinition[] tiers = new TargetTierDefinition[]
        {
            new TargetTierDefinition
            {
                tierName = "Factory Core",
                baseHp = 60.0,
                baseBounty = 250.0,
                baseGoldenCharges = 5,
                bodyColor = new Color(0.25f, 0.85f, 0.75f, 1f),
                shadowColor = new Color(0.06f, 0.24f, 0.21f, 1f),
                glowColor = new Color(0.40f, 0.92f, 0.83f, 0.90f)
            },
            new TargetTierDefinition
            {
                tierName = "Silver Medallion",
                baseHp = 350.0,
                baseBounty = 1200.0,
                baseGoldenCharges = 8,
                bodyColor = new Color(0.72f, 0.78f, 0.86f, 1f),
                shadowColor = new Color(0.35f, 0.40f, 0.48f, 1f),
                glowColor = new Color(0.85f, 0.92f, 1f, 0.95f)
            },
            new TargetTierDefinition
            {
                tierName = "Gilded Ingot",
                baseHp = 1800.0,
                baseBounty = 5500.0,
                baseGoldenCharges = 12,
                bodyColor = new Color(0.96f, 0.74f, 0.12f, 1f),
                shadowColor = new Color(0.55f, 0.38f, 0.04f, 1f),
                glowColor = new Color(1f, 0.88f, 0.35f, 1f)
            },
            new TargetTierDefinition
            {
                tierName = "Bank Strongbox",
                baseHp = 9000.0,
                baseBounty = 28000.0,
                baseGoldenCharges = 18,
                bodyColor = new Color(0.32f, 0.45f, 0.58f, 1f),
                shadowColor = new Color(0.14f, 0.20f, 0.28f, 1f),
                glowColor = new Color(0.45f, 0.85f, 0.95f, 0.95f)
            },
            new TargetTierDefinition
            {
                tierName = "Royal Vault Core",
                baseHp = 45000.0,
                baseBounty = 150000.0,
                baseGoldenCharges = 30,
                bodyColor = new Color(0.68f, 0.35f, 0.92f, 1f),
                shadowColor = new Color(0.34f, 0.12f, 0.52f, 1f),
                glowColor = new Color(0.88f, 0.55f, 1f, 1f)
            }
        };

        private const string PrefTierIndex = "Snapple_Target_TierIndex";
        private const string PrefLoopCount = "Snapple_Target_LoopCount";
        private const string PrefIntegrity = "Snapple_Target_Integrity";

        private int currentTierIndex = 0;
        private int currentLoopCount = 0;
        private double maxIntegrity = 60.0;
        private double currentIntegrity = 60.0;

        // Spring Drop-in & Recoil Physics
        private Vector2 restPosition = Vector2.zero;
        private Vector2 currentPosition = Vector2.zero;
        private Vector2 positionVelocity = Vector2.zero;

        // Fill bar + reward toast state
        private RectTransform durabilityFillRect;
        private float toastTimer = 0f;
        private float toastScale = 1f;
        private float toastScaleVelocity = 0f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (durabilityFillImage != null)
            {
                // A Filled image needs a sprite to render; use plain width driven by anchors instead
                durabilityFillImage.type = Image.Type.Simple;
                durabilityFillRect = durabilityFillImage.rectTransform;
                durabilityFillRect.anchorMin = new Vector2(0f, 0f);
                durabilityFillRect.anchorMax = new Vector2(1f, 1f);
            }

            if (rewardToastBg != null)
            {
                rewardToastBg.raycastTarget = false;
            }

            if (rewardToastText != null)
            {
                rewardToastText.raycastTarget = false;
            }

            if (rewardToastGroup != null)
            {
                rewardToastGroup.alpha = 0f;
                rewardToastGroup.blocksRaycasts = false;
                rewardToastGroup.interactable = false;
                rewardToastGroup.gameObject.SetActive(false);
            }
            else if (rewardToastText != null)
            {
                rewardToastText.gameObject.SetActive(false);
            }

            if (targetBodyTransform != null)
            {
                restPosition = targetBodyTransform.anchoredPosition;
                currentPosition = restPosition;

                if (targetJuicyButton == null) targetJuicyButton = targetBodyTransform.GetComponent<JuicyButton>();
                if (targetBodyGraphic == null) targetBodyGraphic = targetBodyTransform.GetComponent<Image>();
                if (targetHighlightGraphic == null)
                {
                    Transform hl = targetBodyTransform.Find("HighlightRing");
                    if (hl != null) targetHighlightGraphic = hl.GetComponent<Image>();
                }
            }

            if (creatureChamber == null)
            {
                creatureChamber = GetComponentInChildren<ZeroGCreatureChamberController>();
            }

            SetupProceduralCrackSprites();
            LoadTargetState();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) SaveTargetState();
        }

        private void OnApplicationQuit()
        {
            SaveTargetState();
        }

        private void OnEnable()
        {
            SkinManager.SkinApplied += HandleSkinApplied;
            ApplyThemedTargetVisuals();
        }

        private void OnDisable()
        {
            SkinManager.SkinApplied -= HandleSkinApplied;
        }

        private void HandleSkinApplied(SkinPreset preset, bool userInitiated)
        {
            ApplyThemedTargetVisuals();
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);

            // 1. Harmonic spring position tracking (handles elastic drop-in and hit recoil)
            if (targetBodyTransform != null)
            {
                Vector2 displacement = currentPosition - restPosition;
                Vector2 springForce = -springStiffness * displacement - springDamping * positionVelocity;
                positionVelocity += springForce * dt;
                currentPosition += positionVelocity * dt;
                targetBodyTransform.anchoredPosition = currentPosition;
            }

            // 2. Reward message timing
            UpdateRewardToast(dt);
        }

        /// <summary>
        /// Called directly when player clicks the main button.
        /// Applies damage equal to gold earned on that tap.
        /// </summary>
        public void ApplyDamage(long damage, bool isCrit, bool isGoldenCharge, Vector3 clickPosition)
        {
            if (damage <= 0) return;

            currentIntegrity = Math.Max(0.0, currentIntegrity - damage);
            OnTargetDamaged?.Invoke();

            if (creatureChamber != null)
            {
                creatureChamber.OnDamageApplied(damage, currentIntegrity, maxIntegrity, clickPosition);
            }

            UpdateCrackVisuals();
            UpdateHUDDisplay();

            if (isCrit)
            {
                // Extra impulse on critical hit
                positionVelocity += new Vector2(UnityEngine.Random.Range(-25f, 25f), -35f);
            }

            if (currentIntegrity <= 0.0)
            {
                Shatter(clickPosition);
            }
        }

        private void Shatter(Vector3 clickPosition)
        {
            TargetTierDefinition tier = tiers[currentTierIndex];
            double bountyMult = CardEffectEngine.Instance != null ? CardEffectEngine.Instance.BountyMultiplier : 1.0;
            double bounty = System.Math.Round(CalculateTierBounty(currentTierIndex, currentLoopCount) * bountyMult);
            int charges = tier.baseGoldenCharges + (currentLoopCount * 5);

            // 1. Award Shatter Jackpot to player economy
            if (ClickerGameManager.Instance != null)
            {
                ClickerGameManager.Instance.AddGold(bounty);
                ClickerGameManager.Instance.AddGoldenCharges(charges);
            }

            // 2. Multi-sensory feedback: Heavy explosion, haptics, and particle shards
            JuicyAudioManager.Instance?.PlayShatterExplosion();
            MobileHaptics.TriggerHeavyImpact();

            if (JuicyParticleController.Instance != null)
            {
                JuicyParticleController.Instance.PlayShatterBurst(clickPosition, tier.glowColor);
            }

            // 3. Reward message goes to a fixed spot away from the button (never covers taps)
            ShowRewardToast(bounty, charges);

            if (creatureChamber != null)
            {
                creatureChamber.OnTargetShattered();
            }

            OnTargetShattered?.Invoke();

            // 4. Advance Tier or Loop
            int nextTier = currentTierIndex + 1;
            int nextLoop = currentLoopCount;

            if (nextTier >= tiers.Length)
            {
                nextTier = 0;
                nextLoop++;
            }

            // 5. Respawn next target with spring drop-in from top
            InitializeTarget(nextTier, nextLoop);
            SaveTargetState();
            TriggerSpringDropIn();
        }

        private void InitializeTarget(int tierIdx, int loop, double initialIntegrity = -1.0)
        {
            currentTierIndex = Mathf.Clamp(tierIdx, 0, tiers.Length - 1);
            currentLoopCount = loop;

            maxIntegrity = CalculateTierHp(currentTierIndex, currentLoopCount);
            currentIntegrity = (initialIntegrity > 0.0 && initialIntegrity < maxIntegrity) ? initialIntegrity : maxIntegrity;

            // Apply active SkinPreset theme colors
            ApplyThemedTargetVisuals();

            // Display bold crisp white TAP! text
            if (buttonCenterLabel != null)
            {
                buttonCenterLabel.SetText("TAP!");
                buttonCenterLabel.color = Color.white;
            }

            UpdateCrackVisuals();
            UpdateTierLabel();
            UpdateDurabilityDisplay();

            if (creatureChamber != null)
            {
                creatureChamber.SetupTierHerd(currentTierIndex, currentLoopCount, maxIntegrity, currentIntegrity);
            }
        }

        private void TriggerSpringDropIn()
        {
            // Position above screen and let the harmonic oscillator drop it down with an elastic bounce
            currentPosition = restPosition + new Vector2(0f, 380f);
            positionVelocity = new Vector2(0f, -650f);
        }

        private static SkinPreset fallbackDefaultPreset;

        public void ApplyThemedTargetVisuals()
        {
            SkinPreset preset = SkinManager.Instance != null ? SkinManager.Instance.ActivePreset : null;
            if (preset == null)
            {
                if (fallbackDefaultPreset == null)
                {
                    fallbackDefaultPreset = SkinPresets.CreateDefaults()[0];
                }
                preset = fallbackDefaultPreset;
            }

            // Strictly follow the active theme across all tiers (never override button or bar colors per tier)
            Color bodyCol = preset.tapperBody;
            Color shadowCol = preset.tapperShadow;
            Color highlightCol = preset.tapperHighlight;
            activeCrackColor = preset.crackColor;
            Color fillCol = new Color(0.12f, 0.88f, 0.76f, 1f);

            if (rewardToastBg != null)
            {
                rewardToastBg.color = new Color(preset.surface.r, preset.surface.g, preset.surface.b, 0.92f);
            }

            if (rewardToastText != null)
            {
                rewardToastText.color = preset.secondary;
            }

            if (targetBodyGraphic != null)
            {
                targetBodyGraphic.color = bodyCol;
            }

            if (targetJuicyButton != null)
            {
                targetJuicyButton.SetNormalColor(bodyCol);
                targetJuicyButton.SetPressedColor(new Color(
                    Mathf.Clamp01(bodyCol.r + 0.14f),
                    Mathf.Clamp01(bodyCol.g + 0.14f),
                    Mathf.Clamp01(bodyCol.b + 0.14f),
                    bodyCol.a
                ));
                targetJuicyButton.SetShadowColor(shadowCol);
            }

            if (targetHighlightGraphic != null)
            {
                targetHighlightGraphic.color = highlightCol;
            }

            if (durabilityFillImage != null)
            {
                durabilityFillImage.color = fillCol;
            }
        }

        private void UpdateCrackVisuals()
        {
            float ratio = DamageRatio;

            // Crack stages fade in as damage ratio advances
            SetCrackAlpha(crackStage1, ratio >= 0.20f ? Mathf.Clamp01((ratio - 0.20f) / 0.15f) : 0f);
            SetCrackAlpha(crackStage2, ratio >= 0.45f ? Mathf.Clamp01((ratio - 0.45f) / 0.15f) : 0f);
            SetCrackAlpha(crackStage3, ratio >= 0.65f ? Mathf.Clamp01((ratio - 0.65f) / 0.15f) : 0f);
            SetCrackAlpha(crackStage4, ratio >= 0.85f ? Mathf.Clamp01((ratio - 0.85f) / 0.10f) : 0f);
        }

        private void SetCrackAlpha(Image img, float alpha)
        {
            if (img == null) return;
            img.color = new Color(activeCrackColor.r, activeCrackColor.g, activeCrackColor.b, alpha * activeCrackColor.a);
        }

        public void UpdateHUDDisplay()
        {
            UpdateTierLabel();
            UpdateDurabilityDisplay();
        }

        // Only called when the target changes (not per click) to avoid string allocations
        private void UpdateTierLabel()
        {
            if (tierLabelText == null) return;

            TargetTierDefinition tier = tiers[currentTierIndex];
            // Tier number keeps climbing past the last defined tier; names simply cycle
            int displayTier = (currentLoopCount * tiers.Length) + currentTierIndex + 1;
            tierLabelText.text = $"Tier {displayTier}: {tier.tierName}";
        }

        // Zero-allocation per-click durability refresh
        private void UpdateDurabilityDisplay()
        {
            float ratio = Mathf.Clamp01((float)(currentIntegrity / maxIntegrity));

            if (durabilityText != null)
            {
                var dual = IdleNumberFormatter.FormatDual(currentIntegrity, maxIntegrity);
                durabilityText.SetCharArray(dual.buffer, 0, dual.length);
            }

            // Drive the bar width through anchors so it works without any sprite assigned
            if (durabilityFillRect != null)
            {
                durabilityFillRect.anchorMax = new Vector2(ratio, 1f);
            }
        }

        private void ShowRewardToast(double bounty, int charges)
        {
            if (rewardToastText == null) return;

            rewardToastText.SetText("TARGET SHATTERED!\n+{0:0} GOLD  \u00B7  +{1} CHARGES", (float)bounty, charges);
            toastTimer = toastHoldSeconds + toastFadeSeconds;
            toastScale = 1.22f;
            toastScaleVelocity = 0f;

            if (rewardToastGroup != null)
            {
                rewardToastGroup.alpha = 1f;
                rewardToastGroup.gameObject.SetActive(true);
            }
            else
            {
                Color c = rewardToastText.color;
                c.a = 1f;
                rewardToastText.color = c;
                rewardToastText.gameObject.SetActive(true);
            }
        }

        private void UpdateRewardToast(float dt)
        {
            if (rewardToastText == null || toastTimer <= 0f) return;

            toastTimer -= dt;

            // Spring punch-in
            float disp = toastScale - 1f;
            toastScaleVelocity += (-300f * disp - 14f * toastScaleVelocity) * dt;
            toastScale += toastScaleVelocity * dt;

            float alpha = toastTimer >= toastFadeSeconds ? 1f : Mathf.Clamp01(toastTimer / toastFadeSeconds);

            if (rewardToastGroup != null)
            {
                rewardToastGroup.transform.localScale = new Vector3(toastScale, toastScale, 1f);
                rewardToastGroup.alpha = alpha;

                if (toastTimer <= 0f)
                {
                    rewardToastGroup.gameObject.SetActive(false);
                }
            }
            else
            {
                rewardToastText.rectTransform.localScale = new Vector3(toastScale, toastScale, 1f);
                Color c = rewardToastText.color;
                c.a = alpha;
                rewardToastText.color = c;

                if (toastTimer <= 0f)
                {
                    rewardToastText.gameObject.SetActive(false);
                }
            }
        }

        public double CalculateTierHp(int tierIdx, int loop)
        {
            double baseHp = tiers[tierIdx].baseHp;
            return Math.Round(baseHp * Math.Pow(10.0, loop));
        }

        public double CalculateTierBounty(int tierIdx, int loop)
        {
            double baseBounty = tiers[tierIdx].baseBounty;
            return Math.Round(baseBounty * Math.Pow(5.0, loop));
        }

        private void SaveTargetState()
        {
            PlayerPrefs.SetInt(PrefTierIndex, currentTierIndex);
            PlayerPrefs.SetInt(PrefLoopCount, currentLoopCount);
            PlayerPrefs.SetString(PrefIntegrity, currentIntegrity.ToString(System.Globalization.CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }

        private void LoadTargetState()
        {
            int savedTier = Mathf.Clamp(PlayerPrefs.GetInt(PrefTierIndex, 0), 0, tiers.Length - 1);
            int savedLoop = Mathf.Max(0, PlayerPrefs.GetInt(PrefLoopCount, 0));

            double savedIntegrity = -1.0;
            string rawIntegrity = PlayerPrefs.GetString(PrefIntegrity, string.Empty);
            if (!string.IsNullOrEmpty(rawIntegrity) &&
                double.TryParse(rawIntegrity, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double parsedIntegrity))
            {
                savedIntegrity = parsedIntegrity;
            }

            InitializeTarget(savedTier, savedLoop, savedIntegrity);
        }

        /// <summary>
        /// Generates sharp procedural fracture overlay textures at runtime if unassigned.
        /// Zero external asset dependencies, zero runtime allocations after Awake.
        /// </summary>
        private void SetupProceduralCrackSprites()
        {
            if (crackStage1 != null && crackStage1.sprite == null)
                crackStage1.sprite = CreateFractureSprite(1);

            if (crackStage2 != null && crackStage2.sprite == null)
                crackStage2.sprite = CreateFractureSprite(2);

            if (crackStage3 != null && crackStage3.sprite == null)
                crackStage3.sprite = CreateFractureSprite(3);

            if (crackStage4 != null && crackStage4.sprite == null)
                crackStage4.sprite = CreateFractureSprite(4);
        }

        private static Sprite CreateFractureSprite(int stage)
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;

            Color crackPixel = Color.white;

            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            // Draw jagged radiating lines based on stage
            int branchCount = stage * 3;
            float maxRadius = size * 0.45f;

            for (int b = 0; b < branchCount; b++)
            {
                float baseAngle = (b / (float)branchCount) * Mathf.PI * 2f + (stage * 0.35f);
                Vector2 cur = center + new Vector2(Mathf.Cos(baseAngle), Mathf.Sin(baseAngle)) * (size * 0.06f);

                int segments = 8 + stage * 3;
                for (int s = 0; s < segments; s++)
                {
                    float angleDev = (Mathf.Sin(b * 12.3f + s * 4.7f) * 0.55f);
                    float curAngle = baseAngle + angleDev;
                    float segLen = (maxRadius / segments) * (0.8f + Mathf.Cos(s * 3.1f) * 0.4f);

                    Vector2 next = cur + new Vector2(Mathf.Cos(curAngle), Mathf.Sin(curAngle)) * segLen;

                    // Plot jagged line onto texture
                    DrawJaggedLine(pixels, size, (int)cur.x, (int)cur.y, (int)next.x, (int)next.y, crackPixel);
                    cur = next;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static void DrawJaggedLine(Color[] pixels, int texSize, int x0, int y0, int x1, int y1, Color col)
        {
            int dx = Math.Abs(x1 - x0);
            int dy = Math.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;

            while (true)
            {
                for (int ox = -1; ox <= 1; ox++)
                {
                    for (int oy = -1; oy <= 1; oy++)
                    {
                        int px = x0 + ox;
                        int py = y0 + oy;
                        if (px >= 0 && px < texSize && py >= 0 && py < texSize)
                        {
                            pixels[py * texSize + px] = col;
                        }
                    }
                }

                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }

        public float DamageRatio => Mathf.Clamp01(1f - (float)(currentIntegrity / maxIntegrity));
        public int CurrentTierIndex => currentTierIndex;
        public int CurrentLoopCount => currentLoopCount;
        public double CurrentIntegrity => currentIntegrity;
        public double MaxIntegrity => maxIntegrity;
        public Vector3 TargetPosition => targetBodyTransform != null ? targetBodyTransform.position : transform.position;
    }
}
