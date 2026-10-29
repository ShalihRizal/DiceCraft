using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Dice/Passives/Assassin")]
public class AssassinPassive : DicePassive
{
    public float neighborCritBuff = 0.10f; // +10% Crit Chance to adjacent dice
    public float ambushBonusMultiplier = 0.35f; // +35% damage vs targets >70% HP or <30% HP

    private readonly Dictionary<Dice, HashSet<Dice>> _buffSources = new Dictionary<Dice, HashSet<Dice>>();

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
        foreach (var neighbor in owner.GetNeighbors())
        {
            ApplyBuff(neighbor, owner);
        }
    }

    public override void OnDiceRemoved(Dice owner)
    {
        if (owner == null) return;
        foreach (var neighbor in owner.GetNeighbors())
        {
            RemoveBuff(neighbor, owner);
        }
    }

    public override void OnEnemyHit(Dice owner, Enemy enemy, ref float damageDealt)
    {
        if (enemy != null && enemy.MaxHealth > 0f)
        {
            float hpRatio = enemy.health / enemy.MaxHealth;
            if (hpRatio >= 0.70f || hpRatio <= 0.30f)
            {
                damageDealt *= (1f + ambushBonusMultiplier);
            }
        }
    }

    private void ApplyBuff(Dice target, Dice source)
    {
        if (target == null || target.runtimeStats == null || source == null) return;
        if (!_buffSources.ContainsKey(target))
        {
            _buffSources[target] = new HashSet<Dice>();
        }
        _buffSources[target].RemoveWhere(s => s == null);
        _buffSources[target].Add(source);
        RecalculateCrit(target);
    }

    private void RemoveBuff(Dice target, Dice source)
    {
        if (target == null || target.runtimeStats == null || source == null) return;
        if (_buffSources.TryGetValue(target, out var set))
        {
            set.RemoveWhere(s => s == null);
            set.Remove(source);
            RecalculateCrit(target);
            if (set.Count == 0)
            {
                _buffSources.Remove(target);
            }
        }
    }

    private void RecalculateCrit(Dice target)
    {
        if (target == null || target.runtimeStats == null || target.diceData == null) return;

        int lvl = Mathf.Max(0, target.runtimeStats.upgradeLevel);
        float baseCrit = target.diceData.diceCritChance;
        if (target.diceData.tierScaling != null && target.diceData.tierScaling.Length > 0)
        {
            int safeLvl = Mathf.Clamp(lvl, 0, target.diceData.tierScaling.Length - 1);
            baseCrit = target.diceData.tierScaling[safeLvl].diceCritChance;
        }
        else if (lvl > 0)
        {
            baseCrit = Mathf.Clamp01(target.diceData.diceCritChance + lvl * 0.02f);
        }

        int count = 0;
        if (_buffSources.TryGetValue(target, out var set))
        {
            set.RemoveWhere(s => s == null);
            count = set.Count;
        }

        target.runtimeStats.critChance = Mathf.Clamp01(baseCrit + count * neighborCritBuff);
    }

    public override List<Dice> GetAffectedNeighbors(Dice owner)
    {
        if (owner == null) return new List<Dice>();
        return owner.GetNeighbors();
    }
}
