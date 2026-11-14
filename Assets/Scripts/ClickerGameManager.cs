using TMPro;
using UnityEngine;

namespace Snapple.Juice
{
    /// <summary>
    /// Master coordinator for the tactile clicker experience.
    /// Manages score tracking, zero-allocation TextMeshPro score rendering,
    /// and reactive score bump animations.
    /// </summary>
    public class ClickerGameManager : MonoBehaviour
    {
        public static ClickerGameManager Instance { get; private set; }

        [Header("UI References (TextMeshPro)")]
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private RectTransform scoreContainer;

        [Header("Juice Polish")]
        [SerializeField] private float scorePunchScale = 1.18f;
        [SerializeField] private float springStiffness = 320f;
        [SerializeField] private float springDamping = 16f;

        private long totalClicks = 0;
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

            UpdateScoreDisplay();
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
        /// Called when the player clicks the tactile button.
        /// </summary>
        public void OnButtonClicked()
        {
            totalClicks++;
            UpdateScoreDisplay();

            // Punch score scale
            currentScoreScale = new Vector3(scorePunchScale, scorePunchScale, 1f);
            scoreScaleVelocity = Vector3.zero;
        }

        private void UpdateScoreDisplay()
        {
            if (scoreText == null) return;

            // Zero-allocation integer formatting via TextMeshPro
            scoreText.SetText("{0:N0}", totalClicks);
        }

        public long GetTotalClicks() => totalClicks;
    }
}
