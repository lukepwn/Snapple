using System;
using UnityEngine;

namespace Snapple.Juice
{
    [Serializable]
    public struct CardSlotState
    {
        public string cardId;
        public int level;
        public bool isAssigned;
    }

    /// <summary>
    /// Evaluates Tab 3's passive perk cards, drives zero-GC idle ticks (Auto-Taps, Gold Mint,
    /// Golden Reactor), persists hand state to PlayerPrefs, and calculates offline earnings on startup.
    /// </summary>
    public class CardEffectEngine : MonoBehaviour
    {
        public static CardEffectEngine Instance { get; private set; }

        public event Action OnModifiersChanged;
        public event Action<double, double> OnOfflineEarningsAwarded;

        private const string PrefUnlockedCount = "Snapple_Card_UnlockedCount";
        private const string PrefSelectedIndex = "Snapple_Card_SelectedIndex";
        private const string PrefLastUtcTicks = "Snapple_LastActiveUtcTicks";
        private const string PrefSlotIdPrefix = "Snapple_CardSlot_Id_";
        private const string PrefSlotLvPrefix = "Snapple_CardSlot_Lv_";

        private const double MaxOfflineSeconds = 8.0 * 3600.0;
        private const double MinOfflineSeconds = 5.0;
        private const double BaseOfflineEfficiency = 0.20;

        // Cached aggregate modifiers (recalculated only when hand/focus/levels change)
        public float AutoTapsPerSecond { get; private set; }
        public double PassiveGpcFactorPerSecond { get; private set; }
        public double PassiveGoldPerSecond => PassiveGpcFactorPerSecond * (ClickerGameManager.Instance != null ? ClickerGameManager.Instance.BaseGoldPerClick : 1.0);
        public float BonusCritChance { get; private set; }
        public float BonusCritMultiplier { get; private set; }
        public double BountyMultiplier { get; private set; } = 1.0;
        public double DispenserCostMultiplier { get; private set; } = 1.0;
        public float GoldenChargesPerSecond { get; private set; }
        public double GlobalPassiveMultiplier { get; private set; } = 1.0;

