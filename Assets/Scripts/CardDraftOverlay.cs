using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Non-blocking 3-card Draft modal for Tab 3.
    /// Shown when unlocking a new card slot or rerolling a focused slot from the 8-card pool.
    /// Syncs chrome and card visuals with the active SkinPreset.
    /// </summary>
    public class CardDraftOverlay : MonoBehaviour
    {
        public static CardDraftOverlay Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform panelTransform;
        [SerializeField] private TextMeshProUGUI headerText;
        [SerializeField] private JuicyButton[] optionButtons = new JuicyButton[3];
        [SerializeField] private TextMeshProUGUI[] optionRarityTexts = new TextMeshProUGUI[3];
        [SerializeField] private TextMeshProUGUI[] optionTitleTexts = new TextMeshProUGUI[3];
        [SerializeField] private TextMeshProUGUI[] optionStatTexts = new TextMeshProUGUI[3];
        [SerializeField] private Image[] optionBorders = new Image[3];

        private Image panelBgImage;
        private Image panelBorderImage;
        private Image headerBandImage;
        private Image headerDividerImage;
        private TextMeshProUGUI pickCounterText;
        private readonly Image[] optionBgImages = new Image[3];
        private readonly Image[] optionAccentBars = new Image[3];
        private readonly Image[] optionStatPanels = new Image[3];
        private readonly TextMeshProUGUI[] optionPickHints = new TextMeshProUGUI[3];

        private readonly CardDefinition[] currentOptions = new CardDefinition[3];
        private int optionCount = 0;
        private Action<CardDefinition> onCardChosen;
        private bool isOpen = false;

        private float currentScale = 0.85f;
        private float scaleVelocity = 0f;
        private const float SpringStiffness = 380f;
        private const float SpringDamping = 20f;

        private Texture2D bodyTex;
        private Texture2D borderTex;
        private Texture2D pillTex;
        private Sprite cardBodySprite;
        private Sprite cardBorderSprite;
        private Sprite pillSprite;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (canvasGroup == null)
            {
                EnsureRuntimeLayout();
            }

            WireOptionButtons();
            HideImmediate();
        }

        private void OnEnable()
        {
            SkinManager.SkinApplied += HandleSkinApplied;
            if (SkinManager.Instance != null && SkinManager.Instance.ActivePreset != null)
            {
                ApplyTheme(SkinManager.Instance.ActivePreset);
            }
        }

        private void OnDisable()
        {
            SkinManager.SkinApplied -= HandleSkinApplied;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (cardBodySprite != null) Destroy(cardBodySprite);
            if (cardBorderSprite != null) Destroy(cardBorderSprite);
            if (pillSprite != null) Destroy(pillSprite);
            if (bodyTex != null) Destroy(bodyTex);
            if (borderTex != null) Destroy(borderTex);
            if (pillTex != null) Destroy(pillTex);
        }

        private void Update()
        {
            if (!isOpen || panelTransform == null) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            float disp = currentScale - 1f;
            float force = -SpringStiffness * disp - SpringDamping * scaleVelocity;
            scaleVelocity += force * dt;
            currentScale += scaleVelocity * dt;
            panelTransform.localScale = new Vector3(currentScale, currentScale, 1f);
        }

        public void OpenDraft(string promptTitle, string excludeCardId, Action<CardDefinition> callback)
        {
            if (canvasGroup == null)
            {
                EnsureRuntimeLayout();
                WireOptionButtons();
            }

            if (SkinManager.Instance != null && SkinManager.Instance.ActivePreset != null)
            {
                ApplyTheme(SkinManager.Instance.ActivePreset);
            }

            onCardChosen = callback;
            optionCount = CardPoolCatalog.RollDraftOptions(currentOptions, excludeCardId);

            if (headerText != null)
            {
                headerText.SetText(promptTitle);
            }

            for (int i = 0; i < 3; i++)
            {
                bool active = i < optionCount;
                if (optionButtons[i] != null)
                {
                    optionButtons[i].gameObject.SetActive(active);
                }

                if (!active) continue;

                CardDefinition def = currentOptions[i];
                if (optionAccentBars[i] != null)
                {
                    optionAccentBars[i].color = def.accentColor;
                }
                if (optionRarityTexts[i] != null)
                {
                    optionRarityTexts[i].SetText(CardPoolCatalog.GetRarityLabel(def.rarity));
                    optionRarityTexts[i].color = def.accentColor;
                }
                if (optionTitleTexts[i] != null)
                {
                    optionTitleTexts[i].SetText(def.title);
                }
                if (optionStatTexts[i] != null)
                {
                    optionStatTexts[i].SetText(def.statFormat, def.EvaluateValue(1));
                }
                if (optionBorders[i] != null)
                {
                    optionBorders[i].color = def.accentColor;
                }
            }

            isOpen = true;
            gameObject.SetActive(true);
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.blocksRaycasts = true;
                canvasGroup.interactable = true;
            }

            currentScale = 0.86f;
            scaleVelocity = 3.5f;
            if (panelTransform != null)
            {
                panelTransform.localScale = new Vector3(currentScale, currentScale, 1f);
            }
        }

        public void HideImmediate()
        {
            isOpen = false;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }
            gameObject.SetActive(false);
        }

        private void HandleSkinApplied(SkinPreset preset, bool userInitiated)
        {
            ApplyTheme(preset);
        }

        private void ApplyTheme(SkinPreset preset)
        {
            if (preset == null) return;

            if (panelBgImage != null) panelBgImage.color = preset.surface;
            if (panelBorderImage != null) panelBorderImage.color = new Color(preset.primary.r, preset.primary.g, preset.primary.b, 0.45f);
            if (headerBandImage != null) headerBandImage.color = Color.Lerp(preset.surface, preset.pill, 0.65f);
            if (headerDividerImage != null) headerDividerImage.color = new Color(preset.primary.r, preset.primary.g, preset.primary.b, 0.25f);
            if (headerText != null) headerText.color = preset.textPrimary;
            if (pickCounterText != null) pickCounterText.color = preset.primary;

            Color cardNormal = preset.cardBackground;
            Color cardPressed = Color.Lerp(preset.cardBackground, preset.pill, 0.75f);

            for (int i = 0; i < 3; i++)
            {
                if (optionBgImages[i] != null) optionBgImages[i].color = cardNormal;
                if (optionButtons[i] != null)
                {
                    optionButtons[i].SetNormalColor(cardNormal);
                    optionButtons[i].SetPressedColor(cardPressed);
                }
                if (optionTitleTexts[i] != null) optionTitleTexts[i].color = preset.textPrimary;
                if (optionStatPanels[i] != null) optionStatPanels[i].color = preset.pill;
                if (optionStatTexts[i] != null) optionStatTexts[i].color = preset.textSecondary;
                if (optionPickHints[i] != null) optionPickHints[i].color = preset.primary;
            }
        }

        private void OnOptionClicked(int index)
        {
            if (!isOpen || index < 0 || index >= optionCount) return;

            CardDefinition chosen = currentOptions[index];
            Action<CardDefinition> cb = onCardChosen;
            onCardChosen = null;
            HideImmediate();

            JuicyAudioManager.Instance?.PlaySlotUnlock();
            MobileHaptics.TriggerMediumImpact();
            cb?.Invoke(chosen);
        }

        private void WireOptionButtons()
        {
            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (optionButtons[i] == null) continue;
                int capturedIndex = i;
                optionButtons[i].OnClick.RemoveAllListeners();
                optionButtons[i].OnClick.AddListener(() => OnOptionClicked(capturedIndex));
            }
        }

        private void EnsureRuntimeLayout()
        {
            cardBodySprite = ProceduralUiSprites.CreateRoundedRect(64, 18f, 0f, out bodyTex);
            cardBorderSprite = ProceduralUiSprites.CreateRoundedRect(64, 18f, 3f, out borderTex);
            pillSprite = ProceduralUiSprites.CreateRoundedRect(64, 10f, 0f, out pillTex);

            RectTransform rootRt = GetComponent<RectTransform>();
            if (rootRt == null) rootRt = gameObject.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

            Image backdrop = GetComponent<Image>();
            if (backdrop == null) backdrop = gameObject.AddComponent<Image>();
            backdrop.color = new Color(0.02f, 0.03f, 0.05f, 0.80f);

            GameObject panelObj = new GameObject("DraftPanel", typeof(RectTransform), typeof(Image), typeof(Mask));
            panelObj.transform.SetParent(transform, false);
            panelTransform = panelObj.GetComponent<RectTransform>();
            panelTransform.anchoredPosition = Vector2.zero;
            panelTransform.sizeDelta = new Vector2(920f, 520f);
            panelBgImage = panelObj.GetComponent<Image>();
            panelBgImage.sprite = cardBodySprite;
            panelBgImage.type = Image.Type.Sliced;
            panelBgImage.color = new Color(0.10f, 0.13f, 0.18f, 0.98f);
            panelBgImage.raycastTarget = true;
            panelObj.GetComponent<Mask>().showMaskGraphic = true;

            // Header Band
            GameObject bandObj = new GameObject("HeaderBand", typeof(RectTransform), typeof(Image));
            bandObj.transform.SetParent(panelTransform, false);
            RectTransform bandRt = bandObj.GetComponent<RectTransform>();
            bandRt.anchorMin = new Vector2(0f, 1f);
            bandRt.anchorMax = new Vector2(1f, 1f);
            bandRt.pivot = new Vector2(0.5f, 1f);
            bandRt.anchoredPosition = Vector2.zero;
            bandRt.sizeDelta = new Vector2(0f, 64f);
            headerBandImage = bandObj.GetComponent<Image>();
            headerBandImage.color = new Color(0.12f, 0.16f, 0.22f, 0.96f);
            headerBandImage.raycastTarget = false;

            // Header Divider
            GameObject divObj = new GameObject("HeaderDivider", typeof(RectTransform), typeof(Image));
            divObj.transform.SetParent(panelTransform, false);
            RectTransform divRt = divObj.GetComponent<RectTransform>();
            divRt.anchorMin = new Vector2(0f, 1f);
            divRt.anchorMax = new Vector2(1f, 1f);
            divRt.offsetMin = new Vector2(0f, -66f);
            divRt.offsetMax = new Vector2(0f, -64f);
            headerDividerImage = divObj.GetComponent<Image>();
            headerDividerImage.color = new Color(0.25f, 0.85f, 0.75f, 0.28f);
            headerDividerImage.raycastTarget = false;

            // Header Title (Left)
            GameObject headerObj = new GameObject("DraftHeader", typeof(RectTransform), typeof(TextMeshProUGUI));
            headerObj.transform.SetParent(bandRt, false);
            RectTransform headerRt = headerObj.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0f, 0f);
            headerRt.anchorMax = new Vector2(0.75f, 1f);
            headerRt.offsetMin = new Vector2(28f, 0f);
            headerRt.offsetMax = Vector2.zero;
            headerText = headerObj.GetComponent<TextMeshProUGUI>();
            headerText.alignment = TextAlignmentOptions.Left;
            headerText.fontSize = 24f;
            headerText.enableAutoSizing = true;
            headerText.fontSizeMin = 16f;
            headerText.fontSizeMax = 24f;
            headerText.textWrappingMode = TextWrappingModes.NoWrap;
            headerText.fontStyle = FontStyles.Bold;
            headerText.characterSpacing = 3f;
            headerText.color = Color.white;
            headerText.raycastTarget = false;

            // Pick 1 of 3 Badge (Right)
            GameObject pickObj = new GameObject("PickCounter", typeof(RectTransform), typeof(TextMeshProUGUI));
            pickObj.transform.SetParent(bandRt, false);
            RectTransform pickRt = pickObj.GetComponent<RectTransform>();
            pickRt.anchorMin = new Vector2(0.75f, 0f);
            pickRt.anchorMax = new Vector2(1f, 1f);
            pickRt.offsetMin = Vector2.zero;
            pickRt.offsetMax = new Vector2(-28f, 0f);
            pickCounterText = pickObj.GetComponent<TextMeshProUGUI>();
            pickCounterText.alignment = TextAlignmentOptions.Right;
            pickCounterText.fontSize = 20f;
            pickCounterText.fontStyle = FontStyles.Bold;
            pickCounterText.characterSpacing = 2f;
            pickCounterText.color = new Color(0.25f, 0.85f, 0.75f, 1f);
            pickCounterText.raycastTarget = false;
            pickCounterText.SetText("PICK 1 OF 3");

            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 285f;
                GameObject cardObj = new GameObject($"DraftOption_{i}", typeof(RectTransform), typeof(Image), typeof(Mask), typeof(JuicyButton));
                cardObj.transform.SetParent(panelTransform, false);
                RectTransform cardRt = cardObj.GetComponent<RectTransform>();
                cardRt.anchoredPosition = new Vector2(x, -34f);
                cardRt.sizeDelta = new Vector2(260f, 360f);

                Image cardBg = cardObj.GetComponent<Image>();
                cardBg.sprite = cardBodySprite;
                cardBg.type = Image.Type.Sliced;
                cardBg.color = new Color(0.12f, 0.16f, 0.23f, 1f);
                optionBgImages[i] = cardBg;
                cardObj.GetComponent<Mask>().showMaskGraphic = true;

                JuicyButton btn = cardObj.GetComponent<JuicyButton>();
                btn.SetNormalColor(new Color(0.12f, 0.16f, 0.23f, 1f));
                btn.SetPressedColor(new Color(0.18f, 0.24f, 0.34f, 1f));
                optionButtons[i] = btn;

                // Top Rarity Accent Bar
                GameObject accentObj = new GameObject("RarityAccentBar", typeof(RectTransform), typeof(Image));
                accentObj.transform.SetParent(cardRt, false);
                RectTransform accentRt = accentObj.GetComponent<RectTransform>();
                accentRt.anchorMin = new Vector2(0f, 1f);
                accentRt.anchorMax = new Vector2(1f, 1f);
                accentRt.pivot = new Vector2(0.5f, 1f);
                accentRt.anchoredPosition = Vector2.zero;
                accentRt.sizeDelta = new Vector2(0f, 10f);
                Image accentImg = accentObj.GetComponent<Image>();
                accentImg.raycastTarget = false;
                optionAccentBars[i] = accentImg;

                optionRarityTexts[i] = CreateLabel(cardRt, "Rarity", new Vector2(0f, 134f), new Vector2(224f, 32f), 17f, Color.cyan);
                optionRarityTexts[i].characterSpacing = 3f;

                optionTitleTexts[i] = CreateLabel(cardRt, "Title", new Vector2(0f, 64f), new Vector2(230f, 74f), 25f, Color.white);
                optionTitleTexts[i].enableAutoSizing = true;
                optionTitleTexts[i].fontSizeMin = 18f;
                optionTitleTexts[i].fontSizeMax = 25f;

                // Recessed Stat Panel
                GameObject statPanelObj = new GameObject("StatPanel", typeof(RectTransform), typeof(Image));
                statPanelObj.transform.SetParent(cardRt, false);
                RectTransform statPanelRt = statPanelObj.GetComponent<RectTransform>();
                statPanelRt.anchoredPosition = new Vector2(0f, -38f);
                statPanelRt.sizeDelta = new Vector2(226f, 96f);
                Image statPanelImg = statPanelObj.GetComponent<Image>();
                statPanelImg.sprite = pillSprite;
                statPanelImg.type = Image.Type.Sliced;
                statPanelImg.color = new Color(0.14f, 0.19f, 0.26f, 0.92f);
                statPanelImg.raycastTarget = false;
                optionStatPanels[i] = statPanelImg;

                optionStatTexts[i] = CreateLabel(statPanelRt, "Stat", Vector2.zero, new Vector2(204f, 80f), 19f, new Color(0.80f, 0.86f, 0.94f, 1f));
                optionStatTexts[i].enableAutoSizing = true;
                optionStatTexts[i].fontSizeMin = 14f;
                optionStatTexts[i].fontSizeMax = 19f;

                TextMeshProUGUI pickHint = CreateLabel(cardRt, "PickHint", new Vector2(0f, -134f), new Vector2(210f, 32f), 16f, new Color(0.25f, 0.85f, 0.75f, 1f));
                pickHint.characterSpacing = 2.5f;
                pickHint.SetText("TAP TO DRAFT");
                optionPickHints[i] = pickHint;

                GameObject borderObj = new GameObject("Border", typeof(RectTransform), typeof(Image));
                borderObj.transform.SetParent(cardRt, false);
                RectTransform borderRt = borderObj.GetComponent<RectTransform>();
                borderRt.anchorMin = Vector2.zero;
                borderRt.anchorMax = Vector2.one;
                borderRt.sizeDelta = Vector2.zero;
                Image borderImg = borderObj.GetComponent<Image>();
                borderImg.sprite = cardBorderSprite;
                borderImg.type = Image.Type.Sliced;
                borderImg.raycastTarget = false;
                borderObj.transform.SetAsLastSibling();
                optionBorders[i] = borderImg;
            }

            // Outer rounded border on DraftPanel
            GameObject panelBorderObj = new GameObject("PanelBorder", typeof(RectTransform), typeof(Image));
            panelBorderObj.transform.SetParent(panelTransform, false);
            RectTransform panelBorderRt = panelBorderObj.GetComponent<RectTransform>();
            panelBorderRt.anchorMin = Vector2.zero;
            panelBorderRt.anchorMax = Vector2.one;
            panelBorderRt.sizeDelta = Vector2.zero;
            panelBorderImage = panelBorderObj.GetComponent<Image>();
            panelBorderImage.sprite = cardBorderSprite;
            panelBorderImage.type = Image.Type.Sliced;
            panelBorderImage.color = new Color(0.25f, 0.85f, 0.75f, 0.45f);
            panelBorderImage.raycastTarget = false;
            panelBorderObj.transform.SetAsLastSibling();

            if (SkinManager.Instance != null && SkinManager.Instance.ActivePreset != null)
            {
                ApplyTheme(SkinManager.Instance.ActivePreset);
            }
        }

        private static TextMeshProUGUI CreateLabel(Transform parent, string name, Vector2 pos, Vector2 size, float fontSize, Color color)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
