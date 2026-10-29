using UnityEngine;

[System.Serializable]
public class RuntimeDiceData
{
    public DiceData baseData;

    public float fireInterval;
    public float baseDamage;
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

    public RuntimeDiceData(DiceData data)
    {
        baseData = data;
        
        diceSides = data.sides;
        diceName = data.diceName;

        luck = data.luck / 100f;
        multicastChance = Mathf.Clamp01(luck * 0.25f);

        // Apply starting stats
        upgradeLevel = 0; 
    }

    private void ApplyStatsForLevel(int level)
    {
        if (baseData == null) return;

        // 1. Fetch Base or Tier Stats
        float tDamage = baseData.baseDamage;
        float tFireRate = baseData.baseFireInterval;
        float tCrit = baseData.diceCritChance;
        float tSpeed = baseData.projectileSpeed > 0f ? baseData.projectileSpeed : 10f;
        int tCost = baseData.cost;

        if (baseData.tierScaling != null && baseData.tierScaling.Length > 0)
        {
            int safeLevel = Mathf.Min(level, baseData.tierScaling.Length - 1);
            var tier = baseData.tierScaling[safeLevel];
            tDamage = tier.baseDamage;
            tFireRate = tier.baseFireInterval > 0f ? tier.baseFireInterval : baseData.baseFireInterval;
            tCrit = tier.diceCritChance;
            tSpeed = tier.projectileSpeed > 0f ? tier.projectileSpeed : tSpeed;
            tCost = tier.costUpgradeToNext;
        }
        else if (level > 0)
        {
            // Automatic rewarding tier scaling (each merge > doubles output)
            tDamage = Mathf.Round(baseData.baseDamage * Mathf.Pow(2.2f, level));
            tFireRate = Mathf.Max(0.25f, baseData.baseFireInterval * Mathf.Pow(0.92f, level));
            tCrit = Mathf.Clamp01(baseData.diceCritChance + level * 0.02f);
        }

        // 2. Assign
        baseDamage = tDamage;
        fireInterval = tFireRate;
        critChance = tCrit;
        projectileSpeed = tSpeed;
        cost = tCost;
    }
}
