using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Dice/Passives/Poison")]
public class PoisonPassive : DicePassive
{
    public float tickRatio = 0.25f;
    public int ticks = 4;
    public float tickInterval = 0.6f;

    private static readonly Dictionary<Enemy, int> activeStacks = new Dictionary<Enemy, int>();

    public override void OnEnemyHit(Dice owner, Enemy enemy, ref float damageDealt)
    {
        if (enemy == null || enemy.IsDead) return;

        if (!activeStacks.ContainsKey(enemy))
            activeStacks[enemy] = 0;

        activeStacks[enemy] = Mathf.Min(activeStacks[enemy] + 1, 10);
        int stacks = activeStacks[enemy];

        // Bonus instant damage per existing poison stack
        float stackBonus = damageDealt * (0.1f * (stacks - 1));
        damageDealt += stackBonus;

        if (DiceVFXManager.Instance != null)
        {
            DiceVFXManager.Instance.PlayPoisonStatusVFX(enemy.transform.position, stacks);
        }

        float dotDamage = Mathf.Max(1f, Mathf.Round(damageDealt * tickRatio));
        if (DarwinianAdaptationManager.Instance != null)
        {
            dotDamage = DarwinianAdaptationManager.Instance.ApplyPoisonMitigation(dotDamage, ref stacks);
            activeStacks[enemy] = stacks;
        }
        CombatEventBus.RaisePoisonApplied(owner, enemy, enemy.transform.position, stacks, dotDamage);
        enemy.StartCoroutine(ApplyPoisonDoT(enemy, dotDamage, ticks, tickInterval));
    }

    private IEnumerator ApplyPoisonDoT(Enemy target, float dmgPerTick, int count, float interval)
    {
        for (int i = 0; i < count; i++)
        {
            yield return new WaitForSeconds(interval);
            if (target == null || target.IsDead) yield break;
            if (GameManager.Instance != null && !GameManager.Instance.IsCombatActive) yield break;

            target.TakeDamage(dmgPerTick);
            CombatEventBus.RaisePoisonTick(target, target.transform.position + Vector3.up * 0.2f, dmgPerTick, count - i);
        }
    }
}
