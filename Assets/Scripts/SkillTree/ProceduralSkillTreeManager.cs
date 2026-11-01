using System;
using System.Collections.Generic;
using UnityEngine;

public enum SkillNodeCategory
{
    Stat,
    Elemental,
    Utility,
    Keystone
}

public enum SkillEffectType
{
    FlatDamage,
    PercentDamage,
    CritChance,
    MaxHealth,
    StartShield,
    FireRate,
    FireAmplification,
    IceAmplification,
    PoisonAmplification,
    GoldOnKill,
    KeystoneMinRoll,
    KeystonePrismatic
}

[System.Serializable]
public class SkillTreeNode
{
    public string id = "";
    public string title = "";
    public string description = "";
    public SkillNodeCategory category = SkillNodeCategory.Stat;
    public SkillEffectType effectType = SkillEffectType.FlatDamage;
    public int tier = 1; // 1 to 4
    public Vector2 uiPosition = Vector2.zero; // Local anchored position in tree canvas
    public List<string> prerequisiteIds = new List<string>();
    public bool isUnlocked = false;
    public int rolledPip = 0; // 1 to 6 once unlocked
    public float baseValue = 0f;

    public float GetCalculatedValue()
    {
        if (!isUnlocked || rolledPip <= 0) return 0f;

        switch (effectType)
        {
            case SkillEffectType.FlatDamage:
                return rolledPip >= 5 ? 2f : 1f; // +1 flat DMG (+2 on roll 5-6)
            case SkillEffectType.PercentDamage:
                return rolledPip * 0.04f; // +4% per pip (up to +24%)
            case SkillEffectType.CritChance:
                return rolledPip * 0.02f; // +2% per pip (up to +12%)
            case SkillEffectType.MaxHealth:
                return rolledPip * 2f; // +2 HP per pip (up to +12 HP)
            case SkillEffectType.StartShield:
                return rolledPip * 1.5f; // +1.5 Shield per pip (up to +9 Shield)
            case SkillEffectType.FireRate:
                return rolledPip * 0.025f; // +2.5% fire rate per pip
            case SkillEffectType.FireAmplification:
                return rolledPip * 0.06f; // +6% fire DMG per pip
            case SkillEffectType.IceAmplification:
                return rolledPip * 1.0f; // +1 shield on ice procs per pip
            case SkillEffectType.PoisonAmplification:
                return rolledPip * 0.10f; // +10% poison DoT per pip
            case SkillEffectType.GoldOnKill:
                return rolledPip >= 4 ? 2f : 1f; // +1 to +2 gold per kill
            case SkillEffectType.KeystoneMinRoll:
                return rolledPip >= 4 ? 2f : 1f; // Minimum roll floor
            case SkillEffectType.KeystonePrismatic:
                return rolledPip * 0.05f; // +5% rainbow synergy per pip
            default:
                return rolledPip * baseValue;
        }
    }
}

