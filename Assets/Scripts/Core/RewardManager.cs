using UnityEngine;
using System.Collections.Generic;

public class RewardManager : MonoBehaviour
{
    public static RewardManager Instance;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        
        if (rewardUI == null)
        {
            rewardUI = FindAnyObjectByType<RewardUI>(FindObjectsInactive.Include);
        }

        // Auto-find DicePool
        if (dicePool == null)
        {
            var spawner = FindAnyObjectByType<DiceSpawner>();
            if (spawner != null) dicePool = spawner.dicePool;
        }

        // Auto-load Perks if empty
        if (allPerks == null || allPerks.Count == 0)
        {
            allPerks = new List<PerkData>(Resources.LoadAll<PerkData>(""));
        }
    }

    public enum RewardType
    {
        Dice,
        Relic,
        Skill
    }

    public class RewardOption
    {
        public RewardType type;
        public DiceData dice;
        public RelicData relic;
        public PerkData perk;
        public string description;
        public Sprite icon;
    }

    [Header("Databases")]
    public DicePool dicePool;
    public List<PerkData> allPerks;

    [Header("UI Reference")]
    public RewardUI rewardUI;

    [Header("Settings")]
    public int skipGoldReward = 25;
    public int rerollCost = 50;

    private RewardType currentRewardType;

    public void GenerateRewards(RewardType type)
    {
        ContentExpansionManager.Instance?.EnsureAllContentRegistered();

        if (TooltipManager.Instance != null)
        {
            TooltipManager.Instance.HideTooltip();
        }
        
        if (GameManager.Instance != null)
        {
            GameManager.Instance.IsRewardPhaseActive = true;
        }
        
        currentRewardType = type;
        List<RewardOption> options = new List<RewardOption>();

        if (type == RewardType.Dice)
        {
            HashSet<DiceData> pickedDice = new HashSet<DiceData>();
            for (int i = 0; i < 3; i++)
            {
                if (dicePool == null) break;
                DiceData chosen = null;
                for (int attempt = 0; attempt < 10; attempt++)
                {
                    var candidate = dicePool.GetRandomDice();
                    if (candidate != null && (!pickedDice.Contains(candidate) || attempt == 9))
                    {
                        chosen = candidate;
                        break;
                    }
                }
                if (chosen == null) continue;
                pickedDice.Add(chosen);

                RewardOption option = new RewardOption
                {
                    type = RewardType.Dice,
                    dice = chosen,
                    description = $"<color=#FFD700>[{chosen.rarity}]</color>\n{(!string.IsNullOrEmpty(chosen.description) ? chosen.description : "Rolls to attack enemies.")}"
                };

                if (chosen.upgradeSprites != null && chosen.upgradeSprites.Length > 0)
                {
                    option.icon = chosen.upgradeSprites[0];
                }
                else if (chosen.prefab != null)
                {
                    SpriteRenderer sr = chosen.prefab.GetComponent<SpriteRenderer>();
                    if (sr != null) option.icon = sr.sprite;
                }

                options.Add(option);
            }
        }
        else if (type == RewardType.Relic)
        {
            List<RelicData> pool = ContentExpansionManager.Instance != null
                ? ContentExpansionManager.Instance.GetCombinedRelicPool()
                : new List<RelicData>(Resources.LoadAll<RelicData>("Relics"));

            if (pool.Count == 0 && ShopManager.Instance != null && ShopManager.Instance.relicPool != null)
            {
                pool.AddRange(ShopManager.Instance.relicPool);
            }

            List<RelicData> fullBackup = new List<RelicData>(pool);

            // Filter out nulls and already owned relics
            pool.RemoveAll(r => r == null || (RelicManager.Instance != null && RelicManager.Instance.collectedRelics.Contains(r)));

            // Fallback if player owns all relics
            if (pool.Count == 0)
            {
                pool.AddRange(fullBackup);
                pool.RemoveAll(r => r == null);
            }

            for (int i = 0; i < 3 && pool.Count > 0; i++)
            {
                int idx = Random.Range(0, pool.Count);
                RelicData chosen = pool[idx];
                pool.RemoveAt(idx);

                options.Add(new RewardOption
                {
                    type = RewardType.Relic,
                    relic = chosen,
                    description = $"<color=#FFD700>[{chosen.rarity}]</color>\n{chosen.GetDescription()}",
                    icon = chosen.icon
                });
            }
        }
        else if (type == RewardType.Skill)
        {
            List<PerkData> pool = new List<PerkData>();
            if (allPerks != null) pool.AddRange(allPerks);
            pool.RemoveAll(p => p == null);

            for (int i = 0; i < 3 && pool.Count > 0; i++)
            {
                int idx = Random.Range(0, pool.Count);
                PerkData chosen = pool[idx];
                pool.RemoveAt(idx);

                options.Add(new RewardOption
                {
                    type = RewardType.Skill,
                    perk = chosen,
                    description = $"<color=#FFD700>[{chosen.rarity}]</color>\n{(!string.IsNullOrEmpty(chosen.description) ? chosen.description : chosen.perkName)}",
                    icon = chosen.icon
                });
            }
        }

        if (rewardUI != null)
        {
            rewardUI.ShowRewards(options, skipGoldReward, rerollCost);
        }
    }

    public void SelectReward(RewardOption option)
    {
        if (option == null) return;

        if (option.type == RewardType.Dice && option.dice != null)
        {
            bool placed = false;
            var spawner = FindAnyObjectByType<DiceSpawner>();
            if (spawner != null)
            {
                Dice d = spawner.TrySpawnSpecificDice(option.dice);
                if (d != null) placed = true;
            }
            if (!placed && InventoryManager.Instance != null)
            {
                placed = InventoryManager.Instance.AddDice(option.dice);
            }
        }
        else if (option.type == RewardType.Relic && option.relic != null)
        {
            if (RelicManager.Instance == null)
            {
                GameObject go = new GameObject("RelicManager");
                go.AddComponent<RelicManager>();
            }
            RelicManager.Instance?.AddRelic(option.relic);
        }
        else if (option.type == RewardType.Skill && option.perk != null)
        {
            option.perk.Apply();
        }

        CloseRewards();
    }

    public void SkipReward()
    {
        if (PlayerCurrency.Instance != null)
        {
            PlayerCurrency.Instance.AddGold(skipGoldReward);
        }
        CloseRewards();
    }

    public void RerollRewards()
    {
        if (PlayerCurrency.Instance != null && PlayerCurrency.Instance.SpendGold(rerollCost))
        {
            GenerateRewards(currentRewardType);
        }
    }

    private void CloseRewards()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.IsRewardPhaseActive = false;
        }

        if (rewardUI != null) rewardUI.Hide();
        if (GameManager.Instance != null)
        {
            GameManager.Instance.FinishCombatPhase();
        }
    }
}
