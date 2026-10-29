using UnityEngine;

[CreateAssetMenu(menuName = "Dice/Passives/Heal")]
public class HealPassive : DicePassive
{
    public float healAmount = 10f;

    public float GetScaledHeal(int level)
    {
        return Mathf.Round(healAmount * Mathf.Pow(1.85f, Mathf.Max(0, level)) * 10f) / 10f;
    }

    public override void OnDiceFire(Dice owner, ref float damage, ref bool skipProjectile)
    {
        skipProjectile = true; // Support orb handles visual flight

        int level = (owner != null && owner.runtimeStats != null) ? owner.runtimeStats.upgradeLevel : 0;
        float scaledHeal = GetScaledHeal(level);

        var playerHealth = PlayerHealth.Instance != null ? PlayerHealth.Instance : FindAnyObjectByType<PlayerHealth>();
        if (playerHealth != null)
        {
            playerHealth.Heal(scaledHeal);
            if (DiceVFXManager.Instance != null && owner != null)
            {
                DiceVFXManager.Instance.PlaySupportOrbVFX(owner, true, scaledHeal, false);
            }
            else if (owner != null)
            {
                owner.SpawnFloatingText(scaledHeal, false, false, true, false);
            }
        }
    }
}
