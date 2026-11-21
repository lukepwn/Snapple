using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Snapple.Juice
{
    /// <summary>
    /// Slay-the-Spire style card hand for Tab 3.
    /// All unlocked cards (max 5) are always fanned out on an arc like a held hand.
    /// Hover (mouse) or press-and-slide (touch) scrubs across the hand: the card under the
    /// pointer rises, straightens, enlarges and renders on top while its neighbours part to
    /// make room. Releasing a touch (or clicking) selects the card.
    /// Hit-testing uses the cards' RESTING slot positions, so the lifted card never causes
    /// hover flicker.
    /// </summary>
    public class CardHandController : MonoBehaviour
    {
        public static CardHandController Instance { get; private set; }

        [Header("Hand Setup")]
        [SerializeField] private RectTransform handContainer;
        [SerializeField] private HandCardUI cardPrefab;
        [SerializeField] private int maxSlots = 5;

        [Header("Fan Geometry")]
        [SerializeField] private float fanRadius = 900f;
        [SerializeField] private float fanAngleStep = 7f;
        [SerializeField] private float fanBaseY = -50f;
        [SerializeField] private float cardSpacing = 130f;

        [Header("Hover / Scrub")]
        [SerializeField] private float hoverY = 30f;
        [SerializeField] private float hoverScale = 1.5f;
        [SerializeField] private float neighbourPush = 95f;
        [SerializeField] private float selectedLift = 28f;
        [SerializeField] private float restScale = 0.95f;

        private readonly List<HandCardUI> spawnedCards = new List<HandCardUI>();
        private int unlockedSlotCount = 1;
        private int selectedIndex = 0;
        private int hoverIndex = -1;
        private bool wasPressed = false;
        private Camera uiCamera;

        private Color currentFocusedBorder = new Color(1f, 0.85f, 0.25f, 1f);
        private Color currentUnfocusedBorder = new Color(0.20f, 0.25f, 0.33f, 1f);
        private Color currentSlotTag = new Color(0.25f, 0.85f, 0.75f, 1f);
        private Color currentCardBg = new Color(0.10f, 0.13f, 0.18f, 0.98f);
        private Color currentTitleColor = Color.white;
        private Color currentDescColor = new Color(0.72f, 0.78f, 0.86f, 1f);

        private Texture2D bodyTex;
        private Texture2D outlineTex;
        private Sprite cardBodySprite;
        private Sprite cardOutlineSprite;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            cardBodySprite = ProceduralUiSprites.CreateRoundedRect(64, 18f, 0f, out bodyTex);
            cardOutlineSprite = ProceduralUiSprites.CreateRoundedRect(64, 18f, 3f, out outlineTex);
        }

        private void Start()
        {
            if (handContainer != null)
            {
                Canvas rootCanvas = handContainer.GetComponentInParent<Canvas>();
                if (rootCanvas != null)
                {
                    rootCanvas = rootCanvas.rootCanvas;
                    uiCamera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;
                }
            }

            EnsureCardInstances();
            RefreshHandLayout(instantSnap: true);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (bodyTex != null) Destroy(bodyTex);
            if (outlineTex != null) Destroy(outlineTex);
        }

        private void OnEnable()
        {
            SkinManager.SkinApplied += HandleSkinApplied;
            if (SkinManager.Instance != null && SkinManager.Instance.ActivePreset != null)
            {
                HandleSkinApplied(SkinManager.Instance.ActivePreset, false);
            }
        }

        private void OnDisable()
        {
            SkinManager.SkinApplied -= HandleSkinApplied;
            hoverIndex = -1;
            wasPressed = false;
        }

        private void HandleSkinApplied(SkinPreset preset, bool userInitiated)
        {
            if (preset == null) return;
            ApplyTheme(preset.cardFocusedBorder, preset.cardUnfocusedBorder, preset.cardSlotTag, preset.cardBackground, Color.white, new Color(0.72f, 0.78f, 0.86f, 1f));
        }

        public void ApplyTheme(Color focusedBorder, Color unfocusedBorder, Color slotTag, Color cardBg)
        {
            ApplyTheme(focusedBorder, unfocusedBorder, slotTag, cardBg, Color.white, new Color(0.72f, 0.78f, 0.86f, 1f));
        }

        public void ApplyTheme(Color focusedBorder, Color unfocusedBorder, Color slotTag, Color cardBg, Color titleColor, Color descColor)
        {
            currentFocusedBorder = focusedBorder;
            currentUnfocusedBorder = unfocusedBorder;
            currentSlotTag = slotTag;
            currentCardBg = cardBg;
            currentTitleColor = titleColor;
            currentDescColor = descColor;

            if (spawnedCards != null)
            {
                for (int i = 0; i < spawnedCards.Count; i++)
                {
                    if (spawnedCards[i] != null)
                    {
                        spawnedCards[i].SetThemeColors(focusedBorder, unfocusedBorder, slotTag, cardBg, titleColor, descColor);
                    }
                }
            }
        }

        public void EnsureCardInstances()
        {
            if (handContainer == null) return;

            while (spawnedCards.Count < unlockedSlotCount)
            {
                int index = spawnedCards.Count;
                HandCardUI card;

                if (cardPrefab != null)
                {
                    card = Instantiate(cardPrefab, handContainer);
                }
                else
                {
                    card = CreateRuntimeCard(index);
                }

                card.Initialize(index, OnCardClicked);
                spawnedCards.Add(card);
            }

            for (int i = 0; i < spawnedCards.Count; i++)
            {
                spawnedCards[i].gameObject.SetActive(i < unlockedSlotCount);
            }
        }

        private HandCardUI CreateRuntimeCard(int index)
        {
            GameObject cardObj = new GameObject($"CardSlot_{index}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(HandCardUI));
            cardObj.transform.SetParent(handContainer, false);

            RectTransform rt = cardObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(230, 310);

            UnityEngine.UI.Image bg = cardObj.GetComponent<UnityEngine.UI.Image>();
            if (cardBodySprite != null)
            {
                bg.sprite = cardBodySprite;
                bg.type = UnityEngine.UI.Image.Type.Sliced;
            }
            bg.color = currentCardBg;

            // Hollow anti-aliased 9-sliced border
            GameObject borderObj = new GameObject("Border", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            borderObj.transform.SetParent(cardObj.transform, false);
            RectTransform borderRt = borderObj.GetComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.sizeDelta = Vector2.zero;
            UnityEngine.UI.Image borderImg = borderObj.GetComponent<UnityEngine.UI.Image>();
            if (cardOutlineSprite != null)
            {
                borderImg.sprite = cardOutlineSprite;
                borderImg.type = UnityEngine.UI.Image.Type.Sliced;
            }
            borderImg.color = currentUnfocusedBorder;
            borderImg.raycastTarget = false;

            // Slot badge text
            GameObject slotObj = new GameObject("SlotText", typeof(RectTransform), typeof(TextMeshProUGUI));
            slotObj.transform.SetParent(cardObj.transform, false);
            RectTransform slotRt = slotObj.GetComponent<RectTransform>();
            slotRt.anchoredPosition = new Vector2(0, 115);
            slotRt.sizeDelta = new Vector2(200, 30);
            TextMeshProUGUI slotTMP = slotObj.GetComponent<TextMeshProUGUI>();
            slotTMP.alignment = TextAlignmentOptions.Center;
            slotTMP.fontSize = 20;
            slotTMP.fontStyle = FontStyles.Bold;
            slotTMP.characterSpacing = 4f;
            slotTMP.color = currentSlotTag;

            // Title
            GameObject titleObj = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(cardObj.transform, false);
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0, 40);
            titleRt.sizeDelta = new Vector2(200, 50);
            TextMeshProUGUI titleTMP = titleObj.GetComponent<TextMeshProUGUI>();
            titleTMP.alignment = TextAlignmentOptions.Center;
            titleTMP.fontSize = 24;
            titleTMP.fontStyle = FontStyles.Bold;
            titleTMP.characterSpacing = 3f;
            titleTMP.color = currentTitleColor;

            // Desc (Crisp bold vector styling, no muddy text)
            GameObject descObj = new GameObject("DescText", typeof(RectTransform), typeof(TextMeshProUGUI));
            descObj.transform.SetParent(cardObj.transform, false);
            RectTransform descRt = descObj.GetComponent<RectTransform>();
            descRt.anchoredPosition = new Vector2(0, -30);
            descRt.sizeDelta = new Vector2(190, 70);
            TextMeshProUGUI descTMP = descObj.GetComponent<TextMeshProUGUI>();
            descTMP.alignment = TextAlignmentOptions.Center;
            descTMP.fontSize = 18;
            descTMP.fontStyle = FontStyles.Bold;
            descTMP.characterSpacing = 1.5f;
            descTMP.color = currentDescColor;

            // Status
            GameObject statusObj = new GameObject("StatusText", typeof(RectTransform), typeof(TextMeshProUGUI));
            statusObj.transform.SetParent(cardObj.transform, false);
            RectTransform statusRt = statusObj.GetComponent<RectTransform>();
            statusRt.anchoredPosition = new Vector2(0, -115);
            statusRt.sizeDelta = new Vector2(190, 30);
            TextMeshProUGUI statusTMP = statusObj.GetComponent<TextMeshProUGUI>();
            statusTMP.alignment = TextAlignmentOptions.Center;
            statusTMP.fontSize = 18;
            statusTMP.fontStyle = FontStyles.Bold;
            statusTMP.characterSpacing = 3f;

            HandCardUI ui = cardObj.GetComponent<HandCardUI>();
            ui.SetReferences(rt, borderImg, slotTMP, titleTMP, descTMP, statusTMP);
            ui.SetThemeColors(currentFocusedBorder, currentUnfocusedBorder, currentSlotTag, currentCardBg, currentTitleColor, currentDescColor);

            return ui;
        }

        // ==========================================
        // POINTER SCRUBBING (hover on mouse, press-and-slide on touch)
        // ==========================================

        private void Update()
        {
            if (handContainer == null || unlockedSlotCount <= 0) return;

            Pointer pointer = Pointer.current;
            if (pointer == null) return;

            bool isTouch = pointer is Touchscreen;
            bool isPressed = pointer.press.isPressed;

            int newHover = -1;
            bool pointerActive = !isTouch || isPressed;

            if (pointerActive)
            {
                Vector2 screenPos = pointer.position.ReadValue();
                Vector2 local;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(handContainer, screenPos, uiCamera, out local)
                    && handContainer.rect.Contains(local))
                {
                    newHover = NearestSlotFromLocalX(local.x);
                }
            }

            // Release = select whatever card the finger/cursor was on
            if (wasPressed && !isPressed && hoverIndex >= 0)
            {
                SelectCard(hoverIndex);
            }
            wasPressed = isPressed;

            if (newHover != hoverIndex)
            {
                bool gainedHover = newHover >= 0;
                hoverIndex = newHover;
                if (gainedHover)
                {
                    JuicyAudioManager.Instance?.PlayCardElevate();
                    MobileHaptics.TriggerLightImpact();
                }
                RefreshHandLayout(instantSnap: false);
            }
        }

        private int NearestSlotFromLocalX(float localX)
        {
            int best = 0;
            float bestDist = float.MaxValue;
            for (int i = 0; i < unlockedSlotCount; i++)
            {
                float d = Mathf.Abs(RestingX(i) - localX);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }
            return best;
        }

        // ==========================================
        // LAYOUT
        // ==========================================

        private float RestingX(int index)
        {
            float diff = index - (unlockedSlotCount - 1) * 0.5f;
            return diff * cardSpacing;
        }

        public void RefreshHandLayout(bool instantSnap = false)
        {
            EnsureCardInstances();
            if (unlockedSlotCount <= 0) return;

            selectedIndex = Mathf.Clamp(selectedIndex, 0, unlockedSlotCount - 1);
            bool hasHover = hoverIndex >= 0 && hoverIndex < unlockedSlotCount;
            float maxX = handContainer != null ? handContainer.rect.width * 0.5f - 130f : 300f;

            for (int i = 0; i < unlockedSlotCount; i++)
            {
                float diff = i - (unlockedSlotCount - 1) * 0.5f;
                float angleDeg = diff * fanAngleStep;
                float angleRad = angleDeg * Mathf.Deg2Rad;

                // Fan arc: pivot far below the hand
                float posX = RestingX(i);
                float posY = fanBaseY + (Mathf.Cos(angleRad) - 1f) * fanRadius;
                float rotZ = -angleDeg;
                float scale = restScale;
                bool focused = false;

                if (hasHover)
                {
                    if (i == hoverIndex)
                    {
                        // Held card: lifts, straightens and enlarges
                        posX = Mathf.Clamp(posX, -maxX, maxX);
                        posY = hoverY;
                        rotZ = 0f;
                        scale = hoverScale;
                        focused = true;
                    }
                    else
                    {
                        // Neighbours part away from the hovered card, closer ones push more
                        int dist = Mathf.Abs(i - hoverIndex);
                        float falloff = 1f / (1f + (dist - 1) * 0.6f);
                        posX += Mathf.Sign(i - hoverIndex) * neighbourPush * falloff;
                    }
                }
                else if (i == selectedIndex)
                {
                    posY += selectedLift;
                    scale = restScale * 1.04f;
                    focused = true;
                }

                spawnedCards[i].SetTargetState(
                    new Vector2(posX, posY),
                    rotZ,
                    new Vector3(scale, scale, 1f),
                    focused,
                    siblingIndex: -1,
                    instantSnap: instantSnap
                );
            }

            ApplyZOrderHierarchy(hasHover ? hoverIndex : selectedIndex);
        }

        private void ApplyZOrderHierarchy(int topIndex)
        {
            // Natural left-to-right overlap, with the focused card forced on top
            for (int i = 0; i < unlockedSlotCount; i++)
            {
                spawnedCards[i].transform.SetSiblingIndex(i);
            }

            if (topIndex >= 0 && topIndex < spawnedCards.Count)
            {
                spawnedCards[topIndex].transform.SetAsLastSibling();
            }
        }

        // ==========================================
        // SELECTION
        // ==========================================

        private void SelectCard(int index)
        {
            if (index < 0 || index >= unlockedSlotCount || index == selectedIndex) return;
            selectedIndex = index;
            JuicyAudioManager.Instance?.PlayCardElevate();
            MobileHaptics.TriggerLightImpact();
            RefreshHandLayout(instantSnap: false);
        }

        private void OnCardClicked(HandCardUI clickedCard)
        {
            SelectCard(clickedCard.SlotIndex);
        }

        public bool UnlockNewSlot()
        {
            if (unlockedSlotCount >= maxSlots) return false;
            unlockedSlotCount++;
            selectedIndex = unlockedSlotCount - 1; // Focus newly unlocked slot
            RefreshHandLayout(instantSnap: false);
            return true;
        }

        public int UnlockedSlotCount => unlockedSlotCount;
        public int MaxSlots => maxSlots;
    }
}
