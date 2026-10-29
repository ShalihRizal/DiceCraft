using UnityEngine;

[CreateAssetMenu(menuName = "Dice/Passives/Sniper")]
public class SniperPassive : DicePassive
{
    public float ExecuteBonusMultiplier = 1.4f;
    public float ExecuteThreshold = 0.5f;

    public override void OnEnemyHit(Dice owner, Enemy enemy, ref float damageDealt)
    {
        if (enemy == null || enemy.IsDead) return;

        // Deal bonus execute damage to enemies below threshold HP
        if (enemy.MaxHealth > 0f && (enemy.health / enemy.MaxHealth) <= ExecuteThreshold)
        {
            damageDealt *= ExecuteBonusMultiplier;
            if (DiceVFXManager.Instance != null)
            {
                DiceVFXManager.Instance.SpawnFloatingTextAt(
                    enemy.transform.position + Vector3.up * 0.5f,
                    "EXECUTE!",
                    new Color(1f, 0.85f, 0.25f),
                    26,
                    true
                );
            }
        }
    }
}
