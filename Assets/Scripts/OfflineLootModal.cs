using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Tactile "WELCOME BACK!" confirmation modal for claiming accumulated offline earnings.
    /// Self-constructs its rounded-rect layout on demand, springs in with harmonic physics,
    /// themes to the active SkinPreset, and requires a deliberate tap on CLAIM to dismiss.
    /// </summary>
    public class OfflineLootModal : MonoBehaviour
    {
        public static OfflineLootModal Instance { get; private set; }

        private CanvasGroup canvasGroup;
        private RectTransform panelTransform;
        private Image panelBackground;
        private Image panelBorder;
        private TextMeshProUGUI headerText;
        private TextMeshProUGUI durationText;
        private TextMeshProUGUI amountText;
        private TextMeshProUGUI subtitleText;
        private JuicyButton claimButton;
        private RectTransform claimButtonRect;
        private TextMeshProUGUI claimButtonLabel;

        private Texture2D bodyTex;
        private Texture2D borderTex;
        private Sprite roundedBodySprite;
        private Sprite roundedBorderSprite;

        private Action onClaimCallback;
        private bool isOpen;
        private bool isSettled;
        private float currentScale = 0.84f;
        private float scaleVelocity;

        private readonly char[] amountBuffer = new char[48];

        private const float SpringStiffness = 380f;
        private const float SpringDamping = 18f;
        private const float SettleEpsilon = 0.0005f;

        public static OfflineLootModal GetOrCreate()
        {
            if (Instance != null) return Instance;

            Transform parent = null;
            GameObject safeArea = GameObject.Find("SafeAreaContainer");
            if (safeArea != null)
            {
                parent = safeArea.transform;
            }
            else
            {
                Canvas rootCanvas = FindAnyObjectByType<Canvas>();
                if (rootCanvas != null) parent = rootCanvas.transform;
            }

            GameObject modalObj = new GameObject(
                "OfflineLootModal",
                typeof(RectTransform),
                typeof(CanvasGroup),
                typeof(Image),
                typeof(OfflineLootModal)
            );
            if (parent != null)
            {
                modalObj.transform.SetParent(parent, false);
                modalObj.transform.SetAsLastSibling();
            }

            return modalObj.GetComponent<OfflineLootModal>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            EnsureRuntimeLayout();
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
            if (bodyTex != null) Destroy(bodyTex);
            if (borderTex != null) Destroy(borderTex);
        }

        private void HandleSkinApplied(SkinPreset preset, bool userInitiated)
        {
            if (preset != null) ApplyTheme(preset);
        }

        private void ApplyTheme(SkinPreset preset)
        {
            if (panelBackground != null)
            {
                panelBackground.color = new Color(preset.surface.r, preset.surface.g, preset.surface.b, 0.98f);
            }
            if (panelBorder != null)
            {
                panelBorder.color = preset.secondary;
            }
            if (headerText != null)
            {
                headerText.color = preset.primary;
            }
            if (durationText != null)
            {
                durationText.color = preset.textSecondary;
            }
            if (amountText != null)
            {
                amountText.color = preset.secondary;
            }
            if (claimButton != null)
            {
                claimButton.SetNormalColor(preset.unlockBody);
                claimButton.SetPressedColor(preset.unlockPressed);
                claimButton.SetShadowColor(preset.unlockShadow);
            }
        }

        public void Show(double goldEarned, double elapsedSeconds, bool wasCapped, Action onClaim)
        {
            EnsureRuntimeLayout();
            onClaimCallback = onClaim;

            if (SkinManager.Instance != null && SkinManager.Instance.ActivePreset != null)
            {
                ApplyTheme(SkinManager.Instance.ActivePreset);
            }

            SetDurationLabel(elapsedSeconds, wasCapped);
            SetAmountLabel(goldEarned);

            transform.SetAsLastSibling();
            isOpen = true;
            isSettled = false;
            currentScale = 0.84f;
            scaleVelocity = 4.2f;

            if (panelTransform != null)
            {
                panelTransform.localScale = new Vector3(currentScale, currentScale, 1f);
            }

            gameObject.SetActive(true);
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.blocksRaycasts = true;
                canvasGroup.interactable = true;
            }
        }

        public void HideImmediate()
        {
            isOpen = false;
            isSettled = true;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!isOpen || isSettled || panelTransform == null) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            float disp = currentScale - 1f;
            float force = -SpringStiffness * disp - SpringDamping * scaleVelocity;
            scaleVelocity += force * dt;
            currentScale += scaleVelocity * dt;

            if (Mathf.Abs(disp) < SettleEpsilon && Mathf.Abs(scaleVelocity) < SettleEpsilon)
            {
                currentScale = 1f;
                scaleVelocity = 0f;
                isSettled = true;
            }

            panelTransform.localScale = new Vector3(currentScale, currentScale, 1f);
        }

        private void OnClaimClicked()
        {
            if (!isOpen) return;

            Vector3 burstPos = claimButtonRect != null ? claimButtonRect.position : new Vector3(Screen.width * 0.5f, Screen.height * 0.45f, 0f);
            Action cb = onClaimCallback;
            onClaimCallback = null;
            HideImmediate();

            JuicyAudioManager.Instance?.PlayGoldenHarvest();
            MobileHaptics.TriggerHeavyImpact();
            JuicyParticleController.Instance?.PlayBurst(burstPos);

            cb?.Invoke();
        }

        private void SetDurationLabel(double elapsedSeconds, bool wasCapped)
        {
            if (durationText == null) return;

            int totalSec = Mathf.Max(1, (int)Math.Floor(elapsedSeconds));
            int hours = totalSec / 3600;
            int mins = (totalSec % 3600) / 60;
            int secs = totalSec % 60;

            if (wasCapped)
            {
                durationText.SetText("AWAY FOR {0:0}H {1:0}M \u00B7 MAX", (float)hours, (float)mins);
            }
            else if (hours > 0)
            {
                durationText.SetText("AWAY FOR {0:0}H {1:0}M", (float)hours, (float)mins);
            }
            else if (mins > 0)
            {
                durationText.SetText("AWAY FOR {0:0}M {1:0}S", (float)mins, (float)secs);
            }
            else
            {
                durationText.SetText("AWAY FOR {0:0}S", (float)secs);
            }
        }

        private void SetAmountLabel(double goldEarned)
        {
            if (amountText == null) return;

            var formatted = IdleNumberFormatter.FormatShared(goldEarned);
            int idx = 0;
            amountBuffer[idx++] = '+';
            int copyLen = Math.Min(formatted.length, amountBuffer.Length - 6);
            Array.Copy(formatted.buffer, 0, amountBuffer, idx, copyLen);
            idx += copyLen;
            amountBuffer[idx++] = ' ';
            amountBuffer[idx++] = 'G';
            amountBuffer[idx++] = 'O';
            amountBuffer[idx++] = 'L';
            amountBuffer[idx++] = 'D';

            amountText.SetCharArray(amountBuffer, 0, idx);
        }

        private void EnsureRuntimeLayout()
        {
            if (panelTransform != null) return;

            roundedBodySprite = ProceduralUiSprites.CreateRoundedRect(64, 20f, 0f, out bodyTex);
            roundedBorderSprite = ProceduralUiSprites.CreateRoundedRect(64, 20f, 3f, out borderTex);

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
            backdrop.color = new Color(0.03f, 0.05f, 0.08f, 0.86f);
            backdrop.raycastTarget = true;

            // Main modal card
            GameObject panelObj = new GameObject("OfflineLootPanel", typeof(RectTransform), typeof(Image));
            panelObj.transform.SetParent(transform, false);
            panelTransform = panelObj.GetComponent<RectTransform>();
            panelTransform.anchoredPosition = Vector2.zero;
            panelTransform.sizeDelta = new Vector2(760f, 520f);
            panelBackground = panelObj.GetComponent<Image>();
            panelBackground.sprite = roundedBodySprite;
            panelBackground.type = Image.Type.Sliced;
            panelBackground.color = new Color(0.10f, 0.13f, 0.18f, 0.98f);

            // Accent border
            GameObject borderObj = new GameObject("Border", typeof(RectTransform), typeof(Image));
            borderObj.transform.SetParent(panelTransform, false);
            RectTransform borderRt = borderObj.GetComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.sizeDelta = Vector2.zero;
            panelBorder = borderObj.GetComponent<Image>();
            panelBorder.sprite = roundedBorderSprite;
            panelBorder.type = Image.Type.Sliced;
            panelBorder.color = new Color(1f, 0.85f, 0.25f, 1f);
            panelBorder.raycastTarget = false;

            headerText = CreateLabel(panelTransform, "Header", new Vector2(0f, 178f), new Vector2(680f, 56f), 34f, new Color(0.25f, 0.85f, 0.75f, 1f), 6f);
            headerText.SetText("WELCOME BACK!");

            durationText = CreateLabel(panelTransform, "Duration", new Vector2(0f, 118f), new Vector2(680f, 38f), 22f, new Color(0.72f, 0.78f, 0.86f, 1f), 3f);

            amountText = CreateLabel(panelTransform, "Amount", new Vector2(0f, 22f), new Vector2(680f, 96f), 60f, new Color(1f, 0.85f, 0.25f, 1f), 2f);

            subtitleText = CreateLabel(panelTransform, "Subtitle", new Vector2(0f, -52f), new Vector2(660f, 36f), 18f, new Color(0.58f, 0.66f, 0.76f, 0.95f), 2f);
            subtitleText.SetText("PASSIVE CARDS EARNED WHILE AWAY");

            // Tactile CLAIM button
            GameObject btnObj = new GameObject("ClaimButton", typeof(RectTransform), typeof(Image), typeof(JuicyButton));
            btnObj.transform.SetParent(panelTransform, false);
            claimButtonRect = btnObj.GetComponent<RectTransform>();
            claimButtonRect.anchoredPosition = new Vector2(0f, -156f);
            claimButtonRect.sizeDelta = new Vector2(460f, 96f);

            Image btnBg = btnObj.GetComponent<Image>();
            btnBg.sprite = roundedBodySprite;
            btnBg.type = Image.Type.Sliced;
            btnBg.color = new Color(0.25f, 0.85f, 0.75f, 1f);

            claimButton = btnObj.GetComponent<JuicyButton>();
            claimButton.SetNormalColor(new Color(0.25f, 0.85f, 0.75f, 1f));
            claimButton.SetPressedColor(new Color(0.40f, 0.92f, 0.83f, 1f));
            claimButton.SetShadowColor(new Color(0.06f, 0.24f, 0.21f, 1f));
            claimButton.OnClick.RemoveAllListeners();
            claimButton.OnClick.AddListener(OnClaimClicked);

            claimButtonLabel = CreateLabel(claimButtonRect, "ClaimLabel", Vector2.zero, new Vector2(420f, 70f), 32f, new Color(0.06f, 0.08f, 0.11f, 1f), 5f);
            claimButtonLabel.SetText("CLAIM");
        }

        private static TextMeshProUGUI CreateLabel(Transform parent, string name, Vector2 pos, Vector2 size, float fontSize, Color color, float tracking)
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
            tmp.characterSpacing = tracking;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
