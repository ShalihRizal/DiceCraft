using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Dice/Passives/Anemo")]
public class AnemoPassive : DicePassive
{
    public float attackSpeedBuff = 0.2f; // 20% faster

    // Track which sources are buffing a target
    // Target -> Set of Sources
    private Dictionary<Dice, HashSet<Dice>> buffSources = new Dictionary<Dice, HashSet<Dice>>();

    public override void OnNeighborSpawn(Dice owner, Dice neighbor)
    {
        ApplyBuff(neighbor, owner);
    }

    public override void OnNeighborRemoved(Dice owner, Dice neighbor)
    {
        RemoveBuff(neighbor, owner);
    }

    public override void OnDiceSpawn(Dice owner, RuntimeDiceData stats)
    {
        if (owner == null) return;
        // Apply to existing neighbors
        foreach (var neighbor in owner.GetNeighbors())
        {
            ApplyBuff(neighbor, owner);
        }
    }

    public override void OnDiceRemoved(Dice owner)
    {
        if (owner == null) return;
        // Remove from existing neighbors
        foreach (var neighbor in owner.GetNeighbors())
        {
            RemoveBuff(neighbor, owner);
        }
    }

    private void ApplyBuff(Dice target, Dice source)
    {
        if (target == null || target.runtimeStats == null || source == null) return;

        // Initialize set if needed
        if (!buffSources.ContainsKey(target))
        {
            buffSources[target] = new HashSet<Dice>();
        }

        // Clean up any destroyed sources
        buffSources[target].RemoveWhere(s => s == null);

        // Add source (HashSet prevents duplicates)
        buffSources[target].Add(source);

        // Recalculate fire interval from base/tier value
        RecalculateFireInterval(target);
    }

    private void RemoveBuff(Dice target, Dice source)
    {
        if (target == null || target.runtimeStats == null || source == null) return;
        
        if (buffSources.ContainsKey(target))
        {
            buffSources[target].RemoveWhere(s => s == null);
            buffSources[target].Remove(source);
            
            // Recalculate fire interval from base/tier value
            RecalculateFireInterval(target);

            // Clean up if no sources remain
            if (buffSources[target].Count == 0)
            {
                buffSources.Remove(target);
            }
        }
    }

    private void RecalculateFireInterval(Dice target)
    {
        if (target == null || target.runtimeStats == null || target.diceData == null) return;

        // Start from base fire interval (respecting tier scaling or automatic level scaling)
        float baseInterval = target.diceData.baseFireInterval;
        int targetLevel = Mathf.Max(0, target.runtimeStats.upgradeLevel);
        if (target.diceData.tierScaling != null && target.diceData.tierScaling.Length > 0)
        {
            int safeLevel = Mathf.Clamp(targetLevel, 0, target.diceData.tierScaling.Length - 1);
            baseInterval = target.diceData.tierScaling[safeLevel].baseFireInterval;
        }
        else if (targetLevel > 0)
        {
            baseInterval = Mathf.Max(0.15f, target.diceData.baseFireInterval * Mathf.Pow(0.92f, targetLevel));
        }
        
        // Get current buff count (number of unique active sources)
        int buffCount = 0;
        if (buffSources.ContainsKey(target))
        {
            buffSources[target].RemoveWhere(s => s == null);
            buffCount = buffSources[target].Count;
        }
        
        // Apply buff based on count (stacks multiplicatively)
        float totalMultiplier = Mathf.Pow(1f + attackSpeedBuff, buffCount);
        target.runtimeStats.fireInterval = baseInterval / totalMultiplier;
    }

    public override List<Dice> GetAffectedNeighbors(Dice owner)
    {
        if (owner == null) return new List<Dice>();
        return owner.GetNeighbors();
    }
}
