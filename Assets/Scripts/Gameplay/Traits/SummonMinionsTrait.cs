using UnityEngine;

[CreateAssetMenu(fileName = "Trait_SummonMinions", menuName = "Game/Enemy/Traits/Summon Minions")]
public class SummonMinionsTrait : EnemyTrait
{
    [Header("Summon Settings")]
    public GameObject minionPrefab;
    public int minionCount = 2;
    public float spawnRadius = 2.0f;

    public override void ExecuteEffect(Enemy owner)
    {
        if (minionPrefab == null)
        {
            Debug.LogWarning($"{traitName}: No minion prefab assigned!");
            return;
        }

        Sprite minionSprite = Resources.Load<Sprite>("Sprites/Enemies/Enemy_Minion");

        for (int i = 0; i < minionCount; i++)
        {
            float xOffset = (i == 0 ? -1f : 1f) * Random.Range(1.2f, spawnRadius);
            Vector3 spawnPos = new Vector3(
                Mathf.Clamp(owner.transform.position.x + xOffset, -6.5f, 6.5f),
                Mathf.Clamp(owner.transform.position.y + Random.Range(-0.6f, 0.3f), 2.8f, 4.4f),
                0f
            );

            GameObject minion = Instantiate(minionPrefab, spawnPos, Quaternion.identity);
            Enemy minionEnemy = minion.GetComponent<Enemy>();
            
            if (minionEnemy != null)
            {
                minionEnemy.isPreScaled = true;
                minionEnemy.isMinion = true;

                EnemyData runtimeData = ScriptableObject.CreateInstance<EnemyData>();
                runtimeData.enemyName = "Void Minion";
                runtimeData.enemyType = EnemyType.Normal;
                runtimeData.maxHealth = Mathf.Max(20f, Mathf.Round(owner.MaxHealth * 0.15f));
                runtimeData.damage = Mathf.Max(2f, Mathf.Round(owner.projectileDamage * 0.5f));
                runtimeData.attackInterval = 2.2f;
                runtimeData.icon = minionSprite;
                minionEnemy.enemyData = runtimeData;

                if (minionEnemy.healthBarPrefab == null && owner.healthBarPrefab != null)
                {
                    minionEnemy.healthBarPrefab = owner.healthBarPrefab;
                }

                EnemySpawner.RegisterEnemy(minionEnemy);
            }
        }

        Debug.Log($"{owner.name} summoned {minionCount} Void Minions!");
    }
}
