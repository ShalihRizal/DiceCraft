using System;
using UnityEngine;

/// <summary>
/// Type classification for combat events emitted across the damage and status pipeline.
/// </summary>
public enum CombatEventType
{
    DamageDealt,
    DamageReceived,
    DamageBlocked,
    CriticalHit,
    PoisonApplied,
    PoisonTick,
    UnitHealed,
    ShieldGained,
    ShieldAbsorbed,
    EnemyKilled,
    GoldGained
}

/// <summary>
/// Damage classification for elemental and status effects.
/// </summary>
public enum CombatDamageType
{
    Physical,
    Fire,
    Ice,
    Electro,
    Poison,
    Dark,
    TrueDamage
}

/// <summary>
/// Immutable payload passed through the combat event bus to decoupled listeners (VFX, UI, floating text, telemetry).
/// </summary>
public struct CombatEventPayload
{
    public CombatEventType eventType;
    public object source;
    public object target;
    public Vector3 worldPosition;
    public float amount;
    public CombatDamageType damageType;
    public bool isCrit;
    public int stacks;
    public string customLabel;

    public CombatEventPayload(
        CombatEventType eventType,
        object source,
        object target,
        Vector3 worldPosition,
        float amount,
        CombatDamageType damageType = CombatDamageType.Physical,
        bool isCrit = false,
        int stacks = 0,
        string customLabel = null)
    {
        this.eventType = eventType;
        this.source = source;
        this.target = target;
        this.worldPosition = worldPosition;
        this.amount = amount;
        this.damageType = damageType;
        this.isCrit = isCrit;
        this.stacks = stacks;
        this.customLabel = customLabel;
    }
}

/// <summary>
/// Authoritative, decoupled event bus and telemetry tracker for all combat occurrences.
/// Enforces strict separation between gameplay calculations and presentation layer.
/// </summary>
public static class CombatEventBus
{
    // Global generic event
    public static event Action<CombatEventPayload> OnCombatEvent;

    // Specific convenience events for performance and clean subscriptions
    public static event Action<CombatEventPayload> OnDamageDealt;
    public static event Action<CombatEventPayload> OnDamageReceived;
    public static event Action<CombatEventPayload> OnDamageBlocked;
    public static event Action<CombatEventPayload> OnUnitHealed;
    public static event Action<CombatEventPayload> OnShieldGained;
    public static event Action<CombatEventPayload> OnShieldAbsorbed;
    public static event Action<CombatEventPayload> OnPoisonApplied;
    public static event Action<CombatEventPayload> OnPoisonTick;
    public static event Action<CombatEventPayload> OnEnemyKilled;
    public static event Action<CombatEventPayload> OnGoldGained;

    // Telemetry Accumulator
    public static class Telemetry
    {
        public static float TotalDamageDealt { get; private set; }
        public static float TotalDamageTaken { get; private set; }
        public static float TotalHealed { get; private set; }
        public static float TotalShieldGained { get; private set; }
        public static int EnemiesDefeated { get; private set; }
        public static int DiceMerged { get; private set; }
        public static int GoldEarned { get; private set; }
        public static int MutationsOvercome { get; private set; }

        public static void RecordDamageDealt(float amount) => TotalDamageDealt += Mathf.Max(0f, amount);
        public static void RecordDamageTaken(float amount) => TotalDamageTaken += Mathf.Max(0f, amount);
        public static void RecordHeal(float amount) => TotalHealed += Mathf.Max(0f, amount);
        public static void RecordShieldGained(float amount) => TotalShieldGained += Mathf.Max(0f, amount);
        public static void RecordEnemyKilled() => EnemiesDefeated++;
        public static void RecordDiceMerged() => DiceMerged++;
        public static void RecordGoldEarned(int amount) => GoldEarned += Mathf.Max(0, amount);
        public static void RecordMutationOvercome() => MutationsOvercome++;

        public static void ResetRunTelemetry()
        {
            TotalDamageDealt = 0f;
            TotalDamageTaken = 0f;
            TotalHealed = 0f;
            TotalShieldGained = 0f;
            EnemiesDefeated = 0;
            DiceMerged = 0;
            GoldEarned = 0;
            MutationsOvercome = 0;
        }
    }

