using TMPro;
using UnityEngine;

namespace Snapple.Juice
{
    /// <summary>
    /// Drives the Skin Shop tab: refreshes the cards, and when the player equips a skin plays the
    /// diagonal wipe on the hero banner (spring-driven split line + scale punch), audio, haptics and particles.
    /// Zero allocations per frame; the spring sleeps once settled.
    /// </summary>
    public class SkinShopController : MonoBehaviour
    {
        [Header("Hero Banner")]
        [SerializeField] private DiagonalSplitGraphic heroSwatch;
        [SerializeField] private RectTransform heroRect;
        [SerializeField] private TextMeshProUGUI heroNameText;
        [SerializeField] private TextMeshProUGUI heroDescText;

        [Header("Cards")]
        [SerializeField] private SkinShopItemUI[] items;

        [Header("Wipe Spring")]
        [SerializeField] private float wipeStiffness = 190f;
        [SerializeField] private float wipeDamping = 10f;
        [SerializeField] private float punchScale = 1.06f;

        private float wipeOffset;
        private float wipeVelocity;
        private float scale = 1f;
        private float scaleVelocity;
        private bool animating;

        private const float SettleEpsilon = 0.0005f;

        private void Awake()
        {
            EnsureCardSlotsForCatalog();
        }

        private void EnsureCardSlotsForCatalog()
        {
            int targetCount = SkinPresets.Count;
            if (items == null || items.Length == 0 || items.Length >= targetCount) return;

            SkinShopItemUI template = items[items.Length - 1];
            if (template == null) return;

            SkinShopItemUI[] expanded = new SkinShopItemUI[targetCount];
            for (int i = 0; i < items.Length; i++)
            {
                expanded[i] = items[i];
            }

            Transform cardParent = template.transform.parent;
            for (int i = items.Length; i < targetCount; i++)
            {
                SkinShopItemUI clone = Instantiate(template, cardParent);
                clone.gameObject.name = "SkinCard_" + (i + 1);
                clone.SetPresetIndex(i);
                expanded[i] = clone;
            }

            items = expanded;

            // Reflow cards vertically so 4+ skins fit cleanly between the hero banner and bottom nav bar.
            const float cardHeight = 156f;
            const float stepY = 172f;
            const float startY = 125f;
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null) continue;
                RectTransform rt = items[i].GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.sizeDelta = new Vector2(rt.sizeDelta.x, cardHeight);
                    rt.anchoredPosition = new Vector2(0f, startY - i * stepY);
                }
            }

            if (heroRect != null)
            {
                heroRect.anchoredPosition = new Vector2(0f, 340f);
                heroRect.sizeDelta = new Vector2(heroRect.sizeDelta.x, 200f);
            }

            if (heroSwatch != null)
            {
                RectTransform swatchRt = heroSwatch.rectTransform;
                swatchRt.sizeDelta = new Vector2(swatchRt.sizeDelta.x, 200f);
            }
        }

        private void OnEnable()
        {
            SkinManager.SkinApplied += HandleSkinApplied;
            RefreshAll();
        }

        private void OnDisable()
        {
            SkinManager.SkinApplied -= HandleSkinApplied;
        }

        private void HandleSkinApplied(SkinPreset preset, bool userInitiated)
        {
            RefreshAll();

            if (!userInitiated) return;

            // Start with the whole banner showing the new secondary color, then spring the diagonal across.
            wipeOffset = 1.1f;
            wipeVelocity = 0f;
            scale = punchScale;
            scaleVelocity = 0f;
            animating = true;
            if (heroSwatch != null) heroSwatch.SetSplitOffset(wipeOffset);

            MobileHaptics.TriggerMediumImpact();
            if (JuicyAudioManager.Instance != null) JuicyAudioManager.Instance.PlaySlotUnlock();
            if (JuicyParticleController.Instance != null && heroRect != null)
            {
                JuicyParticleController.Instance.PlayBurst(heroRect.position);
            }
        }

        private void RefreshAll()
        {
            SkinManager mgr = SkinManager.Instance;
            if (mgr == null) return;

            SkinPreset active = mgr.ActivePreset;

            if (heroSwatch != null)
            {
                heroSwatch.SetColors(active.primary, active.secondary, active.background);
            }

            if (heroNameText != null) heroNameText.SetText(active.displayName);
            if (heroDescText != null) heroDescText.SetText(active.description);

            if (items == null) return;
            for (int i = 0; i < items.Length; i++)
            {
                SkinShopItemUI item = items[i];
                if (item == null) continue;
                item.Refresh(mgr.GetPreset(item.PresetIndex), active, item.PresetIndex == mgr.ActiveIndex);
            }
        }

        private void Update()
        {
            if (!animating) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);

            float force = -wipeStiffness * wipeOffset - wipeDamping * wipeVelocity;
            wipeVelocity += force * dt;
            wipeOffset += wipeVelocity * dt;

            float scaleDisp = scale - 1f;
            float scaleForce = -320f * scaleDisp - 16f * scaleVelocity;
            scaleVelocity += scaleForce * dt;
            scale += scaleVelocity * dt;

            bool settled = Mathf.Abs(wipeOffset) < SettleEpsilon && Mathf.Abs(wipeVelocity) < SettleEpsilon
                           && Mathf.Abs(scaleDisp) < SettleEpsilon && Mathf.Abs(scaleVelocity) < SettleEpsilon;

            if (settled)
            {
                wipeOffset = 0f;
                scale = 1f;
                animating = false;
            }

            if (heroSwatch != null) heroSwatch.SetSplitOffset(wipeOffset);
            if (heroRect != null) heroRect.localScale = new Vector3(scale, scale, 1f);
        }
    }
}

