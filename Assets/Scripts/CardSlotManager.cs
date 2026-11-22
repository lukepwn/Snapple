using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Manages the purchase and unlocking of additional card slots in the player's hand.
    /// Dynamically scales cost and coordinates with CardHandController.
    /// </summary>
    public class CardSlotManager : MonoBehaviour
    {
        public static CardSlotManager Instance { get; private set; }

        [Header("Slot Costs")]
        [SerializeField] private long[] slotCosts = new long[] { 150, 1500, 15000, 150000, 1500000 };

        [Header("Unlock Slot UI")]
        [SerializeField] private TextMeshProUGUI buttonLabel;
        [SerializeField] private Button actionButton;
        [SerializeField] private JuicyButton actionJuicyButton;

        [Header("Upgrade UI")]
        [SerializeField] private TextMeshProUGUI upgradeButtonLabel;
        [SerializeField] private JuicyButton upgradeJuicyButton;

        [Header("Dock Chassis")]
        [SerializeField] private DeckControlChassis deckChassis;

        private string costHexColor = "ffd940";
        private string slotCostFormat = "ADD CARD #{0}\n<size=18><color=#ffd940>{1:0} GOLD</color></size>";
        private string replaceCostFormat = "REPLACE CARD\n<size=18><color=#ffd940>{0:0} GOLD</color></size>";
        private string upgradeCostFormat = "UPGRADE LV.{0}\n<size=18><color=#ffd940>{1:0} GOLD</color></size>";

        private Color activeNormalColor = new Color(0.25f, 0.85f, 0.75f, 1f);
        private Color activePressedColor = new Color(0.40f, 0.92f, 0.83f, 1f);
        private Color activeShadowColor = new Color(0.06f, 0.24f, 0.21f, 1f);
        private Color mutedNormalColor = new Color(0.10f, 0.13f, 0.18f, 0.85f);
        private Color mutedPressedColor = new Color(0.14f, 0.18f, 0.24f, 0.90f);
        private Color mutedShadowColor = new Color(0.05f, 0.07f, 0.10f, 0.85f);
        private Color mutedTextColor = new Color(0.48f, 0.56f, 0.66f, 1f);

        public void SetThemeColors(Color normal, Color pressed, Color shadow, Color secondary)
        {
            activeNormalColor = normal;
            activePressedColor = pressed;
            activeShadowColor = shadow;

            costHexColor = ColorUtility.ToHtmlStringRGB(secondary);
            slotCostFormat = $"ADD CARD #{{0}}\n<size=18><color=#{costHexColor}>{{1:0}} GOLD</color></size>";
            replaceCostFormat = $"REPLACE CARD\n<size=18><color=#{costHexColor}>{{0:0}} GOLD</color></size>";
            upgradeCostFormat = $"UPGRADE LV.{{0}}\n<size=18><color=#{costHexColor}>{{1:0}} GOLD</color></size>";

            ApplyButtonTheme(actionJuicyButton, normal, pressed, shadow);
            UpdateUI();
        }

        private static void ApplyButtonTheme(JuicyButton btn, Color normal, Color pressed, Color shadow)
        {
            if (btn == null) return;
            btn.SetNormalColor(normal);
            btn.SetPressedColor(pressed);
            btn.SetShadowColor(shadow);
        }

        public void SetThemeColors(Color normal, Color pressed, Color shadow)
        {
            SetThemeColors(normal, pressed, shadow, new Color(1f, 0.85f, 0.25f, 1f));
        }

        private void OnEnable()
        {
            SkinManager.SkinApplied += HandleSkinApplied;
            if (SkinManager.Instance != null && SkinManager.Instance.ActivePreset != null)
            {
                HandleSkinApplied(SkinManager.Instance.ActivePreset, false);
            }
        }

        private void OnDisable()
        {
            SkinManager.SkinApplied -= HandleSkinApplied;
        }

        private void HandleSkinApplied(SkinPreset preset, bool userInitiated)
        {
            if (preset == null) return;
            mutedNormalColor = preset.inactiveTab;
            mutedPressedColor = preset.inactiveTabPressed;
            mutedShadowColor = new Color(
                preset.inactiveTab.r * 0.65f,
                preset.inactiveTab.g * 0.65f,
                preset.inactiveTab.b * 0.65f,
                preset.inactiveTab.a);
            mutedTextColor = preset.inactiveText;
            SetThemeColors(preset.unlockBody, preset.unlockPressed, preset.unlockShadow, preset.secondary);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (ClickerGameManager.Instance != null)
            {
                ClickerGameManager.Instance.OnStateChanged += UpdateUI;
            }
            UpdateUI();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (ClickerGameManager.Instance != null)
            {
                ClickerGameManager.Instance.OnStateChanged -= UpdateUI;
            }
        }

        /// <summary>
        /// Called when the player clicks the Add Card / Replace Card button.
        /// Unlocks a new slot up to 5/5; once full, drafts a replacement for the focused slot.
        /// </summary>
        public void OnUnlockSlotClicked()
        {
            if (CardHandController.Instance == null || ClickerGameManager.Instance == null) return;

            int currentSlots = CardHandController.Instance.UnlockedSlotCount;
            if (currentSlots >= CardHandController.Instance.MaxSlots)
            {
                if (!CardHandController.Instance.HasFocusedCard) return;
                long replaceCost = CardHandController.Instance.GetFocusedRerollCost();
                if (replaceCost <= 0 || !ClickerGameManager.Instance.TrySpendGold(replaceCost)) return;

                CardHandController.Instance.RerollFocusedSlot();
                UpdateUI();
                return;
            }

            int costIndex = Mathf.Clamp(currentSlots, 0, slotCosts.Length - 1);
            long cost = slotCosts.Length > 0 ? slotCosts[costIndex] : 2500;
            if (!ClickerGameManager.Instance.TrySpendGold(cost)) return;

            CardHandController.Instance.UnlockNewSlot(() =>
            {
                if (deckChassis != null) deckChassis.PulseSlotCount();
            });
            JuicyAudioManager.Instance?.PlaySlotUnlock();
            UpdateUI();
        }

        public void OnUpgradeFocusedClicked()
        {
            if (CardHandController.Instance == null || ClickerGameManager.Instance == null) return;
            if (!CardHandController.Instance.HasFocusedCard) return;
            if (CardHandController.Instance.IsFocusedCardMaxed()) return;

            long cost = CardHandController.Instance.GetFocusedUpgradeCost();
            if (cost <= 0 || !ClickerGameManager.Instance.TrySpendGold(cost)) return;

            CardHandController.Instance.UpgradeFocusedCard();
            UpdateUI();
        }

        public void UpdateUI()
        {
            if (CardHandController.Instance == null) return;

            int currentSlots = CardHandController.Instance.UnlockedSlotCount;
            int maxSlots = CardHandController.Instance.MaxSlots;

            if (currentSlots >= maxSlots)
            {
                long replaceCost = CardHandController.Instance.GetFocusedRerollCost();
                if (buttonLabel != null)
                {
                    buttonLabel.SetText(replaceCostFormat, replaceCost);
                }
            }
            else
            {
                int costIndex = Mathf.Clamp(currentSlots, 0, slotCosts.Length - 1);
                long cost = slotCosts.Length > 0 ? slotCosts[costIndex] : 2500;
                int nextSlotNum = currentSlots + 1;

                if (buttonLabel != null)
                {
                    buttonLabel.SetText(slotCostFormat, nextSlotNum, cost);
                }
            }

            if (deckChassis != null)
            {
                deckChassis.SetSlotCount(currentSlots, maxSlots);
            }

            UpdateFocusedActionButtons();
        }

        private void UpdateFocusedActionButtons()
        {
            if (upgradeButtonLabel == null) return;

            bool hasCard = CardHandController.Instance != null && CardHandController.Instance.HasFocusedCard;
            bool isMaxed = hasCard && CardHandController.Instance.IsFocusedCardMaxed();
            bool isActionable = hasCard && !isMaxed;

            if (!hasCard)
            {
                upgradeButtonLabel.SetText("NO CARD FOCUSED");
            }
            else if (isMaxed)
            {
                upgradeButtonLabel.SetText("MAXED");
            }
            else
            {
                long upgradeCost = CardHandController.Instance.GetFocusedUpgradeCost();
                int nextLv = CardHandController.Instance.FocusedLevel + 1;
                upgradeButtonLabel.SetText(upgradeCostFormat, nextLv, upgradeCost);
            }

            if (isActionable)
            {
                ApplyButtonTheme(upgradeJuicyButton, activeNormalColor, activePressedColor, activeShadowColor);
                upgradeButtonLabel.color = Color.white;
            }
            else
            {
                ApplyButtonTheme(upgradeJuicyButton, mutedNormalColor, mutedPressedColor, mutedShadowColor);
                upgradeButtonLabel.color = mutedTextColor;
            }
        }
    }
}
