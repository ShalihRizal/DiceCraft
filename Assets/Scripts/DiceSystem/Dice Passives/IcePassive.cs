using UnityEngine;

[CreateAssetMenu(menuName = "Dice/Passives/Ice")]
public class IcePassive : DicePassive
{
    public float shieldAmount = 5f;

    public float GetScaledShield(int level)
    {
        return Mathf.Round(shieldAmount * Mathf.Pow(1.85f, Mathf.Max(0, level)) * 10f) / 10f;
    }

    public override void OnDiceFire(Dice owner, ref float damage, ref bool skipProjectile)
    {
        skipProjectile = true; // Support orb handles visual flight

        int level = (owner != null && owner.runtimeStats != null) ? owner.runtimeStats.upgradeLevel : 0;
        float scaledShield = GetScaledShield(level);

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
