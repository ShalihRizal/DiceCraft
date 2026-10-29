using UnityEngine;

[CreateAssetMenu(menuName = "Dice/Passives/Fire")]
public class FirePassive : DicePassive
{
    public float damageMultiplier = 1.5f;
    public int enemyThreshold = 2;

    public override void OnDiceFire(Dice owner, ref float damage, ref bool skipProjectile)
    {
        if (EnemySpawner.activeEnemies.Count >= enemyThreshold)
        {
            float bonus = RelicManager.Instance != null ? RelicManager.Instance.GetFirePassiveBonus() : 0f;
            damage *= (damageMultiplier + bonus);
        }
    }

    public override float GetProjectedDamageMultiplier(Dice owner)
    {
        // Return the multiplier if conditions are met
        if (EnemySpawner.activeEnemies.Count >= enemyThreshold)
        {
            float bonus = RelicManager.Instance != null ? RelicManager.Instance.GetFirePassiveBonus() : 0f;
            return damageMultiplier + bonus;
        }
        return 1f;
    }
}
