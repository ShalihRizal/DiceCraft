using UnityEngine;

[CreateAssetMenu(menuName = "Dice/Passives/Heal")]
public class HealPassive : DicePassive
{
    public float healAmount = 3.5f;

    public float GetScaledHeal(int level)
    {
        // Tooltip projection: average roll 3.5 + level flat bonus
        return Mathf.Round((3.5f + Mathf.Max(0, level) * 1f) * 10f) / 10f;
    }

    public override void OnDiceFire(Dice owner, ref float damage, ref bool skipProjectile)
    {
        skipProjectile = true; // Support orb handles visual flight

        // Rolled pip determines base heal (plus upgrade flat bonuses and modifiers)
        float scaledHeal = Mathf.Max(1f, damage);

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
