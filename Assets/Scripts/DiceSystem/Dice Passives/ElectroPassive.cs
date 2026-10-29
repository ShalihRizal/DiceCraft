using UnityEngine;

[CreateAssetMenu(menuName = "Dice/Passives/Electro")]
public class ElectroPassive : DicePassive
{
    public float chainDamageRatio = 0.35f; // 35% base chain damage

    public override void OnEnemyHit(Dice owner, Enemy enemy, ref float damageDealt)
    {
        if (enemy == null) return;

        int level = (owner != null && owner.runtimeStats != null) ? owner.runtimeStats.upgradeLevel : 0;
        float effectiveRatio = chainDamageRatio + (level * 0.05f);

        Enemy target = null;
        float minDist = float.MaxValue;

        foreach (var e in EnemySpawner.activeEnemies)
        {
            if (e == null || e == enemy || e.IsDead) continue;
            float dist = Vector3.Distance(enemy.transform.position, e.transform.position);
            if (dist < minDist && dist < 6.5f)
            {
                minDist = dist;
                target = e;
            }
        }

        if (target != null)
        {
            float chainDamage = Mathf.Max(1f, damageDealt * effectiveRatio);
            target.TakeDamage(chainDamage);

            if (DiceVFXManager.Instance != null)
            {
                DiceVFXManager.Instance.PlayElectroChainVFX(enemy.transform.position, target.transform.position);
                DiceVFXManager.Instance.SpawnFloatingTextAt(
                    target.transform.position + Vector3.up * 0.22f,
                    $"{NumberFormatter.FormatNumber(chainDamage)}",
                    new Color(0.75f, 0.45f, 1f),
                    28,
                    false
                );
            }
        }
    }
}
