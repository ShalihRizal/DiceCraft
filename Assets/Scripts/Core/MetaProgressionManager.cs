using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

[Serializable]
public class MetaSaveData
{
    public int soulShards = 0;
    public int selectedDeckIndex = 0;
    public List<int> unlockedDecks = new List<int> { 0 };

    // Workshop upgrade levels (0..5 each)
    public int vitalityLevel = 0;
    public int goldLevel = 0;
    public int damageLevel = 0;
    public int fireRateLevel = 0;

    // Lifetime stats
    public int totalRuns = 0;
    public int totalVictories = 0;
    public int highestPlane = 1;
    public int totalKills = 0;
    public int totalMerges = 0;

    public List<string> unlockedAchievements = new List<string>();
}

public struct StarterDeckDef
{
    public int index;
    public string name;
    public int unlockCost;
    public string description;
    public string[] starterDiceNames;
    public int bonusGold;
    public float bonusCombatOneShield;
}

public struct WorkshopUpgradeDef
{
    public int index;
    public string name;
    public string effectPerLevel;
    public int currentLevel;
    public int maxLevel;
    public int nextCost;
}

public struct AchievementDef
{
    public string id;
    public string title;
    public string description;
    public int shardReward;
}

/// <summary>
/// Manages persistent meta-progression across runs: SkillDice, permanent Workshop upgrades,
/// unlockable Starter Decks, lifetime statistics, and 8 tracked Achievements with toast popups.
/// </summary>
public class MetaProgressionManager : MonoBehaviour
{
    private static MetaProgressionManager _instance;
    private static bool _isShuttingDown;

    public static bool HasInstance => _instance != null && !_isShuttingDown;

    public static MetaProgressionManager Instance
    {
        get
        {
            if (_isShuttingDown || !Application.isPlaying) return _instance;
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<MetaProgressionManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("MetaProgressionManager");
                    _instance = go.AddComponent<MetaProgressionManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return _instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _isShuttingDown = false;
    }

    private const string SaveKey = "DiceCraft_MetaSave_v1";
    public const int MaxWorkshopLevel = 5;

    public MetaSaveData Data { get; private set; } = new MetaSaveData();

    // Current-run tracking
    public int RunKills { get; private set; }
    public int RunMerges { get; private set; }
    public int RunNodesCleared { get; private set; }

    private bool _runEndAwarded = false;
    private int _lastAwardedShards = 0;
    private bool _firstCombatShieldGranted = false;

    public static event Action OnMetaChanged;

    private static readonly StarterDeckDef[] _decks = new StarterDeckDef[]
    {
        new StarterDeckDef
        {
            index = 0,
            name = "Balanced Deck",
            unlockCost = 0,
            description = "2 random starter dice + 20 bonus Gold.",
            starterDiceNames = new string[0],
            bonusGold = 20,
            bonusCombatOneShield = 0f
        },
        new StarterDeckDef
        {
            index = 1,
            name = "Pyromancer Deck",
            unlockCost = 60,
            description = "Starts with Fire Dice + Anemo Dice.",
            starterDiceNames = new string[] { "Fire Dice", "Anemo Dice" },
            bonusGold = 0,
            bonusCombatOneShield = 0f
        },
        new StarterDeckDef
        {
            index = 2,
            name = "Frost Bastion Deck",
            unlockCost = 80,
            description = "Starts with Ice Dice + Poison Dice + 25 Shield on Combat 1.",
            starterDiceNames = new string[] { "Ice Dice", "Poison Dice" },
            bonusGold = 0,
            bonusCombatOneShield = 25f
        },
        new StarterDeckDef
        {
            index = 3,
            name = "High Roller Deck",
            unlockCost = 120,
            description = "Starts with Gold Dice + Joker Dice + 25 bonus Gold.",
            starterDiceNames = new string[] { "Gold Dice", "Joker Dice" },
            bonusGold = 25,
            bonusCombatOneShield = 0f
        }
    };

    private static readonly AchievementDef[] _achievements = new AchievementDef[]
    {
        new AchievementDef { id = "first_blood",   title = "First Blood",        description = "Defeat 10 enemies across runs.",            shardReward = 25 },
        new AchievementDef { id = "master_forger", title = "Master Forger",      description = "Merge dice 10 times across runs.",          shardReward = 30 },
        new AchievementDef { id = "max_pip",       title = "Six-Pip Perfection", description = "Upgrade any dice to 6 Pips (MAX).",         shardReward = 50 },
        new AchievementDef { id = "wealthy",       title = "Golden Hoard",       description = "Hold 300 or more Gold at once.",            shardReward = 40 },
        new AchievementDef { id = "relic_hunter",  title = "Relic Collector",    description = "Hold 5 or more Relics in a single run.",    shardReward = 45 },
        new AchievementDef { id = "plane_1_clear", title = "Wilds Conqueror",    description = "Defeat the Plane 1 Boss.",                  shardReward = 50 },
        new AchievementDef { id = "slayer_100",    title = "Centurion Slayer",   description = "Defeat 100 enemies lifetime.",              shardReward = 60 },
        new AchievementDef { id = "champion",      title = "Grand Champion",     description = "Conquer all 3 Planes of DiceCraft.",        shardReward = 120 }
    };

    private void Awake()
    {
        _isShuttingDown = false;
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        if (Application.isPlaying)
        {
            DontDestroyOnLoad(gameObject);
        }

        LoadSave();
        SubscribeEvents();
    }

    private void OnApplicationQuit()
    {
        _isShuttingDown = true;
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            UnsubscribeEvents();
            _instance = null;
        }
    }

