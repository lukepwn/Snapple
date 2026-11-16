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
            SkinManager skinMgr = EnsureComponent<SkinManager>(managersRoot);

            // Remove any stray root objects on Canvas outside SafeAreaContainer
            DestroyChildIfExists(canvas.transform, "ScoreContainer");
            DestroyChildIfExists(canvas.transform, "JuicyTactileButton");
            DestroyChildIfExists(canvas.transform, "TopHUD");
            DestroyChildIfExists(canvas.transform, "TabsContainer");
            DestroyChildIfExists(canvas.transform, "BottomNavBar");

            // 4. Background (Full-bleed edge-to-edge)
            Image backgroundImg = CreateBackground(canvas.transform);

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

            // 7d. Tab 4: Skin Shop View
            Tab4References tab4 = CreateTab4View(tabsRt);

            // 8. Bottom Navigation Bar (Inside Safe Area)
            BottomBarReferences bar = CreateBottomNavBar(safeAreaContainer);

            // 9. Wire References
            WireGameManager(gameMgr, hud);
            WireFloatingPools(scorePool, badgePool, safeAreaContainer);
            WireTabController(tabCtrl, tab1.root, tab2.root, tab3.root, tab4.root, bar);
            WireSpamController(spamCtrl, tab2);
            WireHandController(handCtrl, tab3);
            WireSlotManager(slotMgr, tab3);
            WireSkinManager(skinMgr, tabCtrl, backgroundImg, hud, tab1, tab2, tab3, tab4, bar);

            // Initial view setup
            tabCtrl.SwitchToTab(0);
            spamCtrl.UpdateUI();
            gameMgr.UpdateDisplay();

            UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
            Debug.Log("<color=#44FF88><b>[Snapple]</b> 4-Tab Tactile Clicker Scene successfully constructed & fully wired with Safe Area containment!</color>");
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

        private static Image CreateBackground(Transform parent)
        {
            Transform existingBg = parent.Find("Background");
            if (existingBg != null)
            {
                return EnsureComponent<Image>(existingBg.gameObject);
            }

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
            return img;
        }

        private struct HUDReferences
        {
            public TextMeshProUGUI titleText;
            public Image gpcPillImage;
            public Image boostPillImage;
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
            refs.titleText = titleTMP;
            refs.gpcPillImage = gpcBg;
            refs.boostPillImage = chargeBg;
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
            public DestructibleTargetController targetController;
            public TextMeshProUGUI header;
        }

        private static Image EnsureOverlayImage(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            GameObject obj;
            if (existing != null)
            {
                obj = existing.gameObject;
            }
            else
            {
                obj = new GameObject(name, typeof(RectTransform), typeof(Image));
                obj.transform.SetParent(parent, false);
            }

            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.sizeDelta = Vector2.zero;

            Image img = obj.GetComponent<Image>();
            img.raycastTarget = false;
            img.color = new Color(1f, 1f, 1f, 0f);
            return img;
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
            TextMeshProUGUI tab1Header = CreateTabHeader(tabRt, "TAPPER", new Color(0.2f, 0.9f, 0.8f, 1f));

            // Durability & Tier Panel (y = 360) - Strictly non-blocking
            GameObject panelObj = EnsureChildGameObject(tabRt, "DurabilityPanel");
            RectTransform panelRt = panelObj.GetComponent<RectTransform>();
            panelRt.anchoredPosition = new Vector2(0, 360);
            panelRt.sizeDelta = new Vector2(500, 90);

            // 1. Tier Name
            GameObject tierObj = EnsureChildGameObject(panelRt, "TierLabel");
            RectTransform tierRt = tierObj.GetComponent<RectTransform>();
            tierRt.anchoredPosition = new Vector2(0, 26);
            tierRt.sizeDelta = new Vector2(500, 32);
            TextMeshProUGUI tierTMP = EnsureComponent<TextMeshProUGUI>(tierObj);
            tierTMP.alignment = TextAlignmentOptions.Center;
            tierTMP.fontSize = 24;
            tierTMP.fontStyle = FontStyles.Bold;
            tierTMP.color = new Color(1f, 0.85f, 0.4f, 1f);
            tierTMP.raycastTarget = false;

            // 2. Durability Bar Background
            GameObject barBgObj = EnsureChildGameObject(panelRt, "BarBg");
            RectTransform barBgRt = barBgObj.GetComponent<RectTransform>();
            barBgRt.anchoredPosition = new Vector2(0, -2);
            barBgRt.sizeDelta = new Vector2(460, 16);
            Image barBgImg = EnsureComponent<Image>(barBgObj);
            barBgImg.color = new Color(0.08f, 0.10f, 0.14f, 0.85f);
            barBgImg.raycastTarget = false;

            // 3. Durability Bar Fill
            GameObject barFillObj = EnsureChildGameObject(barBgRt, "Fill");
            RectTransform barFillRt = barFillObj.GetComponent<RectTransform>();
            barFillRt.anchorMin = Vector2.zero;
            barFillRt.anchorMax = Vector2.one;
            barFillRt.offsetMin = new Vector2(2, 2);
            barFillRt.offsetMax = new Vector2(-2, -2);
            Image barFillImg = EnsureComponent<Image>(barFillObj);
            barFillImg.color = new Color(0.18f, 0.82f, 0.44f, 1f);
            barFillImg.type = Image.Type.Simple;
            barFillImg.raycastTarget = false;

            // 4. Durability Numeric Text
            GameObject numObj = EnsureChildGameObject(panelRt, "DurabilityNum");
            RectTransform numRt = numObj.GetComponent<RectTransform>();
            numRt.anchoredPosition = new Vector2(0, -26);
            numRt.sizeDelta = new Vector2(500, 26);
            TextMeshProUGUI numTMP = EnsureComponent<TextMeshProUGUI>(numObj);
            numTMP.alignment = TextAlignmentOptions.Center;
            numTMP.fontSize = 18;
            numTMP.color = new Color(0.68f, 0.74f, 0.82f, 1f);
            numTMP.raycastTarget = false;

            // Main Clicker Button: Aligned at (0, 110) with size (360, 360) - Signature Cyan Factory Look
            Color bodyColor = new Color(0.25f, 0.85f, 0.75f, 1f);
            Color shadowColor = new Color(0.06f, 0.24f, 0.21f, 1f);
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
                fontSize: 64
            );

            Transform bodyTr = mainBtn.transform.parent != null ? mainBtn.transform.parent.Find("Body") : mainBtn.transform;
            RectTransform bodyRt = bodyTr.GetComponent<RectTransform>();
            Image bodyImg = mainBtn.GetComponent<Image>();
            TextMeshProUGUI centerLabel = bodyTr.Find("Label")?.GetComponent<TextMeshProUGUI>();
            if (centerLabel != null)
            {
                centerLabel.raycastTarget = false;
                centerLabel.text = "TAP!";
                centerLabel.color = Color.white;
            }

            // Crack & Glow Overlays under Body (strictly non-blocking)
            // Glow layer was removed (flashing was distracting); clean it from older scenes
            DestroyChildIfExists(bodyTr, "UnderlayerGlow");

            Image crack1 = EnsureOverlayImage(bodyTr, "CrackStage1");
            Image crack2 = EnsureOverlayImage(bodyTr, "CrackStage2");
            Image crack3 = EnsureOverlayImage(bodyTr, "CrackStage3");
            Image crack4 = EnsureOverlayImage(bodyTr, "CrackStage4");

            // Make sure HighlightRing and Label stay on top
            Transform hl = bodyTr.Find("HighlightRing");
            if (hl != null)
            {
                hl.SetAsLastSibling();
                Image hlImg = hl.GetComponent<Image>();
                if (hlImg != null) hlImg.color = new Color(0.40f, 0.92f, 0.83f, 0.90f);
            }
            if (centerLabel != null) centerLabel.transform.SetAsLastSibling();

            if (mainBtn != null)
            {
                Color pressedColor = new Color(0.35f, 0.95f, 0.85f, 1f);
                SerializedObject mbSO = new SerializedObject(mainBtn);
                mbSO.FindProperty("isMainClickerButton").boolValue = true;
                mbSO.FindProperty("normalColor").colorValue = bodyColor;
                mbSO.FindProperty("pressedColor").colorValue = pressedColor;
                mbSO.ApplyModifiedProperties();

                mainBtn.SetMainClicker(true);
                mainBtn.SetNormalColor(bodyColor);
                mainBtn.SetPressedColor(pressedColor);
            }

            // Reward message: fixed spot below the button, never covers the tap area
            GameObject toastObj = EnsureChildGameObject(tabRt, "RewardToast");
            RectTransform toastRt = toastObj.GetComponent<RectTransform>();
            toastRt.anchoredPosition = new Vector2(0, -250);
            toastRt.sizeDelta = new Vector2(760, 110);
            TextMeshProUGUI toastTMP = EnsureComponent<TextMeshProUGUI>(toastObj);
            toastTMP.alignment = TextAlignmentOptions.Center;
            toastTMP.fontSize = 34;
            toastTMP.fontStyle = FontStyles.Bold;
            toastTMP.color = new Color(1f, 0.86f, 0.25f, 1f);
            toastTMP.raycastTarget = false;
            toastTMP.text = string.Empty;

            // Attach & Wire DestructibleTargetController
            DestructibleTargetController targetCtrl = EnsureComponent<DestructibleTargetController>(tabObj);
            SerializedObject tcSO = new SerializedObject(targetCtrl);
            tcSO.FindProperty("rewardToastText").objectReferenceValue = toastTMP;
            tcSO.FindProperty("tierLabelText").objectReferenceValue = tierTMP;
            tcSO.FindProperty("durabilityText").objectReferenceValue = numTMP;
            tcSO.FindProperty("durabilityFillImage").objectReferenceValue = barFillImg;
            tcSO.FindProperty("targetBodyTransform").objectReferenceValue = bodyRt;
            tcSO.FindProperty("targetBodyGraphic").objectReferenceValue = bodyImg;
            tcSO.FindProperty("targetJuicyButton").objectReferenceValue = mainBtn;
            tcSO.FindProperty("targetHighlightGraphic").objectReferenceValue = hl != null ? hl.GetComponent<Image>() : null;
            tcSO.FindProperty("buttonCenterLabel").objectReferenceValue = centerLabel;
            tcSO.FindProperty("crackStage1").objectReferenceValue = crack1;
            tcSO.FindProperty("crackStage2").objectReferenceValue = crack2;
            tcSO.FindProperty("crackStage3").objectReferenceValue = crack3;
            tcSO.FindProperty("crackStage4").objectReferenceValue = crack4;
            tcSO.ApplyModifiedProperties();

            targetCtrl.UpdateHUDDisplay();

            Tab1References refs;
            refs.root = tabObj;
            refs.mainButton = mainBtn;
            refs.targetController = targetCtrl;
            refs.header = tab1Header;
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
            public TextMeshProUGUI header;
            public Image summaryImage;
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
            TextMeshProUGUI tab2Header = CreateTabHeader(tabRt, "DISPENSER", new Color(0.95f, 0.75f, 0.25f, 1f));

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
            refs.header = tab2Header;
            refs.summaryImage = sBoxImg;
            return refs;
        }

        private struct Tab3References
        {
            public GameObject root;
            public RectTransform handContainer;
            public TextMeshProUGUI unlockSlotLabel;
            public JuicyButton unlockSlotButton;
            public TextMeshProUGUI header;
            public Image deckImage;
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
            TextMeshProUGUI tab3Header = CreateTabHeader(tabRt, "CARD HAND", new Color(0.75f, 0.52f, 0.98f, 1f));

            // Hand Container
            GameObject containerObj = EnsureChildGameObject(tabRt, "HandContainer");
            RectTransform containerRt = containerObj.GetComponent<RectTransform>();
            containerRt.anchoredPosition = new Vector2(0, 80);
            containerRt.sizeDelta = new Vector2(900, 540);

            // Compact Add Card bar at (0, -250) matching Tab 2 width
            GameObject deckControls = EnsureChildGameObject(tabRt, "DeckControlBox");
            RectTransform deckRt = deckControls.GetComponent<RectTransform>();
            deckRt.anchoredPosition = new Vector2(0, -250);
            deckRt.sizeDelta = new Vector2(900, 100);
            Image deckBg = EnsureComponent<Image>(deckControls);
            deckBg.color = new Color(0.10f, 0.13f, 0.18f, 0.95f);

            // Legacy prev/next chevron row is no longer used (hover-scrub replaced it)
            DestroyChildIfExists(deckControls.transform, "NavRow");

            // Tactile Add Card Button inside deckControls
            Color unlockBody = new Color(0.55f, 0.22f, 0.85f, 1f);
            Color unlockShadow = new Color(0.30f, 0.10f, 0.48f, 1f);
            JuicyButton unlockJuicyBtn = CreateTactileButton(
                deckControls.transform,
                "UnlockSlotButton",
                new Vector2(0, 0),
                new Vector2(840, 64),
                "ADD CARD #2 (100 GOLD)",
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
            refs.unlockSlotLabel = unlockTMP;
            refs.unlockSlotButton = unlockJuicyBtn;
            refs.header = tab3Header;
            refs.deckImage = deckBg;
            return refs;
        }

        private struct Tab4References
        {
            public GameObject root;
            public TextMeshProUGUI header;
        }

        private static TextMeshProUGUI EnsureLabel(Transform parent, string name, Vector2 pos, Vector2 size, float fontSize, FontStyles style, Color color, TextAlignmentOptions alignment)
        {
            GameObject obj = EnsureChildGameObject(parent, name);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            TextMeshProUGUI tmp = EnsureComponent<TextMeshProUGUI>(obj);
            tmp.alignment = alignment;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static DiagonalSplitGraphic EnsureSwatch(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            GameObject obj = EnsureChildGameObject(parent, name);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            DiagonalSplitGraphic swatch = EnsureComponent<DiagonalSplitGraphic>(obj);
            swatch.raycastTarget = false;
            return swatch;
        }

        private static Tab4References CreateTab4View(RectTransform parent)
        {
            GameObject tabObj = EnsureChildGameObject(parent, "Tab4_SkinShopView");
            RectTransform tabRt = tabObj.GetComponent<RectTransform>();
            tabRt.anchorMin = Vector2.zero;
            tabRt.anchorMax = Vector2.one;
            tabRt.offsetMin = Vector2.zero;
            tabRt.offsetMax = Vector2.zero;
            tabRt.sizeDelta = Vector2.zero;

            TextMeshProUGUI header = CreateTabHeader(tabRt, "SKIN SHOP", new Color(0.25f, 0.85f, 0.75f, 1f));

            // Hero banner: the whole banner is the diagonal split of the equipped skin
            GameObject heroObj = EnsureChildGameObject(tabRt, "ActiveSkinBanner");
            RectTransform heroRt = heroObj.GetComponent<RectTransform>();
            heroRt.anchoredPosition = new Vector2(0, 320);
            heroRt.sizeDelta = new Vector2(900, 220);

            DiagonalSplitGraphic heroSwatch = EnsureSwatch(heroRt, "HeroSwatch", Vector2.zero, new Vector2(900, 220));

            GameObject panelObj = EnsureChildGameObject(heroRt, "HeroPanel");
            RectTransform panelRt = panelObj.GetComponent<RectTransform>();
            panelRt.anchoredPosition = Vector2.zero;
            panelRt.sizeDelta = new Vector2(540, 130);
            Image panelImg = EnsureComponent<Image>(panelObj);
            panelImg.color = new Color(0.04f, 0.05f, 0.08f, 0.82f);
            panelImg.raycastTarget = false;

            EnsureLabel(panelRt, "HeroCaption", new Vector2(0, 42), new Vector2(520, 30), 20, FontStyles.Bold, new Color(0.62f, 0.70f, 0.80f, 1f), TextAlignmentOptions.Center)
                .SetText("ACTIVE SKIN");
            TextMeshProUGUI heroName = EnsureLabel(panelRt, "HeroName", new Vector2(0, 6), new Vector2(520, 56), 42, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            TextMeshProUGUI heroDesc = EnsureLabel(panelRt, "HeroDesc", new Vector2(0, -38), new Vector2(520, 40), 20, FontStyles.Normal, new Color(0.72f, 0.78f, 0.86f, 1f), TextAlignmentOptions.Center);

            // Skin cards
            SkinShopItemUI[] items = new SkinShopItemUI[SkinPresets.Count];
            float[] cardY = { 70f, -120f, -310f };
            for (int i = 0; i < items.Length; i++)
            {
                items[i] = CreateSkinCard(tabRt, i, new Vector2(0, cardY[i]));
            }

            // Controller on the tab root
            SkinShopController controller = EnsureComponent<SkinShopController>(tabObj);
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("heroSwatch").objectReferenceValue = heroSwatch;
            so.FindProperty("heroRect").objectReferenceValue = heroRt;
            so.FindProperty("heroNameText").objectReferenceValue = heroName;
            so.FindProperty("heroDescText").objectReferenceValue = heroDesc;
            SerializedProperty itemsProp = so.FindProperty("items");
            itemsProp.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                itemsProp.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
            so.ApplyModifiedProperties();

            Tab4References refs;
            refs.root = tabObj;
            refs.header = header;
            return refs;
        }

        private static SkinShopItemUI CreateSkinCard(RectTransform parent, int index, Vector2 pos)
        {
            SkinPreset preset = SkinPresets.CreateDefaults()[index];

            GameObject cardObj = EnsureChildGameObject(parent, "SkinCard_" + (index + 1));
            RectTransform cardRt = cardObj.GetComponent<RectTransform>();
            cardRt.anchoredPosition = pos;
            cardRt.sizeDelta = new Vector2(900, 170);
            Image cardBg = EnsureComponent<Image>(cardObj);
            cardBg.color = preset.surface;
            cardBg.raycastTarget = false;

            DiagonalSplitGraphic swatch = EnsureSwatch(cardRt, "Swatch", new Vector2(-355, 0), new Vector2(130, 130));
            swatch.SetColors(preset.primary, preset.secondary, preset.background);

            TextMeshProUGUI nameTMP = EnsureLabel(cardRt, "Name", new Vector2(-75, 30), new Vector2(380, 44), 34, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            nameTMP.SetText(preset.displayName);
            TextMeshProUGUI descTMP = EnsureLabel(cardRt, "Desc", new Vector2(-75, -26), new Vector2(380, 60), 21, FontStyles.Normal, new Color(0.68f, 0.74f, 0.82f, 1f), TextAlignmentOptions.TopLeft);
            descTMP.SetText(preset.description);

            JuicyButton equipBtn = CreateTactileButton(
                cardRt,
                "EquipButton",
                new Vector2(305, 6),
                new Vector2(240, 84),
                "EQUIP",
                "",
                new Color(0.20f, 0.25f, 0.33f, 1f),
                new Color(0.08f, 0.10f, 0.14f, 1f),
                false,
                28
            );
            TextMeshProUGUI equipLabel = equipBtn.GetComponentInChildren<TextMeshProUGUI>();

            SkinShopItemUI item = EnsureComponent<SkinShopItemUI>(cardObj);
            SerializedObject so = new SerializedObject(item);
            so.FindProperty("presetIndex").intValue = index;
            so.FindProperty("cardBackground").objectReferenceValue = cardBg;
            so.FindProperty("swatch").objectReferenceValue = swatch;
            so.FindProperty("nameText").objectReferenceValue = nameTMP;
            so.FindProperty("descText").objectReferenceValue = descTMP;
            so.FindProperty("equipLabel").objectReferenceValue = equipLabel;
            so.FindProperty("equipButton").objectReferenceValue = equipBtn;
            so.ApplyModifiedProperties();

            AddPersistentListenerSafe(GetJuicyOnClick(equipBtn), item.OnEquipClicked);
            return item;
        }

        private struct BottomBarReferences
        {
            public Image barBg;
            public Image tab4Bg;
            public JuicyButton tab4Btn;
            public TextMeshProUGUI tab4Label;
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

            JuicyButton tab1 = CreateTactileButton(barRt, "TabBtn_1", new Vector2(-390, 0), new Vector2(230, 110), "TAPPER", "", TactileTabController.ActiveTabColor, tabShadow, false, 26);
            JuicyButton tab2 = CreateTactileButton(barRt, "TabBtn_2", new Vector2(-130, 0), new Vector2(230, 110), "DISPENSER", "", TactileTabController.InactiveTabColor, tabShadow, false, 24);
            JuicyButton tab3 = CreateTactileButton(barRt, "TabBtn_3", new Vector2(130, 0), new Vector2(230, 110), "HAND", "", TactileTabController.InactiveTabColor, tabShadow, false, 26);
            JuicyButton tab4 = CreateTactileButton(barRt, "TabBtn_4", new Vector2(390, 0), new Vector2(230, 110), "SKINS", "", TactileTabController.InactiveTabColor, tabShadow, false, 26);

            ConfigureTabButtonColors(tab1, true);
            ConfigureTabButtonColors(tab2, false);
            ConfigureTabButtonColors(tab3, false);
            ConfigureTabButtonColors(tab4, false);

            BottomBarReferences refs;
            refs.barBg = barBg;
            refs.tab4Bg = tab4.GetComponent<Image>();
            refs.tab4Btn = tab4;
            refs.tab4Label = tab4.transform.parent != null ? tab4.transform.parent.Find("Body/Label")?.GetComponent<TextMeshProUGUI>() : tab4.GetComponentInChildren<TextMeshProUGUI>();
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

        private static void WireTabController(TactileTabController tabCtrl, GameObject t1, GameObject t2, GameObject t3, GameObject t4, BottomBarReferences bar)
        {
            SerializedObject so = new SerializedObject(tabCtrl);
            so.FindProperty("tab1View").objectReferenceValue = t1;
            so.FindProperty("tab2View").objectReferenceValue = t2;
            so.FindProperty("tab3View").objectReferenceValue = t3;
            so.FindProperty("tab4View").objectReferenceValue = t4;
            so.FindProperty("tab4Bg").objectReferenceValue = bar.tab4Bg;
            so.FindProperty("tab4Btn").objectReferenceValue = bar.tab4Btn;
            so.FindProperty("tab4Label").objectReferenceValue = bar.tab4Label;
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
            AddPersistentListenerSafe(GetJuicyOnClick(bar.tab4Btn), tabCtrl.OnTab4Clicked);
        }

        private static void WireSkinManager(
            SkinManager mgr,
            TactileTabController tabCtrl,
            Image backgroundImg,
            HUDReferences hud,
            Tab1References tab1,
            Tab2References tab2,
            Tab3References tab3,
            Tab4References tab4,
            BottomBarReferences bar)
        {
            SerializedObject so = new SerializedObject(mgr);
            so.FindProperty("backgroundImage").objectReferenceValue = backgroundImg;
            so.FindProperty("navBarImage").objectReferenceValue = bar.barBg;
            so.FindProperty("hudTitleText").objectReferenceValue = hud.titleText;
            so.FindProperty("hudScoreText").objectReferenceValue = hud.scoreText;
            so.FindProperty("baseGpcText").objectReferenceValue = hud.baseGPCText;
            so.FindProperty("gpcPillImage").objectReferenceValue = hud.gpcPillImage;
            so.FindProperty("boostPillImage").objectReferenceValue = hud.boostPillImage;
            so.FindProperty("tapperHeaderText").objectReferenceValue = tab1.header;
            so.FindProperty("dispenserHeaderText").objectReferenceValue = tab2.header;
            so.FindProperty("handHeaderText").objectReferenceValue = tab3.header;
            so.FindProperty("skinHeaderText").objectReferenceValue = tab4.header;
            so.FindProperty("dispenserButton").objectReferenceValue = tab2.dispenserButton;
            so.FindProperty("unlockButton").objectReferenceValue = tab3.unlockSlotButton;
            so.FindProperty("tabController").objectReferenceValue = tabCtrl;

            SerializedProperty surfaces = so.FindProperty("surfaceImages");
            surfaces.arraySize = 2;
            surfaces.GetArrayElementAtIndex(0).objectReferenceValue = tab2.summaryImage;
            surfaces.GetArrayElementAtIndex(1).objectReferenceValue = tab3.deckImage;
            so.ApplyModifiedProperties();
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
            so.ApplyModifiedProperties();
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
