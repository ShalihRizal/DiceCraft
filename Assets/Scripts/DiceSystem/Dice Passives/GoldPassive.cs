using UnityEngine;

[CreateAssetMenu(menuName = "Dice/Passives/Gold")]
public class GoldPassive : DicePassive
{
    public float baseMintChance = 0.25f;
    public float mintChancePerLevel = 0.07f;
    public int baseGoldPerProc = 3;
    public int goldPerLevel = 2;
    public float maxWealthBonus = 1.20f; // Up to +120% damage at 1200g

    public float GetWealthMultiplier()
    {
        int gold = PlayerCurrency.Instance != null ? PlayerCurrency.Instance.CurrentGold : 0;
        float bonus = Mathf.Clamp((gold / 10f) * 0.01f, 0f, maxWealthBonus);
        return 1f + bonus;
    }

    public override float GetProjectedDamageMultiplier(Dice owner)
    {
        return GetWealthMultiplier();
    }

    public override void OnDiceFire(Dice owner, ref float damage, ref bool skipProjectile)
    {
        damage *= GetWealthMultiplier();
    }

    public override void OnEnemyHit(Dice owner, Enemy enemy, ref float damageDealt)
    {
        int lvl = (owner != null && owner.runtimeStats != null) ? owner.runtimeStats.upgradeLevel : 0;
        float chance = Mathf.Clamp01(baseMintChance + lvl * mintChancePerLevel);

        if (Random.value <= chance && PlayerCurrency.Instance != null)
        {
            int goldEarned = baseGoldPerProc + lvl * goldPerLevel;
            PlayerCurrency.Instance.AddGold(goldEarned);

            if (enemy != null && DiceVFXManager.HasInstance)
            {
                DiceVFXManager.Instance.SpawnFloatingTextAt(
                    enemy.transform.position + new Vector3(0f, 0.55f, 0f),
                    $"+{goldEarned}g",
                    new Color(1f, 0.88f, 0.22f),
                    28,
                    false
                );
            }
        }
    }
}
