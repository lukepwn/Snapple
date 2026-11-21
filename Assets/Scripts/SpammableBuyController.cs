using TMPro;
using UnityEngine;

namespace Snapple.Juice
{
    /// <summary>
    /// High-frequency spammable perk dispenser controller for Tab 2.
    /// Deducts gold, drops consumable click charges, permanent base gold buffs, and crit boosts
    /// that empower Tab 1, and emits non-blocking floating rarity chips without garbage allocation.
    /// </summary>
    public class SpammableBuyController : MonoBehaviour
    {
        public static SpammableBuyController Instance { get; private set; }

        [Header("Economy Settings")]
        [SerializeField] private long baseCost = 25;
        [SerializeField] private float costScaling = 1.08f;

        [Header("UI Text References")]
        [SerializeField] private RectTransform dispenserButtonTransform;
        [SerializeField] private TextMeshProUGUI costText;
        [SerializeField] private TextMeshProUGUI rollsSummaryText;
        [SerializeField] private TextMeshProUGUI bankedChargesText;
        [SerializeField] private TextMeshProUGUI critBonusText;

        private double currentCost;
        private int totalRolls = 0;
        private float accumulatedCritBonus = 0f;
        private string costHexColor = "ffd940";
        private string costTextFormat = "MASH BUY!\n<size=22><color=#ffd940>{0:N0} GOLD</color></size>";

        // Cached Colors to prevent allocations
        private readonly Color baseGoldBg = new Color(0.12f, 0.82f, 0.74f, 0.95f);
        private readonly Color baseGoldText = new Color(0.06f, 0.08f, 0.11f, 1f);

        private readonly Color rareBg = new Color(0.85f, 0.55f, 0.1f, 0.95f);
        private readonly Color rareText = new Color(0.08f, 0.08f, 0.1f, 1f);

        private readonly Color epicBg = new Color(0.55f, 0.2f, 0.85f, 0.95f);
        private readonly Color epicText = Color.white;

        private readonly Color jackpotBg = new Color(1f, 0.84f, 0f, 1f);
        private readonly Color jackpotText = new Color(0.1f, 0.1f, 0.1f, 1f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            currentCost = baseCost;
            UpdateUI();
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
            SetThemeColors(preset.primary, preset.secondary, preset.tertiary, preset.surface);
        }

        public void SetThemeColors(Color primary, Color secondary, Color tertiary, Color surface)
        {
            costHexColor = ColorUtility.ToHtmlStringRGB(secondary);
            costTextFormat = $"MASH BUY!\n<size=22><color=#{costHexColor}>{{0:N0}} GOLD</color></size>";
            if (rollsSummaryText != null) rollsSummaryText.color = primary;
            if (bankedChargesText != null) bankedChargesText.color = secondary;
            if (critBonusText != null) critBonusText.color = tertiary;
            UpdateUI();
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
        /// Called when the player clicks the spammable dispenser button.
        /// Zero frame delays, 100% spammable.
        /// </summary>
        public void OnDispenserClicked()
        {
            if (ClickerGameManager.Instance == null) return;
            if (!ClickerGameManager.Instance.TrySpendGold(currentCost)) return;

            totalRolls++;
            Vector3 spawnPos = dispenserButtonTransform != null ? dispenserButtonTransform.position : transform.position;

            float roll = UnityEngine.Random.value;
            string badgeText;
            Color bgColor;
            Color textColor;

            if (roll < 0.45f)
            {
                // 5x Golden Click Charges
                int charges = 15;
                ClickerGameManager.Instance.AddGoldenCharges(charges);
                badgeText = "+15 5X CHARGES!";
                bgColor = rareBg;
                textColor = rareText;
            }
            else if (roll < 0.70f)
            {
                // Permanent Base Gold Per Tap Buff
                ClickerGameManager.Instance.AddBaseGPC(1);
                badgeText = "+1 BASE GOLD!";
                bgColor = baseGoldBg;
                textColor = baseGoldText;
            }
            else if (roll < 0.90f)
            {
                // Crit Chance Boost
                float critBonus = 0.005f; // +0.5%
                accumulatedCritBonus += 0.5f;
                ClickerGameManager.Instance.AddCritChance(critBonus);
                badgeText = "+0.5% CRIT RATE";
                bgColor = epicBg;
                textColor = epicText;
            }
            else
            {
                // Jackpot Charges
                int charges = 40;
                ClickerGameManager.Instance.AddGoldenCharges(charges);
                badgeText = "+40 CHARGES JACKPOT!";
                bgColor = jackpotBg;
                textColor = jackpotText;
            }

            // Emit non-blocking floating rarity chip
            if (FloatingBadgePool.Instance != null)
            {
                FloatingBadgePool.Instance.Spawn(spawnPos, badgeText, bgColor, textColor);
            }

            // Pitch-ramped rapid sound
            if (JuicyAudioManager.Instance != null)
            {
                JuicyAudioManager.Instance.PlayRapidSpamClick();
            }

            // Gentle exponential cost scaling
            currentCost = System.Math.Round(baseCost * System.Math.Pow(costScaling, System.Math.Min(totalRolls, 80)));
            UpdateUI();
        }

        public void UpdateUI()
        {
            if (costText != null)
            {
                costText.SetText(costTextFormat, (long)currentCost);
            }

            if (rollsSummaryText != null)
            {
                rollsSummaryText.SetText("Total Rolls: {0}", totalRolls);
            }

            if (bankedChargesText != null && ClickerGameManager.Instance != null)
            {
                bankedChargesText.SetText("{0} Charges", ClickerGameManager.Instance.ActiveGoldenCharges);
            }

            if (critBonusText != null)
            {
                float totalCritPercent = ClickerGameManager.Instance != null ? ClickerGameManager.Instance.CritChance * 100f : (5f + accumulatedCritBonus);
                critBonusText.SetText("+{0:F1}% Crit ({1:F1}%)", accumulatedCritBonus, totalCritPercent);
            }
        }
    }
}
