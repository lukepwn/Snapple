using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Individual card element in the player's hand deck.
    /// Utilizes zero-allocation damped harmonic oscillator springs for smooth position,
    /// rotation, and elevation scaling transitions, with full touch drag/swipe support,
    /// tactile squash-and-stretch, and zero-GC sleep state.
    /// </summary>
    public class HandCardUI : MonoBehaviour,
        IPointerClickHandler,
        IPointerDownHandler,
        IPointerUpHandler
    {
        [Header("UI References")]
        [SerializeField] private RectTransform rectTransform;
        [SerializeField] private Image cardBorder;
        [SerializeField] private Image rarityAccentBar;
        [SerializeField] private Image statPanelBg;
        [SerializeField] private Image statusPillBg;
        [SerializeField] private TextMeshProUGUI slotNumberText;
        [SerializeField] private TextMeshProUGUI cardTitleText;
        [SerializeField] private TextMeshProUGUI cardDescText;
        [SerializeField] private TextMeshProUGUI statusText;

        [Header("Spring Physics")]
        [SerializeField] private float springStiffness = 340f;
        [SerializeField] private float springDamping = 18f;

        private Action<HandCardUI> onClickCallback;
        private int slotIndex = 0;

        // Position oscillator
        private Vector2 targetPosition = Vector2.zero;
        private Vector2 currentPosition = Vector2.zero;
        private Vector2 posVelocity = Vector2.zero;

        // Rotation oscillator (Z angle)
        private float targetRotationZ = 0f;
        private float currentRotationZ = 0f;
        private float rotVelocity = 0f;

        // Scale oscillator
        private Vector3 targetBaseScale = Vector3.one;
        private Vector3 targetScale = Vector3.one;
        private Vector3 currentScale = Vector3.one;
        private Vector3 scaleVelocity = Vector3.zero;

        // Interaction state
        private bool isPressed = false;
        private bool isSleeping = false;

        private Color focusedBorderColor = new Color(1f, 0.85f, 0.25f, 1f);
        private Color unfocusedBorderColor = new Color(0.20f, 0.25f, 0.33f, 1f);
        private Color slotTagColor = new Color(0.25f, 0.85f, 0.75f, 1f);
        private Color cardBgColor = new Color(0.10f, 0.13f, 0.18f, 0.98f);
        private Color pillBgColor = new Color(0.12f, 0.16f, 0.22f, 0.92f);
        private Color passiveTextColor = new Color(0.72f, 0.78f, 0.86f, 1f);
        private Color focusedPillTextColor = new Color(0.08f, 0.08f, 0.10f, 1f);
        private bool isCurrentlyFocused = false;
        private bool hasRarityColor = false;
        private Color rarityColor = Color.white;

        private const float SettleEpsilonPos = 0.001f;
        private const float SettleEpsilonRot = 0.01f;
        private const float SettleEpsilonScale = 0.0001f;

        private void Awake()
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            currentPosition = rectTransform != null ? rectTransform.anchoredPosition : Vector2.zero;
            currentRotationZ = rectTransform != null ? rectTransform.localEulerAngles.z : 0f;
            currentScale = rectTransform != null ? rectTransform.localScale : Vector3.one;
            targetPosition = currentPosition;
            targetRotationZ = currentRotationZ;
            targetBaseScale = currentScale;
            targetScale = currentScale;
        }

        public void SetReferences(RectTransform rt, Image border, TextMeshProUGUI slot, TextMeshProUGUI title, TextMeshProUGUI desc, TextMeshProUGUI status, Image accentBar = null, Image statBg = null, Image statusBg = null)
        {
            rectTransform = rt;
            cardBorder = border;
            rarityAccentBar = accentBar;
            statPanelBg = statBg;
            statusPillBg = statusBg;
            slotNumberText = slot;
            cardTitleText = title;
            cardDescText = desc;
            statusText = status;
        }

        public void Initialize(int index, Action<HandCardUI> onClick)
        {
            slotIndex = index;
            onClickCallback = onClick;

            if (slotNumberText != null)
            {
                slotNumberText.SetText("SLOT #{0}", slotIndex + 1);
            }

            if (cardTitleText != null)
            {
                cardTitleText.SetText("Card Slot #{0}", slotIndex + 1);
            }

            if (cardDescText != null)
            {
                cardDescText.SetText("Passive perk slot.");
            }
        }

        public void BindCardData(CardDefinition def, int level, bool isFocused)
        {
            isCurrentlyFocused = isFocused;
            hasRarityColor = true;
            rarityColor = def.accentColor;

            if (rarityAccentBar != null)
            {
                rarityAccentBar.color = rarityColor;
            }

            if (slotNumberText != null)
            {
                slotNumberText.SetText(CardPoolCatalog.GetLevelRarityFormat(def.rarity), level);
                slotNumberText.color = rarityColor;
            }

            if (cardTitleText != null)
            {
                cardTitleText.SetText(def.title);
            }

            if (cardDescText != null)
            {
                float effectiveVal = def.EvaluateValue(level) * (isFocused ? 2f : 1f);
                cardDescText.SetText(def.statFormat, effectiveVal);
            }

            ApplyStatusVisual(isFocused);
        }

        public void SetThemeColors(Color focusedBorder, Color unfocusedBorder, Color slotTag, Color cardBg)
        {
            SetThemeColors(focusedBorder, unfocusedBorder, slotTag, cardBg, Color.white, new Color(0.72f, 0.78f, 0.86f, 1f), pillBgColor, focusedPillTextColor);
        }

        public void SetThemeColors(Color focusedBorder, Color unfocusedBorder, Color slotTag, Color cardBg, Color titleColor, Color descColor)
        {
            SetThemeColors(focusedBorder, unfocusedBorder, slotTag, cardBg, titleColor, descColor, pillBgColor, focusedPillTextColor);
        }

        public void SetThemeColors(Color focusedBorder, Color unfocusedBorder, Color slotTag, Color cardBg, Color titleColor, Color descColor, Color pillBg, Color focusedPillText)
        {
            focusedBorderColor = focusedBorder;
            unfocusedBorderColor = unfocusedBorder;
            slotTagColor = slotTag;
            cardBgColor = cardBg;
            pillBgColor = pillBg;
            passiveTextColor = descColor;
            focusedPillTextColor = focusedPillText;

            Image bg = GetComponent<Image>();
            if (bg != null) bg.color = cardBgColor;

            if (rarityAccentBar != null) rarityAccentBar.color = hasRarityColor ? rarityColor : slotTagColor;
            if (statPanelBg != null) statPanelBg.color = pillBgColor;
            if (slotNumberText != null) slotNumberText.color = hasRarityColor ? rarityColor : slotTagColor;
            if (cardBorder != null) cardBorder.color = isCurrentlyFocused ? focusedBorderColor : unfocusedBorderColor;
            if (cardTitleText != null) cardTitleText.color = titleColor;
            if (cardDescText != null) cardDescText.color = descColor;

            ApplyStatusVisual(isCurrentlyFocused);
        }

        private void ApplyStatusVisual(bool isFocused)
        {
            if (statusPillBg != null)
            {
                statusPillBg.color = isFocused ? focusedBorderColor : pillBgColor;
            }

            if (statusText != null)
            {
                statusText.SetText(isFocused ? "FOCUSED \u00B7 2X" : "PASSIVE \u00B7 1X");
                statusText.color = statusPillBg != null
                    ? (isFocused ? focusedPillTextColor : passiveTextColor)
                    : (isFocused ? focusedBorderColor : passiveTextColor);
            }
        }

        public void SetTargetState(Vector2 targetPos, float targetRot, Vector3 scale, bool isFocused, int siblingIndex = -1, bool instantSnap = false)
        {
            targetPosition = targetPos;
            targetRotationZ = targetRot;
            targetBaseScale = scale;
            targetScale = isPressed ? targetBaseScale * 0.94f : targetBaseScale;
            isCurrentlyFocused = isFocused;

            if (siblingIndex >= 0)
            {
                transform.SetSiblingIndex(siblingIndex);
            }

            if (cardBorder != null)
            {
                cardBorder.color = isFocused ? focusedBorderColor : unfocusedBorderColor;
            }

            ApplyStatusVisual(isFocused);

            if (instantSnap)
            {
                SnapToTarget();
            }
            else
            {
                isSleeping = false;
            }
        }

        /// <summary>
        /// Instantly teleports the card's current position without dragging across the screen.
        /// Essential for circular carousel wrap-around.
        /// </summary>
        public void TeleportPosition(Vector2 newPos)
        {
            currentPosition = newPos;
            posVelocity = Vector2.zero;
            if (rectTransform != null)
            {
                rectTransform.anchoredPosition = currentPosition;
            }
            isSleeping = false;
        }

        /// <summary>
        /// Snaps all spring values directly to targets and enters sleep state.
        /// </summary>
        public void SnapToTarget()
        {
            currentPosition = targetPosition;
            currentRotationZ = targetRotationZ;
            currentScale = targetScale;
            posVelocity = Vector2.zero;
            rotVelocity = 0f;
            scaleVelocity = Vector3.zero;

            if (rectTransform != null)
            {
                rectTransform.anchoredPosition = currentPosition;
                rectTransform.localEulerAngles = new Vector3(0f, 0f, currentRotationZ);
                rectTransform.localScale = currentScale;
            }

            isSleeping = true;
        }

        private void Update()
        {
            if (rectTransform == null || isSleeping) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);

            // 1. Spring Position
            Vector2 posDisplacement = currentPosition - targetPosition;
            Vector2 posForce = -springStiffness * posDisplacement - springDamping * posVelocity;
            posVelocity += posForce * dt;
            currentPosition += posVelocity * dt;
            rectTransform.anchoredPosition = currentPosition;

            // 2. Spring Rotation (Z)
            float rotDisplacement = Mathf.DeltaAngle(targetRotationZ, currentRotationZ);
            float rotForce = -springStiffness * rotDisplacement - springDamping * rotVelocity;
            rotVelocity += rotForce * dt;
            currentRotationZ += rotVelocity * dt;
            rectTransform.localEulerAngles = new Vector3(0f, 0f, currentRotationZ);

            // 3. Spring Scale
            Vector3 scaleDisplacement = currentScale - targetScale;
            Vector3 scaleForce = -springStiffness * scaleDisplacement - springDamping * scaleVelocity;
            scaleVelocity += scaleForce * dt;
            currentScale += scaleVelocity * dt;
            rectTransform.localScale = currentScale;

            // 4. Zero-GC Settlement Check to prevent continuous Canvas dirtying
            bool posSettled = posDisplacement.sqrMagnitude < SettleEpsilonPos && posVelocity.sqrMagnitude < SettleEpsilonPos;
            bool rotSettled = Mathf.Abs(rotDisplacement) < SettleEpsilonRot && Mathf.Abs(rotVelocity) < SettleEpsilonRot;
            bool scaleSettled = scaleDisplacement.sqrMagnitude < SettleEpsilonScale && scaleVelocity.sqrMagnitude < SettleEpsilonScale;

            if (posSettled && rotSettled && scaleSettled)
            {
                SnapToTarget();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            isPressed = true;
            targetScale = targetBaseScale * 0.94f;
            isSleeping = false;

            MobileHaptics.TriggerLightImpact();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            isPressed = false;
            targetScale = targetBaseScale;
            // Elastic spring rebound impulse on release
            scaleVelocity += new Vector3(0.6f, 0.6f, 0f);
            isSleeping = false;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            onClickCallback?.Invoke(this);
        }

        public Vector2 CurrentPosition => currentPosition;
        public int SlotIndex => slotIndex;
    }
}
