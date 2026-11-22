using UnityEngine;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Coordinates seamless switching between the 4 main game tabs:
    /// Tab 1: Tactile Tapper Stage
    /// Tab 2: Spammable Perk Dispenser
    /// Tab 3: Looping Card Hand
    /// Tab 4: Skin Shop
    /// </summary>
    public class TactileTabController : MonoBehaviour
    {
        public static TactileTabController Instance { get; private set; }

        [Header("Tab Panels")]
        [SerializeField] private GameObject tab1View;
        [SerializeField] private GameObject tab2View;
        [SerializeField] private GameObject tab3View;
        [SerializeField] private GameObject tab4View;

        [Header("Tab Buttons (Graphics & JuicyButtons)")]
        [SerializeField] private Image tab1Bg;
        [SerializeField] private Image tab2Bg;
        [SerializeField] private Image tab3Bg;
        [SerializeField] private Image tab4Bg;
        [SerializeField] private JuicyButton tab1Btn;
        [SerializeField] private JuicyButton tab2Btn;
        [SerializeField] private JuicyButton tab3Btn;
        [SerializeField] private JuicyButton tab4Btn;

        [Header("Tab Labels")]
        [SerializeField] private TMPro.TextMeshProUGUI tab1Label;
        [SerializeField] private TMPro.TextMeshProUGUI tab2Label;
        [SerializeField] private TMPro.TextMeshProUGUI tab3Label;
        [SerializeField] private TMPro.TextMeshProUGUI tab4Label;

        [Header("Tab Transition")]
        [SerializeField] private DiagonalBlockFadeGraphic transitionOverlay;
        [SerializeField, Min(0.05f)] private float coverDuration = 0.30f;
        [SerializeField, Min(0.05f)] private float revealDuration = 0.30f;

        // Mutable so the active skin can retheme the tab bar at runtime (defaults = original look).
        public static Color ActiveTabColor = new Color(0.18f, 0.24f, 0.32f, 1f);
        public static Color ActiveTabPressedColor = new Color(0.24f, 0.32f, 0.42f, 1f);
        public static Color InactiveTabColor = new Color(0.08f, 0.10f, 0.14f, 0.6f);
        public static Color InactiveTabPressedColor = new Color(0.14f, 0.18f, 0.24f, 0.85f);
        public static Color ActiveTextColor = Color.white;
        public static Color InactiveTextColor = new Color(0.48f, 0.56f, 0.66f, 1f);

        private enum TransitionPhase
        {
            Idle,
            Covering,
            Revealing
        }

        private const int TabCount = 4;
        private int currentTabIndex = 0;
        private TransitionPhase transitionPhase = TransitionPhase.Idle;
        private float transitionProgress;
        private bool transitionReverse;
        private bool hasSwappedTab;

        public int CurrentTabIndex => currentTabIndex;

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
            if (tab4Btn == null && tab4Bg != null) tab4Btn = tab4Bg.GetComponent<JuicyButton>();

            if (tab1Btn != null) tab1Btn.SetClickAudioStyle(JuicyButton.ClickAudioStyle.CardSnap);
            if (tab2Btn != null) tab2Btn.SetClickAudioStyle(JuicyButton.ClickAudioStyle.CardSnap);
            if (tab3Btn != null) tab3Btn.SetClickAudioStyle(JuicyButton.ClickAudioStyle.CardSnap);
            if (tab4Btn != null) tab4Btn.SetClickAudioStyle(JuicyButton.ClickAudioStyle.CardSnap);

            if (tab1Label == null && tab1Btn != null) tab1Label = tab1Btn.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (tab2Label == null && tab2Btn != null) tab2Label = tab2Btn.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (tab3Label == null && tab3Btn != null) tab3Label = tab3Btn.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (tab4Label == null && tab4Btn != null) tab4Label = tab4Btn.GetComponentInChildren<TMPro.TextMeshProUGUI>();

            EnsureTransitionOverlay();
            SkinManager.SkinApplied += HandleSkinApplied;

            SwitchToTab(0, immediate: true);
        }

        private void Start()
        {
            if (SkinManager.Instance != null)
            {
                ApplyOverlaySkin(SkinManager.Instance.ActivePreset);
            }
        }

        private void OnDestroy()
        {
            SkinManager.SkinApplied -= HandleSkinApplied;
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (transitionPhase == TransitionPhase.Idle || transitionOverlay == null)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            if (transitionPhase == TransitionPhase.Covering)
            {
                float dur = Mathf.Max(0.05f, coverDuration);
                transitionProgress += dt / dur;
                if (transitionProgress >= 1f)
                {
                    if (!hasSwappedTab)
                    {
                        ApplyActiveTabView(currentTabIndex);
                        hasSwappedTab = true;
                    }
                    transitionPhase = TransitionPhase.Revealing;
                }
            }
            else if (transitionPhase == TransitionPhase.Revealing)
            {
                float dur = Mathf.Max(0.05f, revealDuration);
                transitionProgress += dt / dur;
                if (transitionProgress >= 2f)
                {
                    FinishTransition();
                    return;
                }
            }

            transitionOverlay.SetProgress(transitionProgress, transitionReverse);
        }

        public void SwitchToTab(int tabIndex)
        {
            SwitchToTab(tabIndex, immediate: false);
        }

        public void SwitchToTab(int tabIndex, bool immediate)
        {
            int clamped = Mathf.Clamp(tabIndex, 0, TabCount - 1);
            if (!immediate && clamped == currentTabIndex)
            {
                return;
            }

            bool reverse = clamped < currentTabIndex;
            currentTabIndex = clamped;
            RefreshTabVisuals();

            if (immediate || transitionOverlay == null)
            {
                FinishTransition();
                ApplyActiveTabView(currentTabIndex);
                return;
            }

            if (transitionPhase == TransitionPhase.Idle)
            {
                transitionReverse = reverse;
                transitionPhase = TransitionPhase.Covering;
                transitionProgress = 0f;
                hasSwappedTab = false;
                transitionOverlay.gameObject.SetActive(true);
                transitionOverlay.SetProgress(0f, transitionReverse);
            }
            else if (transitionPhase == TransitionPhase.Covering)
            {
                // Keep sweep direction locked during Covering; midpoint will swap to updated currentTabIndex.
            }
            else if (transitionProgress < 1.25f)
            {
                // Still mostly covered: swap immediately and reveal cleanly.
                ApplyActiveTabView(currentTabIndex);
                transitionProgress = 1f;
                transitionOverlay.SetProgress(1f, transitionReverse);
            }
            else
            {
                // Nearly revealed: start a fresh cover wave toward the new tab.
                transitionReverse = reverse;
                transitionPhase = TransitionPhase.Covering;
                transitionProgress = 0f;
                hasSwappedTab = false;
                transitionOverlay.SetProgress(0f, transitionReverse);
            }
        }

        private void ApplyActiveTabView(int tabIndex)
        {
            if (tab1View != null) tab1View.SetActive(tabIndex == 0);
            if (tab2View != null) tab2View.SetActive(tabIndex == 1);
            if (tab3View != null) tab3View.SetActive(tabIndex == 2);
            if (tab4View != null) tab4View.SetActive(tabIndex == 3);

            if (tabIndex == 2 && CardHandController.Instance != null)
            {
                CardHandController.Instance.RefreshHandLayout();
            }
        }

        private void FinishTransition()
        {
            transitionPhase = TransitionPhase.Idle;
            transitionProgress = 0f;
            hasSwappedTab = false;
            if (transitionOverlay != null)
            {
                transitionOverlay.SetProgress(0f, false);
                transitionOverlay.gameObject.SetActive(false);
            }
        }

        private void EnsureTransitionOverlay()
        {
            if (transitionOverlay == null && tab1View != null && tab1View.transform.parent != null)
            {
                Transform tabsParent = tab1View.transform.parent;
                Transform existing = tabsParent.Find("TabTransitionOverlay");
                if (existing != null)
                {
                    transitionOverlay = existing.GetComponent<DiagonalBlockFadeGraphic>();
                }

                if (transitionOverlay == null)
                {
                    GameObject overlayObj = new GameObject("TabTransitionOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(DiagonalBlockFadeGraphic));
                    overlayObj.transform.SetParent(tabsParent, false);
                    RectTransform rt = overlayObj.GetComponent<RectTransform>();
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                    transitionOverlay = overlayObj.GetComponent<DiagonalBlockFadeGraphic>();
                }
            }

            if (transitionOverlay != null)
            {
                transitionOverlay.raycastTarget = false;
                transitionOverlay.transform.SetAsLastSibling();
                transitionOverlay.gameObject.SetActive(false);
            }
        }

        private void HandleSkinApplied(SkinPreset preset, bool _)
        {
            ApplyOverlaySkin(preset);
        }

        private void ApplyOverlaySkin(SkinPreset preset)
        {
            if (transitionOverlay != null && preset != null)
            {
                Color checker = Color.Lerp(preset.surface, preset.background, 0.45f);
                transitionOverlay.SetColors(preset.surface, checker, preset.primary);
            }
        }

        /// <summary>Applies a new tab-bar palette and re-colors every tab button for the current selection.</summary>
        public void SetThemeColors(Color activeNormal, Color activePressed, Color inactiveNormal, Color inactivePressed, Color activeText, Color inactiveText)
        {
            ActiveTabColor = activeNormal;
            ActiveTabPressedColor = activePressed;
            InactiveTabColor = inactiveNormal;
            InactiveTabPressedColor = inactivePressed;
            ActiveTextColor = activeText;
            InactiveTextColor = inactiveText;
            RefreshTabVisuals();
        }

        private void RefreshTabVisuals()
        {
            ApplyTabButtonState(tab1Bg, tab1Btn, tab1Label, currentTabIndex == 0);
            ApplyTabButtonState(tab2Bg, tab2Btn, tab2Label, currentTabIndex == 1);
            ApplyTabButtonState(tab3Bg, tab3Btn, tab3Label, currentTabIndex == 2);
            ApplyTabButtonState(tab4Bg, tab4Btn, tab4Label, currentTabIndex == 3);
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
        public void OnTab4Clicked() => SwitchToTab(3);
    }
}