    private void LoadSave()
    {
        string json = PlayerPrefs.GetString(SaveKey, "");
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                Data = JsonUtility.FromJson<MetaSaveData>(json) ?? new MetaSaveData();
            }
            catch
            {
                Data = new MetaSaveData();
            }
        }
        else
        {
            Data = new MetaSaveData();
        }

        if (Data.unlockedDecks == null) Data.unlockedDecks = new List<int> { 0 };
        if (!Data.unlockedDecks.Contains(0)) Data.unlockedDecks.Add(0);
        if (Data.unlockedAchievements == null) Data.unlockedAchievements = new List<string>();
        Data.selectedDeckIndex = Mathf.Clamp(Data.selectedDeckIndex, 0, _decks.Length - 1);
        if (!Data.unlockedDecks.Contains(Data.selectedDeckIndex)) Data.selectedDeckIndex = 0;
    }

    public void Save()
    {
        string json = JsonUtility.ToJson(Data);
        PlayerPrefs.SetString(SaveKey, json);
        PlayerPrefs.Save();
        OnMetaChanged?.Invoke();
    }

    private void SubscribeEvents()
    {
        GameEvents.OnEnemyKilled += HandleEnemyKilled;
        GameEvents.OnDiceMerged += HandleDiceMerged;
        GameEvents.OnCurrencyChanged += HandleCurrencyChanged;
        GameEvents.OnCombatStarted += HandleCombatStarted;
        RelicManager.OnRelicAdded += HandleRelicAdded;
    }

    private void UnsubscribeEvents()
    {
        GameEvents.OnEnemyKilled -= HandleEnemyKilled;
        GameEvents.OnDiceMerged -= HandleDiceMerged;
        GameEvents.OnCurrencyChanged -= HandleCurrencyChanged;
        GameEvents.OnCombatStarted -= HandleCombatStarted;
        RelicManager.OnRelicAdded -= HandleRelicAdded;
    }

    // =========================================================
    // RUN LIFECYCLE & STAT BONUSES
    // =========================================================
    public void ResetRunTracking()
    {
        RunKills = 0;
        RunMerges = 0;
        RunNodesCleared = 0;
        _runEndAwarded = false;
        _lastAwardedShards = 0;
        _firstCombatShieldGranted = false;
        Data.totalRuns++;
        Save();
    }

    public void NotifyNodeCleared(int currentPlane)
    {
        RunNodesCleared++;
        if (currentPlane > Data.highestPlane)
        {
            Data.highestPlane = currentPlane;
            Save();
        }
    }

    public void NotifyPlaneCleared(int clearedPlane)
    {
        if (clearedPlane >= 1)
        {
            TryUnlockAchievement("plane_1_clear");
        }
        if (clearedPlane + 1 > Data.highestPlane && clearedPlane < MapManager.MaxPlanes)
        {
            Data.highestPlane = clearedPlane + 1;
            Save();
        }
    }

    public int AwardRunEndSkillDice(bool victory)
    {
        if (_runEndAwarded) return _lastAwardedShards;
        _runEndAwarded = true;

        int plane = MapManager.Instance != null ? MapManager.Instance.currentPlane : 1;
        if (plane > Data.highestPlane) Data.highestPlane = plane;

        if (victory)
        {
            Data.totalVictories++;
            TryUnlockAchievement("champion");
        }

        int shards = Mathf.Max(5, (plane - 1) * 20 + RunNodesCleared * 4 + (RunKills / 3) + (RunMerges * 2) + (victory ? 65 : 0));
        Data.soulShards += shards;
        _lastAwardedShards = shards;
        Save();
        return shards;
    }

    public int AwardRunEndShards(bool victory) => AwardRunEndSkillDice(victory);

    public float GetBonusMaxHP() => Data.vitalityLevel * 4f;
    public int GetBonusStartingGold() => Data.goldLevel * 15 + GetSelectedDeck().bonusGold;
    public float GetBonusDamageMultiplier() => Data.damageLevel * 0.08f;
    public float GetBonusFireRateMultiplier() => Data.fireRateLevel * 0.06f;

    // =========================================================
    // STARTER DECKS & WORKSHOP
    // =========================================================
    public StarterDeckDef[] GetAllDecks() => _decks;
    public StarterDeckDef GetSelectedDeck() => _decks[Mathf.Clamp(Data.selectedDeckIndex, 0, _decks.Length - 1)];
    public bool IsDeckUnlocked(int index) => Data.unlockedDecks.Contains(index);

    public bool SelectOrUnlockDeck(int index)
    {
        if (index < 0 || index >= _decks.Length) return false;
        if (IsDeckUnlocked(index))
        {
            Data.selectedDeckIndex = index;
            AudioManager.Play(SFXType.ButtonClick);
            Save();
            return true;
        }

        int cost = _decks[index].unlockCost;
        if (Data.soulShards >= cost)
        {
            Data.soulShards -= cost;
            Data.unlockedDecks.Add(index);
            Data.selectedDeckIndex = index;
            AudioManager.Play(SFXType.ShopBuy);
            Save();
            return true;
        }
        return false;
    }

    public WorkshopUpgradeDef[] GetWorkshopUpgrades()
    {
        return new WorkshopUpgradeDef[]
        {
            new WorkshopUpgradeDef
            {
                index = 0,
                name = "Vitality Training",
                effectPerLevel = $"+15 Max HP/lv (Current: +{Data.vitalityLevel * 15} HP)",
                currentLevel = Data.vitalityLevel,
                maxLevel = MaxWorkshopLevel,
                nextCost = 30 + Data.vitalityLevel * 25
            },
            new WorkshopUpgradeDef
            {
                index = 1,
                name = "Starting Purse",
                effectPerLevel = $"+35 Start Gold/lv (Current: +{Data.goldLevel * 35}g)",
                currentLevel = Data.goldLevel,
                maxLevel = MaxWorkshopLevel,
                nextCost = 30 + Data.goldLevel * 25
            },
            new WorkshopUpgradeDef
            {
                index = 2,
                name = "Sharpened Pips",
                effectPerLevel = $"+8% Global DMG/lv (Current: +{Data.damageLevel * 8}%)",
                currentLevel = Data.damageLevel,
                maxLevel = MaxWorkshopLevel,
                nextCost = 40 + Data.damageLevel * 30
            },
            new WorkshopUpgradeDef
            {
                index = 3,
                name = "Quick Hands",
                effectPerLevel = $"+6% Fire Rate/lv (Current: +{Data.fireRateLevel * 6}%)",
                currentLevel = Data.fireRateLevel,
                maxLevel = MaxWorkshopLevel,
                nextCost = 40 + Data.fireRateLevel * 30
            }
        };
    }

    public bool TryPurchaseWorkshopUpgrade(int index)
    {
        var list = GetWorkshopUpgrades();
        if (index < 0 || index >= list.Length) return false;
        var upg = list[index];
        if (upg.currentLevel >= upg.maxLevel || Data.soulShards < upg.nextCost) return false;

        Data.soulShards -= upg.nextCost;
        switch (index)
        {
            case 0: Data.vitalityLevel++; break;
            case 1: Data.goldLevel++; break;
            case 2: Data.damageLevel++; break;
            case 3: Data.fireRateLevel++; break;
        }

        AudioManager.Play(SFXType.ShopBuy);
        Save();
        return true;
    }

    // =========================================================
    // ACHIEVEMENTS & TOAST POPUP
    // =========================================================
    public AchievementDef[] GetAllAchievements() => _achievements;
    public bool IsAchievementUnlocked(string id) => Data.unlockedAchievements.Contains(id);

    public void NotifyDiceUpgradedToLevel(int upgradeLevel)
    {
        if (upgradeLevel >= 5)
        {
            TryUnlockAchievement("max_pip");
        }
    }

    private void HandleEnemyKilled()
    {
        RunKills++;
        Data.totalKills++;
        if (Data.totalKills >= 10) TryUnlockAchievement("first_blood");
        if (Data.totalKills >= 100) TryUnlockAchievement("slayer_100");
    }

    private void HandleDiceMerged(Dice a, Dice b)
    {
        RunMerges++;
        Data.totalMerges++;
        if (Data.totalMerges >= 10) TryUnlockAchievement("master_forger");
        if (b != null && b.runtimeStats != null && b.runtimeStats.upgradeLevel >= 5)
        {
            TryUnlockAchievement("max_pip");
        }
        Save();
    }

    private void HandleCurrencyChanged(int gold)
    {
        if (gold >= 300)
        {
            TryUnlockAchievement("wealthy");
        }
    }

    private void HandleRelicAdded(RelicData relic)
    {
        if (RelicManager.Instance != null && RelicManager.Instance.collectedRelics.Count >= 5)
        {
            TryUnlockAchievement("relic_hunter");
        }
    }

    private void HandleCombatStarted()
    {
        if (!_firstCombatShieldGranted)
        {
            _firstCombatShieldGranted = true;
            float shield = GetSelectedDeck().bonusCombatOneShield;
            if (shield > 0f && PlayerHealth.Instance != null)
            {
                PlayerHealth.Instance.AddShield(shield);
            }
        }
    }

    public void TryUnlockAchievement(string id)
    {
        if (string.IsNullOrEmpty(id) || Data.unlockedAchievements.Contains(id)) return;

        AchievementDef found = default;
        bool exists = false;
        foreach (var a in _achievements)
        {
            if (a.id == id)
            {
                found = a;
                exists = true;
                break;
            }
        }
        if (!exists) return;

        Data.unlockedAchievements.Add(id);
        Data.soulShards += found.shardReward;
        Save();

        AudioManager.Play(SFXType.Achievement, 0f);
        ShowAchievementToast(found);
    }

    private void ShowAchievementToast(AchievementDef def)
    {
        if (_isShuttingDown || !Application.isPlaying) return;
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        GameObject toast = new GameObject("AchievementToast", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(CanvasGroup));
        toast.transform.SetParent(canvas.transform, false);
        toast.transform.SetAsLastSibling();

        RectTransform rt = toast.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, 80f);
        rt.sizeDelta = new Vector2(460f, 62f);

        Image bg = toast.GetComponent<Image>();
        bg.color = new Color(0.10f, 0.15f, 0.25f, 0.98f);
        bg.raycastTarget = false;

        Outline outline = toast.GetComponent<Outline>();
        outline.effectColor = new Color(1f, 0.84f, 0.25f, 0.95f);
        outline.effectDistance = new Vector2(2f, -2f);

        CanvasGroup cg = toast.GetComponent<CanvasGroup>();
        cg.alpha = 0f;

        GameObject txtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGO.transform.SetParent(toast.transform, false);
        RectTransform txtRect = txtGO.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = new Vector2(14f, 6f);
        txtRect.offsetMax = new Vector2(-14f, -6f);

        TextMeshProUGUI tmp = txtGO.GetComponent<TextMeshProUGUI>();
        tmp.text = $"<color=#FFD700>[ACHIEVEMENT UNLOCKED]</color> <b>{def.title}</b>\n<size=13><color=#A8D8FF>{def.description}  (+{def.shardReward} SkillDice)</color></size>";
        tmp.fontSize = 15.5f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;

        Sequence seq = DOTween.Sequence().SetUpdate(true).SetLink(toast);
        seq.Append(rt.DOAnchorPosY(-18f, 0.35f).SetEase(Ease.OutBack));
        seq.Join(cg.DOFade(1f, 0.25f));
        seq.AppendInterval(2.8f);
        seq.Append(rt.DOAnchorPosY(80f, 0.3f).SetEase(Ease.InBack));
        seq.Join(cg.DOFade(0f, 0.25f));
        seq.OnComplete(() => { if (toast != null) Destroy(toast); });
    }
}
