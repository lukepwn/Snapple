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
        [SerializeField] private long[] slotCosts = new long[] { 100, 250, 600, 1500 };

        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI buttonLabel;
        [SerializeField] private Button actionButton;
        [SerializeField] private JuicyButton actionJuicyButton;

        private Color slotUnlockActiveColor = new Color(0.25f, 0.85f, 0.75f, 1f);
        private Color slotUnlockDisabledColor = new Color(0.10f, 0.22f, 0.20f, 0.6f);
        private string costHexColor = "ffd940";
        private string slotCostFormat = "ADD CARD #{0}  <size=22><color=#ffd940>{1:N0} GOLD</color></size>";

        public void SetThemeColors(Color normal, Color pressed, Color shadow, Color secondary)
        {
            slotUnlockActiveColor = normal;
            slotUnlockDisabledColor = new Color(normal.r * 0.35f, normal.g * 0.35f, normal.b * 0.35f, 0.6f);
            costHexColor = ColorUtility.ToHtmlStringRGB(secondary);
            slotCostFormat = $"ADD CARD #{{0}}  <size=22><color=#{costHexColor}>{{1:N0}} GOLD</color></size>";

            if (actionJuicyButton != null)
            {
                actionJuicyButton.SetPressedColor(pressed);
                actionJuicyButton.SetShadowColor(shadow);
            }
            UpdateUI();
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
        /// Called when the player clicks the Unlock Card Slot button.
        /// </summary>
        public void OnUnlockSlotClicked()
        {
            if (CardHandController.Instance == null || ClickerGameManager.Instance == null) return;

            int currentSlots = CardHandController.Instance.UnlockedSlotCount;
            if (currentSlots >= CardHandController.Instance.MaxSlots) return;

            int costIndex = currentSlots - 1; // Slot 2 is at index 0 (cost 100)
            if (costIndex < 0 || costIndex >= slotCosts.Length) return;

            long cost = slotCosts[costIndex];
            if (!ClickerGameManager.Instance.TrySpendGold(cost)) return;

            CardHandController.Instance.UnlockNewSlot();
            JuicyAudioManager.Instance?.PlaySlotUnlock();
            UpdateUI();
        }

        public void UpdateUI()
        {
            if (CardHandController.Instance == null) return;

            int currentSlots = CardHandController.Instance.UnlockedSlotCount;
            int maxSlots = CardHandController.Instance.MaxSlots;

            if (currentSlots >= maxSlots)
            {
                if (buttonLabel != null)
                {
                    buttonLabel.SetText("HAND FULL (5/5 CARDS)");
                }
                if (actionButton != null)
                {
                    actionButton.interactable = false;
                }
                if (actionJuicyButton != null)
                {
                    actionJuicyButton.SetNormalColor(slotUnlockDisabledColor);
                }
                return;
            }

            int costIndex = currentSlots - 1;
            long cost = (costIndex >= 0 && costIndex < slotCosts.Length) ? slotCosts[costIndex] : 9999;
            int nextSlotNum = currentSlots + 1;

            if (buttonLabel != null)
            {
                buttonLabel.SetText(slotCostFormat, nextSlotNum, cost);
            }

            bool canAfford = ClickerGameManager.Instance != null && ClickerGameManager.Instance.CurrentGold >= cost;

            if (actionButton != null)
            {
                actionButton.interactable = canAfford;
            }

            if (actionJuicyButton != null)
            {
                actionJuicyButton.SetNormalColor(canAfford ? slotUnlockActiveColor : slotUnlockDisabledColor);
            }
        }
    }
}