        private float autoTapAccumulator;
        private double passiveGoldAccumulator;
        private float chargeAccumulator;
        private float saveTimestampTimer;
        private bool offlineProcessed;
        private bool modifiersLoaded;
        private bool isAwaitingOfflineClaim;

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
            ProcessOfflineEarningsIfReady();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                if (!isAwaitingOfflineClaim)
                {
                    SaveTimestamp();
                }
                offlineProcessed = false;
            }
            else
            {
                ProcessOfflineEarningsIfReady();
            }
        }

        private void OnApplicationQuit()
        {
            if (!isAwaitingOfflineClaim)
            {
                SaveTimestamp();
            }
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            // 1. Auto-Tapper ticks
            if (AutoTapsPerSecond > 0f && ClickerGameManager.Instance != null)
            {
                float effectiveRate = AutoTapsPerSecond * (float)GlobalPassiveMultiplier;
                autoTapAccumulator += effectiveRate * dt;
                while (autoTapAccumulator >= 1f)
                {
                    autoTapAccumulator -= 1f;
                    ClickerGameManager.Instance.PerformAutoTap();
                }
            }

            // 2. Passive Gold Mint ticks (scales off BaseGoldPerClick; flush whole gold chunks)
            if (PassiveGpcFactorPerSecond > 0.0 && ClickerGameManager.Instance != null)
            {
                double mintGps = PassiveGpcFactorPerSecond * ClickerGameManager.Instance.BaseGoldPerClick;
                passiveGoldAccumulator += mintGps * GlobalPassiveMultiplier * dt;
                if (passiveGoldAccumulator >= 1.0)
                {
                    double wholeGold = Math.Floor(passiveGoldAccumulator);
                    passiveGoldAccumulator -= wholeGold;
                    ClickerGameManager.Instance.AddGoldPassive(wholeGold);
                }
            }

            // 3. Golden Reactor ticks
            if (GoldenChargesPerSecond > 0f && ClickerGameManager.Instance != null)
            {
                chargeAccumulator += GoldenChargesPerSecond * dt;
                if (chargeAccumulator >= 1f)
                {
                    int wholeCharges = Mathf.FloorToInt(chargeAccumulator);
                    chargeAccumulator -= wholeCharges;
                    ClickerGameManager.Instance.AddGoldenCharges(wholeCharges);
                }
            }

            // 4. Periodic timestamp checkpoint every 10s so unexpected closes still credit offline time
            if (!isAwaitingOfflineClaim)
            {
                saveTimestampTimer += dt;
                if (saveTimestampTimer >= 10f)
                {
                    saveTimestampTimer = 0f;
                    SaveTimestamp();
                }
            }
        }

        /// <summary>
        /// Recalculates all passive modifiers from the current hand state.
        /// Every unlocked card grants 1x effect; the focused card grants 2x effect.
        /// </summary>
        public void RecalculateModifiers(CardSlotState[] slots, int unlockedCount, int focusedIndex)
        {
            float autoTaps = 0f;
            double passiveGold = 0.0;
            float bonusCrit = 0f;
            float bonusCritMult = 0f;
            double bountyBonus = 0.0;
            double costDiscount = 0.0;
            float chargesPerSec = 0f;
            double globalPassiveBonus = 0.0;

            if (slots != null)
            {
                int count = Mathf.Min(unlockedCount, slots.Length);
                for (int i = 0; i < count; i++)
                {
                    if (!slots[i].isAssigned) continue;
                    if (!CardPoolCatalog.TryGetById(slots[i].cardId, out CardDefinition def)) continue;

                    float focusMultiplier = (i == focusedIndex) ? 2f : 1f;
                    float val = def.EvaluateValue(slots[i].level) * focusMultiplier;

                    switch (def.archetype)
                    {
                        case CardArchetype.AutoTapper:
                            autoTaps += val;
                            break;
                        case CardArchetype.GoldMint:
                            passiveGold += val * 0.01;
                            break;
                        case CardArchetype.CritCapacitor:
                            bonusCrit += val * 0.01f;
                            break;
                        case CardArchetype.GoldenReactor:
                            chargesPerSec += val / 60f;
                            break;
                        case CardArchetype.BountyHunter:
                            bountyBonus += val * 0.01f;
                            break;
                        case CardArchetype.OverclockCoil:
                            bonusCritMult += val;
                            break;
                        case CardArchetype.CouponPress:
                            costDiscount += val * 0.01f;
                            break;
                        case CardArchetype.PrismCore:
                            globalPassiveBonus += val * 0.01f;
                            break;
                    }
                }
            }

            AutoTapsPerSecond = autoTaps;
            PassiveGpcFactorPerSecond = passiveGold;
            BonusCritChance = bonusCrit;
            BonusCritMultiplier = bonusCritMult;
            BountyMultiplier = 1.0 + bountyBonus;
            DispenserCostMultiplier = Math.Max(0.55, 1.0 - costDiscount);
            GoldenChargesPerSecond = chargesPerSec;
            GlobalPassiveMultiplier = 1.0 + globalPassiveBonus;
            modifiersLoaded = true;

            OnModifiersChanged?.Invoke();

            if (!offlineProcessed)
            {
                ProcessOfflineEarningsIfReady();
            }
        }

        /// <summary>
        /// Returns estimated total Gold per second from all passive Tab 3 cards (including crits).
        /// </summary>
        public double EstimateTotalIdleGoldPerSecond()
        {
            double tapValue = ClickerGameManager.Instance != null ? ClickerGameManager.Instance.BaseGoldPerClick : 1.0;
            float critChance = ClickerGameManager.Instance != null ? ClickerGameManager.Instance.EffectiveCritChance : 0.05f;
            float critMult = ClickerGameManager.Instance != null ? ClickerGameManager.Instance.EffectiveCritMultiplier : 5f;
            double expectedCritFactor = (1.0 - critChance) + (critChance * critMult);

            double autoTapGps = AutoTapsPerSecond * tapValue * expectedCritFactor;
            double mintGps = PassiveGpcFactorPerSecond * tapValue;
            return (mintGps + autoTapGps) * GlobalPassiveMultiplier;
        }

        public void SaveHandState(CardSlotState[] slots, int unlockedCount, int selectedIndex)
        {
            PlayerPrefs.SetInt(PrefUnlockedCount, unlockedCount);
            PlayerPrefs.SetInt(PrefSelectedIndex, selectedIndex);

            if (slots != null)
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    PlayerPrefs.SetString(PrefSlotIdPrefix + i, slots[i].isAssigned ? slots[i].cardId : string.Empty);
                    PlayerPrefs.SetInt(PrefSlotLvPrefix + i, slots[i].isAssigned ? Mathf.Max(1, slots[i].level) : 1);
                }
            }

            SaveTimestamp();
        }

        public void LoadHandState(CardSlotState[] slots, out int unlockedCount, out int selectedIndex)
        {
            unlockedCount = Mathf.Clamp(PlayerPrefs.GetInt(PrefUnlockedCount, 0), 0, slots != null ? slots.Length : 5);
            selectedIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefSelectedIndex, 0), 0, Mathf.Max(0, unlockedCount - 1));

            if (slots != null)
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    string id = PlayerPrefs.GetString(PrefSlotIdPrefix + i, string.Empty);
                    int lv = Mathf.Max(1, PlayerPrefs.GetInt(PrefSlotLvPrefix + i, 1));
                    bool valid = i < unlockedCount && !string.IsNullOrEmpty(id) && CardPoolCatalog.TryGetById(id, out _);

                    slots[i] = new CardSlotState
                    {
                        cardId = valid ? id : string.Empty,
                        level = valid ? lv : 1,
                        isAssigned = valid
                    };
                }
            }
        }

        private void SaveTimestamp()
        {
            PlayerPrefs.SetString(PrefLastUtcTicks, DateTime.UtcNow.Ticks.ToString());
            PlayerPrefs.Save();
        }

        private void ProcessOfflineEarningsIfReady()
        {
            if (offlineProcessed || isAwaitingOfflineClaim || !modifiersLoaded) return;
            offlineProcessed = true;

            string rawTicks = PlayerPrefs.GetString(PrefLastUtcTicks, string.Empty);
            if (string.IsNullOrEmpty(rawTicks) || !long.TryParse(rawTicks, out long lastTicks))
            {
                SaveTimestamp();
                return;
            }

            double elapsedSeconds = (DateTime.UtcNow.Ticks - lastTicks) / (double)TimeSpan.TicksPerSecond;
            if (elapsedSeconds < MinOfflineSeconds)
            {
                SaveTimestamp();
                return;
            }

            double clampedSeconds = Math.Min(elapsedSeconds, MaxOfflineSeconds);
            bool wasCapped = elapsedSeconds >= MaxOfflineSeconds;
            double gps = EstimateTotalIdleGoldPerSecond();
            double earned = Math.Floor(clampedSeconds * gps * BaseOfflineEfficiency);

            if (earned >= 1.0 && ClickerGameManager.Instance != null)
            {
                isAwaitingOfflineClaim = true;
                OfflineLootModal modal = OfflineLootModal.GetOrCreate();
                modal.Show(earned, clampedSeconds, wasCapped, () =>
                {
                    isAwaitingOfflineClaim = false;
                    SaveTimestamp();
                    ClickerGameManager.Instance?.AddGold(earned);
                    OnOfflineEarningsAwarded?.Invoke(earned, clampedSeconds);
                });
            }
            else
            {
                SaveTimestamp();
            }
        }
    }
}

