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

            // 3. Create Managers
            GameObject managersRoot = EnsureGameObject("--- MANAGERS ---");
            
            EnsureComponent<JuicyAudioManager>(managersRoot);
            EnsureComponent<JuicyParticleController>(managersRoot);
            FloatingScorePool scorePool = EnsureComponent<FloatingScorePool>(managersRoot);
            ClickerGameManager gameMgr = EnsureComponent<ClickerGameManager>(managersRoot);

            // 4. Create Background UI
            CreateBackground(canvas.transform);

            // 5. Create Score UI
            TextMeshProUGUI scoreText = CreateScoreHeader(canvas.transform);

            // 6. Create Tactile Button
            CreateTactileButton(canvas.transform);

            // 7. Wire References into Game Manager
            SerializedObject gmSO = new SerializedObject(gameMgr);
            gmSO.FindProperty("scoreText").objectReferenceValue = scoreText;
            gmSO.FindProperty("scoreContainer").objectReferenceValue = scoreText.rectTransform;
            gmSO.ApplyModifiedProperties();

            // Wire FloatingScorePool container to canvas
            SerializedObject poolSO = new SerializedObject(scorePool);
            poolSO.FindProperty("poolContainer").objectReferenceValue = canvas.GetComponent<RectTransform>();
            poolSO.ApplyModifiedProperties();

            UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
            Debug.Log("<color=#44FF88><b>[Snapple]</b> Juicy Clicker Scene successfully constructed & wired!</color>");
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

        private static GameObject EnsureGameObject(string name)
        {
            GameObject obj = GameObject.Find(name);
            if (obj == null)
            {
                obj = new GameObject(name);
            }
            return obj;
        }

        private static T EnsureComponent<T>(GameObject target) where T : Component
        {
            T comp = target.GetComponent<T>();
            if (comp == null)
            {
                comp = target.AddComponent<T>();
            }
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
            rt.sizeDelta = Vector2.zero;

            Image img = bg.GetComponent<Image>();
            img.color = new Color(0.09f, 0.11f, 0.15f, 1f); // Deep modern slate
            img.raycastTarget = false;
        }

        private static TextMeshProUGUI CreateScoreHeader(Transform parent)
        {
            Transform existing = parent.Find("ScoreContainer");
            if (existing != null)
            {
                return existing.Find("ScoreValue")?.GetComponent<TextMeshProUGUI>();
            }

            GameObject container = new GameObject("ScoreContainer", typeof(RectTransform));
            container.transform.SetParent(parent, false);

            RectTransform containerRt = container.GetComponent<RectTransform>();
            containerRt.anchorMin = new Vector2(0.5f, 0.78f);
            containerRt.anchorMax = new Vector2(0.5f, 0.78f);
            containerRt.sizeDelta = new Vector2(800, 220);

            // Subtitle "CLICKS"
            GameObject titleObj = new GameObject("ScoreLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(container.transform, false);
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0, 50);
            titleRt.sizeDelta = new Vector2(800, 50);

            TextMeshProUGUI titleTMP = titleObj.GetComponent<TextMeshProUGUI>();
            titleTMP.alignment = TextAlignmentOptions.Center;
            titleTMP.fontSize = 32;
            titleTMP.fontStyle = FontStyles.Bold;
            titleTMP.characterSpacing = 12f;
            titleTMP.color = new Color(0.55f, 0.62f, 0.72f, 1f);
            titleTMP.text = "TOTAL CLICKS";

            // Big Numeric Value
            GameObject valObj = new GameObject("ScoreValue", typeof(RectTransform), typeof(TextMeshProUGUI));
            valObj.transform.SetParent(container.transform, false);
            RectTransform valRt = valObj.GetComponent<RectTransform>();
            valRt.anchoredPosition = new Vector2(0, -20);
            valRt.sizeDelta = new Vector2(800, 110);

            TextMeshProUGUI valTMP = valObj.GetComponent<TextMeshProUGUI>();
            valTMP.alignment = TextAlignmentOptions.Center;
            valTMP.fontSize = 86;
            valTMP.fontStyle = FontStyles.Bold;
            valTMP.color = Color.white;
            valTMP.text = "0";

            return valTMP;
        }

        private static JuicyButton CreateTactileButton(Transform parent)
        {
            Transform existing = parent.Find("JuicyTactileButton");
            if (existing != null)
            {
                return existing.GetComponent<JuicyButton>();
            }

            GameObject btnRoot = new GameObject("JuicyTactileButton", typeof(RectTransform));
            btnRoot.transform.SetParent(parent, false);

            RectTransform rootRt = btnRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 0.44f);
            rootRt.anchorMax = new Vector2(0.5f, 0.44f);
            rootRt.sizeDelta = new Vector2(340, 340);

            // 1. Button Shadow / Base
            GameObject shadowObj = new GameObject("ButtonShadow", typeof(RectTransform), typeof(Image));
            shadowObj.transform.SetParent(btnRoot.transform, false);
            RectTransform shadowRt = shadowObj.GetComponent<RectTransform>();
            shadowRt.sizeDelta = new Vector2(340, 340);
            shadowRt.anchoredPosition = new Vector2(0, -14);
            Image shadowImg = shadowObj.GetComponent<Image>();
            shadowImg.color = new Color(0.04f, 0.42f, 0.46f, 1f); // Deep shadow teal
            shadowImg.raycastTarget = false;

            // 2. Button Body (Depressible Front)
            GameObject bodyObj = new GameObject("ButtonBody", typeof(RectTransform), typeof(Image));
            bodyObj.transform.SetParent(btnRoot.transform, false);
            RectTransform bodyRt = bodyObj.GetComponent<RectTransform>();
            bodyRt.sizeDelta = new Vector2(340, 340);
            bodyRt.anchoredPosition = Vector2.zero;
            Image bodyImg = bodyObj.GetComponent<Image>();
            bodyImg.color = new Color(0.12f, 0.82f, 0.74f, 1f); // Vibrant tactile turquoise
            bodyImg.raycastTarget = true;

            // 3. Inner Bevel Highlight
            GameObject highlightObj = new GameObject("HighlightRing", typeof(RectTransform), typeof(Image));
            highlightObj.transform.SetParent(bodyObj.transform, false);
            RectTransform hlRt = highlightObj.GetComponent<RectTransform>();
            hlRt.sizeDelta = new Vector2(300, 300);
            Image hlImg = highlightObj.GetComponent<Image>();
            hlImg.color = new Color(1f, 1f, 1f, 0.15f);
            hlImg.raycastTarget = false;

            // 4. Center Label "TAP!"
            GameObject labelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObj.transform.SetParent(bodyObj.transform, false);
            RectTransform lblRt = labelObj.GetComponent<RectTransform>();
            lblRt.sizeDelta = new Vector2(280, 100);
            TextMeshProUGUI lblTMP = labelObj.GetComponent<TextMeshProUGUI>();
            lblTMP.alignment = TextAlignmentOptions.Center;
            lblTMP.fontSize = 58;
            lblTMP.fontStyle = FontStyles.Bold;
            lblTMP.color = Color.white;
            lblTMP.text = "TAP!";
            lblTMP.raycastTarget = false;

            // Add JuicyButton component to the clickable body
            JuicyButton jb = bodyObj.AddComponent<JuicyButton>();

            // Assign serialized fields
            SerializedObject jbSO = new SerializedObject(jb);
            jbSO.FindProperty("buttonBody").objectReferenceValue = bodyRt;
            jbSO.FindProperty("buttonShadow").objectReferenceValue = shadowRt;
            jbSO.FindProperty("buttonGraphic").objectReferenceValue = bodyImg;
            jbSO.ApplyModifiedProperties();

            return jb;
        }
    }
}
#endif

