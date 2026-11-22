using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Skins Tab 3's DeckControlBox at startup with 9-sliced rounded procedural sprites
    /// (card body + mask and outer ring border), syncs chrome colors across active SkinPresets,
    /// displays the unlocked slot counter, and drives a zero-GC spring pulse on slot unlock.
    /// </summary>
    public class DeckControlChassis : MonoBehaviour
    {
        [Header("Chrome Images")]
        [SerializeField] private Image cardImage;
        [SerializeField] private Image borderImage;
        [SerializeField] private Image headerBandImage;
        [SerializeField] private Image headerDividerImage;

        [Header("Header Labels")]
        [SerializeField] private TextMeshProUGUI headerTitleText;
        [SerializeField] private TextMeshProUGUI slotCountText;

        [Header("Geometry & Spring")]
        [SerializeField] private float cornerRadius = 22f;
        [SerializeField] private float springStiffness = 320f;
        [SerializeField] private float springDamping = 16f;

        private Texture2D bodyTex;
        private Texture2D ringTex;
        private Sprite bodySprite;
        private Sprite ringSprite;

        private RectTransform slotCountRect;
        private float slotScale = 1f;
        private float slotVelocity;
        private bool springActive;

        private void Awake()
        {
            bodySprite = ProceduralUiSprites.CreateRoundedRect(64, cornerRadius, 0f, out bodyTex);
            if (cardImage != null)
            {
                cardImage.sprite = bodySprite;
                cardImage.type = Image.Type.Sliced;
            }

            if (borderImage != null)
            {
                ringSprite = ProceduralUiSprites.CreateRoundedRect(64, cornerRadius, 2.5f, out ringTex);
                borderImage.sprite = ringSprite;
                borderImage.type = Image.Type.Sliced;
            }

            if (slotCountText != null)
            {
                slotCountRect = slotCountText.rectTransform;
            }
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
            ResetSpring();
        }

        private void OnDestroy()
        {
            DestroyAsset(bodySprite);
            DestroyAsset(ringSprite);
            DestroyAsset(bodyTex);
            DestroyAsset(ringTex);
        }

        private void Update()
        {
            if (!springActive || slotCountRect == null) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            float displacement = slotScale - 1f;
            if (Mathf.Abs(displacement) < 0.0005f && Mathf.Abs(slotVelocity) < 0.0005f)
            {
                slotScale = 1f;
                slotVelocity = 0f;
                slotCountRect.localScale = Vector3.one;
                springActive = false;
                return;
            }

            float force = -springStiffness * displacement - springDamping * slotVelocity;
            slotVelocity += force * dt;
            slotScale += slotVelocity * dt;
            slotCountRect.localScale = new Vector3(slotScale, slotScale, 1f);
        }

        public void SetSlotCount(int unlocked, int max)
        {
            if (slotCountText != null)
            {
                slotCountText.SetText("{0:0} / {1:0} SLOTS", (float)unlocked, (float)max);
            }
        }

        public void PulseSlotCount()
        {
            slotScale = 1.15f;
            slotVelocity = 0f;
            springActive = true;
            if (slotCountRect != null)
            {
                slotCountRect.localScale = new Vector3(slotScale, slotScale, 1f);
            }
        }

        public void ApplyTheme(SkinPreset preset)
        {
            if (preset == null) return;

            if (cardImage != null)
            {
                cardImage.color = preset.surface;
            }

            if (borderImage != null)
            {
                borderImage.color = new Color(preset.primary.r, preset.primary.g, preset.primary.b, 0.42f);
            }

            if (headerBandImage != null)
            {
                headerBandImage.color = Color.Lerp(preset.surface, preset.pill, 0.65f);
            }

            if (headerDividerImage != null)
            {
                headerDividerImage.color = new Color(preset.primary.r, preset.primary.g, preset.primary.b, 0.25f);
            }

            if (headerTitleText != null)
            {
                headerTitleText.color = preset.textSecondary;
            }

            if (slotCountText != null)
            {
                slotCountText.color = preset.primary;
            }
        }

        private void HandleSkinApplied(SkinPreset preset, bool userInitiated)
        {
            ApplyTheme(preset);
        }

        private void ResetSpring()
        {
            slotScale = 1f;
            slotVelocity = 0f;
            springActive = false;
            if (slotCountRect != null)
            {
                slotCountRect.localScale = Vector3.one;
            }
        }

        private static void DestroyAsset(Object asset)
        {
            if (asset != null) Destroy(asset);
        }
    }
}

