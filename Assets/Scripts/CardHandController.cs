using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Snapple.Juice
{
    /// <summary>
    /// Manages the player's fanned hand of cards in Tab 3.
    /// Supports infinite looping carousel cycling, touch drag/swipe navigation,
    /// dynamic hand slot expansion (starts at 1), radial arc geometry, and glitch-free
    /// wrap-around transitions with correct Z-ordering hierarchy.
    /// </summary>
    public class CardHandController : MonoBehaviour
    {
        public static CardHandController Instance { get; private set; }

        [Header("Hand Setup")]
        [SerializeField] private RectTransform handContainer;
        [SerializeField] private HandCardUI cardPrefab;
        [SerializeField] private TextMeshProUGUI loopIndicatorText;
        [SerializeField] private int maxSlots = 5;

        private readonly List<HandCardUI> spawnedCards = new List<HandCardUI>();
        private int unlockedSlotCount = 1;
        private int currentFocusOffset = 0;

        // Touch Drag & Swipe Tracking
        private bool isDragging = false;
        private Vector2 dragStartPos = Vector2.zero;
        private float dragVisualOffset = 0f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            EnsureCardInstances();
            RefreshHandLayout(instantSnap: true);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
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
            bg.color = new Color(0.11f, 0.14f, 0.19f, 0.98f);

            // Inner border
            GameObject borderObj = new GameObject("Border", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            borderObj.transform.SetParent(cardObj.transform, false);
            RectTransform borderRt = borderObj.GetComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.sizeDelta = Vector2.zero;
            UnityEngine.UI.Image borderImg = borderObj.GetComponent<UnityEngine.UI.Image>();
            borderImg.color = new Color(0.28f, 0.33f, 0.41f, 1f);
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
            slotTMP.color = new Color(0.65f, 0.45f, 0.95f, 1f);

            // Title
            GameObject titleObj = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(cardObj.transform, false);
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0, 40);
            titleRt.sizeDelta = new Vector2(200, 50);
            TextMeshProUGUI titleTMP = titleObj.GetComponent<TextMeshProUGUI>();
            titleTMP.alignment = TextAlignmentOptions.Center;
            titleTMP.fontSize = 26;
            titleTMP.fontStyle = FontStyles.Bold;
            titleTMP.color = Color.white;

            // Desc
            GameObject descObj = new GameObject("DescText", typeof(RectTransform), typeof(TextMeshProUGUI));
            descObj.transform.SetParent(cardObj.transform, false);
            RectTransform descRt = descObj.GetComponent<RectTransform>();
            descRt.anchoredPosition = new Vector2(0, -30);
            descRt.sizeDelta = new Vector2(190, 70);
            TextMeshProUGUI descTMP = descObj.GetComponent<TextMeshProUGUI>();
            descTMP.alignment = TextAlignmentOptions.Center;
            descTMP.fontSize = 18;
            descTMP.color = new Color(0.6f, 0.68f, 0.76f, 1f);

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

            HandCardUI ui = cardObj.GetComponent<HandCardUI>();
            ui.SetReferences(rt, borderImg, slotTMP, titleTMP, descTMP, statusTMP);

            return ui;
        }

        public void RefreshHandLayout(bool instantSnap = false, float dragOffset = 0f)
        {
            EnsureCardInstances();
            if (unlockedSlotCount <= 0) return;

            int centerCardIndex = -1;

            // 1. Calculate positions and update target states
            for (int i = 0; i < unlockedSlotCount; i++)
            {
                int diff;
                if (unlockedSlotCount == 1)
                {
                    diff = 0;
                }
                else if (unlockedSlotCount == 2)
                {
                    // Symmetric 2-card layout: active card at center, other card opposite
                    if (i == currentFocusOffset)
                    {
                        diff = 0;
                    }
                    else
                    {
                        diff = (currentFocusOffset == 0) ? 1 : -1;
                    }
                }
                else
                {
                    diff = (i - currentFocusOffset + unlockedSlotCount) % unlockedSlotCount;
                    if (diff > unlockedSlotCount / 2) diff -= unlockedSlotCount;
                }

                bool isCenter = (diff == 0);
                if (isCenter) centerCardIndex = i;

                float posX = diff * 115f + dragOffset;
                float posY = -Mathf.Abs(diff) * 16f + (isCenter ? 40f : 0f);
                float rotZ = -diff * 11f;
                float scale = isCenter ? 1.12f : 0.94f;

                // Detect wrap-around and teleport to opposite boundary to prevent slingshot across screen
                if (!instantSnap && !isDragging)
                {
                    float currentX = spawnedCards[i].CurrentPosition.x;
                    float deltaX = posX - currentX;
                    if (deltaX > 220f)
                    {
                        spawnedCards[i].TeleportPosition(new Vector2(posX + 80f, posY));
                    }
                    else if (deltaX < -220f)
                    {
                        spawnedCards[i].TeleportPosition(new Vector2(posX - 80f, posY));
                    }
                }

                spawnedCards[i].SetTargetState(
                    new Vector2(posX, posY),
                    rotZ,
                    new Vector3(scale, scale, 1f),
                    isCenter,
                    siblingIndex: -1,
                    instantSnap: instantSnap
                );
            }

            // 2. Correct Z-Ordering: Sort hierarchy so background cards are rendered first,
            // and the center focused card is guaranteed on top
            ApplyZOrderHierarchy(centerCardIndex);

            // 3. Update Text Display
            if (loopIndicatorText != null)
            {
                int currentHumanIndex = ((currentFocusOffset % unlockedSlotCount + unlockedSlotCount) % unlockedSlotCount) + 1;
                loopIndicatorText.SetText("Card {0} / {1}", (float)currentHumanIndex, (float)unlockedSlotCount);
            }
        }

        private void ApplyZOrderHierarchy(int centerIndex)
        {
            if (unlockedSlotCount <= 1)
            {
                if (spawnedCards.Count > 0) spawnedCards[0].transform.SetAsLastSibling();
                return;
            }

            int currentSiblingIndex = 0;

            // Push furthest cards to lowest sibling indices first (0, 1, ...)
            for (int dist = unlockedSlotCount / 2; dist >= 1; dist--)
            {
                for (int i = 0; i < unlockedSlotCount; i++)
                {
                    if (i == centerIndex) continue;

                    int diff;
                    if (unlockedSlotCount == 2)
                    {
                        diff = (i == currentFocusOffset) ? 0 : 1;
                    }
                    else
                    {
                        diff = (i - currentFocusOffset + unlockedSlotCount) % unlockedSlotCount;
                        if (diff > unlockedSlotCount / 2) diff -= unlockedSlotCount;
                    }

                    if (Mathf.Abs(diff) == dist)
                    {
                        spawnedCards[i].transform.SetSiblingIndex(currentSiblingIndex++);
                    }
                }
            }

            // Foreground center card is guaranteed to be rendered on top
            if (centerIndex >= 0 && centerIndex < spawnedCards.Count)
            {
                spawnedCards[centerIndex].transform.SetAsLastSibling();
            }
        }

        public void CycleHand(int direction)
        {
            if (unlockedSlotCount <= 0) return;
            currentFocusOffset = (currentFocusOffset + direction + unlockedSlotCount) % unlockedSlotCount;
            JuicyAudioManager.Instance?.PlayCardElevate();
            MobileHaptics.TriggerLightImpact();
            RefreshHandLayout(instantSnap: false);
        }

        public void OnNextClicked() => CycleHand(1);
        public void OnPrevClicked() => CycleHand(-1);

        private void OnCardClicked(HandCardUI clickedCard)
        {
            if (currentFocusOffset == clickedCard.SlotIndex) return;
            currentFocusOffset = clickedCard.SlotIndex;
            JuicyAudioManager.Instance?.PlayCardElevate();
            MobileHaptics.TriggerLightImpact();
            RefreshHandLayout(instantSnap: false);
        }

        // ==========================================
        // TOUCH SWIPE & DRAG GESTURE HANDLERS
        // ==========================================

        public void OnCardBeginDrag(PointerEventData eventData)
        {
            if (unlockedSlotCount <= 1) return;
            isDragging = true;
            dragStartPos = eventData.position;
            dragVisualOffset = 0f;
        }

        public void OnCardDrag(PointerEventData eventData)
        {
            if (!isDragging) return;
            float rawDeltaX = eventData.position.x - dragStartPos.x;
            // Elastic damping resistance
            dragVisualOffset = Mathf.Sign(rawDeltaX) * Mathf.Pow(Mathf.Abs(rawDeltaX), 0.85f);
            dragVisualOffset = Mathf.Clamp(dragVisualOffset, -140f, 140f);
            RefreshHandLayout(instantSnap: false, dragOffset: dragVisualOffset);
        }

        public void OnCardEndDrag(PointerEventData eventData)
        {
            if (!isDragging) return;
            isDragging = false;

            float totalDeltaX = eventData.position.x - dragStartPos.x;
            dragVisualOffset = 0f;
            const float swipeThreshold = 55f;

            if (totalDeltaX < -swipeThreshold)
            {
                // Swiped Left -> Advance to next card
                CycleHand(1);
            }
            else if (totalDeltaX > swipeThreshold)
            {
                // Swiped Right -> Advance to previous card
                CycleHand(-1);
            }
            else
            {
                // Incomplete flick: spring back to current card
                RefreshHandLayout(instantSnap: false, dragOffset: 0f);
                MobileHaptics.TriggerLightImpact();
            }
        }

        public bool UnlockNewSlot()
        {
            if (unlockedSlotCount >= maxSlots) return false;
            unlockedSlotCount++;
            currentFocusOffset = unlockedSlotCount - 1; // Focus newly unlocked slot
            RefreshHandLayout(instantSnap: false);
            return true;
        }

        public int UnlockedSlotCount => unlockedSlotCount;
        public int MaxSlots => maxSlots;
    }
}
