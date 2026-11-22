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
            CardEffectEngine cardEngine = EnsureComponent<CardEffectEngine>(managersRoot);
            SkinManager skinMgr = EnsureComponent<SkinManager>(managersRoot);
            TractorBeamPool beamPool = EnsureComponent<TractorBeamPool>(managersRoot);
            SettingsPanelController settingsCtrl = EnsureComponent<SettingsPanelController>(managersRoot);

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

            // 7e. Diagonal Block Fade Overlay (Top sibling in TabsContainer)
            DiagonalBlockFadeGraphic transitionOverlay = CreateTabTransitionOverlay(tabsRt);

            // 8. Bottom Navigation Bar (Inside Safe Area)
            BottomBarReferences bar = CreateBottomNavBar(safeAreaContainer);

            // 8b. Settings Overlay (Inside Safe Area, rendered on top of tabs & HUD)
            SettingsOverlayReferences settingsOverlay = CreateSettingsOverlay(safeAreaContainer);

            // 9. Wire References
            WireGameManager(gameMgr, hud);
            WireEditAndSettings(tab1.editController, settingsCtrl, tabCtrl, hud, settingsOverlay);
            WireFloatingPools(scorePool, badgePool, safeAreaContainer);

            SerializedObject beamSO = new SerializedObject(beamPool);
            beamSO.FindProperty("poolContainer").objectReferenceValue = tab1.beamLayer != null ? tab1.beamLayer : safeAreaContainer;
            beamSO.ApplyModifiedProperties();

            WireTabController(tabCtrl, tab1.root, tab2.root, tab3.root, tab4.root, bar, transitionOverlay);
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
            if (Object.FindAnyObjectByType<EventSystem>() == null)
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
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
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
            public JuicyButton settingsButton;
            public Image settingsIconImage;
            public JuicyButton doneButton;
            public JuicyButton resetButton;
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
            chargeTMP.text = "5X \u00B7 0";

            // Flat Settings Gear Button (Top-Right of TopHUD)
            JuicyButton settingsBtn = CreateFlatButton(
                hudRoot.transform,
                "SettingsButton",
                new Vector2(-56, -44),
                new Vector2(60, 60),
                "",
                new Color(0.14f, 0.20f, 0.28f, 0.9f),
                fontSize: 20
            );
            RectTransform settingsRt = settingsBtn.GetComponent<RectTransform>();
            settingsRt.anchorMin = new Vector2(1f, 1f);
            settingsRt.anchorMax = new Vector2(1f, 1f);
            settingsRt.anchoredPosition = new Vector2(-56, -44);

            GameObject gearIconObj = EnsureChildGameObject(settingsBtn.transform, "Icon");
            RectTransform gearIconRt = gearIconObj.GetComponent<RectTransform>();
            gearIconRt.anchorMin = new Vector2(0.5f, 0.5f);
            gearIconRt.anchorMax = new Vector2(0.5f, 0.5f);
            gearIconRt.anchoredPosition = Vector2.zero;
            gearIconRt.sizeDelta = new Vector2(36, 36);
            Image gearIconImg = EnsureComponent<Image>(gearIconObj);
            gearIconImg.color = new Color(0.85f, 0.92f, 1f, 1f);
            gearIconImg.raycastTarget = false;

            // Flat Done Button (Top-Right of TopHUD, visible only during Tab 1 Edit Mode)
            JuicyButton doneBtn = CreateFlatButton(
                hudRoot.transform,
                "DoneLayoutButton",
                new Vector2(-92, -44),
                new Vector2(128, 48),
                "DONE",
                new Color(0.18f, 0.78f, 0.68f, 1f),
                fontSize: 22
            );
            RectTransform doneRt = doneBtn.GetComponent<RectTransform>();
            doneRt.anchorMin = new Vector2(1f, 1f);
            doneRt.anchorMax = new Vector2(1f, 1f);
            doneRt.anchoredPosition = new Vector2(-92, -44);
            doneBtn.gameObject.SetActive(false);

            // Flat Reset Button (Top-Left of TopHUD, visible only during Tab 1 Edit Mode)
            JuicyButton resetBtn = CreateFlatButton(
                hudRoot.transform,
                "ResetLayoutButton",
                new Vector2(92, -44),
                new Vector2(136, 48),
                "RESET",
                new Color(0.34f, 0.16f, 0.18f, 1f),
                fontSize: 22
            );
            RectTransform resetRt = resetBtn.GetComponent<RectTransform>();
            resetRt.anchorMin = new Vector2(0f, 1f);
            resetRt.anchorMax = new Vector2(0f, 1f);
            resetRt.anchoredPosition = new Vector2(92, -44);
            resetBtn.gameObject.SetActive(false);

            HUDReferences refs;
            refs.titleText = titleTMP;
            refs.gpcPillImage = gpcBg;
            refs.boostPillImage = chargeBg;
            refs.scoreText = scoreTMP;
            refs.scoreContainer = scoreRt;
            refs.baseGPCText = gpcTMP;
            refs.chargesText = chargeTMP;
            refs.chargesBadge = chargePill;
            refs.settingsButton = settingsBtn;
            refs.settingsIconImage = gearIconImg;
            refs.doneButton = doneBtn;
            refs.resetButton = resetBtn;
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
            public ZeroGCreatureChamberController chamberController;
            public Tab1ButtonEditController editController;
            public RectTransform beamLayer;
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

        private static void CreateRectOutline(Transform parent, string name, Color color, float thickness)
        {
            GameObject outlineObj = EnsureChildGameObject(parent, name);
            RectTransform outlineRt = outlineObj.GetComponent<RectTransform>();
            outlineRt.anchorMin = Vector2.zero;
            outlineRt.anchorMax = Vector2.one;
            outlineRt.offsetMin = Vector2.zero;
            outlineRt.offsetMax = Vector2.zero;

            Image rootImg = outlineObj.GetComponent<Image>();
            if (rootImg != null) Object.DestroyImmediate(rootImg);

            CreateLineEdge(outlineObj.transform, "Top", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -thickness), Vector2.zero, color);
            CreateLineEdge(outlineObj.transform, "Bottom", new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, thickness), color);
            CreateLineEdge(outlineObj.transform, "Left", new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(thickness, 0), color);
            CreateLineEdge(outlineObj.transform, "Right", new Vector2(1, 0), new Vector2(1, 1), new Vector2(-thickness, 0), Vector2.zero, color);
        }

        private static void CreateLineEdge(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color color)
        {
            GameObject lineObj = EnsureChildGameObject(parent, name);
            RectTransform rt = lineObj.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            Image img = EnsureComponent<Image>(lineObj);
            img.color = color;
            img.raycastTarget = false;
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
            DestroyChildIfExists(tabObj.transform, "DurabilityPanel");
            DestroyChildIfExists(tabObj.transform, "Header");
            DestroyChildIfExists(tabObj.transform, "EditLayoutButton");
            DestroyChildIfExists(tabObj.transform, "ResetLayoutButton");

            // Zero-G Creature Chamber: rebuilt from scratch every run so no ghost bars/children can linger
            DestroyChildIfExists(tabRt, "ZeroGCreatureChamber");
            DestroyChildIfExists(tabRt, "BarBg");
            DestroyChildIfExists(tabRt, "TierLabel");
            DestroyChildIfExists(tabRt, "DurabilityNum");
            DestroyChildIfExists(tabRt, "Fill");

            GameObject chamberObj = EnsureChildGameObject(tabRt, "ZeroGCreatureChamber");
            RectTransform chamberRt = chamberObj.GetComponent<RectTransform>();
            chamberRt.anchoredPosition = new Vector2(0, 260);
            chamberRt.sizeDelta = new Vector2(940, 420);

            // Rounded body (sprite baked at runtime by ZeroGChamberChassis). Mask rounds every child, footer included.
            Image chamberBg = EnsureComponent<Image>(chamberObj);
            chamberBg.color = new Color(0.02f, 0.03f, 0.07f, 1f);
            chamberBg.raycastTarget = false;
            Mask chamberMask = EnsureComponent<Mask>(chamberObj);
            chamberMask.showMaskGraphic = true;

            // Dot-matrix starfield backdrop
            GameObject gridObj = EnsureChildGameObject(chamberObj.transform, "DotGrid");
            RectTransform gridRt = gridObj.GetComponent<RectTransform>();
            gridRt.anchorMin = Vector2.zero;
            gridRt.anchorMax = Vector2.one;
            gridRt.offsetMin = Vector2.zero;
            gridRt.offsetMax = Vector2.zero;
            Image gridImg = EnsureComponent<Image>(gridObj);
            gridImg.color = new Color(0.22f, 0.90f, 0.62f, 0.20f);
            gridImg.raycastTarget = false;

            // Header band + divider
            GameObject bandObj = EnsureChildGameObject(chamberObj.transform, "HeaderBand");
            RectTransform bandRt = bandObj.GetComponent<RectTransform>();
            bandRt.anchorMin = new Vector2(0f, 1f);
            bandRt.anchorMax = new Vector2(1f, 1f);
            bandRt.pivot = new Vector2(0.5f, 1f);
            bandRt.anchoredPosition = Vector2.zero;
            bandRt.sizeDelta = new Vector2(0f, 42f);
            Image bandImg = EnsureComponent<Image>(bandObj);
            bandImg.color = new Color(0.07f, 0.12f, 0.19f, 0.55f);
            bandImg.raycastTarget = false;
            CreateLineEdge(chamberObj.transform, "HeaderDivider", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -43), new Vector2(0, -42), new Color(0.18f, 0.82f, 0.70f, 0.22f));

            // Chamber Title (Top Left)
            GameObject titleObj = EnsureChildGameObject(chamberObj.transform, "ChamberTitle");
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(-220, 189);
            titleRt.sizeDelta = new Vector2(450, 32);
            TextMeshProUGUI titleTMP = EnsureComponent<TextMeshProUGUI>(titleObj);
            titleTMP.alignment = TextAlignmentOptions.Left;
            titleTMP.fontSize = 20;
            titleTMP.fontStyle = FontStyles.Bold;
            titleTMP.characterSpacing = 3f;
            titleTMP.color = new Color(0.35f, 0.90f, 0.80f, 1f);
            titleTMP.raycastTarget = false;
            titleTMP.text = "ZERO-G BOVINE SANCTUARY";

            // Herd Status (Top Right)
            GameObject herdObj = EnsureChildGameObject(chamberObj.transform, "HerdStatus");
            RectTransform herdRt = herdObj.GetComponent<RectTransform>();
            herdRt.anchoredPosition = new Vector2(270, 189);
            herdRt.sizeDelta = new Vector2(350, 32);
            TextMeshProUGUI herdTMP = EnsureComponent<TextMeshProUGUI>(herdObj);
            herdTMP.alignment = TextAlignmentOptions.Right;
            herdTMP.fontSize = 18;
            herdTMP.fontStyle = FontStyles.Bold;
            herdTMP.characterSpacing = 2f;
            herdTMP.color = new Color(0.85f, 0.92f, 1f, 0.9f);
            herdTMP.raycastTarget = false;
            herdTMP.text = "20 / 20 IN ORBIT";

            // Beam Layer inside Chamber (underneath creatures, above background)
            GameObject beamLayerObj = EnsureChildGameObject(chamberObj.transform, "BeamLayer");
            RectTransform beamLayerRt = beamLayerObj.GetComponent<RectTransform>();
            beamLayerRt.anchorMin = Vector2.zero;
            beamLayerRt.anchorMax = Vector2.one;
            beamLayerRt.offsetMin = new Vector2(16, 54);
            beamLayerRt.offsetMax = new Vector2(-16, -46);

            // Wire TractorBeamPool container to beamLayerRt
            TractorBeamPool beamPool = Object.FindAnyObjectByType<TractorBeamPool>();
            if (beamPool != null)
            {
                SerializedObject bpSO = new SerializedObject(beamPool);
                bpSO.FindProperty("poolContainer").objectReferenceValue = beamLayerRt;
                bpSO.ApplyModifiedProperties();
            }

            // Creatures Root Viewport inside Chamber (identical rect to the beam layer so coordinates match)
            GameObject creaturesRootObj = EnsureChildGameObject(chamberObj.transform, "CreaturesContainer");
            RectTransform creaturesRt = creaturesRootObj.GetComponent<RectTransform>();
            creaturesRt.anchorMin = Vector2.zero;
            creaturesRt.anchorMax = Vector2.one;
            creaturesRt.offsetMin = new Vector2(16, 54);
            creaturesRt.offsetMax = new Vector2(-16, -46);

            // The ONE durability footer: flush full-width bar at the base of the card
            GameObject panelObj = EnsureChildGameObject(chamberObj.transform, "DurabilityPanel");
            RectTransform panelRt = panelObj.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0f, 0f);
            panelRt.anchorMax = new Vector2(1f, 0f);
            panelRt.pivot = new Vector2(0.5f, 0f);
            panelRt.anchoredPosition = Vector2.zero;
            panelRt.sizeDelta = new Vector2(0f, 52f);

            Image panelBg = EnsureComponent<Image>(panelObj);
            panelBg.color = new Color(0.05f, 0.08f, 0.13f, 1f);
            panelBg.raycastTarget = false;

            // Durability fill (anchor-driven width, gradient sprite baked at runtime)
            GameObject barFillObj = EnsureChildGameObject(panelObj.transform, "Fill");
            RectTransform barFillRt = barFillObj.GetComponent<RectTransform>();
            barFillRt.anchorMin = Vector2.zero;
            barFillRt.anchorMax = Vector2.one;
            barFillRt.offsetMin = Vector2.zero;
            barFillRt.offsetMax = Vector2.zero;
            Image barFillImg = EnsureComponent<Image>(barFillObj);
            barFillImg.color = new Color(0.12f, 0.88f, 0.76f, 1f);
            barFillImg.raycastTarget = false;

            CreateLineEdge(panelObj.transform, "Divider", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -1.5f), Vector2.zero, new Color(0.18f, 0.82f, 0.70f, 0.30f));

            // Tier Name (left)
            GameObject tierObj = EnsureChildGameObject(panelObj.transform, "TierLabel");
            RectTransform tierRt = tierObj.GetComponent<RectTransform>();
            tierRt.anchorMin = new Vector2(0f, 0.5f);
            tierRt.anchorMax = new Vector2(0f, 0.5f);
            tierRt.pivot = new Vector2(0f, 0.5f);
            tierRt.anchoredPosition = new Vector2(28f, 0f);
            tierRt.sizeDelta = new Vector2(450f, 36f);
            TextMeshProUGUI tierTMP = EnsureComponent<TextMeshProUGUI>(tierObj);
            tierTMP.alignment = TextAlignmentOptions.Left;
            tierTMP.fontSize = 22;
            tierTMP.fontStyle = FontStyles.Bold;
            tierTMP.color = new Color(1f, 0.90f, 0.45f, 1f);
            tierTMP.raycastTarget = false;
            tierTMP.text = "Tier 1: Bronze Coin";

            // Durability numbers (right)
            GameObject numObj = EnsureChildGameObject(panelObj.transform, "DurabilityNum");
            RectTransform numRt = numObj.GetComponent<RectTransform>();
            numRt.anchorMin = new Vector2(1f, 0.5f);
            numRt.anchorMax = new Vector2(1f, 0.5f);
            numRt.pivot = new Vector2(1f, 0.5f);
            numRt.anchoredPosition = new Vector2(-28f, 0f);
            numRt.sizeDelta = new Vector2(400f, 36f);
            TextMeshProUGUI numTMP = EnsureComponent<TextMeshProUGUI>(numObj);
            numTMP.alignment = TextAlignmentOptions.Right;
            numTMP.fontSize = 22;
            numTMP.fontStyle = FontStyles.Bold;
            numTMP.color = Color.white;
            numTMP.raycastTarget = false;
            numTMP.text = "60 / 60";

            // Reward Banner: grounded top-left inside ZeroGCreatureChamber below HeaderBand (moves with chamber in Edit Mode)
            GameObject bannerObj = EnsureChildGameObject(chamberObj.transform, "RewardBanner");
            RectTransform bannerRt = bannerObj.GetComponent<RectTransform>();
            bannerRt.anchorMin = new Vector2(0f, 1f);
            bannerRt.anchorMax = new Vector2(0f, 1f);
            bannerRt.pivot = new Vector2(0f, 1f);
            bannerRt.anchoredPosition = new Vector2(20f, -54f);
            bannerRt.sizeDelta = new Vector2(460f, 76f);

            Image bannerBg = EnsureComponent<Image>(bannerObj);
            bannerBg.color = new Color(0.06f, 0.09f, 0.14f, 0.92f);
            bannerBg.raycastTarget = false;

            CanvasGroup bannerGroup = EnsureComponent<CanvasGroup>(bannerObj);
            bannerGroup.alpha = 0f;
            bannerGroup.blocksRaycasts = false;
            bannerGroup.interactable = false;

            CreateRectOutline(bannerObj.transform, "Border", new Color(1f, 0.86f, 0.25f, 0.45f), 2f);

            GameObject bannerTextObj = EnsureChildGameObject(bannerObj.transform, "RewardText");
            RectTransform bannerTextRt = bannerTextObj.GetComponent<RectTransform>();
            bannerTextRt.anchorMin = Vector2.zero;
            bannerTextRt.anchorMax = Vector2.one;
            bannerTextRt.offsetMin = new Vector2(16f, 8f);
            bannerTextRt.offsetMax = new Vector2(-16f, -8f);
            TextMeshProUGUI toastTMP = EnsureComponent<TextMeshProUGUI>(bannerTextObj);
            toastTMP.alignment = TextAlignmentOptions.Left;
            toastTMP.fontSize = 21;
            toastTMP.fontStyle = FontStyles.Bold;
            toastTMP.color = new Color(1f, 0.86f, 0.25f, 1f);
            toastTMP.raycastTarget = false;
            toastTMP.text = string.Empty;

            // Glowing rounded border sits on top of everything
            GameObject borderObj = EnsureChildGameObject(chamberObj.transform, "CardBorder");
            RectTransform borderRt = borderObj.GetComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.offsetMin = Vector2.zero;
            borderRt.offsetMax = Vector2.zero;
            Image borderImg = EnsureComponent<Image>(borderObj);
            borderImg.color = new Color(0.18f, 0.82f, 0.70f, 0.60f);
            borderImg.raycastTarget = false;
            borderObj.transform.SetAsLastSibling();

            // Runtime skinning (rounded sprites, dot grid, gradient fill)
            ZeroGChamberChassis chassis = EnsureComponent<ZeroGChamberChassis>(chamberObj);
            SerializedObject chSO = new SerializedObject(chassis);
            chSO.FindProperty("cardImage").objectReferenceValue = chamberBg;
            chSO.FindProperty("borderImage").objectReferenceValue = borderImg;
            chSO.FindProperty("gridImage").objectReferenceValue = gridImg;
            chSO.FindProperty("fillImage").objectReferenceValue = barFillImg;
            chSO.ApplyModifiedProperties();

            // Setup ZeroGCreatureChamberController
            ZeroGCreatureChamberController chamberCtrl = EnsureComponent<ZeroGCreatureChamberController>(chamberObj);
            SerializedObject ccSO = new SerializedObject(chamberCtrl);
            ccSO.FindProperty("chamberContainer").objectReferenceValue = creaturesRt;
            ccSO.FindProperty("chamberTitleText").objectReferenceValue = titleTMP;
            ccSO.FindProperty("herdStatusText").objectReferenceValue = herdTMP;
            ccSO.FindProperty("chamberBorderGlow").objectReferenceValue = chamberBg;
            ccSO.FindProperty("herdCapacity").intValue = 20;
            ccSO.FindProperty("creatureVisualScale").floatValue = 1.0f;
            ccSO.FindProperty("clickShockwaveForce").floatValue = 180f;
            ccSO.ApplyModifiedProperties();

            // Main Clicker Button: Aligned at (0, -150) with size (330, 330) - Signature Cyan Factory Look
            Color bodyColor = new Color(0.25f, 0.85f, 0.75f, 1f);
            Color shadowColor = new Color(0.06f, 0.24f, 0.21f, 1f);
            JuicyButton mainBtn = CreateTactileButton(
                tabRt,
                "MainTactileButton",
                new Vector2(0, -150),
                new Vector2(330, 330),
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

            // Clean up legacy floating RewardToast from Tab1_TapperView (now housed inside ZeroGCreatureChamber/RewardBanner)
            DestroyChildIfExists(tabRt, "RewardToast");

            // Attach & Wire DestructibleTargetController
            DestructibleTargetController targetCtrl = EnsureComponent<DestructibleTargetController>(tabObj);
            SerializedObject tcSO = new SerializedObject(targetCtrl);
            tcSO.FindProperty("rewardToastGroup").objectReferenceValue = bannerGroup;
            tcSO.FindProperty("rewardToastBg").objectReferenceValue = bannerBg;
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
            tcSO.FindProperty("creatureChamber").objectReferenceValue = chamberCtrl;
            tcSO.ApplyModifiedProperties();

            targetCtrl.UpdateHUDDisplay();

            // Edit Mode controls on Tab 1: allows dragging MainTactileButton and ZeroGCreatureChamber inside Tab1_TapperView
            RectTransform mainBtnRootRt = mainBtn.transform.parent != null
                ? mainBtn.transform.parent.GetComponent<RectTransform>()
                : mainBtn.GetComponent<RectTransform>();

            // Selection ring around MainTactileButton (visible only while Edit Mode is active)
            Transform selectionRingParent = mainBtnRootRt != null ? mainBtnRootRt : mainBtn.transform;
            CreateRectOutline(selectionRingParent, "EditSelectionRing", new Color(0.35f, 0.95f, 0.85f, 0.85f), 4f);
            Transform selectionRingTr = selectionRingParent.Find("EditSelectionRing");
            if (selectionRingTr != null)
            {
                selectionRingTr.SetAsLastSibling();
                selectionRingTr.gameObject.SetActive(false);
            }

            // Selection ring around ZeroGCreatureChamber (visible only while Edit Mode is active)
            CreateRectOutline(chamberRt, "ChamberEditSelectionRing", new Color(0.35f, 0.95f, 0.85f, 0.85f), 4f);
            Transform chamberRingTr = chamberRt.Find("ChamberEditSelectionRing");
            if (chamberRingTr != null)
            {
                chamberRingTr.SetAsLastSibling();
                chamberRingTr.gameObject.SetActive(false);
            }

            // Draggable handle on MainTactileButton/Body (alongside JuicyButton)
            DraggableButtonHandle dragHandle = EnsureComponent<DraggableButtonHandle>(mainBtn.gameObject);
            SerializedObject dhSO = new SerializedObject(dragHandle);
            dhSO.FindProperty("targetRoot").objectReferenceValue = mainBtnRootRt;
            dhSO.FindProperty("boundsContainer").objectReferenceValue = tabRt;
            dhSO.FindProperty("edgePadding").floatValue = 16f;
            dhSO.ApplyModifiedProperties();

            // Draggable handle on ZeroGCreatureChamber
            DraggableButtonHandle chamberDragHandle = EnsureComponent<DraggableButtonHandle>(chamberObj);
            SerializedObject cdhSO = new SerializedObject(chamberDragHandle);
            cdhSO.FindProperty("targetRoot").objectReferenceValue = chamberRt;
            cdhSO.FindProperty("boundsContainer").objectReferenceValue = tabRt;
            cdhSO.FindProperty("edgePadding").floatValue = 16f;
            cdhSO.ApplyModifiedProperties();

            // Attach & Wire Tab1ButtonEditController (TopHUD buttons are wired in WireEditAndSettings)
            Tab1ButtonEditController editCtrl = EnsureComponent<Tab1ButtonEditController>(tabObj);
            SerializedObject ecSO = new SerializedObject(editCtrl);
            ecSO.FindProperty("mainButtonRoot").objectReferenceValue = mainBtnRootRt;
            ecSO.FindProperty("mainJuicyButton").objectReferenceValue = mainBtn;
            ecSO.FindProperty("dragHandle").objectReferenceValue = dragHandle;
            ecSO.FindProperty("editSelectionRing").objectReferenceValue = selectionRingTr != null ? selectionRingTr.gameObject : null;
            ecSO.FindProperty("chamberRoot").objectReferenceValue = chamberRt;
            ecSO.FindProperty("chamberDragHandle").objectReferenceValue = chamberDragHandle;
            ecSO.FindProperty("chamberGraphic").objectReferenceValue = chamberBg;
            ecSO.FindProperty("chamberSelectionRing").objectReferenceValue = chamberRingTr != null ? chamberRingTr.gameObject : null;
            ecSO.FindProperty("defaultButtonPosition").vector2Value = new Vector2(0f, -150f);
            ecSO.FindProperty("defaultChamberPosition").vector2Value = new Vector2(0f, 260f);
            ecSO.ApplyModifiedProperties();

            Tab1References refs = default;
            refs.root = tabObj;
            refs.mainButton = mainBtn;
            refs.targetController = targetCtrl;
            refs.chamberController = chamberCtrl;
            refs.editController = editCtrl;
            refs.beamLayer = beamLayerRt;
            refs.header = null;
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
            public DispenserSummaryChassis summaryChassis;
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
            TextMeshProUGUI tab2Header = CreateTabHeader(tabRt, "DISPENSER", new Color(0.25f, 0.85f, 0.75f, 1f));

            // Big Spammable Dispenser Button
            Color dispenserBody = new Color(0.25f, 0.85f, 0.75f, 1f);
            Color dispenserShadow = new Color(0.06f, 0.24f, 0.21f, 1f);
            JuicyButton dispenserBtn = CreateTactileButton(
                tabRt,
                "SpamDispenserButton",
                new Vector2(0, 110),
                new Vector2(360, 360),
                "MASH BUY!",
                "<color=#ffd940>25 GOLD</color>",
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
                dbSO.FindProperty("pressedColor").colorValue = new Color(0.40f, 0.92f, 0.83f, 1f);
                dbSO.ApplyModifiedProperties();

                dispenserBtn.SetMainClicker(false);
                dispenserBtn.SetNormalColor(dispenserBody);
                dispenserBtn.SetPressedColor(new Color(0.40f, 0.92f, 0.83f, 1f));
            }

            // Summary Stats Card: rebuilt from scratch every run so no stale children linger
            DestroyChildIfExists(tabRt, "SummaryBox");

            GameObject summaryBox = EnsureChildGameObject(tabRt, "SummaryBox");
            RectTransform sBoxRt = summaryBox.GetComponent<RectTransform>();
            sBoxRt.anchoredPosition = new Vector2(0f, -255f);
            sBoxRt.sizeDelta = new Vector2(900f, 206f);
            Image sBoxImg = EnsureComponent<Image>(summaryBox);
            sBoxImg.color = new Color(0.10f, 0.13f, 0.18f, 0.95f);
            sBoxImg.raycastTarget = false;
            Mask sBoxMask = EnsureComponent<Mask>(summaryBox);
            sBoxMask.showMaskGraphic = true;

            // Header Band + Divider (matches Tab 1 ZeroGCreatureChamber chrome)
            GameObject headerBandObj = EnsureChildGameObject(summaryBox.transform, "HeaderBand");
            RectTransform headerBandRt = headerBandObj.GetComponent<RectTransform>();
            headerBandRt.anchorMin = new Vector2(0f, 1f);
            headerBandRt.anchorMax = new Vector2(1f, 1f);
            headerBandRt.pivot = new Vector2(0.5f, 1f);
            headerBandRt.anchoredPosition = Vector2.zero;
            headerBandRt.sizeDelta = new Vector2(0f, 46f);
            Image headerBandImg = EnsureComponent<Image>(headerBandObj);
            headerBandImg.color = new Color(0.11f, 0.15f, 0.21f, 0.95f);
            headerBandImg.raycastTarget = false;

            CreateLineEdge(summaryBox.transform, "HeaderDivider", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -47.5f), new Vector2(0f, -46f), new Color(0.25f, 0.85f, 0.75f, 0.25f));
            Image headerDividerImg = summaryBox.transform.Find("HeaderDivider")?.GetComponent<Image>();

            // Header Title (Top Left)
            GameObject headerTitleObj = EnsureChildGameObject(headerBandObj.transform, "HeaderTitle");
            RectTransform headerTitleRt = headerTitleObj.GetComponent<RectTransform>();
            headerTitleRt.anchorMin = new Vector2(0f, 0f);
            headerTitleRt.anchorMax = new Vector2(0.55f, 1f);
            headerTitleRt.offsetMin = new Vector2(24f, 0f);
            headerTitleRt.offsetMax = Vector2.zero;
            TextMeshProUGUI headerTitleTMP = EnsureComponent<TextMeshProUGUI>(headerTitleObj);
            headerTitleTMP.alignment = TextAlignmentOptions.Left;
            headerTitleTMP.fontSize = 18;
            headerTitleTMP.fontStyle = FontStyles.Bold;
            headerTitleTMP.characterSpacing = 3f;
            headerTitleTMP.color = new Color(0.72f, 0.78f, 0.86f, 1f);
            headerTitleTMP.raycastTarget = false;
            headerTitleTMP.text = "DISPENSER STATS";

            // Rolls Counter (Top Right, right-pivoted so spring pulse expands cleanly inward)
            GameObject rollsObj = EnsureChildGameObject(headerBandObj.transform, "RollsText");
            RectTransform rollsRt = rollsObj.GetComponent<RectTransform>();
            rollsRt.anchorMin = new Vector2(0.55f, 0f);
            rollsRt.anchorMax = new Vector2(1f, 1f);
            rollsRt.pivot = new Vector2(1f, 0.5f);
            rollsRt.offsetMin = Vector2.zero;
            rollsRt.offsetMax = new Vector2(-24f, 0f);
            TextMeshProUGUI rollsTMP = EnsureComponent<TextMeshProUGUI>(rollsObj);
            rollsTMP.alignment = TextAlignmentOptions.Right;
            rollsTMP.fontSize = 20;
            rollsTMP.fontStyle = FontStyles.Bold;
            rollsTMP.characterSpacing = 1.5f;
            rollsTMP.color = new Color(0.25f, 0.85f, 0.75f, 1f);
            rollsTMP.raycastTarget = false;
            rollsTMP.text = "0 ROLLS";

            // Proportional 2-Column Stat Tiles Row
            GameObject statsRowObj = EnsureChildGameObject(summaryBox.transform, "StatsRow");
            RectTransform statsRowRt = statsRowObj.GetComponent<RectTransform>();
            statsRowRt.anchorMin = Vector2.zero;
            statsRowRt.anchorMax = Vector2.one;
            statsRowRt.offsetMin = new Vector2(16f, 16f);
            statsRowRt.offsetMax = new Vector2(-16f, -62f);

            // Left Stat Tile: Banked 5x Charges
            GameObject chargesTileObj = EnsureChildGameObject(statsRowObj.transform, "ChargesTile");
            RectTransform chargesTileRt = chargesTileObj.GetComponent<RectTransform>();
            chargesTileRt.anchorMin = new Vector2(0f, 0f);
            chargesTileRt.anchorMax = new Vector2(0.5f, 1f);
            chargesTileRt.offsetMin = Vector2.zero;
            chargesTileRt.offsetMax = new Vector2(-8f, 0f);
            Image chargesTileImg = EnsureComponent<Image>(chargesTileObj);
            chargesTileImg.color = new Color(0.12f, 0.16f, 0.22f, 0.9f);
            chargesTileImg.raycastTarget = false;

            GameObject chargesCaptionObj = EnsureChildGameObject(chargesTileObj.transform, "ChargesCaption");
            RectTransform chargesCaptionRt = chargesCaptionObj.GetComponent<RectTransform>();
            chargesCaptionRt.anchorMin = new Vector2(0f, 0.58f);
            chargesCaptionRt.anchorMax = new Vector2(1f, 0.92f);
            chargesCaptionRt.offsetMin = new Vector2(12f, 0f);
            chargesCaptionRt.offsetMax = new Vector2(-12f, 0f);
            TextMeshProUGUI chargesCaptionTMP = EnsureComponent<TextMeshProUGUI>(chargesCaptionObj);
            chargesCaptionTMP.alignment = TextAlignmentOptions.Center;
            chargesCaptionTMP.fontSize = 15;
            chargesCaptionTMP.fontStyle = FontStyles.Bold;
            chargesCaptionTMP.characterSpacing = 2.5f;
            chargesCaptionTMP.color = new Color(0.72f, 0.78f, 0.86f, 1f);
            chargesCaptionTMP.raycastTarget = false;
            chargesCaptionTMP.text = "BANKED 5X CHARGES";

            GameObject bankedObj = EnsureChildGameObject(chargesTileObj.transform, "BankedText");
            RectTransform bankedRt = bankedObj.GetComponent<RectTransform>();
            bankedRt.anchorMin = new Vector2(0f, 0.08f);
            bankedRt.anchorMax = new Vector2(1f, 0.60f);
            bankedRt.offsetMin = new Vector2(12f, 0f);
            bankedRt.offsetMax = new Vector2(-12f, 0f);
            TextMeshProUGUI bankedTMP = EnsureComponent<TextMeshProUGUI>(bankedObj);
            bankedTMP.alignment = TextAlignmentOptions.Center;
            bankedTMP.fontSize = 36;
            bankedTMP.enableAutoSizing = true;
            bankedTMP.fontSizeMin = 20;
            bankedTMP.fontSizeMax = 36;
            bankedTMP.textWrappingMode = TextWrappingModes.NoWrap;
            bankedTMP.fontStyle = FontStyles.Bold;
            bankedTMP.color = new Color(1f, 0.85f, 0.25f, 1f);
            bankedTMP.raycastTarget = false;
            bankedTMP.text = "0";

            // Right Stat Tile: Crit Chance Bonus
            GameObject critTileObj = EnsureChildGameObject(statsRowObj.transform, "CritTile");
            RectTransform critTileRt = critTileObj.GetComponent<RectTransform>();
            critTileRt.anchorMin = new Vector2(0.5f, 0f);
            critTileRt.anchorMax = new Vector2(1f, 1f);
            critTileRt.offsetMin = new Vector2(8f, 0f);
            critTileRt.offsetMax = Vector2.zero;
            Image critTileImg = EnsureComponent<Image>(critTileObj);
            critTileImg.color = new Color(0.12f, 0.16f, 0.22f, 0.9f);
            critTileImg.raycastTarget = false;

            GameObject critCaptionObj = EnsureChildGameObject(critTileObj.transform, "CritCaption");
            RectTransform critCaptionRt = critCaptionObj.GetComponent<RectTransform>();
            critCaptionRt.anchorMin = new Vector2(0f, 0.58f);
            critCaptionRt.anchorMax = new Vector2(1f, 0.92f);
            critCaptionRt.offsetMin = new Vector2(12f, 0f);
            critCaptionRt.offsetMax = new Vector2(-12f, 0f);
            TextMeshProUGUI critCaptionTMP = EnsureComponent<TextMeshProUGUI>(critCaptionObj);
            critCaptionTMP.alignment = TextAlignmentOptions.Center;
            critCaptionTMP.fontSize = 15;
            critCaptionTMP.fontStyle = FontStyles.Bold;
            critCaptionTMP.characterSpacing = 2.5f;
            critCaptionTMP.color = new Color(0.72f, 0.78f, 0.86f, 1f);
            critCaptionTMP.raycastTarget = false;
            critCaptionTMP.text = "CRIT CHANCE BONUS";

            GameObject critObj = EnsureChildGameObject(critTileObj.transform, "CritText");
            RectTransform critRt = critObj.GetComponent<RectTransform>();
            critRt.anchorMin = new Vector2(0f, 0.08f);
            critRt.anchorMax = new Vector2(1f, 0.60f);
            critRt.offsetMin = new Vector2(12f, 0f);
            critRt.offsetMax = new Vector2(-12f, 0f);
            TextMeshProUGUI critTMP = EnsureComponent<TextMeshProUGUI>(critObj);
            critTMP.alignment = TextAlignmentOptions.Center;
            critTMP.fontSize = 30;
            critTMP.enableAutoSizing = true;
            critTMP.fontSizeMin = 18;
            critTMP.fontSizeMax = 30;
            critTMP.textWrappingMode = TextWrappingModes.NoWrap;
            critTMP.fontStyle = FontStyles.Bold;
            critTMP.color = new Color(0.35f, 0.88f, 0.80f, 1f);
            critTMP.raycastTarget = false;
            critTMP.text = "+0.0% (5.0%)";

            // Rounded outer border sits on top of everything
            GameObject borderObj = EnsureChildGameObject(summaryBox.transform, "CardBorder");
            RectTransform borderRt = borderObj.GetComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.offsetMin = Vector2.zero;
            borderRt.offsetMax = Vector2.zero;
            Image borderImg = EnsureComponent<Image>(borderObj);
            borderImg.color = new Color(0.25f, 0.85f, 0.75f, 0.42f);
            borderImg.raycastTarget = false;
            borderObj.transform.SetAsLastSibling();

            // Runtime skinning & zero-GC spring pulse controller
            DispenserSummaryChassis summaryChassis = EnsureComponent<DispenserSummaryChassis>(summaryBox);
            SerializedObject scSO = new SerializedObject(summaryChassis);
            scSO.FindProperty("cardImage").objectReferenceValue = sBoxImg;
            scSO.FindProperty("borderImage").objectReferenceValue = borderImg;
            scSO.FindProperty("headerBandImage").objectReferenceValue = headerBandImg;
            scSO.FindProperty("headerDividerImage").objectReferenceValue = headerDividerImg;
            scSO.FindProperty("chargesTileImage").objectReferenceValue = chargesTileImg;
            scSO.FindProperty("critTileImage").objectReferenceValue = critTileImg;
            scSO.FindProperty("headerTitleText").objectReferenceValue = headerTitleTMP;
            scSO.FindProperty("chargesCaptionText").objectReferenceValue = chargesCaptionTMP;
            scSO.FindProperty("critCaptionText").objectReferenceValue = critCaptionTMP;
            scSO.FindProperty("rollsTextTransform").objectReferenceValue = rollsRt;
            scSO.FindProperty("chargesTileTransform").objectReferenceValue = chargesTileRt;
            scSO.FindProperty("critTileTransform").objectReferenceValue = critTileRt;
            scSO.ApplyModifiedProperties();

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
            refs.summaryChassis = summaryChassis;
            return refs;
        }

        private struct Tab3References
        {
            public GameObject root;
            public RectTransform handContainer;
            public GameObject emptyHandPrompt;
            public TextMeshProUGUI unlockSlotLabel;
            public JuicyButton unlockSlotButton;
            public TextMeshProUGUI upgradeLabel;
            public JuicyButton upgradeButton;
            public TextMeshProUGUI header;
            public Image deckImage;
            public DeckControlChassis deckChassis;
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
            TextMeshProUGUI tab3Header = CreateTabHeader(tabRt, "CARD HAND", new Color(0.25f, 0.85f, 0.75f, 1f));

            // Hand Container
            GameObject containerObj = EnsureChildGameObject(tabRt, "HandContainer");
            RectTransform containerRt = containerObj.GetComponent<RectTransform>();
            containerRt.anchoredPosition = new Vector2(0, 95);
            containerRt.sizeDelta = new Vector2(900, 520);

            // Empty Hand Prompt (visible only when 0 cards are unlocked)
            DestroyChildIfExists(containerRt, "EmptyHandPrompt");
            GameObject emptyPromptObj = EnsureChildGameObject(containerRt, "EmptyHandPrompt");
            RectTransform emptyRt = emptyPromptObj.GetComponent<RectTransform>();
            emptyRt.anchoredPosition = new Vector2(0f, -10f);
            emptyRt.sizeDelta = new Vector2(580f, 180f);
            Image emptyBg = EnsureComponent<Image>(emptyPromptObj);
            emptyBg.color = new Color(0.10f, 0.13f, 0.18f, 0.95f);
            emptyBg.raycastTarget = false;

            GameObject emptyBorderObj = EnsureChildGameObject(emptyPromptObj.transform, "Border");
            RectTransform emptyBorderRt = emptyBorderObj.GetComponent<RectTransform>();
            emptyBorderRt.anchorMin = Vector2.zero;
            emptyBorderRt.anchorMax = Vector2.one;
            emptyBorderRt.offsetMin = Vector2.zero;
            emptyBorderRt.offsetMax = Vector2.zero;
            Image emptyBorderImg = EnsureComponent<Image>(emptyBorderObj);
            emptyBorderImg.color = new Color(0.25f, 0.85f, 0.75f, 0.38f);
            emptyBorderImg.raycastTarget = false;

            TextMeshProUGUI emptyTitleTMP = EnsureLabel(emptyPromptObj.transform, "EmptyTitle", new Vector2(0f, 32f), new Vector2(520f, 38f), 22f, FontStyles.Bold, new Color(0.25f, 0.85f, 0.75f, 1f), TextAlignmentOptions.Center);
            emptyTitleTMP.characterSpacing = 3.5f;
            emptyTitleTMP.text = "NO CARDS IN HAND";

            TextMeshProUGUI emptySubTMP = EnsureLabel(emptyPromptObj.transform, "EmptySubtitle", new Vector2(0f, -24f), new Vector2(500f, 64f), 20f, FontStyles.Normal, new Color(0.72f, 0.78f, 0.86f, 1f), TextAlignmentOptions.Center);
            emptySubTMP.text = "Tap ADD CARD #1 below to draft your first passive perk.";

            // Rounded Deck Control Dock at (0, -255), matching Tab 2 SummaryBox width & chrome
            DestroyChildIfExists(tabRt, "DeckControlBox");
            GameObject deckControls = EnsureChildGameObject(tabRt, "DeckControlBox");
            RectTransform deckRt = deckControls.GetComponent<RectTransform>();
            deckRt.anchoredPosition = new Vector2(0f, -255f);
            deckRt.sizeDelta = new Vector2(900f, 176f);
            Image deckBg = EnsureComponent<Image>(deckControls);
            deckBg.color = new Color(0.10f, 0.13f, 0.18f, 0.95f);
            deckBg.raycastTarget = false;
            Mask deckMask = EnsureComponent<Mask>(deckControls);
            deckMask.showMaskGraphic = true;

            // Header Band + Divider
            GameObject deckHeaderBand = EnsureChildGameObject(deckControls.transform, "HeaderBand");
            RectTransform deckHeaderBandRt = deckHeaderBand.GetComponent<RectTransform>();
            deckHeaderBandRt.anchorMin = new Vector2(0f, 1f);
            deckHeaderBandRt.anchorMax = new Vector2(1f, 1f);
            deckHeaderBandRt.pivot = new Vector2(0.5f, 1f);
            deckHeaderBandRt.anchoredPosition = Vector2.zero;
            deckHeaderBandRt.sizeDelta = new Vector2(0f, 46f);
            Image deckHeaderBandImg = EnsureComponent<Image>(deckHeaderBand);
            deckHeaderBandImg.color = new Color(0.11f, 0.15f, 0.21f, 0.95f);
            deckHeaderBandImg.raycastTarget = false;

            CreateLineEdge(deckControls.transform, "HeaderDivider", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -47.5f), new Vector2(0f, -46f), new Color(0.25f, 0.85f, 0.75f, 0.25f));
            Image deckHeaderDividerImg = deckControls.transform.Find("HeaderDivider")?.GetComponent<Image>();

            // Header Title (Top Left)
            GameObject deckTitleObj = EnsureChildGameObject(deckHeaderBand.transform, "HeaderTitle");
            RectTransform deckTitleRt = deckTitleObj.GetComponent<RectTransform>();
            deckTitleRt.anchorMin = new Vector2(0f, 0f);
            deckTitleRt.anchorMax = new Vector2(0.55f, 1f);
            deckTitleRt.offsetMin = new Vector2(24f, 0f);
            deckTitleRt.offsetMax = Vector2.zero;
            TextMeshProUGUI deckTitleTMP = EnsureComponent<TextMeshProUGUI>(deckTitleObj);
            deckTitleTMP.alignment = TextAlignmentOptions.Left;
            deckTitleTMP.fontSize = 18;
            deckTitleTMP.fontStyle = FontStyles.Bold;
            deckTitleTMP.characterSpacing = 3f;
            deckTitleTMP.color = new Color(0.72f, 0.78f, 0.86f, 1f);
            deckTitleTMP.raycastTarget = false;
            deckTitleTMP.text = "DECK CONTROLS";

            // Slot Counter (Top Right, right-pivoted for clean spring pulse)
            GameObject slotCountObj = EnsureChildGameObject(deckHeaderBand.transform, "SlotCountText");
            RectTransform slotCountRt = slotCountObj.GetComponent<RectTransform>();
            slotCountRt.anchorMin = new Vector2(0.55f, 0f);
            slotCountRt.anchorMax = new Vector2(1f, 1f);
            slotCountRt.pivot = new Vector2(1f, 0.5f);
            slotCountRt.offsetMin = Vector2.zero;
            slotCountRt.offsetMax = new Vector2(-24f, 0f);
            TextMeshProUGUI slotCountTMP = EnsureComponent<TextMeshProUGUI>(slotCountObj);
            slotCountTMP.alignment = TextAlignmentOptions.Right;
            slotCountTMP.fontSize = 20;
            slotCountTMP.fontStyle = FontStyles.Bold;
            slotCountTMP.characterSpacing = 1.5f;
            slotCountTMP.color = new Color(0.25f, 0.85f, 0.75f, 1f);
            slotCountTMP.raycastTarget = false;
            slotCountTMP.text = "0 / 5 SLOTS";

            // Left: Add Card / Replace Card (when 5/5 full)
            Color unlockBody = new Color(0.25f, 0.85f, 0.75f, 1f);
            Color unlockShadow = new Color(0.06f, 0.24f, 0.21f, 1f);
            JuicyButton unlockJuicyBtn = CreateTactileButton(
                deckControls.transform,
                "UnlockSlotButton",
                new Vector2(-215f, -18f),
                new Vector2(410f, 76f),
                "ADD CARD #1",
                "<color=#ffd940>50 GOLD</color>",
                unlockBody,
                unlockShadow,
                hasHighlightRing: false,
                fontSize: 22
            );

            // Right: Upgrade Focused Card
            JuicyButton upgradeJuicyBtn = CreateTactileButton(
                deckControls.transform,
                "UpgradeCardButton",
                new Vector2(215f, -18f),
                new Vector2(410f, 76f),
                "NO CARD FOCUSED",
                "",
                unlockBody,
                unlockShadow,
                hasHighlightRing: false,
                fontSize: 22
            );

            TextMeshProUGUI unlockTMP = FindButtonLabel(unlockJuicyBtn);
            TextMeshProUGUI upgradeTMP = FindButtonLabel(upgradeJuicyBtn);

            // Rounded outer border sits on top of everything
            GameObject deckBorderObj = EnsureChildGameObject(deckControls.transform, "CardBorder");
            RectTransform deckBorderRt = deckBorderObj.GetComponent<RectTransform>();
            deckBorderRt.anchorMin = Vector2.zero;
            deckBorderRt.anchorMax = Vector2.one;
            deckBorderRt.offsetMin = Vector2.zero;
            deckBorderRt.offsetMax = Vector2.zero;
            Image deckBorderImg = EnsureComponent<Image>(deckBorderObj);
            deckBorderImg.color = new Color(0.25f, 0.85f, 0.75f, 0.42f);
            deckBorderImg.raycastTarget = false;
            deckBorderObj.transform.SetAsLastSibling();

            // Attach & Wire DeckControlChassis
            DeckControlChassis deckChassis = EnsureComponent<DeckControlChassis>(deckControls);
            SerializedObject dcSO = new SerializedObject(deckChassis);
            dcSO.FindProperty("cardImage").objectReferenceValue = deckBg;
            dcSO.FindProperty("borderImage").objectReferenceValue = deckBorderImg;
            dcSO.FindProperty("headerBandImage").objectReferenceValue = deckHeaderBandImg;
            dcSO.FindProperty("headerDividerImage").objectReferenceValue = deckHeaderDividerImg;
            dcSO.FindProperty("headerTitleText").objectReferenceValue = deckTitleTMP;
            dcSO.FindProperty("slotCountText").objectReferenceValue = slotCountTMP;
            dcSO.ApplyModifiedProperties();

            Tab3References refs;
            refs.root = tabObj;
            refs.handContainer = containerRt;
            refs.emptyHandPrompt = emptyPromptObj;
            refs.unlockSlotLabel = unlockTMP;
            refs.unlockSlotButton = unlockJuicyBtn;
            refs.upgradeLabel = upgradeTMP;
            refs.upgradeButton = upgradeJuicyBtn;
            refs.header = tab3Header;
            refs.deckImage = deckBg;
            refs.deckChassis = deckChassis;
            return refs;
        }

        private static TextMeshProUGUI FindButtonLabel(JuicyButton btn)
        {
            if (btn == null) return null;
            TextMeshProUGUI tmp = btn.transform.parent != null
                ? btn.transform.parent.Find("Body/Label")?.GetComponent<TextMeshProUGUI>()
                : null;
            return tmp != null ? tmp : btn.GetComponentInChildren<TextMeshProUGUI>();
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
            heroRt.anchoredPosition = new Vector2(0, 340);
            heroRt.sizeDelta = new Vector2(900, 200);

            DiagonalSplitGraphic heroSwatch = EnsureSwatch(heroRt, "HeroSwatch", Vector2.zero, new Vector2(900, 200));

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
            const float startY = 125f;
            const float stepY = 172f;
            for (int i = 0; i < items.Length; i++)
            {
                items[i] = CreateSkinCard(tabRt, i, new Vector2(0, startY - i * stepY));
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
            cardRt.sizeDelta = new Vector2(900, 156);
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

            tab1.SetClickAudioStyle(JuicyButton.ClickAudioStyle.CardSnap);
            tab2.SetClickAudioStyle(JuicyButton.ClickAudioStyle.CardSnap);
            tab3.SetClickAudioStyle(JuicyButton.ClickAudioStyle.CardSnap);
            tab4.SetClickAudioStyle(JuicyButton.ClickAudioStyle.CardSnap);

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

        private static JuicyButton CreateFlatButton(
            Transform parent,
            string name,
            Vector2 pos,
            Vector2 size,
            string text,
            Color bodyColor,
            int fontSize = 22)
        {
            DestroyChildIfExists(parent, name);

            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Image));
            btnObj.transform.SetParent(parent, false);

            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = btnObj.GetComponent<Image>();
            img.color = bodyColor;
            img.raycastTarget = true;

            GameObject labelObj = new GameObject("Label", typeof(RectTransform));
            labelObj.transform.SetParent(btnObj.transform, false);
            RectTransform labelRt = labelObj.GetComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = Vector2.zero;
            labelRt.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = labelObj.AddComponent<TextMeshProUGUI>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = 2f;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            tmp.text = text;

            JuicyButton jb = btnObj.AddComponent<JuicyButton>();
            SerializedObject jbSO = new SerializedObject(jb);
            jbSO.FindProperty("buttonBody").objectReferenceValue = rt;
            jbSO.FindProperty("buttonShadow").objectReferenceValue = null;
            jbSO.FindProperty("buttonGraphic").objectReferenceValue = img;
            jbSO.FindProperty("normalColor").colorValue = bodyColor;
            jbSO.FindProperty("pressedColor").colorValue = new Color(
                Mathf.Clamp01(bodyColor.r + 0.10f),
                Mathf.Clamp01(bodyColor.g + 0.10f),
                Mathf.Clamp01(bodyColor.b + 0.10f),
                bodyColor.a
            );
            jbSO.FindProperty("pressedScale").vector3Value = new Vector3(0.95f, 0.95f, 1f);
            jbSO.ApplyModifiedProperties();

            return jb;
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
                        existingLabel.rectTransform.sizeDelta = new Vector2(size.x - 20, size.y - 20);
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
            so.FindProperty("goldenChargeBackground").objectReferenceValue = hud.boostPillImage;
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

        private static DiagonalBlockFadeGraphic CreateTabTransitionOverlay(RectTransform parent)
        {
            GameObject overlayObj = EnsureChildGameObject(parent, "TabTransitionOverlay");
            RectTransform rt = overlayObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.SetAsLastSibling();

            DiagonalBlockFadeGraphic graphic = EnsureComponent<DiagonalBlockFadeGraphic>(overlayObj);
            graphic.raycastTarget = false;
            overlayObj.SetActive(false);
            return graphic;
        }

        private static void WireTabController(TactileTabController tabCtrl, GameObject t1, GameObject t2, GameObject t3, GameObject t4, BottomBarReferences bar, DiagonalBlockFadeGraphic transitionOverlay)
        {
            SerializedObject so = new SerializedObject(tabCtrl);
            so.FindProperty("tab1View").objectReferenceValue = t1;
            so.FindProperty("tab2View").objectReferenceValue = t2;
            so.FindProperty("tab3View").objectReferenceValue = t3;
            so.FindProperty("tab4View").objectReferenceValue = t4;
            so.FindProperty("transitionOverlay").objectReferenceValue = transitionOverlay;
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
            so.FindProperty("summaryChassis").objectReferenceValue = tab2.summaryChassis;
            so.ApplyModifiedProperties();

            AddPersistentListenerSafe(GetJuicyOnClick(tab2.dispenserButton), ctrl.OnDispenserClicked);
        }

        private static void WireHandController(CardHandController ctrl, Tab3References tab3)
        {
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("handContainer").objectReferenceValue = tab3.handContainer;
            so.FindProperty("emptyHandPrompt").objectReferenceValue = tab3.emptyHandPrompt;
            so.ApplyModifiedProperties();
        }

        private static void WireSlotManager(CardSlotManager mgr, Tab3References tab3)
        {
            SerializedObject so = new SerializedObject(mgr);
            SerializedProperty costsProp = so.FindProperty("slotCosts");
            if (costsProp != null && costsProp.arraySize < 5)
            {
                long[] defaultCosts = new long[] { 50, 150, 400, 1000, 2500 };
                costsProp.arraySize = defaultCosts.Length;
                for (int i = 0; i < defaultCosts.Length; i++)
                {
                    costsProp.GetArrayElementAtIndex(i).longValue = defaultCosts[i];
                }
            }
            so.FindProperty("buttonLabel").objectReferenceValue = tab3.unlockSlotLabel;
            so.FindProperty("actionJuicyButton").objectReferenceValue = tab3.unlockSlotButton;
            so.FindProperty("upgradeButtonLabel").objectReferenceValue = tab3.upgradeLabel;
            so.FindProperty("upgradeJuicyButton").objectReferenceValue = tab3.upgradeButton;
            so.FindProperty("deckChassis").objectReferenceValue = tab3.deckChassis;
            so.ApplyModifiedProperties();

            if (tab3.unlockSlotButton != null)
            {
                AddPersistentListenerSafe(GetJuicyOnClick(tab3.unlockSlotButton), mgr.OnUnlockSlotClicked);
            }
            if (tab3.upgradeButton != null)
            {
                AddPersistentListenerSafe(GetJuicyOnClick(tab3.upgradeButton), mgr.OnUpgradeFocusedClicked);
            }
        }

        private struct SettingsOverlayReferences
        {
            public GameObject root;
            public JuicyButton backdropButton;
            public JuicyButton editLayoutButton;
            public JuicyButton closeButton;
        }

        private static SettingsOverlayReferences CreateSettingsOverlay(RectTransform parent)
        {
            DestroyChildIfExists(parent, "SettingsOverlay");

            GameObject overlayObj = new GameObject("SettingsOverlay", typeof(RectTransform), typeof(Image));
            overlayObj.transform.SetParent(parent, false);
            overlayObj.transform.SetAsLastSibling();

            RectTransform overlayRt = overlayObj.GetComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;

            Image backdropImg = overlayObj.GetComponent<Image>();
            backdropImg.color = new Color(0.02f, 0.03f, 0.05f, 0.78f);
            backdropImg.raycastTarget = true;

            JuicyButton backdropBtn = overlayObj.AddComponent<JuicyButton>();
            SerializedObject bdSO = new SerializedObject(backdropBtn);
            bdSO.FindProperty("buttonBody").objectReferenceValue = null;
            bdSO.FindProperty("buttonShadow").objectReferenceValue = null;
            bdSO.FindProperty("buttonGraphic").objectReferenceValue = backdropImg;
            bdSO.FindProperty("normalColor").colorValue = backdropImg.color;
            bdSO.FindProperty("pressedColor").colorValue = backdropImg.color;
            bdSO.FindProperty("pressedScale").vector3Value = Vector3.one;
            bdSO.FindProperty("animateSpring").boolValue = false;
            bdSO.FindProperty("playClickAudio").boolValue = false;
            bdSO.ApplyModifiedProperties();

            // Centered Card
            GameObject cardObj = new GameObject("SettingsCard", typeof(RectTransform), typeof(Image));
            cardObj.transform.SetParent(overlayObj.transform, false);
            RectTransform cardRt = cardObj.GetComponent<RectTransform>();
            cardRt.anchoredPosition = Vector2.zero;
            cardRt.sizeDelta = new Vector2(680, 420);

            Image cardBg = cardObj.GetComponent<Image>();
            cardBg.color = new Color(0.08f, 0.11f, 0.16f, 0.98f);
            cardBg.raycastTarget = true;
            CreateRectOutline(cardObj.transform, "CardOutline", new Color(0.25f, 0.85f, 0.75f, 0.55f), 3f);

            // Title
            GameObject titleObj = new GameObject("Title", typeof(RectTransform));
            titleObj.transform.SetParent(cardObj.transform, false);
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0, 140);
            titleRt.sizeDelta = new Vector2(560, 56);
            TextMeshProUGUI titleTMP = titleObj.AddComponent<TextMeshProUGUI>();
            titleTMP.alignment = TextAlignmentOptions.Center;
            titleTMP.fontSize = 34;
            titleTMP.fontStyle = FontStyles.Bold;
            titleTMP.characterSpacing = 6f;
            titleTMP.color = new Color(0.35f, 0.92f, 0.82f, 1f);
            titleTMP.raycastTarget = false;
            titleTMP.text = "SETTINGS";

            // Edit Tab 1 Layout Button
            JuicyButton editLayoutBtn = CreateFlatButton(
                cardObj.transform,
                "EditTab1LayoutButton",
                new Vector2(0, 15),
                new Vector2(520, 88),
                "EDIT TAB 1 LAYOUT",
                new Color(0.16f, 0.62f, 0.56f, 1f),
                fontSize: 28
            );

            // Close Button
            JuicyButton closeBtn = CreateFlatButton(
                cardObj.transform,
                "CloseSettingsButton",
                new Vector2(0, -115),
                new Vector2(300, 72),
                "CLOSE",
                new Color(0.16f, 0.21f, 0.29f, 1f),
                fontSize: 24
            );

            overlayObj.SetActive(false);

            SettingsOverlayReferences refs;
            refs.root = overlayObj;
            refs.backdropButton = backdropBtn;
            refs.editLayoutButton = editLayoutBtn;
            refs.closeButton = closeBtn;
            return refs;
        }

        private static void WireEditAndSettings(
            Tab1ButtonEditController editCtrl,
            SettingsPanelController settingsCtrl,
            TactileTabController tabCtrl,
            HUDReferences hud,
            SettingsOverlayReferences overlay)
        {
            if (editCtrl != null)
            {
                SerializedObject ecSO = new SerializedObject(editCtrl);
                ecSO.FindProperty("settingsButtonRoot").objectReferenceValue = hud.settingsButton != null ? hud.settingsButton.gameObject : null;
                ecSO.FindProperty("doneButton").objectReferenceValue = hud.doneButton;
                ecSO.FindProperty("resetButton").objectReferenceValue = hud.resetButton;
                ecSO.ApplyModifiedProperties();

                AddPersistentListenerSafe(GetJuicyOnClick(hud.doneButton), editCtrl.OnDoneClicked);
                AddPersistentListenerSafe(GetJuicyOnClick(hud.resetButton), editCtrl.OnResetClicked);
            }

            if (settingsCtrl != null)
            {
                SerializedObject scSO = new SerializedObject(settingsCtrl);
                scSO.FindProperty("tabController").objectReferenceValue = tabCtrl;
                scSO.FindProperty("tab1EditController").objectReferenceValue = editCtrl;
                scSO.FindProperty("settingsIconImage").objectReferenceValue = hud.settingsIconImage;
                scSO.FindProperty("settingsOverlay").objectReferenceValue = overlay.root;
                scSO.ApplyModifiedProperties();

                AddPersistentListenerSafe(GetJuicyOnClick(hud.settingsButton), settingsCtrl.OpenSettings);
                AddPersistentListenerSafe(GetJuicyOnClick(overlay.backdropButton), settingsCtrl.CloseSettings);
                AddPersistentListenerSafe(GetJuicyOnClick(overlay.closeButton), settingsCtrl.CloseSettings);
                AddPersistentListenerSafe(GetJuicyOnClick(overlay.editLayoutButton), settingsCtrl.OnEditLayoutClicked);

                if (hud.settingsButton != null) hud.settingsButton.SetPlayClickAudio(false);
                if (overlay.closeButton != null) overlay.closeButton.SetPlayClickAudio(false);
                if (overlay.editLayoutButton != null) overlay.editLayoutButton.SetPlayClickAudio(false);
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
