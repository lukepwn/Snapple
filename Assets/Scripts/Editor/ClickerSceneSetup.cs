#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace Snapple.Juice.Editor
{
    public static class ClickerSceneSetup
    {
        [MenuItem("Snapple/Setup Juicy Clicker Scene", false, 10)]
        public static void SetupScene()
        {
            // 1. Ensure EventSystem
            EnsureEventSystem();

            // 2. Create Canvas
            Canvas canvas = EnsureCanvas();

            // 3. Create Managers Root
            GameObject managersRoot = EnsureGameObject("--- MANAGERS ---");
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(managersRoot);

            JuicyAudioManager audioMgr = EnsureComponent<JuicyAudioManager>(managersRoot);
            JuicyParticleController particleMgr = EnsureComponent<JuicyParticleController>(managersRoot);
            FloatingScorePool scorePool = EnsureComponent<FloatingScorePool>(managersRoot);
            FloatingBadgePool badgePool = EnsureComponent<FloatingBadgePool>(managersRoot);
            ClickerGameManager gameMgr = EnsureComponent<ClickerGameManager>(managersRoot);
            TactileTabController tabCtrl = EnsureComponent<TactileTabController>(managersRoot);
            SpammableBuyController spamCtrl = EnsureComponent<SpammableBuyController>(managersRoot);
            CardHandController handCtrl = EnsureComponent<CardHandController>(managersRoot);
            CardSlotManager slotMgr = EnsureComponent<CardSlotManager>(managersRoot);

            // Remove any stray root objects on Canvas outside SafeAreaContainer
            DestroyChildIfExists(canvas.transform, "ScoreContainer");
            DestroyChildIfExists(canvas.transform, "JuicyTactileButton");
            DestroyChildIfExists(canvas.transform, "TopHUD");
            DestroyChildIfExists(canvas.transform, "TabsContainer");
            DestroyChildIfExists(canvas.transform, "BottomNavBar");

            // 4. Background (Full-bleed edge-to-edge)
            CreateBackground(canvas.transform);

            // 5. Safe Area Container (Respects mobile notches, cutouts, and navigation bars)
            RectTransform safeAreaContainer = EnsureSafeAreaContainer(canvas.transform);

            // 6. Global Top HUD (Inside Safe Area)
            HUDReferences hud = CreateTopHUD(safeAreaContainer);

            // 7. Tab Views Container (Inside Safe Area)
            GameObject tabsRoot = EnsureChildGameObject(safeAreaContainer, "TabsContainer");
            RectTransform tabsRt = tabsRoot.GetComponent<RectTransform>();
            tabsRt.anchorMin = new Vector2(0f, 0.10f);
            tabsRt.anchorMax = new Vector2(1f, 0.84f);
            tabsRt.offsetMin = Vector2.zero;
            tabsRt.offsetMax = Vector2.zero;
            tabsRt.sizeDelta = Vector2.zero;

            // 7a. Tab 1: Tapper View (Main Tap button only)
            Tab1References tab1 = CreateTab1View(tabsRt);

            // 7b. Tab 2: Dispenser View (Mash dispenser + Perk summary)
            Tab2References tab2 = CreateTab2View(tabsRt);

            // 7c. Tab 3: Card Hand View
            Tab3References tab3 = CreateTab3View(tabsRt);

            // 8. Bottom Navigation Bar (Inside Safe Area)
            BottomBarReferences bar = CreateBottomNavBar(safeAreaContainer);

            // 9. Wire References
            WireGameManager(gameMgr, hud);
            WireFloatingPools(scorePool, badgePool, safeAreaContainer);
            WireTabController(tabCtrl, tab1.root, tab2.root, tab3.root, bar);
            WireSpamController(spamCtrl, tab2);
            WireHandController(handCtrl, tab3);
            WireSlotManager(slotMgr, tab3);

            // Initial view setup
            tabCtrl.SwitchToTab(0);
            spamCtrl.UpdateUI();
            gameMgr.UpdateDisplay();

            UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
            Debug.Log("<color=#44FF88><b>[Snapple]</b> 3-Tab Tactile Clicker Scene successfully constructed & fully wired with Safe Area containment!</color>");
        }

        private static void DestroyChildIfExists(Transform parent, string childName)
        {
            Transform child = parent.Find(childName);
            if (child != null)
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();

#if ENABLE_INPUT_SYSTEM
                esObj.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                esObj.AddComponent<StandaloneInputModule>();
#endif
            }
        }

        private static Canvas EnsureCanvas()
        {
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasObj = new GameObject("Canvas_Game");
                canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.pixelPerfect = true;

                CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080, 1920);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;

                canvasObj.AddComponent<GraphicRaycaster>();
            }
            return canvas;
        }

        private static RectTransform EnsureSafeAreaContainer(Transform parent)
        {
            GameObject container = EnsureChildGameObject(parent, "SafeAreaContainer");
            RectTransform rt = container.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.sizeDelta = Vector2.zero;

            EnsureComponent<SafeAreaFitter>(container);
            return rt;
        }

        private static GameObject EnsureGameObject(string name)
        {
            GameObject obj = GameObject.Find(name);
            if (obj == null) obj = new GameObject(name);
            return obj;
        }

        private static GameObject EnsureChildGameObject(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null) return existing.gameObject;

            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            return obj;
        }

        private static T EnsureComponent<T>(GameObject target) where T : Component
        {
            T comp = target.GetComponent<T>();
            if (comp == null) comp = target.AddComponent<T>();
            return comp;
        }

        private static void CreateBackground(Transform parent)
        {
            if (parent.Find("Background") != null) return;

            GameObject bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(parent, false);
            bg.transform.SetAsFirstSibling();

            RectTransform rt = bg.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.sizeDelta = Vector2.zero;

            Image img = bg.GetComponent<Image>();
            img.color = new Color(0.06f, 0.08f, 0.11f, 1f); // Deep modern obsidian
            img.raycastTarget = false;
        }

        private struct HUDReferences
        {
            public TextMeshProUGUI scoreText;
            public RectTransform scoreContainer;
            public TextMeshProUGUI baseGPCText;
            public TextMeshProUGUI chargesText;
            public GameObject chargesBadge;
        }

        private static HUDReferences CreateTopHUD(Transform parent)
        {
            GameObject hudRoot = EnsureChildGameObject(parent, "TopHUD");
            RectTransform hudRt = hudRoot.GetComponent<RectTransform>();
            hudRt.anchorMin = new Vector2(0f, 0.84f);
            hudRt.anchorMax = new Vector2(1f, 1f);
            hudRt.offsetMin = Vector2.zero;
            hudRt.offsetMax = Vector2.zero;
            hudRt.sizeDelta = Vector2.zero;

            // Subtitle
            GameObject titleObj = EnsureChildGameObject(hudRoot.transform, "TitleLabel");
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0, 75);
            titleRt.sizeDelta = new Vector2(800, 40);
            TextMeshProUGUI titleTMP = EnsureComponent<TextMeshProUGUI>(titleObj);
            titleTMP.alignment = TextAlignmentOptions.Center;
            titleTMP.fontSize = 26;
            titleTMP.fontStyle = FontStyles.Bold;
            titleTMP.characterSpacing = 10f;
            titleTMP.color = new Color(0.25f, 0.85f, 0.75f, 1f);
            titleTMP.text = "SNAPPLE FACTORY";

            // Score Value
            GameObject scoreObj = EnsureChildGameObject(hudRoot.transform, "ScoreValue");
            RectTransform scoreRt = scoreObj.GetComponent<RectTransform>();
            scoreRt.anchoredPosition = new Vector2(0, 15);
            scoreRt.sizeDelta = new Vector2(800, 95);
            TextMeshProUGUI scoreTMP = EnsureComponent<TextMeshProUGUI>(scoreObj);
            scoreTMP.alignment = TextAlignmentOptions.Center;
            scoreTMP.fontSize = 82;
            scoreTMP.fontStyle = FontStyles.Bold;
            scoreTMP.color = new Color(1f, 0.85f, 0.25f, 1f);
            scoreTMP.text = "150";

            // Badges Row
            GameObject badgesRow = EnsureChildGameObject(hudRoot.transform, "BadgesRow");
            RectTransform rowRt = badgesRow.GetComponent<RectTransform>();
            rowRt.anchoredPosition = new Vector2(0, -65);
            rowRt.sizeDelta = new Vector2(800, 60);

            // Badge 1: Base GPC
            GameObject gpcPill = EnsureChildGameObject(badgesRow.transform, "Pill_GPC");
            RectTransform gpcRt = gpcPill.GetComponent<RectTransform>();
            gpcRt.anchoredPosition = new Vector2(-160, 0);
            gpcRt.sizeDelta = new Vector2(240, 50);
            Image gpcBg = EnsureComponent<Image>(gpcPill);
            gpcBg.color = new Color(0.12f, 0.16f, 0.22f, 0.9f);
            TextMeshProUGUI gpcTMP = EnsureComponent<TextMeshProUGUI>(EnsureChildGameObject(gpcPill.transform, "Text"));
            gpcTMP.alignment = TextAlignmentOptions.Center;
            gpcTMP.fontSize = 24;
            gpcTMP.fontStyle = FontStyles.Bold;
            gpcTMP.color = new Color(0.2f, 0.9f, 0.8f, 1f);
            gpcTMP.text = "+1";

            // Badge 2: Golden Charges Boost
            GameObject chargePill = EnsureChildGameObject(badgesRow.transform, "Pill_Charges");
            RectTransform chargeRt = chargePill.GetComponent<RectTransform>();
            chargeRt.anchoredPosition = new Vector2(160, 0);
            chargeRt.sizeDelta = new Vector2(280, 50);
            Image chargeBg = EnsureComponent<Image>(chargePill);
            chargeBg.color = new Color(0.9f, 0.65f, 0.1f, 1f);
            TextMeshProUGUI chargeTMP = EnsureComponent<TextMeshProUGUI>(EnsureChildGameObject(chargePill.transform, "Text"));
            chargeTMP.alignment = TextAlignmentOptions.Center;
            chargeTMP.fontSize = 22;
            chargeTMP.fontStyle = FontStyles.Bold;
            chargeTMP.color = new Color(0.08f, 0.08f, 0.1f, 1f);
            chargeTMP.text = "5X BOOST";

            HUDReferences refs;
            refs.scoreText = scoreTMP;
            refs.scoreContainer = scoreRt;
            refs.baseGPCText = gpcTMP;
            refs.chargesText = chargeTMP;
            refs.chargesBadge = chargePill;
            return refs;
        }

        private static TextMeshProUGUI CreateTabHeader(RectTransform parent, string title, Color color)
        {
            GameObject headerObj = EnsureChildGameObject(parent, "Header");
            RectTransform headerRt = headerObj.GetComponent<RectTransform>();
            headerRt.anchoredPosition = new Vector2(0, 480);
            headerRt.sizeDelta = new Vector2(900, 40);
            TextMeshProUGUI headerTMP = EnsureComponent<TextMeshProUGUI>(headerObj);
            headerTMP.alignment = TextAlignmentOptions.Center;
            headerTMP.fontSize = 28;
            headerTMP.fontStyle = FontStyles.Bold;
            headerTMP.characterSpacing = 4f;
            headerTMP.color = color;
            headerTMP.text = title;
            return headerTMP;
        }

        private struct Tab1References
        {
            public GameObject root;
            public JuicyButton mainButton;
        }

        private static Tab1References CreateTab1View(RectTransform parent)
        {
            GameObject tabObj = EnsureChildGameObject(parent, "Tab1_TapperView");
            RectTransform tabRt = tabObj.GetComponent<RectTransform>();
            tabRt.anchorMin = Vector2.zero;
            tabRt.anchorMax = Vector2.one;
            tabRt.offsetMin = Vector2.zero;
            tabRt.offsetMax = Vector2.zero;
            tabRt.sizeDelta = Vector2.zero;

            DestroyChildIfExists(tabObj.transform, "QuickUpgradeBox");
            DestroyChildIfExists(tabObj.transform, "TapperStatsBox");

            // Clean Minimal Single-Line Header (y = 480)
            CreateTabHeader(tabRt, "TAPPER", new Color(0.2f, 0.9f, 0.8f, 1f));

            // Main Clicker Button: Aligned at (0, 110) with size (360, 360) matching Tab 2
            Color bodyColor = new Color(0.12f, 0.82f, 0.74f, 1f);
            Color shadowColor = new Color(0.04f, 0.42f, 0.46f, 1f);
            JuicyButton mainBtn = CreateTactileButton(
                tabRt,
                "MainTactileButton",
                new Vector2(0, 110),
                new Vector2(360, 360),
                "TAP!",
                "",
                bodyColor,
                shadowColor,
                hasHighlightRing: true,
                fontSize: 58
            );

            if (mainBtn != null)
            {
                SerializedObject mbSO = new SerializedObject(mainBtn);
                mbSO.FindProperty("isMainClickerButton").boolValue = true;
                mbSO.FindProperty("normalColor").colorValue = bodyColor;
                mbSO.FindProperty("pressedColor").colorValue = new Color(0.18f, 0.95f, 0.86f, 1f);
                mbSO.ApplyModifiedProperties();

                mainBtn.SetMainClicker(true);
                mainBtn.SetNormalColor(bodyColor);
                mainBtn.SetPressedColor(new Color(0.18f, 0.95f, 0.86f, 1f));
            }

            Tab1References refs;
            refs.root = tabObj;
            refs.mainButton = mainBtn;
            return refs;
        }

        private struct Tab2References
        {
            public GameObject root;
            public JuicyButton dispenserButton;
            public RectTransform dispenserButtonRect;
            public TextMeshProUGUI costText;
            public TextMeshProUGUI rollsSummaryText;
            public TextMeshProUGUI bankedChargesText;
            public TextMeshProUGUI critBonusText;
        }

        private static Tab2References CreateTab2View(RectTransform parent)
        {
            GameObject tabObj = EnsureChildGameObject(parent, "Tab2_DispenserView");
            RectTransform tabRt = tabObj.GetComponent<RectTransform>();
            tabRt.anchorMin = Vector2.zero;
            tabRt.anchorMax = Vector2.one;
            tabRt.offsetMin = Vector2.zero;
            tabRt.offsetMax = Vector2.zero;
            tabRt.sizeDelta = Vector2.zero;

            // Remove any old standalone QuickUpgradeBox card
            DestroyChildIfExists(tabObj.transform, "QuickUpgradeBox");

            // Clean Minimal Single-Line Header (y = 480)
            CreateTabHeader(tabRt, "DISPENSER", new Color(0.95f, 0.75f, 0.25f, 1f));

            // Big Spammable Dispenser Button
            Color dispenserBody = new Color(0.92f, 0.60f, 0.12f, 1f);
            Color dispenserShadow = new Color(0.48f, 0.28f, 0.04f, 1f);
            JuicyButton dispenserBtn = CreateTactileButton(
                tabRt,
                "SpamDispenserButton",
                new Vector2(0, 110),
                new Vector2(360, 360),
                "MASH BUY!",
                "25 GOLD",
                dispenserBody,
                dispenserShadow,
                hasHighlightRing: true,
                fontSize: 52
            );

            if (dispenserBtn != null)
            {
                SerializedObject dbSO = new SerializedObject(dispenserBtn);
                dbSO.FindProperty("isMainClickerButton").boolValue = false;
                dbSO.FindProperty("normalColor").colorValue = dispenserBody;
                dbSO.FindProperty("pressedColor").colorValue = new Color(1f, 0.75f, 0.25f, 1f);
                dbSO.ApplyModifiedProperties();

                dispenserBtn.SetMainClicker(false);
                dispenserBtn.SetNormalColor(dispenserBody);
                dispenserBtn.SetPressedColor(new Color(1f, 0.75f, 0.25f, 1f));
            }

            // Summary Stats Box
            GameObject summaryBox = EnsureChildGameObject(tabRt, "SummaryBox");
            RectTransform sBoxRt = summaryBox.GetComponent<RectTransform>();
            sBoxRt.anchoredPosition = new Vector2(0, -240);
            sBoxRt.sizeDelta = new Vector2(900, 160);
            Image sBoxImg = EnsureComponent<Image>(summaryBox);
            sBoxImg.color = new Color(0.10f, 0.13f, 0.18f, 0.95f);

            // Summary Texts
            TextMeshProUGUI rollsTMP = EnsureComponent<TextMeshProUGUI>(EnsureChildGameObject(summaryBox.transform, "RollsText"));
            RectTransform rollsRt = rollsTMP.GetComponent<RectTransform>();
            rollsRt.anchoredPosition = new Vector2(0, 45);
            rollsRt.sizeDelta = new Vector2(800, 40);
            rollsTMP.alignment = TextAlignmentOptions.Center;
            rollsTMP.fontSize = 24;
            rollsTMP.fontStyle = FontStyles.Bold;
            rollsTMP.color = new Color(0.35f, 0.85f, 0.95f, 1f);
            rollsTMP.text = "Total Rolls: 0";

            TextMeshProUGUI bankedTMP = EnsureComponent<TextMeshProUGUI>(EnsureChildGameObject(summaryBox.transform, "BankedText"));
            RectTransform bankedRt = bankedTMP.GetComponent<RectTransform>();
            bankedRt.anchoredPosition = new Vector2(-200, -20);
            bankedRt.sizeDelta = new Vector2(380, 50);
            bankedTMP.alignment = TextAlignmentOptions.Center;
            bankedTMP.fontSize = 26;
            bankedTMP.fontStyle = FontStyles.Bold;
            bankedTMP.color = new Color(1f, 0.85f, 0.25f, 1f);
            bankedTMP.text = "0 Charges";

            TextMeshProUGUI critTMP = EnsureComponent<TextMeshProUGUI>(EnsureChildGameObject(summaryBox.transform, "CritText"));
            RectTransform critRt = critTMP.GetComponent<RectTransform>();
            critRt.anchoredPosition = new Vector2(200, -20);
            critRt.sizeDelta = new Vector2(380, 50);
            critTMP.alignment = TextAlignmentOptions.Center;
            critTMP.fontSize = 26;
            critTMP.fontStyle = FontStyles.Bold;
            critTMP.color = new Color(0.75f, 0.45f, 0.95f, 1f);
            critTMP.text = "+0.0% Crit";

            Tab2References refs;
            refs.root = tabObj;
            refs.dispenserButton = dispenserBtn;
            refs.dispenserButtonRect = dispenserBtn != null ? dispenserBtn.GetComponent<RectTransform>() : null;
            refs.costText = dispenserBtn != null ? dispenserBtn.transform.Find("Label")?.GetComponent<TextMeshProUGUI>() : null;
            refs.rollsSummaryText = rollsTMP;
            refs.bankedChargesText = bankedTMP;
            refs.critBonusText = critTMP;
            return refs;
        }

        private struct Tab3References
        {
            public GameObject root;
            public RectTransform handContainer;
            public TextMeshProUGUI loopIndicatorText;
            public JuicyButton prevButton;
            public JuicyButton nextButton;
            public TextMeshProUGUI unlockSlotLabel;
            public JuicyButton unlockSlotButton;
        }

        private static Tab3References CreateTab3View(RectTransform parent)
        {
            GameObject tabObj = EnsureChildGameObject(parent, "Tab3_CardHandView");
            RectTransform tabRt = tabObj.GetComponent<RectTransform>();
            tabRt.anchorMin = Vector2.zero;
            tabRt.anchorMax = Vector2.one;
            tabRt.offsetMin = Vector2.zero;
            tabRt.offsetMax = Vector2.zero;
            tabRt.sizeDelta = Vector2.zero;

            // Remove legacy direct children to ensure clean hierarchy
            DestroyChildIfExists(tabObj.transform, "NavRow");
            DestroyChildIfExists(tabObj.transform, "UnlockSlotButton");

            // Clean Minimal Single-Line Header (y = 480)
            CreateTabHeader(tabRt, "CARD HAND", new Color(0.75f, 0.52f, 0.98f, 1f));

            // Hand Container
            GameObject containerObj = EnsureChildGameObject(tabRt, "HandContainer");
            RectTransform containerRt = containerObj.GetComponent<RectTransform>();
            containerRt.anchoredPosition = new Vector2(0, 110);
            containerRt.sizeDelta = new Vector2(900, 480);

            // Aligned Deck Controls Container at (0, -240), size (900, 160) matching Tab 2
            GameObject deckControls = EnsureChildGameObject(tabRt, "DeckControlBox");
            RectTransform deckRt = deckControls.GetComponent<RectTransform>();
            deckRt.anchoredPosition = new Vector2(0, -240);
            deckRt.sizeDelta = new Vector2(900, 160);
            Image deckBg = EnsureComponent<Image>(deckControls);
            deckBg.color = new Color(0.10f, 0.13f, 0.18f, 0.95f);

            // Cycle Navigation Row inside deckControls (y = 38)
            GameObject navRow = EnsureChildGameObject(deckControls.transform, "NavRow");
            RectTransform navRt = navRow.GetComponent<RectTransform>();
            navRt.anchoredPosition = new Vector2(0, 38);
            navRt.sizeDelta = new Vector2(840, 50);

            Color navBody = new Color(0.18f, 0.22f, 0.28f, 1f);
            Color navShadow = new Color(0.08f, 0.10f, 0.14f, 1f);
            JuicyButton prevBtn = CreateTactileButton(navRt, "Btn_Prev", new Vector2(-220, 0), new Vector2(70, 48), "<", "", navBody, navShadow, false, 28);

            TextMeshProUGUI loopTMP = EnsureComponent<TextMeshProUGUI>(EnsureChildGameObject(navRow.transform, "Indicator"));
            RectTransform indRt = loopTMP.GetComponent<RectTransform>();
            indRt.anchoredPosition = Vector2.zero;
            indRt.sizeDelta = new Vector2(300, 48);
            loopTMP.alignment = TextAlignmentOptions.Center;
            loopTMP.fontSize = 24;
            loopTMP.fontStyle = FontStyles.Bold;
            loopTMP.color = Color.white;
            loopTMP.text = "Card 1 / 1";

            JuicyButton nextBtn = CreateTactileButton(navRt, "Btn_Next", new Vector2(220, 0), new Vector2(70, 48), ">", "", navBody, navShadow, false, 28);

            // Tactile Unlock Slot Button inside deckControls (y = -32)
            Color unlockBody = new Color(0.55f, 0.22f, 0.85f, 1f);
            Color unlockShadow = new Color(0.30f, 0.10f, 0.48f, 1f);
            JuicyButton unlockJuicyBtn = CreateTactileButton(
                deckControls.transform,
                "UnlockSlotButton",
                new Vector2(0, -32),
                new Vector2(840, 60),
                "UNLOCK CARD SLOT #2 (100 GOLD)",
                "",
                unlockBody,
                unlockShadow,
                hasHighlightRing: true,
                fontSize: 22
            );

            TextMeshProUGUI unlockTMP = unlockJuicyBtn != null && unlockJuicyBtn.transform.parent != null
                ? unlockJuicyBtn.transform.parent.Find("Body/Label")?.GetComponent<TextMeshProUGUI>()
                : null;
            if (unlockTMP == null && unlockJuicyBtn != null)
            {
                unlockTMP = unlockJuicyBtn.GetComponentInChildren<TextMeshProUGUI>();
            }

            Tab3References refs;
            refs.root = tabObj;
            refs.handContainer = containerRt;
            refs.loopIndicatorText = loopTMP;
            refs.prevButton = prevBtn;
            refs.nextButton = nextBtn;
            refs.unlockSlotLabel = unlockTMP;
            refs.unlockSlotButton = unlockJuicyBtn;
            return refs;
        }

        private struct BottomBarReferences
        {
            public Image tab1Bg;
            public Image tab2Bg;
            public Image tab3Bg;
            public JuicyButton tab1Btn;
            public JuicyButton tab2Btn;
            public JuicyButton tab3Btn;
            public TextMeshProUGUI tab1Label;
            public TextMeshProUGUI tab2Label;
            public TextMeshProUGUI tab3Label;
        }

        private static BottomBarReferences CreateBottomNavBar(Transform parent)
        {
            GameObject barObj = EnsureChildGameObject(parent, "BottomNavBar");
            RectTransform barRt = barObj.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0f, 0f);
            barRt.anchorMax = new Vector2(1f, 0.10f);
            barRt.offsetMin = Vector2.zero;
            barRt.offsetMax = Vector2.zero;
            barRt.sizeDelta = Vector2.zero;

            Image barBg = EnsureComponent<Image>(barObj);
            barBg.color = new Color(0.08f, 0.10f, 0.14f, 0.98f);

            Color tabShadow = new Color(0.05f, 0.07f, 0.10f, 1f);

            JuicyButton tab1 = CreateTactileButton(barRt, "TabBtn_1", new Vector2(-320, 0), new Vector2(280, 110), "TAPPER", "", TactileTabController.ActiveTabColor, tabShadow, false, 26);
            JuicyButton tab2 = CreateTactileButton(barRt, "TabBtn_2", new Vector2(0, 0), new Vector2(280, 110), "DISPENSER", "", TactileTabController.InactiveTabColor, tabShadow, false, 26);
            JuicyButton tab3 = CreateTactileButton(barRt, "TabBtn_3", new Vector2(320, 0), new Vector2(280, 110), "HAND", "", TactileTabController.InactiveTabColor, tabShadow, false, 26);

            ConfigureTabButtonColors(tab1, true);
            ConfigureTabButtonColors(tab2, false);
            ConfigureTabButtonColors(tab3, false);

            BottomBarReferences refs;
            refs.tab1Bg = tab1.GetComponent<Image>();
            refs.tab2Bg = tab2.GetComponent<Image>();
            refs.tab3Bg = tab3.GetComponent<Image>();
            refs.tab1Btn = tab1;
            refs.tab2Btn = tab2;
            refs.tab3Btn = tab3;
            refs.tab1Label = tab1.transform.parent != null ? tab1.transform.parent.Find("Body/Label")?.GetComponent<TextMeshProUGUI>() : tab1.GetComponentInChildren<TextMeshProUGUI>();
            refs.tab2Label = tab2.transform.parent != null ? tab2.transform.parent.Find("Body/Label")?.GetComponent<TextMeshProUGUI>() : tab2.GetComponentInChildren<TextMeshProUGUI>();
            refs.tab3Label = tab3.transform.parent != null ? tab3.transform.parent.Find("Body/Label")?.GetComponent<TextMeshProUGUI>() : tab3.GetComponentInChildren<TextMeshProUGUI>();
            return refs;
        }

        private static void ConfigureTabButtonColors(JuicyButton btn, bool isActive)
        {
            if (btn == null) return;
            Color normal = isActive ? TactileTabController.ActiveTabColor : TactileTabController.InactiveTabColor;
            Color pressed = isActive ? TactileTabController.ActiveTabPressedColor : TactileTabController.InactiveTabPressedColor;

            SerializedObject so = new SerializedObject(btn);
            so.FindProperty("normalColor").colorValue = normal;
            so.FindProperty("pressedColor").colorValue = pressed;
            so.ApplyModifiedProperties();

            btn.SetNormalColor(normal);
            btn.SetPressedColor(pressed);
        }

        private static JuicyButton CreateTactileButton(
            Transform parent,
            string name,
            Vector2 pos,
            Vector2 size,
            string text,
            string subtext,
            Color bodyColor,
            Color shadowColor,
            bool hasHighlightRing = true,
            int fontSize = 54)
        {
            Transform existing = parent.Find(name);
            if (existing != null)
            {
                RectTransform existingRootRt = existing.GetComponent<RectTransform>();
                if (existingRootRt != null)
                {
                    existingRootRt.anchoredPosition = pos;
                    existingRootRt.sizeDelta = size;
                }

                JuicyButton existingBtn = existing.GetComponentInChildren<JuicyButton>();
                if (existingBtn != null)
                {
                    Transform bodyTransform = existing.Find("Body");
                    Transform shadowTransform = existing.Find("Shadow");
                    RectTransform existingBodyRt = bodyTransform != null ? bodyTransform.GetComponent<RectTransform>() : existingBtn.GetComponent<RectTransform>();
                    RectTransform existingShadowRt = shadowTransform != null ? shadowTransform.GetComponent<RectTransform>() : null;
                    Image existingBodyImg = existingBtn.GetComponent<Image>();
                    Image existingShadowImg = shadowTransform != null ? shadowTransform.GetComponent<Image>() : null;

                    if (existingBodyRt != null) existingBodyRt.sizeDelta = size;
                    if (existingShadowRt != null) existingShadowRt.sizeDelta = size;
                    if (existingBodyImg != null) existingBodyImg.color = bodyColor;
                    if (existingShadowImg != null) existingShadowImg.color = shadowColor;

                    if (bodyTransform != null)
                    {
                        Transform hlTransform = bodyTransform.Find("HighlightRing");
                        if (hasHighlightRing && hlTransform == null)
                        {
                            GameObject hlObj = new GameObject("HighlightRing", typeof(RectTransform), typeof(Image));
                            hlObj.transform.SetParent(bodyTransform, false);
                            hlObj.transform.SetAsFirstSibling();
                            RectTransform hlRt = hlObj.GetComponent<RectTransform>();
                            hlRt.sizeDelta = new Vector2(Mathf.Max(20, size.x - 40), Mathf.Max(20, size.y - 40));
                            Image hlImg = hlObj.GetComponent<Image>();
                            hlImg.color = new Color(1f, 1f, 1f, 0.15f);
                            hlImg.raycastTarget = false;
                        }
                        else if (hasHighlightRing && hlTransform != null)
                        {
                            RectTransform hlRt = hlTransform.GetComponent<RectTransform>();
                            if (hlRt != null) hlRt.sizeDelta = new Vector2(Mathf.Max(20, size.x - 40), Mathf.Max(20, size.y - 40));
                        }
                        else if (!hasHighlightRing && hlTransform != null)
                        {
                            Object.DestroyImmediate(hlTransform.gameObject);
                        }
                    }

                    SerializedObject jbSO = new SerializedObject(existingBtn);
                    if (existingBodyRt != null) jbSO.FindProperty("buttonBody").objectReferenceValue = existingBodyRt;
                    if (existingShadowRt != null) jbSO.FindProperty("buttonShadow").objectReferenceValue = existingShadowRt;
                    if (existingBodyImg != null) jbSO.FindProperty("buttonGraphic").objectReferenceValue = existingBodyImg;
                    jbSO.FindProperty("normalColor").colorValue = bodyColor;
                    jbSO.FindProperty("pressedColor").colorValue = new Color(
                        Mathf.Clamp01(bodyColor.r + 0.12f),
                        Mathf.Clamp01(bodyColor.g + 0.12f),
                        Mathf.Clamp01(bodyColor.b + 0.12f),
                        bodyColor.a
                    );
                    jbSO.ApplyModifiedProperties();

                    TextMeshProUGUI existingLabel = existing.GetComponentInChildren<TextMeshProUGUI>();
                    if (existingLabel != null)
                    {
                        existingLabel.fontSize = fontSize;
                        existingLabel.text = string.IsNullOrEmpty(subtext) ? text : $"{text}\n<size=22><color=#fff0b0>{subtext}</color></size>";
                    }
                    return existingBtn;
                }

                Object.DestroyImmediate(existing.gameObject);
            }

            GameObject btnRoot = new GameObject(name, typeof(RectTransform));
            btnRoot.transform.SetParent(parent, false);
            RectTransform rootRt = btnRoot.GetComponent<RectTransform>();
            rootRt.anchoredPosition = pos;
            rootRt.sizeDelta = size;

            // Shadow
            GameObject shadowObj = new GameObject("Shadow", typeof(RectTransform), typeof(Image));
            shadowObj.transform.SetParent(btnRoot.transform, false);
            RectTransform shadowRt = shadowObj.GetComponent<RectTransform>();
            shadowRt.sizeDelta = size;
            shadowRt.anchoredPosition = new Vector2(0, -14);
            Image shadowImg = shadowObj.GetComponent<Image>();
            shadowImg.color = shadowColor;
            shadowImg.raycastTarget = false;

            // Body
            GameObject bodyObj = new GameObject("Body", typeof(RectTransform), typeof(Image));
            bodyObj.transform.SetParent(btnRoot.transform, false);
            RectTransform bodyRt = bodyObj.GetComponent<RectTransform>();
            bodyRt.sizeDelta = size;
            bodyRt.anchoredPosition = Vector2.zero;
            Image bodyImg = bodyObj.GetComponent<Image>();
            bodyImg.color = bodyColor;
            bodyImg.raycastTarget = true;

            // Highlight Ring (Inner bevel)
            if (hasHighlightRing)
            {
                GameObject hlObj = new GameObject("HighlightRing", typeof(RectTransform), typeof(Image));
                hlObj.transform.SetParent(bodyObj.transform, false);
                RectTransform hlRt = hlObj.GetComponent<RectTransform>();
                hlRt.sizeDelta = new Vector2(Mathf.Max(20, size.x - 40), Mathf.Max(20, size.y - 40));
                Image hlImg = hlObj.GetComponent<Image>();
                hlImg.color = new Color(1f, 1f, 1f, 0.15f);
                hlImg.raycastTarget = false;
            }

            // Label
            GameObject labelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObj.transform.SetParent(bodyObj.transform, false);
            RectTransform lblRt = labelObj.GetComponent<RectTransform>();
            lblRt.sizeDelta = new Vector2(size.x - 20, size.y - 20);
            TextMeshProUGUI lblTMP = labelObj.GetComponent<TextMeshProUGUI>();
            lblTMP.alignment = TextAlignmentOptions.Center;
            lblTMP.fontSize = fontSize;
            lblTMP.fontStyle = FontStyles.Bold;
            lblTMP.color = Color.white;
            lblTMP.text = string.IsNullOrEmpty(subtext) ? text : $"{text}\n<size=22><color=#fff0b0>{subtext}</color></size>";
            lblTMP.raycastTarget = false;

            JuicyButton jb = bodyObj.AddComponent<JuicyButton>();
            SerializedObject newJbSO = new SerializedObject(jb);
            newJbSO.FindProperty("buttonBody").objectReferenceValue = bodyRt;
            newJbSO.FindProperty("buttonShadow").objectReferenceValue = shadowRt;
            newJbSO.FindProperty("buttonGraphic").objectReferenceValue = bodyImg;
            newJbSO.FindProperty("normalColor").colorValue = bodyColor;
            newJbSO.FindProperty("pressedColor").colorValue = new Color(
                Mathf.Clamp01(bodyColor.r + 0.12f),
                Mathf.Clamp01(bodyColor.g + 0.12f),
                Mathf.Clamp01(bodyColor.b + 0.12f),
                bodyColor.a
            );
            newJbSO.ApplyModifiedProperties();

            return jb;
        }

        private static void WireGameManager(ClickerGameManager gm, HUDReferences hud)
        {
            SerializedObject so = new SerializedObject(gm);
            so.FindProperty("scoreText").objectReferenceValue = hud.scoreText;
            so.FindProperty("scoreContainer").objectReferenceValue = hud.scoreContainer;
            so.FindProperty("baseGPCText").objectReferenceValue = hud.baseGPCText;
            so.FindProperty("goldenChargesText").objectReferenceValue = hud.chargesText;
            so.FindProperty("goldenChargeBadge").objectReferenceValue = hud.chargesBadge;
            so.ApplyModifiedProperties();
        }

        private static void WireFloatingPools(FloatingScorePool scorePool, FloatingBadgePool badgePool, RectTransform container)
        {
            SerializedObject spSO = new SerializedObject(scorePool);
            spSO.FindProperty("poolContainer").objectReferenceValue = container;
            spSO.ApplyModifiedProperties();

            SerializedObject bpSO = new SerializedObject(badgePool);
            bpSO.FindProperty("poolContainer").objectReferenceValue = container;
            bpSO.ApplyModifiedProperties();
        }

        private static void WireTabController(TactileTabController tabCtrl, GameObject t1, GameObject t2, GameObject t3, BottomBarReferences bar)
        {
            SerializedObject so = new SerializedObject(tabCtrl);
            so.FindProperty("tab1View").objectReferenceValue = t1;
            so.FindProperty("tab2View").objectReferenceValue = t2;
            so.FindProperty("tab3View").objectReferenceValue = t3;
            so.FindProperty("tab1Bg").objectReferenceValue = bar.tab1Bg;
            so.FindProperty("tab2Bg").objectReferenceValue = bar.tab2Bg;
            so.FindProperty("tab3Bg").objectReferenceValue = bar.tab3Bg;
            so.FindProperty("tab1Btn").objectReferenceValue = bar.tab1Btn;
            so.FindProperty("tab2Btn").objectReferenceValue = bar.tab2Btn;
            so.FindProperty("tab3Btn").objectReferenceValue = bar.tab3Btn;
            so.FindProperty("tab1Label").objectReferenceValue = bar.tab1Label;
            so.FindProperty("tab2Label").objectReferenceValue = bar.tab2Label;
            so.FindProperty("tab3Label").objectReferenceValue = bar.tab3Label;
            so.ApplyModifiedProperties();

            // Wire Tab buttons onClick events
            AddPersistentListenerSafe(GetJuicyOnClick(bar.tab1Btn), tabCtrl.OnTab1Clicked);
            AddPersistentListenerSafe(GetJuicyOnClick(bar.tab2Btn), tabCtrl.OnTab2Clicked);
            AddPersistentListenerSafe(GetJuicyOnClick(bar.tab3Btn), tabCtrl.OnTab3Clicked);
        }

        private static void WireSpamController(SpammableBuyController ctrl, Tab2References tab2)
        {
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("dispenserButtonTransform").objectReferenceValue = tab2.dispenserButtonRect;
            so.FindProperty("costText").objectReferenceValue = tab2.costText;
            so.FindProperty("rollsSummaryText").objectReferenceValue = tab2.rollsSummaryText;
            so.FindProperty("bankedChargesText").objectReferenceValue = tab2.bankedChargesText;
            so.FindProperty("critBonusText").objectReferenceValue = tab2.critBonusText;
            so.ApplyModifiedProperties();

            AddPersistentListenerSafe(GetJuicyOnClick(tab2.dispenserButton), ctrl.OnDispenserClicked);
        }

        private static void WireHandController(CardHandController ctrl, Tab3References tab3)
        {
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("handContainer").objectReferenceValue = tab3.handContainer;
            so.FindProperty("loopIndicatorText").objectReferenceValue = tab3.loopIndicatorText;
            so.ApplyModifiedProperties();

            AddPersistentListenerSafe(GetJuicyOnClick(tab3.prevButton), ctrl.OnPrevClicked);
            AddPersistentListenerSafe(GetJuicyOnClick(tab3.nextButton), ctrl.OnNextClicked);
        }

        private static void WireSlotManager(CardSlotManager mgr, Tab3References tab3)
        {
            SerializedObject so = new SerializedObject(mgr);
            so.FindProperty("buttonLabel").objectReferenceValue = tab3.unlockSlotLabel;
            so.FindProperty("actionJuicyButton").objectReferenceValue = tab3.unlockSlotButton;
            so.ApplyModifiedProperties();

            if (tab3.unlockSlotButton != null)
            {
                AddPersistentListenerSafe(GetJuicyOnClick(tab3.unlockSlotButton), mgr.OnUnlockSlotClicked);
            }
        }

        private static UnityEngine.Events.UnityEvent GetJuicyOnClick(JuicyButton btn)
        {
            if (btn == null) return null;
            return btn.OnClick;
        }

        private static void AddPersistentListenerSafe(UnityEngine.Events.UnityEvent unityEvent, UnityEngine.Events.UnityAction action)
        {
            if (unityEvent == null || action == null) return;
            for (int i = 0; i < unityEvent.GetPersistentEventCount(); i++)
            {
                if (unityEvent.GetPersistentTarget(i) == (Object)action.Target &&
                    unityEvent.GetPersistentMethodName(i) == action.Method.Name)
                {
                    return;
                }
            }
            UnityEditor.Events.UnityEventTools.AddPersistentListener(unityEvent, action);
        }
    }
}
#endif
