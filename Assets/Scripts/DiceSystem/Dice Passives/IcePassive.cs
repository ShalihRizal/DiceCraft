using UnityEngine;

[CreateAssetMenu(menuName = "Dice/Passives/Ice")]
public class IcePassive : DicePassive
{
    public float shieldAmount = 3.5f;

    public float GetScaledShield(int level)
    {
        // Tooltip projection: average roll 3.5 + level flat bonus
        return Mathf.Round((3.5f + Mathf.Max(0, level) * 1f) * 10f) / 10f;
    }

    public override void OnDiceFire(Dice owner, ref float damage, ref bool skipProjectile)
    {
        skipProjectile = true; // Support orb handles visual flight

        // Rolled pip determines base shield (plus upgrade flat bonuses and modifiers)
        float scaledShield = Mathf.Max(1f, damage);

        var playerHealth = PlayerHealth.Instance != null ? PlayerHealth.Instance : FindAnyObjectByType<PlayerHealth>();
        if (playerHealth != null)
        {
            playerHealth.AddShield(scaledShield);
            if (DiceVFXManager.Instance != null && owner != null)
            {
                DiceVFXManager.Instance.PlaySupportOrbVFX(owner, false, scaledShield, false);
            }
            else if (owner != null)
            {
                owner.SpawnFloatingText(scaledShield, false, false, false, true);
            }
        }
    }
}