/// <summary>
/// Authoritative manager for the run-seeded procedural skill tree.
/// Unlocked nodes are amplified by rolled SkillDice (1-6 pips).
/// </summary>
public class ProceduralSkillTreeManager : MonoBehaviour
{
    private static ProceduralSkillTreeManager _instance;
    public static ProceduralSkillTreeManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<ProceduralSkillTreeManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("ProceduralSkillTreeManager");
                    _instance = go.AddComponent<ProceduralSkillTreeManager>();
                }
            }
            return _instance;
        }
    }

    public List<SkillTreeNode> treeNodes = new List<SkillTreeNode>();
    public static event Action OnSkillTreeChanged;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
        InitializeTreeIfEmpty();
    }

    public void InitializeTreeIfEmpty()
    {
        if (treeNodes.Count == 0)
        {
            GenerateNewTree(UnityEngine.Random.Range(1000, 999999));
        }
    }

    /// <summary>
    /// Procedurally seeds and builds a branching skill tree for the current run.
    /// </summary>
    public void GenerateNewTree(int seed)
    {
        UnityEngine.Random.InitState(seed);
        treeNodes.Clear();

        // ---------------- TIER 1: ROOTS (Always accessible, 4 nodes) ----------------
        SkillTreeNode root1 = new SkillTreeNode
        {
            id = "t1_vitality",
            title = "Hearty Core",
            description = "+[Val] Max HP to player",
            category = SkillNodeCategory.Stat,
            effectType = SkillEffectType.MaxHealth,
            tier = 1,
            uiPosition = new Vector2(-420f, -340f),
            baseValue = 2f
        };
        SkillTreeNode root2 = new SkillTreeNode
        {
            id = "t1_sharpness",
            title = "Honed Edges",
            description = "+[Val] Flat DMG to all dice",
            category = SkillNodeCategory.Stat,
            effectType = SkillEffectType.FlatDamage,
            tier = 1,
            uiPosition = new Vector2(-140f, -340f),
            baseValue = 1f
        };
        SkillTreeNode root3 = new SkillTreeNode
        {
            id = "t1_swiftness",
            title = "Quickdraw",
            description = "+[Val]% Dice Fire Rate",
            category = SkillNodeCategory.Stat,
            effectType = SkillEffectType.FireRate,
            tier = 1,
            uiPosition = new Vector2(140f, -340f),
            baseValue = 0.025f
        };
        SkillTreeNode root4 = new SkillTreeNode
        {
            id = "t1_fortune",
            title = "Bounty Hunter",
            description = "+[Val] Bonus Gold on kill",
            category = SkillNodeCategory.Utility,
            effectType = SkillEffectType.GoldOnKill,
            tier = 1,
            uiPosition = new Vector2(420f, -340f),
            baseValue = 1f
        };

        treeNodes.Add(root1);
        treeNodes.Add(root2);
        treeNodes.Add(root3);
        treeNodes.Add(root4);

        // ---------------- TIER 2: SPECIALIZED (6 nodes) ----------------
        SkillTreeNode t2_pyro = new SkillTreeNode
        {
            id = "t2_pyro",
            title = "Blazing Mantle",
            description = "+[Val]% Fire Damage",
            category = SkillNodeCategory.Elemental,
            effectType = SkillEffectType.FireAmplification,
            tier = 2,
            uiPosition = new Vector2(-700f, -110f),
            baseValue = 0.06f,
            prerequisiteIds = new List<string> { "t1_sharpness" }
        };
        SkillTreeNode t2_cryo = new SkillTreeNode
        {
            id = "t2_cryo",
            title = "Frost Shell",
            description = "+[Val] Shield per Ice proc",
            category = SkillNodeCategory.Elemental,
            effectType = SkillEffectType.IceAmplification,
            tier = 2,
            uiPosition = new Vector2(-420f, -110f),
            baseValue = 1.0f,
            prerequisiteIds = new List<string> { "t1_vitality" }
        };
        SkillTreeNode t2_crit = new SkillTreeNode
        {
            id = "t2_crit",
            title = "Precision Focus",
            description = "+[Val]% Critical Strike Chance",
            category = SkillNodeCategory.Stat,
            effectType = SkillEffectType.CritChance,
            tier = 2,
            uiPosition = new Vector2(-140f, -110f),
            baseValue = 0.02f,
            prerequisiteIds = new List<string> { "t1_sharpness", "t1_swiftness" }
        };
        SkillTreeNode t2_shield = new SkillTreeNode
        {
            id = "t2_shield",
            title = "Aegis Guard",
            description = "+[Val] Shield on combat start",
            category = SkillNodeCategory.Stat,
            effectType = SkillEffectType.StartShield,
            tier = 2,
            uiPosition = new Vector2(140f, -110f),
            baseValue = 1.5f,
            prerequisiteIds = new List<string> { "t1_vitality" }
        };
        SkillTreeNode t2_venom = new SkillTreeNode
        {
            id = "t2_venom",
            title = "Toxic Virulence",
            description = "+[Val]% Poison DoT tick power",
            category = SkillNodeCategory.Elemental,
            effectType = SkillEffectType.PoisonAmplification,
            tier = 2,
            uiPosition = new Vector2(420f, -110f),
            baseValue = 0.10f,
            prerequisiteIds = new List<string> { "t1_swiftness" }
        };
        SkillTreeNode t2_might = new SkillTreeNode
        {
            id = "t2_might",
            title = "Titan Force",
            description = "+[Val]% Global Damage",
            category = SkillNodeCategory.Stat,
            effectType = SkillEffectType.PercentDamage,
            tier = 2,
            uiPosition = new Vector2(700f, -110f),
            baseValue = 0.04f,
            prerequisiteIds = new List<string> { "t1_fortune", "t1_sharpness" }
        };

        treeNodes.Add(t2_pyro);
        treeNodes.Add(t2_cryo);
        treeNodes.Add(t2_crit);
        treeNodes.Add(t2_shield);
        treeNodes.Add(t2_venom);
        treeNodes.Add(t2_might);

        // ---------------- TIER 3: ADVANCED SYNERGIES (4 nodes) ----------------
        SkillTreeNode t3_inferno = new SkillTreeNode
        {
            id = "t3_inferno",
            title = "Infernal Wrath",
            description = "+[Val]% Global Damage",
            category = SkillNodeCategory.Elemental,
            effectType = SkillEffectType.PercentDamage,
            tier = 3,
            uiPosition = new Vector2(-420f, 120f),
            baseValue = 0.04f,
            prerequisiteIds = new List<string> { "t2_pyro", "t2_crit" }
        };
        SkillTreeNode t3_bulwark = new SkillTreeNode
        {
            id = "t3_bulwark",
            title = "Glacial Bulwark",
            description = "+[Val] Starting Shield & +[Val] HP",
            category = SkillNodeCategory.Stat,
            effectType = SkillEffectType.StartShield,
            tier = 3,
            uiPosition = new Vector2(-140f, 120f),
            baseValue = 1.5f,
            prerequisiteIds = new List<string> { "t2_cryo", "t2_shield" }
        };
        SkillTreeNode t3_pandemia = new SkillTreeNode
        {
            id = "t3_pandemia",
            title = "Pandemic Miasma",
            description = "+[Val]% Poison tick damage",
            category = SkillNodeCategory.Elemental,
            effectType = SkillEffectType.PoisonAmplification,
            tier = 3,
            uiPosition = new Vector2(140f, 120f),
            baseValue = 0.10f,
            prerequisiteIds = new List<string> { "t2_venom", "t2_crit" }
        };
        SkillTreeNode t3_overpower = new SkillTreeNode
        {
            id = "t3_overpower",
            title = "Apex Caliber",
            description = "+[Val] Flat Damage to dice",
            category = SkillNodeCategory.Stat,
            effectType = SkillEffectType.FlatDamage,
            tier = 3,
            uiPosition = new Vector2(420f, 120f),
            baseValue = 1f,
            prerequisiteIds = new List<string> { "t2_might" }
        };

        treeNodes.Add(t3_inferno);
        treeNodes.Add(t3_bulwark);
        treeNodes.Add(t3_pandemia);
        treeNodes.Add(t3_overpower);

        // ---------------- TIER 4: KEYSTONES (2 nodes) ----------------
        SkillTreeNode k1 = new SkillTreeNode
        {
            id = "k_rainbow",
            title = "Prismatic Core",
            description = "+[Val]% DMG for each distinct active dice element",
            category = SkillNodeCategory.Keystone,
            effectType = SkillEffectType.KeystonePrismatic,
            tier = 4,
            uiPosition = new Vector2(-210f, 350f),
            baseValue = 0.05f,
            prerequisiteIds = new List<string> { "t3_inferno", "t3_bulwark" }
        };
        SkillTreeNode k2 = new SkillTreeNode
        {
            id = "k_minroll",
            title = "Grandmaster Floor",
            description = "Dice cannot roll below [Val] pips on combat board",
            category = SkillNodeCategory.Keystone,
            effectType = SkillEffectType.KeystoneMinRoll,
            tier = 4,
            uiPosition = new Vector2(210f, 350f),
            baseValue = 1f,
            prerequisiteIds = new List<string> { "t3_pandemia", "t3_overpower" }
        };

        treeNodes.Add(k1);
        treeNodes.Add(k2);

        OnSkillTreeChanged?.Invoke();
    }

    public SkillTreeNode GetNode(string id)
    {
        return treeNodes.Find(n => n.id == id);
    }

    public bool CanAllocateNode(SkillTreeNode node)
    {
        if (node == null || node.isUnlocked) return false;

        // Check prerequisites
        if (node.prerequisiteIds != null && node.prerequisiteIds.Count > 0)
        {
            bool hasUnlockedPrereq = false;
            foreach (var reqId in node.prerequisiteIds)
            {
                var reqNode = GetNode(reqId);
                if (reqNode != null && reqNode.isUnlocked)
                {
                    hasUnlockedPrereq = true;
                    break;
                }
            }
            if (!hasUnlockedPrereq) return false;
        }

        return true;
    }

    public bool AllocateSkillDice(SkillTreeNode node, bool consumeInventory = true)
    {
        if (!CanAllocateNode(node)) return false;

        // 1. Consume 1 SkillDice from inventory if requested and available
        if (consumeInventory && InventoryManager.Instance != null && InventoryManager.Instance.inventoryDice != null && InventoryManager.Instance.inventoryDice.Count > 0)
        {
            if (InventoryManager.Instance.GetTotalSkillDice() <= 0) return false;
            bool consumed = InventoryManager.Instance.ConsumeSkillDice(1);
            if (!consumed) return false;
        }

        // 2. Roll 1d6 for this node
        int roll = UnityEngine.Random.Range(1, 7);
        node.isUnlocked = true;
        node.rolledPip = roll;

        // 3. Audio & VFX
        AudioManager.Play(SFXType.Achievement, 0f);

        // 4. Update stats in game
        ApplyActiveTreeStats();

        OnSkillTreeChanged?.Invoke();
        return true;
    }

    public void ApplyActiveTreeStats()
    {
        // Max HP bonus
        float maxHpBonus = GetTotalBonus(SkillEffectType.MaxHealth);
        if (PlayerHealth.Instance != null)
        {
            PlayerHealth.Instance.maxHealth = 30f + maxHpBonus + (MetaProgressionManager.Instance != null ? MetaProgressionManager.Instance.GetBonusMaxHP() : 0f);
        }
    }

    public float GetTotalBonus(SkillEffectType type)
    {
        float sum = 0f;
        foreach (var node in treeNodes)
        {
            if (node != null && node.isUnlocked && node.effectType == type)
            {
                sum += node.GetCalculatedValue();
            }
        }
        return sum;
    }

    public int GetMinRollFloor()
    {
        float val = GetTotalBonus(SkillEffectType.KeystoneMinRoll);
        return Mathf.Clamp(Mathf.RoundToInt(val), 1, 3);
    }
}
