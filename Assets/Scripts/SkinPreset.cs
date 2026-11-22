using System;
using UnityEngine;

namespace Snapple.Juice
{
    /// <summary>
    /// Immutable-by-convention palette describing one purchasable/equippable look for the whole game.
    /// Preset index 0 reproduces the original factory styling exactly.
    /// </summary>
    [Serializable]
    public sealed class SkinPreset
    {
        public string id;
        public string displayName;
        public string description;

        [Header("Split Swatch Colors")]
        public Color primary;
        public Color secondary;
        public Color tertiary;

        [Header("Surfaces")]
        public Color background;
        public Color surface;
        public Color pill;
        public Color boostPill;
        public Color navBar;

        [Header("Tab Buttons")]
        public Color activeTab;
        public Color activeTabPressed;
        public Color inactiveTab;
        public Color inactiveTabPressed;
        public Color inactiveText;

        [Header("Action Buttons")]
        public Color dispenserBody;
        public Color dispenserPressed;
        public Color dispenserShadow;
        public Color unlockBody;
        public Color unlockPressed;
        public Color unlockShadow;

        [Header("Particles")]
        public Color burstA;
        public Color burstB;

        [Header("Main Tapper Button")]
        public Color tapperBody;
        public Color tapperShadow;
        public Color tapperHighlight;
        public Color durabilityFill;

        [Header("Crack & Fractures")]
        public Color crackColor;

        [Header("Floating Scores")]
        public Color floatingScoreNormal;
        public Color floatingScoreCrit;

        [Header("Card Hand (Tab 3)")]
        public Color cardFocusedBorder;
        public Color cardUnfocusedBorder;
        public Color cardSlotTag;
        public Color cardBackground;

        [Header("Typography")]
        public Color textPrimary = Color.white;
        public Color textSecondary = new Color(0.72f, 0.78f, 0.86f, 1f);
        public Color activeTabText = Color.white;
        public Color boostPillText = new Color(0.08f, 0.08f, 0.10f, 1f);
    }

    /// <summary>
    /// Built-in skin catalogue. Index 0 is the original game look; 1..3 are alternates.
    /// </summary>
    public static class SkinPresets
    {
        public const int Count = 4;

