using UnityEngine;

[CreateAssetMenu(menuName = "Dice/Passives/Vampire")]
public class VampirePassive : DicePassive
{
    public float baseLifesteal = 2f;
    public float lifestealPerLevel = 1.2f;
    public float woundedBonusMultiplier = 0.25f;

    private float _lastPopupTime = -10f;

    public float GetScaledLifesteal(int level)
    {
        return baseLifesteal + Mathf.Max(0, level) * lifestealPerLevel;
    }

    public override void OnEnemyHit(Dice owner, Enemy enemy, ref float damageDealt)
    {
        if (enemy != null && enemy.MaxHealth > 0f && (enemy.health / enemy.MaxHealth) < 0.6f)
        {
            damageDealt *= (1f + woundedBonusMultiplier);
        }

        int lvl = (owner != null && owner.runtimeStats != null) ? owner.runtimeStats.upgradeLevel : 0;
        float healAmt = GetScaledLifesteal(lvl);

        PlayerHealth ph = PlayerHealth.Instance != null ? PlayerHealth.Instance : FindAnyObjectByType<PlayerHealth>();
        if (ph != null && healAmt > 0f)
        {
            ph.Heal(healAmt);
            if (owner != null && DiceVFXManager.HasInstance && (Time.time - _lastPopupTime) > 0.35f)
            {
                _lastPopupTime = Time.time;
                DiceVFXManager.Instance.SpawnFloatingTextAt(
                    owner.transform.position + Vector3.up * 0.42f,
                    $"+{Mathf.RoundToInt(healAmt)} HP",
                    new Color(1f, 0.32f, 0.48f),
                    24,
                    false
                );
            }
        }
    }
}
