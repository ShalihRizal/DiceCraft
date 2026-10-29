using UnityEngine;

[CreateAssetMenu(fileName = "Trait_RapidVolley", menuName = "Game/Enemy/Traits/RapidVolley")]
public class RapidVolleyTrait : EnemyTrait
{
    [Header("Volley Settings")]
    public float speedBoostPercent = 35f;

    public override void ExecuteEffect(Enemy owner)
    {
        if (owner == null || owner.IsDead) return;
        float factor = Mathf.Clamp(1f - (speedBoostPercent / 100f), 0.35f, 0.9f);
        owner.fireInterval = Mathf.Max(0.45f, owner.fireInterval * factor);
    }
}
