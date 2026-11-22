using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Owns the skin catalogue, persists the equipped skin, and restyles the live scene
    /// (background, HUD, tab headers, surfaces, nav bar, action buttons, particles) when a skin is applied.
    /// </summary>
    public class SkinManager : MonoBehaviour
    {
        public static SkinManager Instance { get; private set; }

        /// <summary>Raised after a skin is applied. Second argument is true when the player triggered it.</summary>
        public static event Action<SkinPreset, bool> SkinApplied;

        private const string PrefKey = "Snapple_SelectedSkinPreset";

        [Header("Backdrop")]
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image navBarImage;

        [Header("HUD")]
        [SerializeField] private TextMeshProUGUI hudTitleText;
        [SerializeField] private TextMeshProUGUI hudScoreText;
        [SerializeField] private TextMeshProUGUI baseGpcText;
        [SerializeField] private Image gpcPillImage;
        [SerializeField] private Image boostPillImage;

        [Header("Tab Headers")]
        [SerializeField] private TextMeshProUGUI tapperHeaderText;
        [SerializeField] private TextMeshProUGUI dispenserHeaderText;
        [SerializeField] private TextMeshProUGUI handHeaderText;
        [SerializeField] private TextMeshProUGUI skinHeaderText;

        [Header("Surfaces & Buttons")]
        [SerializeField] private Image[] surfaceImages;
        [SerializeField] private JuicyButton dispenserButton;
        [SerializeField] private JuicyButton unlockButton;
        [SerializeField] private TactileTabController tabController;

        private SkinPreset[] presets;
        private int activeIndex;

        public int PresetCount
        {
            get
            {
                EnsureInitialized();
                return presets != null ? presets.Length : 0;
            }
        }

        public int ActiveIndex
        {
            get
            {
                EnsureInitialized();
                return activeIndex;
            }
        }

        public SkinPreset ActivePreset
        {
            get
            {
                EnsureInitialized();
                return presets[activeIndex];
            }
        }

        public SkinPreset GetPreset(int index)
        {
            EnsureInitialized();
            return presets[Mathf.Clamp(index, 0, presets.Length - 1)];
        }

        private void EnsureInitialized()
        {
            if (presets != null) return;
            presets = SkinPresets.CreateDefaults();
            activeIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, presets.Length - 1);
        }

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

        private void Start()
        {
            ApplyToScene(presets[activeIndex]);
            SkinApplied?.Invoke(presets[activeIndex], false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Equips the preset at the given index on behalf of the player and persists the choice.</summary>
        public void ApplySkin(int index)
        {
            int clamped = Mathf.Clamp(index, 0, presets.Length - 1);
            if (clamped == activeIndex) return;

            activeIndex = clamped;
            PlayerPrefs.SetInt(PrefKey, activeIndex);
            PlayerPrefs.Save();

            SkinPreset preset = presets[activeIndex];
            ApplyToScene(preset);
            SkinApplied?.Invoke(preset, true);
        }

        private void ApplyToScene(SkinPreset p)
        {
            SetImage(backgroundImage, p.background);
            SetImage(navBarImage, p.navBar);

            SetText(hudTitleText, p.primary);
            SetText(hudScoreText, p.secondary);
            SetText(baseGpcText, p.primary);
            SetImage(gpcPillImage, p.pill);
            SetImage(boostPillImage, p.boostPill);

            if (ClickerGameManager.Instance != null)
            {
                ClickerGameManager.Instance.ApplyChargeColors(p.boostPill, p.pill, p.boostPillText, p.inactiveText);
            }

            SetText(tapperHeaderText, p.primary);
            SetText(dispenserHeaderText, p.primary);
            SetText(handHeaderText, p.primary);
            SetText(skinHeaderText, p.primary);

            if (surfaceImages != null)
            {
                for (int i = 0; i < surfaceImages.Length; i++)
                {
                    SetImage(surfaceImages[i], p.surface);
                }
            }

            if (dispenserButton != null)
            {
                dispenserButton.SetNormalColor(p.dispenserBody);
                dispenserButton.SetPressedColor(p.dispenserPressed);
                dispenserButton.SetShadowColor(p.dispenserShadow);
            }

            if (unlockButton != null)
            {
                unlockButton.SetNormalColor(p.unlockBody);
                unlockButton.SetPressedColor(p.unlockPressed);
                unlockButton.SetShadowColor(p.unlockShadow);
            }

            if (tabController != null)
            {
                tabController.SetThemeColors(p.activeTab, p.activeTabPressed, p.inactiveTab, p.inactiveTabPressed, p.activeTabText, p.inactiveText);
            }

            if (JuicyParticleController.Instance != null)
            {
                JuicyParticleController.Instance.SetBurstColors(p.burstA, p.burstB);
            }

            if (FloatingScorePool.Instance != null)
            {
                FloatingScorePool.Instance.SetThemeColors(p.floatingScoreNormal, p.floatingScoreCrit);
            }

            if (SpammableBuyController.Instance != null)
            {
                SpammableBuyController.Instance.SetThemeColors(p.primary, p.secondary, p.tertiary, p.surface);
            }

            if (CardHandController.Instance != null)
            {
                CardHandController.Instance.ApplyTheme(p.cardFocusedBorder, p.cardUnfocusedBorder, p.cardSlotTag, p.cardBackground, p.textPrimary, p.textSecondary);
            }

            if (CardSlotManager.Instance != null)
            {
                CardSlotManager.Instance.SetThemeColors(p.unlockBody, p.unlockPressed, p.unlockShadow, p.secondary);
            }

            if (DestructibleTargetController.Instance != null)
            {
                DestructibleTargetController.Instance.ApplyThemedTargetVisuals();
            }

            if (TractorBeamPool.Instance != null)
            {
                TractorBeamPool.Instance.SetThemeColor(p.primary);
            }
        }

        private static void SetImage(Image img, Color c)
        {
            if (img != null) img.color = c;
        }

        private static void SetText(TextMeshProUGUI tmp, Color c)
        {
            if (tmp != null) tmp.color = c;
        }
    }
}

