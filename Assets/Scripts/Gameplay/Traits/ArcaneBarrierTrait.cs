using UnityEngine;

[CreateAssetMenu(fileName = "Trait_ArcaneBarrier", menuName = "Game/Enemy/Traits/ArcaneBarrier")]
public class ArcaneBarrierTrait : EnemyTrait
{
    [Header("Barrier Settings")]
    public float barrierPercent = 30f;

    public override void ExecuteEffect(Enemy owner)
    {
        if (owner == null || owner.IsDead) return;
        float shieldAmount = Mathf.Max(15f, owner.MaxHealth * (barrierPercent / 100f));
        owner.AddShield(shieldAmount);
    }
}
