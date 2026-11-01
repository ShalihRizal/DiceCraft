using UnityEngine;

[System.Serializable]
public class RuntimeDiceData
{
    public DiceData baseData;

    public float fireInterval;
    public float baseDamage;
    public float flatDamageBonus;
    public float projectileSpeed;
    public int diceSides;
    public int cost;
    public string diceName;

    [SerializeField]
    private int _upgradeLevel = 0;
    public int upgradeLevel
    {
        get => _upgradeLevel;
        set
        {
            _upgradeLevel = value;
            ApplyStatsForLevel(_upgradeLevel);
        }
    }

    public float luck;
    public float critChance;
    public float multicastChance;

    public bool isSkillDice = false;
    public int stackCount = 1;

    public static RuntimeDiceData CreateSkillDice(int count = 1)
    {
        RuntimeDiceData sd = new RuntimeDiceData(null);
        sd.isSkillDice = true;
        sd.stackCount = Mathf.Max(1, count);
        sd.diceName = "SkillDice";
        sd.diceSides = 6;
        return sd;
    }

    public RuntimeDiceData(DiceData data)
    {
        baseData = data;
        
        if (data != null)
        {
            diceSides = data.sides;
            diceName = data.diceName;
            luck = data.luck / 100f;
            multicastChance = Mathf.Clamp01(luck * 0.25f);
            upgradeLevel = 0;
        }
        else
        {
            diceSides = 6;
            diceName = "SkillDice";
            luck = 0f;
            multicastChance = 0f;
        }
    }

    private void ApplyStatsForLevel(int level)
    {
        if (baseData == null) return;

        // 1. Fetch Base or Tier Stats (normalized baseline: rolled pip is base, upgrades add flat bonus)
        float startingFlat = baseData.flatDamageBonus > 0f ? baseData.flatDamageBonus : (baseData.baseDamage <= 6f ? baseData.baseDamage : 0f);
        float tFlatDamage = startingFlat;
        float tFireRate = baseData.baseFireInterval;
        float tCrit = baseData.diceCritChance;
        float tSpeed = baseData.projectileSpeed > 0f ? baseData.projectileSpeed : 10f;
        int tCost = baseData.cost;

        if (baseData.tierScaling != null && baseData.tierScaling.Length > 0)
        {
            int safeLevel = Mathf.Min(level, baseData.tierScaling.Length - 1);
            var tier = baseData.tierScaling[safeLevel];
            tFlatDamage = tier.flatDamageBonus > 0f ? tier.flatDamageBonus : tier.baseDamage;
            tFireRate = tier.baseFireInterval > 0f ? tier.baseFireInterval : baseData.baseFireInterval;
            tCrit = tier.diceCritChance;
            tSpeed = tier.projectileSpeed > 0f ? tier.projectileSpeed : tSpeed;
            tCost = tier.costUpgradeToNext;
        }
        else if (level > 0)
        {
            // Linear flat scaling (+1 flat damage per merge star) and modest interval reduction
            tFlatDamage += level * 1f;
            tFireRate = Mathf.Max(0.25f, baseData.baseFireInterval * Mathf.Pow(0.95f, level));
            tCrit = Mathf.Clamp01(baseData.diceCritChance + level * 0.02f);
        }

        // 2. Assign
        flatDamageBonus = tFlatDamage;
        baseDamage = tFlatDamage; // Kept aligned for legacy readers
        fireInterval = tFireRate;
        critChance = tCrit;
        projectileSpeed = tSpeed;
        cost = tCost;
    }
}
