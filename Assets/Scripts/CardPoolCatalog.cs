using UnityEngine;

namespace Snapple.Juice
{
    public enum CardArchetype
    {
        AutoTapper,
        GoldMint,
        CritCapacitor,
        GoldenReactor,
        BountyHunter,
        OverclockCoil,
        CouponPress,
        PrismCore
    }

    public enum CardRarity
    {
        Common,
        Rare,
        Epic,
        Golden
    }

    public struct CardDefinition
    {
        public string id;
        public string title;
        public string statFormat;
        public CardArchetype archetype;
        public CardRarity rarity;
        public float baseValue;
        public float valuePerLevel;
        public long baseUpgradeCost;
        public float costGrowth;
        public Color accentColor;

        public float EvaluateValue(int level)
        {
            int lv = Mathf.Max(1, level);
            return baseValue + valuePerLevel * (lv - 1);
        }

        public long GetUpgradeCost(int currentLevel)
        {
            int lv = Mathf.Max(1, currentLevel);
            return (long)System.Math.Round(baseUpgradeCost * System.Math.Pow(costGrowth, lv - 1));
        }
    }

    /// <summary>
    /// Static catalog of all passive perk cards available for drafting into Tab 3's hand.
    /// Zero-allocation lookups and draft rolling.
    /// </summary>
    public static class CardPoolCatalog
    {
        private static readonly CardDefinition[] Catalog = new CardDefinition[]
        {
            new CardDefinition
            {
                id = "pulse_drone",
                title = "PULSE DRONE",
                statFormat = "+{0:2} AUTO-TAPS / SEC",
                archetype = CardArchetype.AutoTapper,
                rarity = CardRarity.Common,
                baseValue = 0.5f,
                valuePerLevel = 0.25f,
                baseUpgradeCost = 50,
                costGrowth = 1.55f,
                accentColor = new Color(0.25f, 0.85f, 0.75f, 1f)
            },
            new CardDefinition
            {
                id = "gold_mint",
                title = "GOLD MINT",
                statFormat = "+{0:0}% TAP GOLD / SEC",
                archetype = CardArchetype.GoldMint,
                rarity = CardRarity.Common,
                baseValue = 25f,
                valuePerLevel = 15f,
                baseUpgradeCost = 50,
                costGrowth = 1.55f,
                accentColor = new Color(1f, 0.85f, 0.25f, 1f)
            },
            new CardDefinition
            {
                id = "crit_capacitor",
                title = "CRIT CAPACITOR",
                statFormat = "+{0:1}% CRIT CHANCE",
                archetype = CardArchetype.CritCapacitor,
                rarity = CardRarity.Common,
                baseValue = 3f,
                valuePerLevel = 1.5f,
                baseUpgradeCost = 65,
                costGrowth = 1.60f,
                accentColor = new Color(0.95f, 0.45f, 0.35f, 1f)
            },
            new CardDefinition
            {
                id = "golden_reactor",
                title = "GOLDEN REACTOR",
                statFormat = "+{0:1} 5X CHARGES / MIN",
                archetype = CardArchetype.GoldenReactor,
                rarity = CardRarity.Rare,
                baseValue = 4f,
                valuePerLevel = 1.5f,
                baseUpgradeCost = 100,
                costGrowth = 1.65f,
                accentColor = new Color(1f, 0.72f, 0.15f, 1f)
            },
            new CardDefinition
            {
                id = "bounty_hunter",
                title = "BOUNTY HUNTER",
                statFormat = "+{0:0}% SHATTER BOUNTY",
                archetype = CardArchetype.BountyHunter,
                rarity = CardRarity.Rare,
                baseValue = 15f,
                valuePerLevel = 10f,
                baseUpgradeCost = 120,
                costGrowth = 1.65f,
                accentColor = new Color(0.35f, 0.75f, 1f, 1f)
            },
            new CardDefinition
            {
                id = "overclock_coil",
                title = "OVERCLOCK COIL",
                statFormat = "+{0:1}X CRIT MULTIPLIER",
                archetype = CardArchetype.OverclockCoil,
                rarity = CardRarity.Epic,
                baseValue = 1.0f,
                valuePerLevel = 0.5f,
                baseUpgradeCost = 180,
                costGrowth = 1.70f,
                accentColor = new Color(0.75f, 0.40f, 1f, 1f)
            },
            new CardDefinition
            {
                id = "coupon_press",
                title = "COUPON PRESS",
                statFormat = "-{0:0}% TAB 2 COST",
                archetype = CardArchetype.CouponPress,
                rarity = CardRarity.Epic,
                baseValue = 5f,
                valuePerLevel = 3f,
                baseUpgradeCost = 160,
                costGrowth = 1.70f,
                accentColor = new Color(0.40f, 0.92f, 0.55f, 1f)
            },
            new CardDefinition
            {
                id = "prism_core",
                title = "PRISM CORE",
                statFormat = "+{0:0}% ALL IDLE OUTPUT",
                archetype = CardArchetype.PrismCore,
                rarity = CardRarity.Golden,
                baseValue = 12f,
                valuePerLevel = 6f,
                baseUpgradeCost = 250,
                costGrowth = 1.75f,
                accentColor = new Color(1f, 0.88f, 0.35f, 1f)
            }
        };

