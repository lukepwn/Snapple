using System;
using TMPro;
using UnityEngine;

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

            UpdateDisplay();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (scoreContainer == null) return;

            // Spring return for score punch
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            Vector3 displacement = currentScoreScale - Vector3.one;
            Vector3 springForce = -springStiffness * displacement - springDamping * scoreScaleVelocity;
            scoreScaleVelocity += springForce * dt;
            currentScoreScale += scoreScaleVelocity * dt;
            scoreContainer.localScale = currentScoreScale;
        }

        /// <summary>
        /// Called when the player clicks the main tactile button on Tab 1.
        /// </summary>
        public void OnMainButtonClicked(Vector3 clickPosition)
        {
            long earned = baseGoldPerClick;
            bool isGoldenBoost = false;
            bool isCrit = false;

            if (activeGoldenCharges > 0)
            {
                activeGoldenCharges--;
                earned = baseGoldPerClick * 5;
                isGoldenBoost = true;
            }
            else if (UnityEngine.Random.value < critChance)
            {
                earned = (long)(baseGoldPerClick * critMultiplier);
                isCrit = true;
            }

            currentGold += earned;
            PunchScore();
            UpdateDisplay();
            OnStateChanged?.Invoke();

            // Multi-sensory feedback
            if (isCrit)
            {
                JuicyAudioManager.Instance?.PlayGoldenHarvest();
            }

            JuicyParticleController.Instance?.PlayBurst(clickPosition);
            FloatingScorePool.Instance?.Spawn(clickPosition, (int)earned, isCrit);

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
            UpdateDisplay();
            OnStateChanged?.Invoke();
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

            if (goldenChargesText != null)
            {
                goldenChargesText.SetText("{0} left", activeGoldenCharges);
            }

            if (goldenChargeBadge != null)
            {
                goldenChargeBadge.SetActive(activeGoldenCharges > 0);
            }
        }

        public double CurrentGold => currentGold;
        public long BaseGoldPerClick => baseGoldPerClick;
        public int ActiveGoldenCharges => activeGoldenCharges;
        public float CritChance => critChance;
    }
}
