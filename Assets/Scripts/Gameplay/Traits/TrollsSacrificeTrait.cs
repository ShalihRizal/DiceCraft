using UnityEngine;

[CreateAssetMenu(fileName = "Trait_TrollsSacrifice", menuName = "Game/Enemy/Traits/Troll's Sacrifice")]
public class TrollsSacrificeTrait : EnemyTrait
{
    [Header("Sacrifice Settings")]
    public GameObject pawnPrefab;
    public int pawnCount = 2;
    public float spawnRadius = 2.2f;

    public override void ExecuteEffect(Enemy owner)
    {
        if (pawnPrefab == null)
        {
            Debug.LogWarning($"{traitName}: No pawn prefab assigned!");
            return;
        }

        Sprite minionSprite = Resources.Load<Sprite>("Sprites/Enemies/Enemy_Minion");

        int successSpawns = 0;
        for (int i = 0; i < pawnCount; i++)
        {
            float xOffset = (i == 0 ? -1f : 1f) * Random.Range(1.4f, spawnRadius);
            Vector3 spawnPos = new Vector3(
                Mathf.Clamp(owner.transform.position.x + xOffset, -6.5f, 6.5f),
                Mathf.Clamp(owner.transform.position.y - Random.Range(0.4f, 0.9f), 2.6f, 4.2f),
                0f
            );

            GameObject minionGO = Instantiate(pawnPrefab, spawnPos, Quaternion.identity);
            Enemy minionEnemy = minionGO.GetComponent<Enemy>();
            if (minionEnemy != null)
            {
                minionEnemy.isPreScaled = true;
                minionEnemy.isMinion = true;

                EnemyData cloneData = ScriptableObject.CreateInstance<EnemyData>();
                cloneData.enemyName = "Sacrificial Pawn";
                cloneData.enemyType = EnemyType.Normal;
                cloneData.maxHealth = Mathf.Max(25f, Mathf.Round(owner.MaxHealth * 0.22f));
                cloneData.damage = Mathf.Max(2f, Mathf.Round(owner.projectileDamage * 0.5f));
                cloneData.attackInterval = 2.0f;
                cloneData.icon = minionSprite;
                minionEnemy.enemyData = cloneData;

                if (minionEnemy.healthBarPrefab == null)
                {
                    if (owner.healthBarPrefab != null)
                    {
                        minionEnemy.healthBarPrefab = owner.healthBarPrefab;
                    }
                    else
                    {
                        EnemySpawner spawner = FindAnyObjectByType<EnemySpawner>();
                        if (spawner != null && spawner.enemyPrefab != null)
                        {
                            Enemy defaultEnemy = spawner.enemyPrefab.GetComponent<Enemy>();
                            if (defaultEnemy != null)
                            {
                                minionEnemy.healthBarPrefab = defaultEnemy.healthBarPrefab;
                            }
                        }
                    }
                }

                EnemySpawner.RegisterEnemy(minionEnemy);
                owner.RegisterLinkedMinion(minionEnemy);
                successSpawns++;
            }
        }

        if (successSpawns > 0)
        {
            Debug.Log($"{owner.name} activated Troll's Sacrifice! IMMUNE until pawns are defeated.");
        }
    }
}