        public static SkinPreset[] CreateDefaults()
        {
            return new SkinPreset[]
            {
                new SkinPreset
                {
                    id = "obsidian_gold",
                    displayName = "Obsidian & Gold",
                    description = "The original factory look: deep slate with cyan and gold.",
                    primary = new Color(0.25f, 0.85f, 0.75f, 1f),
                    secondary = new Color(1f, 0.85f, 0.25f, 1f),
                    tertiary = new Color(0.35f, 0.88f, 0.80f, 1f),
                    background = new Color(0.06f, 0.08f, 0.11f, 1f),
                    surface = new Color(0.10f, 0.13f, 0.18f, 0.95f),
                    pill = new Color(0.12f, 0.16f, 0.22f, 0.9f),
                    boostPill = new Color(1f, 0.85f, 0.25f, 1f),
                    navBar = new Color(0.08f, 0.10f, 0.14f, 0.98f),
                    activeTab = new Color(0.18f, 0.24f, 0.32f, 1f),
                    activeTabPressed = new Color(0.24f, 0.32f, 0.42f, 1f),
                    inactiveTab = new Color(0.08f, 0.10f, 0.14f, 0.6f),
                    inactiveTabPressed = new Color(0.14f, 0.18f, 0.24f, 0.85f),
                    inactiveText = new Color(0.48f, 0.56f, 0.66f, 1f),
                    dispenserBody = new Color(0.25f, 0.85f, 0.75f, 1f),
                    dispenserPressed = new Color(0.40f, 0.92f, 0.83f, 1f),
                    dispenserShadow = new Color(0.06f, 0.24f, 0.21f, 1f),
                    unlockBody = new Color(0.25f, 0.85f, 0.75f, 1f),
                    unlockPressed = new Color(0.40f, 0.92f, 0.83f, 1f),
                    unlockShadow = new Color(0.06f, 0.24f, 0.21f, 1f),
                    burstA = new Color(1f, 0.85f, 0.2f, 1f),
                    burstB = new Color(0.25f, 0.85f, 0.75f, 1f),
                    tapperBody = new Color(0.25f, 0.85f, 0.75f, 1f),
                    tapperShadow = new Color(0.06f, 0.24f, 0.21f, 1f),
                    tapperHighlight = new Color(0.40f, 0.92f, 0.83f, 0.90f),
                    durabilityFill = new Color(1f, 0.85f, 0.25f, 1f),
                    crackColor = new Color(1f, 0.95f, 0.75f, 0.95f),
                    floatingScoreNormal = new Color(1f, 0.85f, 0.25f, 1f),
                    floatingScoreCrit = new Color(0.25f, 0.85f, 0.75f, 1f),
                    cardFocusedBorder = new Color(1f, 0.85f, 0.25f, 1f),
                    cardUnfocusedBorder = new Color(0.20f, 0.25f, 0.33f, 1f),
                    cardSlotTag = new Color(0.25f, 0.85f, 0.75f, 1f),
                    cardBackground = new Color(0.10f, 0.13f, 0.18f, 0.98f)
                },
                new SkinPreset
                {
                    id = "neon_synthwave",
                    displayName = "Neon Synthwave",
                    description = "Retro night drive: hot magenta against laser cyan.",
                    primary = new Color(1f, 0.17f, 0.52f, 1f),
                    secondary = new Color(0f, 0.95f, 1f, 1f),
                    tertiary = new Color(0.70f, 0.45f, 1f, 1f),
                    background = new Color(0.07f, 0.035f, 0.11f, 1f),
                    surface = new Color(0.15f, 0.07f, 0.22f, 0.95f),
                    pill = new Color(0.18f, 0.08f, 0.26f, 0.9f),
                    boostPill = new Color(0f, 0.85f, 0.92f, 1f),
                    navBar = new Color(0.10f, 0.045f, 0.16f, 0.98f),
                    activeTab = new Color(0.32f, 0.09f, 0.36f, 1f),
                    activeTabPressed = new Color(0.45f, 0.14f, 0.50f, 1f),
                    inactiveTab = new Color(0.10f, 0.045f, 0.16f, 0.6f),
                    inactiveTabPressed = new Color(0.20f, 0.09f, 0.28f, 0.85f),
                    inactiveText = new Color(0.62f, 0.45f, 0.75f, 1f),
                    dispenserBody = new Color(1f, 0.17f, 0.52f, 1f),
                    dispenserPressed = new Color(1f, 0.40f, 0.68f, 1f),
                    dispenserShadow = new Color(0.50f, 0.05f, 0.26f, 1f),
                    unlockBody = new Color(1f, 0.17f, 0.52f, 1f),
                    unlockPressed = new Color(1f, 0.40f, 0.68f, 1f),
                    unlockShadow = new Color(0.50f, 0.05f, 0.26f, 1f),
                    burstA = new Color(1f, 0.17f, 0.52f, 1f),
                    burstB = new Color(0f, 0.95f, 1f, 1f),
                    tapperBody = new Color(1f, 0.17f, 0.52f, 1f),
                    tapperShadow = new Color(0.48f, 0.05f, 0.25f, 1f),
                    tapperHighlight = new Color(0f, 0.95f, 1f, 0.85f),
                    durabilityFill = new Color(0f, 0.95f, 1f, 1f),
                    crackColor = new Color(0f, 0.95f, 1f, 0.95f),
                    floatingScoreNormal = new Color(0f, 0.95f, 1f, 1f),
                    floatingScoreCrit = new Color(1f, 0.17f, 0.52f, 1f),
                    cardFocusedBorder = new Color(0f, 0.95f, 1f, 1f),
                    cardUnfocusedBorder = new Color(0.32f, 0.15f, 0.42f, 1f),
                    cardSlotTag = new Color(0f, 0.95f, 1f, 1f),
                    cardBackground = new Color(0.15f, 0.07f, 0.22f, 0.98f)
                },
                new SkinPreset
                {
                    id = "molten_forge",
                    displayName = "Molten Forge",
                    description = "Volcanic soot and forged iron with incandescent ember orange and molten gold.",
                    primary = new Color(0.95f, 0.34f, 0.12f, 1f),
                    secondary = new Color(1f, 0.82f, 0.24f, 1f),
                    tertiary = new Color(1f, 0.56f, 0.22f, 1f),
                    background = new Color(0.075f, 0.045f, 0.040f, 1f),
                    surface = new Color(0.145f, 0.085f, 0.070f, 0.95f),
                    pill = new Color(0.185f, 0.105f, 0.085f, 0.9f),
                    boostPill = new Color(1f, 0.82f, 0.24f, 1f),
                    navBar = new Color(0.095f, 0.055f, 0.048f, 0.98f),
                    activeTab = new Color(0.30f, 0.14f, 0.10f, 1f),
                    activeTabPressed = new Color(0.42f, 0.19f, 0.13f, 1f),
                    inactiveTab = new Color(0.10f, 0.055f, 0.048f, 0.6f),
                    inactiveTabPressed = new Color(0.20f, 0.10f, 0.08f, 0.85f),
                    inactiveText = new Color(0.68f, 0.54f, 0.48f, 1f),
                    dispenserBody = new Color(0.95f, 0.34f, 0.12f, 1f),
                    dispenserPressed = new Color(1f, 0.50f, 0.24f, 1f),
                    dispenserShadow = new Color(0.46f, 0.12f, 0.03f, 1f),
                    unlockBody = new Color(0.95f, 0.34f, 0.12f, 1f),
                    unlockPressed = new Color(1f, 0.50f, 0.24f, 1f),
                    unlockShadow = new Color(0.46f, 0.12f, 0.03f, 1f),
                    burstA = new Color(1f, 0.82f, 0.24f, 1f),
                    burstB = new Color(0.95f, 0.34f, 0.12f, 1f),
                    tapperBody = new Color(0.95f, 0.34f, 0.12f, 1f),
                    tapperShadow = new Color(0.46f, 0.12f, 0.03f, 1f),
                    tapperHighlight = new Color(1f, 0.78f, 0.28f, 0.88f),
                    durabilityFill = new Color(1f, 0.82f, 0.24f, 1f),
                    crackColor = new Color(1f, 0.92f, 0.62f, 0.95f),
                    floatingScoreNormal = new Color(1f, 0.82f, 0.24f, 1f),
                    floatingScoreCrit = new Color(0.95f, 0.34f, 0.12f, 1f),
                    cardFocusedBorder = new Color(1f, 0.82f, 0.24f, 1f),
                    cardUnfocusedBorder = new Color(0.32f, 0.18f, 0.14f, 1f),
                    cardSlotTag = new Color(0.95f, 0.34f, 0.12f, 1f),
                    cardBackground = new Color(0.145f, 0.085f, 0.070f, 0.98f)
                },
                new SkinPreset
                {
                    id = "chalk_vermilion",
                    displayName = "Chalk & Vermilion",
                    description = "Warm alabaster studio paper with bold vermilion red and charcoal ink.",
                    primary = new Color(0.91f, 0.27f, 0.17f, 1f),
                    secondary = new Color(0.10f, 0.115f, 0.14f, 1f),
                    tertiary = new Color(0.76f, 0.24f, 0.16f, 1f),
                    background = new Color(0.957f, 0.945f, 0.918f, 1f),
                    surface = new Color(1f, 0.992f, 0.976f, 0.97f),
                    pill = new Color(0.91f, 0.89f, 0.847f, 0.95f),
                    boostPill = new Color(0.10f, 0.115f, 0.14f, 1f),
                    navBar = new Color(0.918f, 0.898f, 0.855f, 0.98f),
                    activeTab = new Color(0.85f, 0.824f, 0.773f, 1f),
                    activeTabPressed = new Color(0.79f, 0.76f, 0.705f, 1f),
                    inactiveTab = new Color(0.918f, 0.898f, 0.855f, 0.75f),
                    inactiveTabPressed = new Color(0.86f, 0.835f, 0.785f, 0.9f),
                    inactiveText = new Color(0.43f, 0.415f, 0.39f, 1f),
                    dispenserBody = new Color(0.91f, 0.27f, 0.17f, 1f),
                    dispenserPressed = new Color(0.96f, 0.40f, 0.28f, 1f),
                    dispenserShadow = new Color(0.56f, 0.13f, 0.06f, 1f),
                    unlockBody = new Color(0.91f, 0.27f, 0.17f, 1f),
                    unlockPressed = new Color(0.96f, 0.40f, 0.28f, 1f),
                    unlockShadow = new Color(0.56f, 0.13f, 0.06f, 1f),
                    burstA = new Color(0.91f, 0.27f, 0.17f, 1f),
                    burstB = new Color(0.10f, 0.115f, 0.14f, 1f),
                    tapperBody = new Color(0.91f, 0.27f, 0.17f, 1f),
                    tapperShadow = new Color(0.56f, 0.13f, 0.06f, 1f),
                    tapperHighlight = new Color(1f, 0.96f, 0.91f, 0.85f),
                    durabilityFill = new Color(0.10f, 0.115f, 0.14f, 1f),
                    crackColor = new Color(1f, 0.965f, 0.91f, 0.95f),
                    floatingScoreNormal = new Color(0.10f, 0.115f, 0.14f, 1f),
                    floatingScoreCrit = new Color(0.91f, 0.27f, 0.17f, 1f),
                    cardFocusedBorder = new Color(0.91f, 0.27f, 0.17f, 1f),
                    cardUnfocusedBorder = new Color(0.835f, 0.812f, 0.76f, 1f),
                    cardSlotTag = new Color(0.91f, 0.27f, 0.17f, 1f),
                    cardBackground = new Color(0.985f, 0.976f, 0.955f, 0.98f),
                    textPrimary = new Color(0.10f, 0.115f, 0.14f, 1f),
                    textSecondary = new Color(0.36f, 0.35f, 0.325f, 1f),
                    activeTabText = new Color(0.10f, 0.115f, 0.14f, 1f),
                    boostPillText = new Color(0.957f, 0.945f, 0.918f, 1f)
                }
            };
        }
    }
}