        // Pre-allocated shuffle indices for zero-GC draft rolling
        private static readonly int[] ScratchIndices = new int[8];

        public static int Count => Catalog.Length;

        public static CardDefinition GetAt(int index)
        {
            return Catalog[Mathf.Clamp(index, 0, Catalog.Length - 1)];
        }

        public static bool TryGetById(string id, out CardDefinition definition)
        {
            if (!string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < Catalog.Length; i++)
                {
                    if (Catalog[i].id == id)
                    {
                        definition = Catalog[i];
                        return true;
                    }
                }
            }

            definition = Catalog[0];
            return false;
        }

        public static string GetRarityLabel(CardRarity rarity)
        {
            switch (rarity)
            {
                case CardRarity.Common: return "COMMON";
                case CardRarity.Rare: return "RARE";
                case CardRarity.Epic: return "EPIC";
                case CardRarity.Golden: return "GOLDEN";
                default: return "COMMON";
            }
        }

        public static string GetLevelRarityFormat(CardRarity rarity)
        {
            switch (rarity)
            {
                case CardRarity.Common: return "LV.{0} \u00B7 COMMON";
                case CardRarity.Rare: return "LV.{0} \u00B7 RARE";
                case CardRarity.Epic: return "LV.{0} \u00B7 EPIC";
                case CardRarity.Golden: return "LV.{0} \u00B7 GOLDEN";
                default: return "LV.{0} \u00B7 COMMON";
            }
        }

        /// <summary>
        /// Fills up to 3 distinct card definitions into outOptions without heap allocations.
        /// </summary>
        public static int RollDraftOptions(CardDefinition[] outOptions, string excludeId = null)
        {
            if (outOptions == null || outOptions.Length == 0) return 0;

            int validCount = 0;
            for (int i = 0; i < Catalog.Length; i++)
            {
                if (!string.IsNullOrEmpty(excludeId) && Catalog[i].id == excludeId)
                {
                    continue;
                }
                ScratchIndices[validCount++] = i;
            }

            // Fisher-Yates shuffle on ScratchIndices[0..validCount]
            for (int i = validCount - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int tmp = ScratchIndices[i];
                ScratchIndices[i] = ScratchIndices[j];
                ScratchIndices[j] = tmp;
            }

            int pickCount = Mathf.Min(outOptions.Length, validCount);
            for (int i = 0; i < pickCount; i++)
            {
                outOptions[i] = Catalog[ScratchIndices[i]];
            }

            return pickCount;
        }
    }
}

