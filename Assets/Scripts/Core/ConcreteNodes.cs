using System.Collections.Generic;
using UnityEngine;

namespace TheBazaarFramework.Nodes
{
    // ================== TRIGGERS ==================

    [System.Serializable]
    public class TTriggerOnSpawned : TTrigger
    {
        public override string GetTriggerEventName() => "OnSpawned";
    }

    [System.Serializable]
    public class TTriggerOnDamaged : TTrigger
    {
        public override string GetTriggerEventName() => "OnDamaged";
    }

    // ================== TARGETS ==================

    [System.Serializable]
    public class TTargetSelf : TTarget
    {
        public override List<GameObject> ResolveTargets(AbilityContext context)
        {
            return new List<GameObject> { context.Source };
        }
    }

    [System.Serializable]
    public class TTargetRandomEnemy : TTarget
    {
        public override List<GameObject> ResolveTargets(AbilityContext context)
        {
            // Requires hooking into EnemySpawner.activeEnemies
            List<GameObject> enemies = new List<GameObject>();
            if (EnemySpawner.activeEnemies != null && EnemySpawner.activeEnemies.Count > 0)
            {
                var randomEnemy = EnemySpawner.GetRandomEnemy();
                if (randomEnemy != null) enemies.Add(randomEnemy.gameObject);
            }
            return enemies;
        }
    }

    // ================== CONDITIONS ==================

    [System.Serializable]
    public class TConditionChance : TCondition
    {
        [Range(0f, 1f)]
        public float chanceToPass = 0.5f;

        public override bool Evaluate(AbilityContext context)
        {
            return Random.value <= chanceToPass;
        }
    }

    // ================== ACTIONS ==================

    [System.Serializable]
    public class TActionDealDamage : TAction
    {
        public float damageAmount = 10f;

        public override void Apply(AbilityContext context, List<GameObject> targets)
        {
            foreach (var target in targets)
            {
                var enemy = target.GetComponent<Enemy>();
                if (enemy != null)
                {
                    enemy.TakeDamage(damageAmount);
                }
            }
        }
    }

    [System.Serializable]
    public class TActionHeal : TAction
    {
        public float healAmount = 5f;

        public override void Apply(AbilityContext context, List<GameObject> targets)
        {
            foreach (var target in targets)
            {
                var enemy = target.GetComponent<Enemy>();
                if (enemy != null)
                {
                    enemy.Heal(healAmount); // Assuming Heal exists
                }
            }
        }
    }
}
