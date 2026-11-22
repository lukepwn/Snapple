using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snapple.Juice
{
    /// <summary>
    /// One selectable skin card in the shop: diagonal split swatch, name, description and an Equip button.
    /// </summary>
    public class SkinShopItemUI : MonoBehaviour
    {
        [SerializeField] private int presetIndex;
        [SerializeField] private Image cardBackground;
        [SerializeField] private DiagonalSplitGraphic swatch;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI descText;
        [SerializeField] private TextMeshProUGUI equipLabel;
        [SerializeField] private JuicyButton equipButton;

        private static readonly Color IdleButtonColor = new Color(0.20f, 0.25f, 0.33f, 1f);
        private static readonly Color IdleButtonPressed = new Color(0.30f, 0.36f, 0.46f, 1f);
        private static readonly Color IdleButtonShadow = new Color(0.08f, 0.10f, 0.14f, 1f);
        private static readonly Color EquippedLabelColor = new Color(0.05f, 0.07f, 0.10f, 1f);

        public int PresetIndex => presetIndex;
        public RectTransform SwatchRect => swatch != null ? swatch.rectTransform : null;

        public void SetPresetIndex(int index)
        {
            presetIndex = index;
        }

        /// <summary>Wired to the equip button's onClick.</summary>
        public void OnEquipClicked()
        {
            if (SkinManager.Instance != null)
            {
                SkinManager.Instance.ApplySkin(presetIndex);
            }
        }

        public void Refresh(SkinPreset preset, SkinPreset active, bool equipped)
        {
            if (swatch != null)
            {
                swatch.SetColors(preset.primary, preset.secondary, preset.background);
            }

            if (nameText != null)
            {
                nameText.SetText(preset.displayName);
                nameText.color = active.textPrimary;
            }

            if (descText != null)
            {
                descText.SetText(preset.description);
                descText.color = active.textSecondary;
            }

            if (cardBackground != null)
            {
                cardBackground.color = equipped
                    ? Color.Lerp(active.surface, active.primary, 0.22f)
                    : active.surface;
            }

            if (equipLabel != null)
            {
                equipLabel.SetText(equipped ? "EQUIPPED" : "EQUIP");
                equipLabel.color = equipped ? EquippedLabelColor : Color.white;
            }

            if (equipButton != null)
            {
                if (equipped)
                {
                    equipButton.SetNormalColor(active.primary);
                    equipButton.SetPressedColor(Color.Lerp(active.primary, Color.white, 0.25f));
                    equipButton.SetShadowColor(Color.Lerp(active.primary, Color.black, 0.55f));
                }
                else
                {
                    equipButton.SetNormalColor(IdleButtonColor);
                    equipButton.SetPressedColor(IdleButtonPressed);
                    equipButton.SetShadowColor(IdleButtonShadow);
                }
            }
        }
    }
}

