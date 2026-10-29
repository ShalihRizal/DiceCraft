using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Dice/Passives/Nova")]
public class NovaPassive : DicePassive
{
    public float splashRadius = 3.2f;
    public float baseSplashRatio = 0.45f;
    public float splashRatioPerLevel = 0.07f;

    public float GetSplashRatio(int level)
    {
        return Mathf.Clamp(baseSplashRatio + Mathf.Max(0, level) * splashRatioPerLevel, 0.2f, 1.0f);
    }

    public override void OnEnemyHit(Dice owner, Enemy primaryTarget, ref float damageDealt)
    {
        if (primaryTarget == null) return;

        int lvl = (owner != null && owner.runtimeStats != null) ? owner.runtimeStats.upgradeLevel : 0;
        float splashDmg = Mathf.Max(1f, damageDealt * GetSplashRatio(lvl));
        Vector3 center = primaryTarget.transform.position;

        if (DiceVFXManager.HasInstance)
        {
            DiceVFXManager.Instance.PlayNovaBlastVFX(center, splashRadius);
        }

        // Snapshot list because TakeDamage may kill an enemy and mutate activeEnemies
        List<Enemy> snapshot = new List<Enemy>(EnemySpawner.activeEnemies);
        foreach (var e in snapshot)
        {
            if (e == null || e == primaryTarget || e.IsDead) continue;
            if (Vector3.Distance(center, e.transform.position) <= splashRadius)
            {
                bool immune = e.IsCurrentlyImmune();
                e.TakeDamage(splashDmg);

                if (!immune && DiceVFXManager.HasInstance)
                {
                    DiceVFXManager.Instance.SpawnFloatingTextAt(
                        e.transform.position + Vector3.up * 0.22f,
                        NumberFormatter.FormatNumber(splashDmg),
                        new Color(1f, 0.55f, 0.22f),
                        26,
                        false
                    );
                }
            }
        }
    }
}
