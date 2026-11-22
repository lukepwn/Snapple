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
        [SerializeField] private CardDraftOverlay draftOverlay;
        [SerializeField] private GameObject emptyHandPrompt;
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
        private readonly CardSlotState[] slotStates = new CardSlotState[5];
        private int unlockedSlotCount = 0;
        private int selectedIndex = 0;
        private int hoverIndex = -1;
        private Camera uiCamera;

        private Color currentFocusedBorder = new Color(1f, 0.85f, 0.25f, 1f);
        private Color currentUnfocusedBorder = new Color(0.20f, 0.25f, 0.33f, 1f);
        private Color currentSlotTag = new Color(0.25f, 0.85f, 0.75f, 1f);
        private Color currentCardBg = new Color(0.10f, 0.13f, 0.18f, 0.98f);
        private Color currentTitleColor = Color.white;
        private Color currentDescColor = new Color(0.72f, 0.78f, 0.86f, 1f);
        private Color currentPillColor = new Color(0.12f, 0.16f, 0.22f, 0.92f);
        private Color currentFocusedPillText = new Color(0.08f, 0.08f, 0.10f, 1f);

        private UnityEngine.UI.Image emptyPromptBg;
        private UnityEngine.UI.Image emptyPromptBorder;
        private TextMeshProUGUI emptyPromptTitle;
        private TextMeshProUGUI emptyPromptSubtitle;

        private Texture2D bodyTex;
        private Texture2D outlineTex;
        private Texture2D pillTex;
        private Sprite cardBodySprite;
        private Sprite cardOutlineSprite;
        private Sprite cardPillSprite;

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
            cardPillSprite = ProceduralUiSprites.CreateRoundedRect(64, 10f, 0f, out pillTex);

            SetupEmptyPromptVisuals();
        }

        private void SetupEmptyPromptVisuals()
        {
            if (emptyHandPrompt == null && handContainer != null)
            {
                Transform found = handContainer.Find("EmptyHandPrompt");
                if (found != null) emptyHandPrompt = found.gameObject;
            }
            if (emptyHandPrompt == null) return;

            emptyPromptBg = emptyHandPrompt.GetComponent<UnityEngine.UI.Image>();
            if (emptyPromptBg != null && cardBodySprite != null)
            {
                emptyPromptBg.sprite = cardBodySprite;
                emptyPromptBg.type = UnityEngine.UI.Image.Type.Sliced;
            }

            Transform borderTr = emptyHandPrompt.transform.Find("Border");
            if (borderTr != null)
            {
                emptyPromptBorder = borderTr.GetComponent<UnityEngine.UI.Image>();
                if (emptyPromptBorder != null && cardOutlineSprite != null)
                {
                    emptyPromptBorder.sprite = cardOutlineSprite;
                    emptyPromptBorder.type = UnityEngine.UI.Image.Type.Sliced;
                }
            }

            Transform titleTr = emptyHandPrompt.transform.Find("EmptyTitle");
            if (titleTr != null) emptyPromptTitle = titleTr.GetComponent<TextMeshProUGUI>();

            Transform subTr = emptyHandPrompt.transform.Find("EmptySubtitle");
            if (subTr != null) emptyPromptSubtitle = subTr.GetComponent<TextMeshProUGUI>();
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

            if (CardEffectEngine.Instance != null)
            {
                CardEffectEngine.Instance.LoadHandState(slotStates, out unlockedSlotCount, out selectedIndex);
            }

            EnsureCardInstances();
            BindAllCards();
            RefreshHandLayout(instantSnap: true);
            SyncEffectsAndSave(save: false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (cardBodySprite != null) Destroy(cardBodySprite);
            if (cardOutlineSprite != null) Destroy(cardOutlineSprite);
            if (cardPillSprite != null) Destroy(cardPillSprite);
            if (bodyTex != null) Destroy(bodyTex);
            if (outlineTex != null) Destroy(outlineTex);
            if (pillTex != null) Destroy(pillTex);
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
        }

        private void HandleSkinApplied(SkinPreset preset, bool userInitiated)
        {
            if (preset == null) return;
            currentPillColor = preset.pill;
            currentFocusedPillText = preset.boostPillText;
            ApplyTheme(preset.cardFocusedBorder, preset.cardUnfocusedBorder, preset.cardSlotTag, preset.cardBackground, preset.textPrimary, preset.textSecondary);
            ApplyEmptyPromptTheme(preset);
        }

        private void ApplyEmptyPromptTheme(SkinPreset preset)
        {
            if (preset == null) return;
            if (emptyPromptBg != null) emptyPromptBg.color = preset.surface;
            if (emptyPromptBorder != null) emptyPromptBorder.color = new Color(preset.primary.r, preset.primary.g, preset.primary.b, 0.38f);
            if (emptyPromptTitle != null) emptyPromptTitle.color = preset.primary;
            if (emptyPromptSubtitle != null) emptyPromptSubtitle.color = preset.textSecondary;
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
                        spawnedCards[i].SetThemeColors(focusedBorder, unfocusedBorder, slotTag, cardBg, titleColor, descColor, currentPillColor, currentFocusedPillText);
                    }
                }
            }
        }

        public void EnsureCardInstances()
        {
            if (handContainer == null) return;

            if (emptyHandPrompt != null)
            {
                emptyHandPrompt.SetActive(unlockedSlotCount == 0);
            }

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
            GameObject cardObj = new GameObject($"CardSlot_{index}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Mask), typeof(HandCardUI));
            cardObj.transform.SetParent(handContainer, false);

            RectTransform rt = cardObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(230f, 310f);

            UnityEngine.UI.Image bg = cardObj.GetComponent<UnityEngine.UI.Image>();
            if (cardBodySprite != null)
            {
                bg.sprite = cardBodySprite;
                bg.type = UnityEngine.UI.Image.Type.Sliced;
            }
            bg.color = currentCardBg;

            UnityEngine.UI.Mask cardMask = cardObj.GetComponent<UnityEngine.UI.Mask>();
            cardMask.showMaskGraphic = true;

            // Top rarity accent bar (clipped cleanly to top rounded corners by Mask)
            GameObject accentObj = new GameObject("RarityAccentBar", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            accentObj.transform.SetParent(cardObj.transform, false);
            RectTransform accentRt = accentObj.GetComponent<RectTransform>();
            accentRt.anchorMin = new Vector2(0f, 1f);
            accentRt.anchorMax = new Vector2(1f, 1f);
            accentRt.pivot = new Vector2(0.5f, 1f);
            accentRt.anchoredPosition = Vector2.zero;
            accentRt.sizeDelta = new Vector2(0f, 9f);
            UnityEngine.UI.Image accentImg = accentObj.GetComponent<UnityEngine.UI.Image>();
            accentImg.color = currentSlotTag;
            accentImg.raycastTarget = false;

            // Level & Rarity badge text
            GameObject slotObj = new GameObject("SlotText", typeof(RectTransform), typeof(TextMeshProUGUI));
            slotObj.transform.SetParent(cardObj.transform, false);
            RectTransform slotRt = slotObj.GetComponent<RectTransform>();
            slotRt.anchoredPosition = new Vector2(0f, 118f);
            slotRt.sizeDelta = new Vector2(202f, 28f);
            TextMeshProUGUI slotTMP = slotObj.GetComponent<TextMeshProUGUI>();
            slotTMP.alignment = TextAlignmentOptions.Center;
            slotTMP.fontSize = 17f;
            slotTMP.enableAutoSizing = true;
            slotTMP.fontSizeMin = 12f;
            slotTMP.fontSizeMax = 17f;
            slotTMP.textWrappingMode = TextWrappingModes.NoWrap;
            slotTMP.fontStyle = FontStyles.Bold;
            slotTMP.characterSpacing = 3f;
            slotTMP.color = currentSlotTag;
            slotTMP.raycastTarget = false;

            // Card Title
            GameObject titleObj = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(cardObj.transform, false);
            RectTransform titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0f, 58f);
            titleRt.sizeDelta = new Vector2(200f, 64f);
            TextMeshProUGUI titleTMP = titleObj.GetComponent<TextMeshProUGUI>();
            titleTMP.alignment = TextAlignmentOptions.Center;
            titleTMP.fontSize = 24f;
            titleTMP.enableAutoSizing = true;
            titleTMP.fontSizeMin = 17f;
            titleTMP.fontSizeMax = 24f;
            titleTMP.fontStyle = FontStyles.Bold;
            titleTMP.characterSpacing = 2.5f;
            titleTMP.color = currentTitleColor;
            titleTMP.raycastTarget = false;

            // Recessed rounded stat panel behind DescText
            GameObject statPanelObj = new GameObject("StatPanel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            statPanelObj.transform.SetParent(cardObj.transform, false);
            RectTransform statPanelRt = statPanelObj.GetComponent<RectTransform>();
            statPanelRt.anchoredPosition = new Vector2(0f, -28f);
            statPanelRt.sizeDelta = new Vector2(198f, 82f);
            UnityEngine.UI.Image statPanelImg = statPanelObj.GetComponent<UnityEngine.UI.Image>();
            if (cardPillSprite != null)
            {
                statPanelImg.sprite = cardPillSprite;
                statPanelImg.type = UnityEngine.UI.Image.Type.Sliced;
            }
            statPanelImg.color = currentPillColor;
            statPanelImg.raycastTarget = false;

            GameObject descObj = new GameObject("DescText", typeof(RectTransform), typeof(TextMeshProUGUI));
            descObj.transform.SetParent(statPanelObj.transform, false);
            RectTransform descRt = descObj.GetComponent<RectTransform>();
            descRt.anchorMin = Vector2.zero;
            descRt.anchorMax = Vector2.one;
            descRt.offsetMin = new Vector2(10f, 6f);
            descRt.offsetMax = new Vector2(-10f, -6f);
            TextMeshProUGUI descTMP = descObj.GetComponent<TextMeshProUGUI>();
            descTMP.alignment = TextAlignmentOptions.Center;
            descTMP.fontSize = 18f;
            descTMP.enableAutoSizing = true;
            descTMP.fontSizeMin = 13f;
            descTMP.fontSizeMax = 18f;
            descTMP.fontStyle = FontStyles.Bold;
            descTMP.characterSpacing = 1f;
            descTMP.color = currentDescColor;
            descTMP.raycastTarget = false;

            // High-contrast Status Pill (FOCUSED · 2X / PASSIVE · 1X)
            GameObject statusPillObj = new GameObject("StatusPill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            statusPillObj.transform.SetParent(cardObj.transform, false);
            RectTransform statusPillRt = statusPillObj.GetComponent<RectTransform>();
            statusPillRt.anchoredPosition = new Vector2(0f, -112f);
            statusPillRt.sizeDelta = new Vector2(198f, 36f);
            UnityEngine.UI.Image statusPillImg = statusPillObj.GetComponent<UnityEngine.UI.Image>();
            if (cardPillSprite != null)
            {
                statusPillImg.sprite = cardPillSprite;
                statusPillImg.type = UnityEngine.UI.Image.Type.Sliced;
            }
            statusPillImg.color = currentPillColor;
            statusPillImg.raycastTarget = false;

            GameObject statusObj = new GameObject("StatusText", typeof(RectTransform), typeof(TextMeshProUGUI));
            statusObj.transform.SetParent(statusPillObj.transform, false);
            RectTransform statusRt = statusObj.GetComponent<RectTransform>();
            statusRt.anchorMin = Vector2.zero;
            statusRt.anchorMax = Vector2.one;
            statusRt.offsetMin = new Vector2(8f, 0f);
            statusRt.offsetMax = new Vector2(-8f, 0f);
            TextMeshProUGUI statusTMP = statusObj.GetComponent<TextMeshProUGUI>();
            statusTMP.alignment = TextAlignmentOptions.Center;
            statusTMP.fontSize = 15f;
            statusTMP.textWrappingMode = TextWrappingModes.NoWrap;
            statusTMP.fontStyle = FontStyles.Bold;
            statusTMP.characterSpacing = 2.5f;
            statusTMP.raycastTarget = false;

            // Hollow anti-aliased 9-sliced border sits on top of everything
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
            borderObj.transform.SetAsLastSibling();

            HandCardUI ui = cardObj.GetComponent<HandCardUI>();
            ui.SetReferences(rt, borderImg, slotTMP, titleTMP, descTMP, statusTMP, accentImg, statPanelImg, statusPillImg);
            ui.SetThemeColors(currentFocusedBorder, currentUnfocusedBorder, currentSlotTag, currentCardBg, currentTitleColor, currentDescColor, currentPillColor, currentFocusedPillText);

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

            // Scrubbing/hovering is purely for viewing; deliberate tap (OnCardClicked) switches focus.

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
                bool focused = (i == selectedIndex);

                if (hasHover)
                {
                    if (i == hoverIndex)
                    {
                        // Hovered card: lifts, straightens and enlarges for viewing without stealing focus
                        posX = Mathf.Clamp(posX, -maxX, maxX);
                        posY = hoverY;
                        rotZ = 0f;
                        scale = hoverScale;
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
            BindAllCards();
            RefreshHandLayout(instantSnap: false);
            SyncEffectsAndSave(save: true);
            CardSlotManager.Instance?.UpdateUI();
        }

        private void OnCardClicked(HandCardUI clickedCard)
        {
            SelectCard(clickedCard.SlotIndex);
        }

        public bool UnlockNewSlot(System.Action onCompleted = null)
        {
            if (unlockedSlotCount >= maxSlots) return false;
            int targetSlot = unlockedSlotCount;

            OpenDraftForSlot(targetSlot, null, chosen =>
            {
                unlockedSlotCount++;
                slotStates[targetSlot] = new CardSlotState
                {
                    cardId = chosen.id,
                    level = 1,
                    isAssigned = true
                };
                selectedIndex = targetSlot;
                EnsureCardInstances();
                BindAllCards();
                RefreshHandLayout(instantSnap: false);
                SyncEffectsAndSave(save: true);
                CardSlotManager.Instance?.UpdateUI();
                onCompleted?.Invoke();
            });
            return true;
        }

        public bool RerollFocusedSlot(System.Action onCompleted = null)
        {
            if (!HasFocusedCard) return false;
            int targetSlot = selectedIndex;
            string currentId = slotStates[targetSlot].cardId;
            int keepLevel = Mathf.Max(1, slotStates[targetSlot].level);

            OpenDraftForSlot(targetSlot, currentId, chosen =>
            {
                slotStates[targetSlot] = new CardSlotState
                {
                    cardId = chosen.id,
                    level = keepLevel,
                    isAssigned = true
                };
                BindAllCards();
                RefreshHandLayout(instantSnap: false);
                SyncEffectsAndSave(save: true);
                CardSlotManager.Instance?.UpdateUI();
                onCompleted?.Invoke();
            });
            return true;
        }

        public bool UpgradeFocusedCard()
        {
            if (!HasFocusedCard) return false;
            slotStates[selectedIndex].level = Mathf.Max(1, slotStates[selectedIndex].level) + 1;
            BindAllCards();
            RefreshHandLayout(instantSnap: false);
            SyncEffectsAndSave(save: true);
            JuicyAudioManager.Instance?.PlaySlotUnlock();
            MobileHaptics.TriggerMediumImpact();
            CardSlotManager.Instance?.UpdateUI();
            return true;
        }

        public long GetFocusedUpgradeCost()
        {
            if (!HasFocusedCard) return 0;
            if (!CardPoolCatalog.TryGetById(slotStates[selectedIndex].cardId, out CardDefinition def)) return 0;
            return def.GetUpgradeCost(slotStates[selectedIndex].level);
        }

        public long GetFocusedRerollCost()
        {
            if (!HasFocusedCard) return 0;
            return 75L * Mathf.Max(1, slotStates[selectedIndex].level);
        }

        public int FocusedLevel => HasFocusedCard ? Mathf.Max(1, slotStates[selectedIndex].level) : 0;
        public bool HasFocusedCard => unlockedSlotCount > 0 && selectedIndex >= 0 && selectedIndex < unlockedSlotCount && slotStates[selectedIndex].isAssigned;

        public bool IsFocusedCardMaxed()
        {
            if (!HasFocusedCard) return false;
            if (!CardPoolCatalog.TryGetById(slotStates[selectedIndex].cardId, out CardDefinition def)) return false;
            if (def.archetype == CardArchetype.CouponPress && CardEffectEngine.Instance != null)
            {
                return CardEffectEngine.Instance.DispenserCostMultiplier <= 0.5501;
            }
            return false;
        }

        private void OpenDraftForSlot(int slotIndex, string excludeId, System.Action<CardDefinition> onChosen)
        {
            EnsureDraftOverlay();
            if (draftOverlay != null)
            {
                string prompt;
                if (excludeId == null)
                {
                    prompt = "DRAFT CARD FOR SLOT #" + (slotIndex + 1);
                }
                else
                {
                    string currentTitle = CardPoolCatalog.TryGetById(excludeId, out CardDefinition existing) ? existing.title : "FOCUSED CARD";
                    prompt = "REPLACES SLOT #" + (slotIndex + 1) + " (" + currentTitle + ")";
                }
                draftOverlay.OpenDraft(prompt, excludeId, onChosen);
            }
            else
            {
                CardDefinition[] fallback = new CardDefinition[3];
                int count = CardPoolCatalog.RollDraftOptions(fallback, excludeId);
                if (count > 0) onChosen?.Invoke(fallback[0]);
            }
        }

        private void EnsureDraftOverlay()
        {
            if (draftOverlay != null) return;
            draftOverlay = CardDraftOverlay.Instance;
            if (draftOverlay != null) return;

            Transform parent = handContainer != null && handContainer.parent != null ? handContainer.parent : transform;
            GameObject overlayObj = new GameObject("CardDraftOverlay", typeof(RectTransform), typeof(CanvasGroup), typeof(UnityEngine.UI.Image), typeof(CardDraftOverlay));
            overlayObj.transform.SetParent(parent, false);
            overlayObj.transform.SetAsLastSibling();
            draftOverlay = overlayObj.GetComponent<CardDraftOverlay>();
        }

        private void BindAllCards()
        {
            for (int i = 0; i < spawnedCards.Count && i < slotStates.Length; i++)
            {
                if (i >= unlockedSlotCount || !slotStates[i].isAssigned) continue;
                if (CardPoolCatalog.TryGetById(slotStates[i].cardId, out CardDefinition def))
                {
                    spawnedCards[i].BindCardData(def, slotStates[i].level, i == selectedIndex);
                }
            }
        }

        private void SyncEffectsAndSave(bool save)
        {
            if (CardEffectEngine.Instance == null) return;
            CardEffectEngine.Instance.RecalculateModifiers(slotStates, unlockedSlotCount, selectedIndex);
            if (save)
            {
                CardEffectEngine.Instance.SaveHandState(slotStates, unlockedSlotCount, selectedIndex);
            }
        }

        public int UnlockedSlotCount => unlockedSlotCount;
        public int MaxSlots => maxSlots;
    }
}
