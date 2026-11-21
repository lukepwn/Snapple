using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Master coordinator for the tactile gold clicker economy.
    /// Manages gold currency, base click power, consumable 5x Golden Charges,
    /// and zero-allocation TextMeshPro HUD rendering.
    /// </summary>
    public class ClickerGameManager : MonoBehaviour
    {
        public static ClickerGameManager Instance { get; private set; }

        public event Action OnStateChanged;

        [Header("UI References (TextMeshPro)")]
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private RectTransform scoreContainer;
        [SerializeField] private TextMeshProUGUI baseGPCText;
        [SerializeField] private TextMeshProUGUI goldenChargesText;
        [SerializeField] private GameObject goldenChargeBadge;
        [SerializeField] private Image goldenChargeBackground;

        [Header("Juice Polish")]
        [SerializeField] private float scorePunchScale = 1.18f;
        [SerializeField] private float springStiffness = 320f;
        [SerializeField] private float springDamping = 16f;

        [Header("Progression State")]
        [SerializeField] private double currentGold = 150.0;
        [SerializeField] private long baseGoldPerClick = 1;
        [SerializeField] private int activeGoldenCharges = 0;
        [SerializeField] private float critChance = 0.05f;
        [SerializeField] private float critMultiplier = 5f;

        private Vector3 currentScoreScale = Vector3.one;
        private Vector3 scoreScaleVelocity = Vector3.zero;
        private float chargeBadgeScale = 1f;
        private float chargeBadgeScaleVelocity = 0f;

        private Color activeChargeBgColor = new Color(0.9f, 0.65f, 0.1f, 1f);
        private Color activeChargeTextColor = new Color(0.08f, 0.08f, 0.1f, 1f);
        private Color dormantChargeBgColor = new Color(0.12f, 0.16f, 0.22f, 0.9f);
        private Color dormantChargeTextColor = new Color(0.58f, 0.66f, 0.76f, 0.9f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (scoreContainer == null && scoreText != null)
            {
                scoreContainer = scoreText.GetComponent<RectTransform>();
            }

            if (goldenChargeBackground == null && goldenChargeBadge != null)
            {
                goldenChargeBackground = goldenChargeBadge.GetComponent<Image>();
            }

            UpdateDisplay();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);

            if (scoreContainer != null)
            {
                // Spring return for score punch
                Vector3 displacement = currentScoreScale - Vector3.one;
                Vector3 springForce = -springStiffness * displacement - springDamping * scoreScaleVelocity;
                scoreScaleVelocity += springForce * dt;
                currentScoreScale += scoreScaleVelocity * dt;
                scoreContainer.localScale = currentScoreScale;
            }

            if (goldenChargeBadge != null && (Mathf.Abs(chargeBadgeScale - 1f) > 0.001f || Mathf.Abs(chargeBadgeScaleVelocity) > 0.001f))
            {
                float disp = chargeBadgeScale - 1f;
                float force = -springStiffness * disp - springDamping * chargeBadgeScaleVelocity;
                chargeBadgeScaleVelocity += force * dt;
                chargeBadgeScale += chargeBadgeScaleVelocity * dt;
                goldenChargeBadge.transform.localScale = new Vector3(chargeBadgeScale, chargeBadgeScale, 1f);
            }
        }

        /// <summary>
        /// Called when the player clicks the main tactile button on Tab 1.
        /// </summary>
        public void OnMainButtonClicked(Vector3 clickPosition)
        {
            bool isGoldenBoost = activeGoldenCharges > 0;
            if (isGoldenBoost)
            {
                activeGoldenCharges--;
            }

            bool isCrit = UnityEngine.Random.value < critChance;

            long multiplier = (isGoldenBoost ? 5L : 1L) * (isCrit ? (long)critMultiplier : 1L);

            long earned = baseGoldPerClick * multiplier;
            currentGold += earned;
            PunchScore();
            UpdateDisplay();
            OnStateChanged?.Invoke();

            // Multi-sensory feedback adhering to Anti-Slop Mobile Standards
            if (isCrit || isGoldenBoost)
            {
                JuicyAudioManager.Instance?.PlayGoldenHarvest();
            }

            if (isCrit)
            {
                if (isGoldenBoost) MobileHaptics.TriggerHeavyImpact();
                else MobileHaptics.TriggerMediumImpact();
            }
            else
            {
                MobileHaptics.TriggerLightImpact();
            }

            JuicyParticleController.Instance?.PlayBurst(clickPosition);
            FloatingScorePool.Instance?.Spawn(clickPosition, earned, isCrit);

            // Apply direct damage to the destructible target (scaled by earned gold / power)
            if (DestructibleTargetController.Instance != null)
            {
                DestructibleTargetController.Instance.ApplyDamage(earned, isCrit, isGoldenBoost, clickPosition);
            }
        }

        public void AddGold(double amount)
        {
            if (amount <= 0) return;
            currentGold += amount;
            PunchScore();
            UpdateDisplay();
            OnStateChanged?.Invoke();
        }

        public bool TrySpendGold(double amount)
        {
            if (amount <= 0 || currentGold < amount) return false;
            currentGold -= amount;
            UpdateDisplay();
            OnStateChanged?.Invoke();
            return true;
        }

        public void AddGoldenCharges(int charges)
        {
            if (charges <= 0) return;
            activeGoldenCharges += charges;
            chargeBadgeScale = 1.18f;
            chargeBadgeScaleVelocity = 0f;
            UpdateDisplay();
            OnStateChanged?.Invoke();
        }

        /// <summary>Updates the active and dormant colors used by the persistent charges pill.</summary>
        public void ApplyChargeColors(Color activeBg, Color dormantBg)
        {
            activeChargeBgColor = activeBg;
            dormantChargeBgColor = dormantBg;
            UpdateDisplay();
        }

        public void AddCritChance(float amount)
        {
            critChance = Mathf.Clamp(critChance + amount, 0.05f, 0.75f);
            UpdateDisplay();
            OnStateChanged?.Invoke();
        }

        public void AddBaseGPC(long amount)
        {
            if (amount <= 0) return;
            baseGoldPerClick += amount;
            UpdateDisplay();
            OnStateChanged?.Invoke();
        }

        private void PunchScore()
        {
            currentScoreScale = new Vector3(scorePunchScale, scorePunchScale, 1f);
            scoreScaleVelocity = Vector3.zero;
        }

        public void UpdateDisplay()
        {
            if (scoreText != null)
            {
                scoreText.SetText("{0:N0}", (long)currentGold);
            }

            if (baseGPCText != null)
            {
                baseGPCText.SetText("+{0}", baseGoldPerClick);
            }

            bool hasCharges = activeGoldenCharges > 0;

            if (goldenChargeBadge != null && !goldenChargeBadge.activeSelf)
            {
                goldenChargeBadge.SetActive(true);
            }

            if (goldenChargesText != null)
            {
                goldenChargesText.SetText("5X \u00B7 {0}", activeGoldenCharges);
                goldenChargesText.color = hasCharges ? activeChargeTextColor : dormantChargeTextColor;
            }

            if (goldenChargeBackground != null)
            {
                goldenChargeBackground.color = hasCharges ? activeChargeBgColor : dormantChargeBgColor;
            }
        }

        public double CurrentGold => currentGold;
        public long BaseGoldPerClick => baseGoldPerClick;
        public int ActiveGoldenCharges => activeGoldenCharges;
        public float CritChance => critChance;
    }
}
