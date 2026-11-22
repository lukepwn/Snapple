using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Tactile mechanical push button featuring physical spring squash-and-stretch,
    /// shadow depression, zero-allocation damped harmonic oscillations, audio,
    /// haptic impulses, and optional particle spawning.
    /// Can be used as the primary clicker or as a universal juicy UI button.
    /// </summary>
    public class JuicyButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public enum ClickAudioStyle
        {
            DefaultClick = 0,
            CardSnap = 1
        }

        [Header("Button Role")]
        [SerializeField] private bool isMainClickerButton = false;
        [SerializeField] private bool playClickAudio = true;
        [SerializeField] private ClickAudioStyle clickAudioStyle = ClickAudioStyle.DefaultClick;
        [SerializeField] private bool triggerParticles = false;
        [SerializeField] private bool animateSpring = true;
        [SerializeField] private bool isEditMode = false;

        [Header("Transforms & Bevels")]
        [SerializeField] private RectTransform buttonBody;
        [SerializeField] private RectTransform buttonShadow;
        [SerializeField] private Image buttonGraphic;

        [Header("Color Reaction")]
        [SerializeField] private Color normalColor = new Color(0.12f, 0.82f, 0.74f, 1f);
        [SerializeField] private Color pressedColor = new Color(0.18f, 0.95f, 0.86f, 1f);

        [Header("Juice Physics Settings")]
        [SerializeField] private Vector3 pressedScale = new Vector3(1.08f, 0.88f, 1f);
        [SerializeField] private float shadowDepressedOffset = -4f;
        [SerializeField] private float shadowRestOffset = -14f;
        [SerializeField] private float springStiffness = 380f;
        [SerializeField] private float springDamping = 18f;

        [Header("Touch Input")]
        [SerializeField] private float releaseTouchSlop = 32f;

        [Header("Callbacks")]
        [SerializeField] private UnityEvent onClick = new UnityEvent();

        public UnityEvent OnClick => onClick ??= new UnityEvent();

        // Spring oscillator state
        private Vector3 targetScale = Vector3.one;
        private Vector3 currentScale = Vector3.one;
        private Vector3 scaleVelocity = Vector3.zero;

        private float targetShadowY = -14f;
        private float currentShadowY = -14f;
        private float shadowVelocity = 0f;
        private int activePressCount = 0;

        private void Awake()
        {
            if (buttonBody == null) buttonBody = GetComponent<RectTransform>();
            if (buttonGraphic == null) buttonGraphic = GetComponent<Image>();
            
            targetShadowY = shadowRestOffset;
            currentShadowY = shadowRestOffset;
            currentScale = buttonBody != null ? buttonBody.localScale : Vector3.one;
            targetScale = Vector3.one;

            if (buttonGraphic != null)
            {
                buttonGraphic.color = normalColor;
            }
        }

        private void OnEnable()
        {
            activePressCount = 0;
            ResetSpringState();
        }

        private void OnDisable()
        {
            activePressCount = 0;
        }

        private void ResetSpringState()
        {
            targetShadowY = shadowRestOffset;
            currentShadowY = shadowRestOffset;
            shadowVelocity = 0f;

            targetScale = Vector3.one;
            currentScale = Vector3.one;
            scaleVelocity = Vector3.zero;

            if (buttonBody != null)
            {
                buttonBody.localScale = Vector3.one;
            }

            if (buttonShadow != null)
            {
                Vector2 shadowPos = buttonShadow.anchoredPosition;
                shadowPos.y = shadowRestOffset;
                buttonShadow.anchoredPosition = shadowPos;
            }

            if (buttonGraphic != null)
            {
                buttonGraphic.color = normalColor;
            }
        }

        private void Update()
        {
            if (!animateSpring) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);

            // Damped harmonic spring physics for scale
            if (buttonBody != null)
            {
                Vector3 scaleDisplacement = currentScale - targetScale;
                Vector3 springForce = -springStiffness * scaleDisplacement - springDamping * scaleVelocity;
                scaleVelocity += springForce * dt;
                currentScale += scaleVelocity * dt;
                buttonBody.localScale = currentScale;
            }

            // Damped spring for shadow displacement
            if (buttonShadow != null)
            {
                float shadowDisplacement = currentShadowY - targetShadowY;
                float shadowForce = -springStiffness * shadowDisplacement - springDamping * shadowVelocity;
                shadowVelocity += shadowForce * dt;
                currentShadowY += shadowVelocity * dt;

                Vector2 shadowPos = buttonShadow.anchoredPosition;
                shadowPos.y = currentShadowY;
                buttonShadow.anchoredPosition = shadowPos;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            activePressCount++;

            if (animateSpring)
            {
                targetScale = pressedScale;
                targetShadowY = shadowDepressedOffset;
            }

            if (buttonGraphic != null)
            {
                buttonGraphic.color = pressedColor;
            }

            if (!isEditMode && playClickAudio && JuicyAudioManager.Instance != null)
            {
                if (clickAudioStyle == ClickAudioStyle.CardSnap)
                {
                    JuicyAudioManager.Instance.PlayCardElevate();
                }
                else
                {
                    JuicyAudioManager.Instance.PlayJuicyClick();
                }
            }

            // Primary clicker button applies taps immediately on touch-down for zero-latency mobile feel
            // (ClickerGameManager handles Light/Medium/Heavy haptics, avoiding duplicate same-frame haptics)
            if (isMainClickerButton && !isEditMode)
            {
                DispatchClick();
            }
            else
            {
                MobileHaptics.TriggerLightImpact();
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            activePressCount = Mathf.Max(0, activePressCount - 1);

            if (activePressCount == 0)
            {
                if (animateSpring)
                {
                    targetScale = Vector3.one;
                    targetShadowY = shadowRestOffset;

                    // Apply elastic overshoot impulse to velocity for snappy spring release
                    scaleVelocity += new Vector3(-1.8f, 2.8f, 0f);
                }

                if (buttonGraphic != null)
                {
                    buttonGraphic.color = normalColor;
                }
            }

            if (isMainClickerButton || isEditMode || eventData == null || eventData.dragging) return;
            if (!IsWithinRestBounds(eventData)) return;

            DispatchClick();
        }

        private void DispatchClick()
        {
            Vector3 clickPos = transform.position;

            if (triggerParticles && JuicyParticleController.Instance != null)
            {
                JuicyParticleController.Instance.PlayBurst(clickPos);
            }

            if (isMainClickerButton && ClickerGameManager.Instance != null)
            {
                ClickerGameManager.Instance.OnMainButtonClicked(clickPos);
            }

            onClick?.Invoke();
        }

        private bool IsWithinRestBounds(PointerEventData eventData)
        {
            if (buttonBody == null) return false;

            // Tactile buttons have a stationary wrapper root (same size as Body) that never scales or recoils
            RectTransform targetRect = (buttonShadow != null && buttonBody.parent is RectTransform stationaryRoot)
                ? stationaryRoot
                : buttonBody;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                targetRect,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPoint))
            {
                return false;
            }

            if (targetRect == buttonBody)
            {
                Vector3 scale = buttonBody.localScale;
                localPoint.x *= scale.x;
                localPoint.y *= scale.y;
            }

            Rect expandedRect = targetRect.rect;
            expandedRect.xMin -= releaseTouchSlop;
            expandedRect.xMax += releaseTouchSlop;
            expandedRect.yMin -= releaseTouchSlop;
            expandedRect.yMax += releaseTouchSlop;
            return expandedRect.Contains(localPoint);
        }

        public bool IsEditMode => isEditMode;
        public void SetEditMode(bool editing) => isEditMode = editing;
        public void SetMainClicker(bool isMain) => isMainClickerButton = isMain;
        public void SetPlayClickAudio(bool play) => playClickAudio = play;
        public void SetClickAudioStyle(ClickAudioStyle style) => clickAudioStyle = style;
        public void SetNormalColor(Color c) { normalColor = c; if (buttonGraphic != null) buttonGraphic.color = c; }
        public void SetPressedColor(Color c) => pressedColor = c;

        public void SetShadowColor(Color c)
        {
            if (buttonShadow == null) return;
            Image shadowImage = buttonShadow.GetComponent<Image>();
            if (shadowImage != null) shadowImage.color = c;
        }
    }
}