    static CombatEventBus()
    {
        // Wire internal telemetry
        OnDamageDealt += (p) => Telemetry.RecordDamageDealt(p.amount);
        OnDamageReceived += (p) => Telemetry.RecordDamageTaken(p.amount);
        OnUnitHealed += (p) => Telemetry.RecordHeal(p.amount);
        OnShieldGained += (p) => Telemetry.RecordShieldGained(p.amount);
        OnEnemyKilled += (p) => Telemetry.RecordEnemyKilled();
        OnGoldGained += (p) => Telemetry.RecordGoldEarned((int)p.amount);
        GameEvents.OnDiceMerged += (d1, d2) => Telemetry.RecordDiceMerged();
    }

    public static void RaiseCombatEvent(CombatEventPayload payload)
    {
        try
        {
            OnCombatEvent?.Invoke(payload);

            switch (payload.eventType)
            {
                case CombatEventType.DamageDealt:
                    OnDamageDealt?.Invoke(payload);
                    break;
                case CombatEventType.DamageReceived:
                    OnDamageReceived?.Invoke(payload);
                    break;
                case CombatEventType.DamageBlocked:
                    OnDamageBlocked?.Invoke(payload);
                    break;
                case CombatEventType.UnitHealed:
                    OnUnitHealed?.Invoke(payload);
                    break;
                case CombatEventType.ShieldGained:
                    OnShieldGained?.Invoke(payload);
                    break;
                case CombatEventType.ShieldAbsorbed:
                    OnShieldAbsorbed?.Invoke(payload);
                    break;
                case CombatEventType.PoisonApplied:
                    OnPoisonApplied?.Invoke(payload);
                    break;
                case CombatEventType.PoisonTick:
                    OnPoisonTick?.Invoke(payload);
                    break;
                case CombatEventType.EnemyKilled:
                    OnEnemyKilled?.Invoke(payload);
                    break;
                case CombatEventType.GoldGained:
                    OnGoldGained?.Invoke(payload);
                    break;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[CombatEventBus] Error dispatching event {payload.eventType}: {ex}");
        }
    }

    // High-convenience publishing helpers
    public static void RaiseDamageDealt(object source, object target, Vector3 worldPos, float amount, CombatDamageType damageType = CombatDamageType.Physical, bool isCrit = false)
    {
        RaiseCombatEvent(new CombatEventPayload(CombatEventType.DamageDealt, source, target, worldPos, amount, damageType, isCrit));
    }

    public static void RaiseDamageReceived(object source, object target, Vector3 worldPos, float amount)
    {
        RaiseCombatEvent(new CombatEventPayload(CombatEventType.DamageReceived, source, target, worldPos, amount));
    }

    public static void RaiseDamageBlocked(object target, Vector3 worldPos, float amount)
    {
        RaiseCombatEvent(new CombatEventPayload(CombatEventType.DamageBlocked, null, target, worldPos, amount));
    }

    public static void RaiseHeal(object target, Vector3 worldPos, float amount)
    {
        RaiseCombatEvent(new CombatEventPayload(CombatEventType.UnitHealed, null, target, worldPos, amount));
    }

    public static void RaiseShieldGained(object target, Vector3 worldPos, float amount)
    {
        RaiseCombatEvent(new CombatEventPayload(CombatEventType.ShieldGained, null, target, worldPos, amount));
    }

    public static void RaiseShieldAbsorbed(object target, Vector3 worldPos, float amount)
    {
        RaiseCombatEvent(new CombatEventPayload(CombatEventType.ShieldAbsorbed, null, target, worldPos, amount));
    }

    public static void RaisePoisonApplied(object source, object target, Vector3 worldPos, int stacks, float dotPerTick)
    {
        RaiseCombatEvent(new CombatEventPayload(CombatEventType.PoisonApplied, source, target, worldPos, dotPerTick, CombatDamageType.Poison, false, stacks));
    }

    public static void RaisePoisonTick(object target, Vector3 worldPos, float amount, int stacks)
    {
        RaiseCombatEvent(new CombatEventPayload(CombatEventType.PoisonTick, null, target, worldPos, amount, CombatDamageType.Poison, false, stacks));
    }

    public static void RaiseEnemyKilled(object source, object target, Vector3 worldPos)
    {
        RaiseCombatEvent(new CombatEventPayload(CombatEventType.EnemyKilled, source, target, worldPos, 0f));
    }

    public static void RaiseGoldGained(object source, Vector3 worldPos, int goldAmount)
    {
        RaiseCombatEvent(new CombatEventPayload(CombatEventType.GoldGained, source, null, worldPos, goldAmount));
    }
}
