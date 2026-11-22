using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// Skins Tab 2's SummaryBox at startup with 9-sliced rounded procedural sprites
    /// (card body + mask, outer ring border, and inner stat tiles), syncs all chrome
    /// colors across active SkinPresets, and drives zero-GC damped harmonic spring
    /// pulses when dispenser rolls land.
    /// </summary>
    public class DispenserSummaryChassis : MonoBehaviour
    {
        [Header("Chrome Images")]
        [SerializeField] private Image cardImage;
        [SerializeField] private Image borderImage;
        [SerializeField] private Image headerBandImage;
        [SerializeField] private Image headerDividerImage;
        [SerializeField] private Image chargesTileImage;
        [SerializeField] private Image critTileImage;

        [Header("Caption Labels")]
        [SerializeField] private TextMeshProUGUI headerTitleText;
        [SerializeField] private TextMeshProUGUI chargesCaptionText;
        [SerializeField] private TextMeshProUGUI critCaptionText;

        [Header("Pulse Targets")]
        [SerializeField] private RectTransform rollsTextTransform;
        [SerializeField] private RectTransform chargesTileTransform;
        [SerializeField] private RectTransform critTileTransform;

        [Header("Geometry & Spring")]
        [SerializeField] private float cornerRadius = 22f;
        [SerializeField] private float tileCornerRadius = 14f;
        [SerializeField] private float springStiffness = 320f;
        [SerializeField] private float springDamping = 16f;

        private Texture2D bodyTex;
        private Texture2D ringTex;
        private Texture2D tileTex;
        private Sprite bodySprite;
        private Sprite ringSprite;
        private Sprite tileSprite;

        private float rollsScale = 1f;
        private float rollsVelocity;
        private float chargesScale = 1f;
        private float chargesVelocity;
        private float critScale = 1f;
        private float critVelocity;
        private bool springsActive;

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

            if (chargesTileImage != null || critTileImage != null)
            {
                tileSprite = ProceduralUiSprites.CreateRoundedRect(64, tileCornerRadius, 0f, out tileTex);
                if (chargesTileImage != null)
                {
                    chargesTileImage.sprite = tileSprite;
                    chargesTileImage.type = Image.Type.Sliced;
                }
                if (critTileImage != null)
                {
                    critTileImage.sprite = tileSprite;
                    critTileImage.type = Image.Type.Sliced;
                }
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
            ResetSprings();
        }

        private void OnDestroy()
        {
            DestroyAsset(bodySprite);
            DestroyAsset(ringSprite);
            DestroyAsset(tileSprite);
            DestroyAsset(bodyTex);
            DestroyAsset(ringTex);
            DestroyAsset(tileTex);
        }

        private void Update()
        {
            if (!springsActive) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            bool anyActive = false;

            anyActive |= StepSpring(rollsTextTransform, ref rollsScale, ref rollsVelocity, dt);
            anyActive |= StepSpring(chargesTileTransform, ref chargesScale, ref chargesVelocity, dt);
            anyActive |= StepSpring(critTileTransform, ref critScale, ref critVelocity, dt);

            springsActive = anyActive;
        }

        public void PulseRoll()
        {
            rollsScale = 1.12f;
            rollsVelocity = 0f;
            springsActive = true;
            if (rollsTextTransform != null)
            {
                rollsTextTransform.localScale = new Vector3(rollsScale, rollsScale, 1f);
            }
        }

        public void PulseCharges(bool isJackpot)
        {
            chargesScale = isJackpot ? 1.13f : 1.07f;
            chargesVelocity = 0f;
            springsActive = true;
            if (chargesTileTransform != null)
            {
                chargesTileTransform.localScale = new Vector3(chargesScale, chargesScale, 1f);
            }
        }

        public void PulseCrit()
        {
            critScale = 1.09f;
            critVelocity = 0f;
            springsActive = true;
            if (critTileTransform != null)
            {
                critTileTransform.localScale = new Vector3(critScale, critScale, 1f);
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

            if (chargesTileImage != null)
            {
                chargesTileImage.color = preset.pill;
            }

            if (critTileImage != null)
            {
                critTileImage.color = preset.pill;
            }

            if (headerTitleText != null)
            {
                headerTitleText.color = preset.textSecondary;
            }

            if (chargesCaptionText != null)
            {
                chargesCaptionText.color = preset.textSecondary;
            }

            if (critCaptionText != null)
            {
                critCaptionText.color = preset.textSecondary;
            }
        }

        private void HandleSkinApplied(SkinPreset preset, bool userInitiated)
        {
            ApplyTheme(preset);
        }

        private bool StepSpring(RectTransform target, ref float scale, ref float velocity, float dt)
        {
            if (target == null)
            {
                scale = 1f;
                velocity = 0f;
                return false;
            }

            float displacement = scale - 1f;
            if (Mathf.Abs(displacement) < 0.0005f && Mathf.Abs(velocity) < 0.0005f)
            {
                if (scale != 1f)
                {
                    scale = 1f;
                    velocity = 0f;
                    target.localScale = Vector3.one;
                }
                return false;
            }

            float force = -springStiffness * displacement - springDamping * velocity;
            velocity += force * dt;
            scale += velocity * dt;
            target.localScale = new Vector3(scale, scale, 1f);
            return true;
        }

        private void ResetSprings()
        {
            rollsScale = 1f;
            rollsVelocity = 0f;
            chargesScale = 1f;
            chargesVelocity = 0f;
            critScale = 1f;
            critVelocity = 0f;
            springsActive = false;

            if (rollsTextTransform != null) rollsTextTransform.localScale = Vector3.one;
            if (chargesTileTransform != null) chargesTileTransform.localScale = Vector3.one;
            if (critTileTransform != null) critTileTransform.localScale = Vector3.one;
        }

        private static void DestroyAsset(Object asset)
        {
            if (asset != null) Destroy(asset);
        }
    }
}

