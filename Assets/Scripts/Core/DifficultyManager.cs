using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Manages difficulty scaling based on nodes completed.
/// Scales enemy HP and ATK smoothly across floors while respecting per-archetype base stats.
/// </summary>
public class DifficultyManager : MonoBehaviour
{
    public static DifficultyManager Instance;

    [Header("🎮 DIFFICULTY TWEAKING")]
    [Tooltip("Reduce this to make the game easier (0.5 = half difficulty, 2.0 = double difficulty)")]
    [Range(0.1f, 3.0f)]
    public float globalDifficultyMultiplier = 1.0f;
    
    [Tooltip("Starting enemy level (lower = easier start)")]
    [Range(1, 10)]
    public int startingLevel = 1;

    [Header("Level System")]
    [Tooltip("Current enemy level (increases per node)")]
    public int currentLevel = 1;
    
    [Tooltip("Levels gained per node completed (lower = slower scaling)")]
    [Range(1, 5)]
    public int levelsPerNode = 1;

    [Header("Multiplier Tables")]
    [Tooltip("HP multiplier curve by level")]
    public AnimationCurve hpMultiplierCurve;
    
    [Tooltip("ATK multiplier curve by level")]
    public AnimationCurve atkMultiplierCurve;

    [Header("Special Multipliers")]
    [Tooltip("Elite enemy HP multiplier (applied if base HP is unscaled)")]
    public float eliteHPMultiplier = 1.6f;
    
    [Tooltip("Elite enemy ATK multiplier (applied if base ATK is unscaled)")]
    public float eliteATKMultiplier = 1.25f;
    
    [Tooltip("Boss enemy HP multiplier (applied if base HP is unscaled)")]
    public float bossHPMultiplier = 3.5f;
    
    [Tooltip("Boss enemy ATK multiplier (applied if base ATK is unscaled)")]
    public float bossATKMultiplier = 1.6f;

    [Header("Current Multipliers (Read-Only)")]
    public float currentHPMultiplier = 1f;
    public float currentATKMultiplier = 1f;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            startingLevel = Mathf.Clamp(startingLevel, 1, 5);
            levelsPerNode = Mathf.Clamp(levelsPerNode, 1, 2);
            currentLevel = startingLevel;
            InitializeDefaultCurves();
            RecalculateMultipliers();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void InitializeDefaultCurves()
    {
        // Always ensure balanced roguelike scaling curves
        hpMultiplierCurve = new AnimationCurve(
            new Keyframe(1f, 1.0f),
            new Keyframe(5f, 1.45f),
            new Keyframe(10f, 2.1f),
            new Keyframe(15f, 2.85f),
            new Keyframe(20f, 3.75f),
            new Keyframe(30f, 5.8f),
            new Keyframe(50f, 11.0f)
        );

        atkMultiplierCurve = new AnimationCurve(
            new Keyframe(1f, 1.0f),
            new Keyframe(5f, 1.25f),
            new Keyframe(10f, 1.6f),
            new Keyframe(15f, 2.0f),
            new Keyframe(20f, 2.45f),
            new Keyframe(30f, 3.4f),
            new Keyframe(50f, 5.5f)
        );
    }

    /// <summary>
    /// Call this when a node is completed
    /// </summary>
    public void OnNodeCompleted()
    {
        currentLevel += levelsPerNode;
        RecalculateMultipliers();
        
        Debug.Log($"📈 Enemy Level increased to {currentLevel}! HP Mult: x{currentHPMultiplier:F2}, ATK Mult: x{currentATKMultiplier:F2}");
    }

