using System.Collections.Generic;
using UnityEngine;

namespace TheBazaarFramework
{
    public class AbilityContext
    {
        public GameObject Source { get; private set; }
        public object Payload { get; private set; } // Can hold damage float, attacker instance, etc.

        public AbilityContext(GameObject source, object payload = null)
        {
            Source = source;
            Payload = payload;
        }
    }

    [System.Serializable]
    public abstract class TTrigger
    {
        /// <summary>
        /// Example: "OnSpawned", "OnDamaged", "OnDiceFire"
        /// The AbilityResolutionEngine uses this to map listeners.
        /// </summary>
        public abstract string GetTriggerEventName();
    }

    [System.Serializable]
    public abstract class TCondition
    {
        public abstract bool Evaluate(AbilityContext context);
    }

    [System.Serializable]
    public abstract class TTarget
    {
        public abstract List<GameObject> ResolveTargets(AbilityContext context);
    }

    [System.Serializable]
    public abstract class TAction
    {
        public abstract void Apply(AbilityContext context, List<GameObject> targets);
    }

    [System.Serializable]
    public class TAbility
    {
        [SerializeReference] public TTrigger Trigger;
        
        // Subject allows conditions to check something other than the source (optional)
        [SerializeReference] public TTarget Subject;
        
        [SerializeReference] public List<TCondition> Conditions = new List<TCondition>();
        
        [SerializeReference] public TTarget ActionTarget;
        [SerializeReference] public TAction Action;

        public bool CanExecute(AbilityContext ctx)
        {
            if (Trigger == null || Action == null) return false;

            if (Conditions != null && Conditions.Count > 0)
            {
                // Optionally map context to Subject here
                foreach (var condition in Conditions)
                {
                    if (condition == null) continue;
                    if (!condition.Evaluate(ctx)) return false;
                }
            }
            return true;
        }

        public void Execute(AbilityContext ctx)
        {
            if (!CanExecute(ctx)) return;

            List<GameObject> resolvedTargets = new List<GameObject> { ctx.Source };
            
            if (ActionTarget != null)
            {
                resolvedTargets = ActionTarget.ResolveTargets(ctx);
            }

            if (Action != null && resolvedTargets != null && resolvedTargets.Count > 0)
            {
                Action.Apply(ctx, resolvedTargets);
            }
        }
    }
}
