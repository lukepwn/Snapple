using UnityEngine;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Coordinates seamless switching between the 3 main game tabs:
    /// Tab 1: Tactile Tapper Stage
    /// Tab 2: Spammable Perk Dispenser
    /// Tab 3: Looping Card Hand
    /// </summary>
    public class TactileTabController : MonoBehaviour
    {
        public static TactileTabController Instance { get; private set; }

        [Header("Tab Panels")]
        [SerializeField] private GameObject tab1View;
        [SerializeField] private GameObject tab2View;
        [SerializeField] private GameObject tab3View;

        [Header("Tab Buttons (Graphics & JuicyButtons)")]
        [SerializeField] private Image tab1Bg;
        [SerializeField] private Image tab2Bg;
        [SerializeField] private Image tab3Bg;
        [SerializeField] private JuicyButton tab1Btn;
        [SerializeField] private JuicyButton tab2Btn;
        [SerializeField] private JuicyButton tab3Btn;

        [Header("Tab Labels")]
        [SerializeField] private TMPro.TextMeshProUGUI tab1Label;
        [SerializeField] private TMPro.TextMeshProUGUI tab2Label;
        [SerializeField] private TMPro.TextMeshProUGUI tab3Label;

        public static readonly Color ActiveTabColor = new Color(0.18f, 0.24f, 0.32f, 1f);
        public static readonly Color ActiveTabPressedColor = new Color(0.24f, 0.32f, 0.42f, 1f);
        public static readonly Color InactiveTabColor = new Color(0.08f, 0.10f, 0.14f, 0.6f);
        public static readonly Color InactiveTabPressedColor = new Color(0.14f, 0.18f, 0.24f, 0.85f);
        public static readonly Color ActiveTextColor = Color.white;
        public static readonly Color InactiveTextColor = new Color(0.48f, 0.56f, 0.66f, 1f);

        private int currentTabIndex = 0;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (tab1Btn == null && tab1Bg != null) tab1Btn = tab1Bg.GetComponent<JuicyButton>();
            if (tab2Btn == null && tab2Bg != null) tab2Btn = tab2Bg.GetComponent<JuicyButton>();
            if (tab3Btn == null && tab3Bg != null) tab3Btn = tab3Bg.GetComponent<JuicyButton>();

            if (tab1Label == null && tab1Btn != null) tab1Label = tab1Btn.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (tab2Label == null && tab2Btn != null) tab2Label = tab2Btn.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (tab3Label == null && tab3Btn != null) tab3Label = tab3Btn.GetComponentInChildren<TMPro.TextMeshProUGUI>();

            SwitchToTab(0);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SwitchToTab(int tabIndex)
        {
            currentTabIndex = Mathf.Clamp(tabIndex, 0, 2);

            if (tab1View != null) tab1View.SetActive(currentTabIndex == 0);
            if (tab2View != null) tab2View.SetActive(currentTabIndex == 1);
            if (tab3View != null) tab3View.SetActive(currentTabIndex == 2);

            ApplyTabButtonState(tab1Bg, tab1Btn, tab1Label, currentTabIndex == 0);
            ApplyTabButtonState(tab2Bg, tab2Btn, tab2Label, currentTabIndex == 1);
            ApplyTabButtonState(tab3Bg, tab3Btn, tab3Label, currentTabIndex == 2);

            if (currentTabIndex == 2 && CardHandController.Instance != null)
            {
                CardHandController.Instance.RefreshHandLayout();
            }

            JuicyAudioManager.Instance?.PlayCardElevate();
        }

        private static void ApplyTabButtonState(Image bg, JuicyButton btn, TMPro.TextMeshProUGUI label, bool isActive)
        {
            Color normal = isActive ? ActiveTabColor : InactiveTabColor;
            Color pressed = isActive ? ActiveTabPressedColor : InactiveTabPressedColor;

            if (btn == null && bg != null)
            {
                btn = bg.GetComponent<JuicyButton>();
            }

            if (btn != null)
            {
                btn.SetNormalColor(normal);
                btn.SetPressedColor(pressed);
            }
            else if (bg != null)
            {
                bg.color = normal;
            }

            if (label != null)
            {
                label.color = isActive ? ActiveTextColor : InactiveTextColor;
            }
        }

        public void OnTab1Clicked() => SwitchToTab(0);
        public void OnTab2Clicked() => SwitchToTab(1);
        public void OnTab3Clicked() => SwitchToTab(2);
    }
}