    void RecalculateMultipliers()
    {
        if (hpMultiplierCurve != null && hpMultiplierCurve.length > 0)
        {
            float maxTime = hpMultiplierCurve.keys[hpMultiplierCurve.length - 1].time;
            if (currentLevel <= maxTime || hpMultiplierCurve.length < 2)
            {
                currentHPMultiplier = hpMultiplierCurve.Evaluate(currentLevel);
            }
            else
            {
                Keyframe lastKey = hpMultiplierCurve.keys[hpMultiplierCurve.length - 1];
                Keyframe secondLastKey = hpMultiplierCurve.keys[hpMultiplierCurve.length - 2];
                float slope = (lastKey.value - secondLastKey.value) / (lastKey.time - secondLastKey.time);
                float timeDiff = currentLevel - lastKey.time;
                currentHPMultiplier = lastKey.value + (slope * timeDiff);
            }
        }
        else
        {
            currentHPMultiplier = 1f;
        }

        if (atkMultiplierCurve != null && atkMultiplierCurve.length > 0)
        {
            float maxTime = atkMultiplierCurve.keys[atkMultiplierCurve.length - 1].time;
            if (currentLevel <= maxTime || atkMultiplierCurve.length < 2)
            {
                currentATKMultiplier = atkMultiplierCurve.Evaluate(currentLevel);
            }
            else
            {
                Keyframe lastKey = atkMultiplierCurve.keys[atkMultiplierCurve.length - 1];
                Keyframe secondLastKey = atkMultiplierCurve.keys[atkMultiplierCurve.length - 2];
                float slope = (lastKey.value - secondLastKey.value) / (lastKey.time - secondLastKey.time);
                float timeDiff = currentLevel - lastKey.time;
                currentATKMultiplier = lastKey.value + (slope * timeDiff);
            }
        }
        else
        {
            currentATKMultiplier = 1f;
        }

        currentHPMultiplier *= globalDifficultyMultiplier;
        currentATKMultiplier *= globalDifficultyMultiplier;
    }

    [ContextMenu("Reset Scaling Curves")]
    public void ResetCurves()
    {
        InitializeDefaultCurves();
        RecalculateMultipliers();
    }

    /// <summary>
    /// Apply difficulty scaling to enemy.
    /// Respects archetypes whose EnemyData already has tier-adjusted base HP (>= 150 for Elite/Boss).
    /// </summary>
    public void ScaleEnemy(Enemy enemy)
    {
        if (enemy == null || enemy.enemyData == null) return;

        EnemyData data = enemy.enemyData;
        float hpMult = currentHPMultiplier;
        float atkMult = currentATKMultiplier;

        // Only apply additional tier multiplier if an Elite/Boss was authored with generic unscaled base HP (<= 20)
        if (data.maxHealth <= 20f && data.enemyType != EnemyType.Normal)
        {
            switch (data.enemyType)
            {
                case EnemyType.Elite:
                    hpMult *= eliteHPMultiplier;
                    atkMult *= eliteATKMultiplier;
                    break;
                case EnemyType.Boss:
                    hpMult *= bossHPMultiplier;
                    atkMult *= bossATKMultiplier;
                    break;
            }
        }

        enemy.health = Mathf.Round(enemy.health * hpMult);
        enemy.projectileDamage = Mathf.Round(enemy.projectileDamage * atkMult * 10f) / 10f;
    }

    /// <summary>
    /// Get scaled stats for display purposes
    /// </summary>
    public float GetScaledHP(float baseHP, EnemyType type = EnemyType.Normal)
    {
        float mult = currentHPMultiplier;
        if (baseHP <= 20f && type != EnemyType.Normal)
        {
            switch (type)
            {
                case EnemyType.Elite:
                    mult *= eliteHPMultiplier;
                    break;
                case EnemyType.Boss:
                    mult *= bossHPMultiplier;
                    break;
            }
        }
        return Mathf.Round(baseHP * mult);
    }

    public float GetScaledDamage(float baseDamage, EnemyType type = EnemyType.Normal)
    {
        float mult = currentATKMultiplier;
        if (baseDamage < 6f)
        {
            switch (type)
            {
                case EnemyType.Elite:
                    mult *= eliteATKMultiplier;
                    break;
                case EnemyType.Boss:
                    mult *= bossATKMultiplier;
                    break;
            }
        }
        return Mathf.Round(baseDamage * mult * 10f) / 10f;
    }

    public float GetScaledAttackInterval(float baseInterval)
    {
        return baseInterval;
    }

    public void ResetDifficulty()
    {
        currentLevel = startingLevel;
        RecalculateMultipliers();
        Debug.Log($"🔄 Difficulty reset to Level {currentLevel}!");
    }

    public string GetLevelDisplay()
    {
        return $"Lv.{currentLevel}";
    }
}
