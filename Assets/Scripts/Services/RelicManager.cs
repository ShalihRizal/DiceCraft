using System.Collections.Generic;
using UnityEngine;

public class RelicManager : MonoBehaviour
{
    public static RelicManager Instance { get; private set; }

    public List<RelicData> collectedRelics = new List<RelicData>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        // cleanup nulls from broken references
        collectedRelics.RemoveAll(r => r == null);
        
        // Subscribe to events
        GameEvents.OnCombatStarted += HandleCombatStart;
        GameEvents.OnEnemyKilled += HandleEnemyKilled;
        GameEvents.OnDiceMerged += HandleDiceMerged;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            GameEvents.OnCombatStarted -= HandleCombatStart;
            GameEvents.OnEnemyKilled -= HandleEnemyKilled;
            GameEvents.OnDiceMerged -= HandleDiceMerged;
        }
    }

    public static event System.Action<RelicData> OnRelicAdded;
    public static event System.Action OnRelicsReset;

    public void ResetRelics()
    {
        collectedRelics.Clear();
        duplicatorMergeCount = 0;
        UpdateDuplicatorUI();
        OnRelicsReset?.Invoke();
    }

    public void AddRelic(RelicData relic)
    {
        if (relic == null) return;

        if (!collectedRelics.Contains(relic))
        {
            collectedRelics.Add(relic);
            Debug.Log($"💎 Relic Acquired: {relic.relicName}");
            
            OnRelicAdded?.Invoke(relic);

            // Apply immediate effects (On Pickup)
            if (relic.relicName != null && (relic.relicName.Contains("Potion") || relic.relicName.Contains("Heal")))
            {
                var playerHealth = PlayerHealth.Instance != null ? PlayerHealth.Instance : FindAnyObjectByType<PlayerHealth>();
                if (playerHealth != null)
                {
                    playerHealth.Heal(relic.effectValue);
                    Debug.Log($"Applied immediate healing from {relic.relicName}");
                }
            }
            else if (relic.relicName != null && (relic.relicName.Contains("Heart") || relic.relicName.Contains("Titan")))
            {
                var playerHealth = PlayerHealth.Instance != null ? PlayerHealth.Instance : FindAnyObjectByType<PlayerHealth>();
                if (playerHealth != null)
                {
                    playerHealth.IncreaseMaxHealth(relic.effectValue);
                    Debug.Log($"Increased Max HP by {relic.effectValue} from {relic.relicName}");
                }
            }
        }
    }

    private void HandleCombatStart()
    {
        foreach (var relic in collectedRelics)
        {
            if (relic == null) continue;
            if (relic.effectType == RelicEffectType.OnCombatStart)
            {
                ApplyEffect(relic);
            }
        }
    }

    private void HandleEnemyKilled()
    {
        foreach (var relic in collectedRelics)
        {
            if (relic == null) continue;
            if (relic.effectType == RelicEffectType.OnKill)
            {
                ApplyEffect(relic);
            }
        }
    }

    private void ApplyEffect(RelicData relic)
    {
        if (relic == null || string.IsNullOrEmpty(relic.relicName)) return;
        Debug.Log($"⚡ Relic Activated: {relic.relicName}");
        
        switch (relic.effectType)
        {
            case RelicEffectType.OnCombatStart:
                // Lucky Coin / Merchant's Wallet (+Gold)
                if (relic.relicName.Contains("Coin") || relic.relicName.Contains("Wallet") || relic.relicName.Contains("Gold"))
                {
                    if (PlayerCurrency.Instance != null)
                        PlayerCurrency.Instance.AddGold(Mathf.RoundToInt(relic.effectValue));
                }
                // Aegis Buckler (+Shield)
                else if (relic.relicName.Contains("Aegis") || relic.relicName.Contains("Buckler") || relic.relicName.Contains("Shield"))
                {
                    var ph = PlayerHealth.Instance != null ? PlayerHealth.Instance : FindAnyObjectByType<PlayerHealth>();
                    if (ph != null)
                        ph.AddShield(relic.effectValue);
                }
                break;

            case RelicEffectType.OnKill:
                // Vampire's Fang / Vampiric Dagger (Heal on Kill)
                if (relic.relicName.Contains("Dagger") || relic.relicName.Contains("Vampir") || relic.relicName.Contains("Fang"))
                {
                    var playerHealth = PlayerHealth.Instance != null ? PlayerHealth.Instance : FindAnyObjectByType<PlayerHealth>();
                    if (playerHealth != null)
                        playerHealth.Heal(relic.effectValue);
                }
                break;

            case RelicEffectType.OnDiceMerge:
                // Alchemist's Stone (+12 Gold & +4 HP on merge)
                if (relic.relicName.Contains("Alchemist") || relic.relicName.Contains("Stone"))
                {
                    int bonusGold = Mathf.Max(1, Mathf.RoundToInt(relic.effectValue));
                    PlayerCurrency.Instance?.AddGold(bonusGold);
                    var ph = PlayerHealth.Instance != null ? PlayerHealth.Instance : FindAnyObjectByType<PlayerHealth>();
                    ph?.Heal(4f);
                }
                break;
                
            case RelicEffectType.StatBoost:
                // Applied on acquisition or checked dynamically
                break;
        }
    }

    public float GetDamageMultiplier()
    {
        float multiplier = 1f;
        foreach (var relic in collectedRelics)
        {
            if (relic == null || string.IsNullOrEmpty(relic.relicName)) continue;
            if (relic.effectType == RelicEffectType.StatBoost &&
                (relic.relicName.Contains("Ring") || relic.relicName.Contains("Executioner") || relic.relicName.Contains("Axe")))
            {
                multiplier += relic.effectValue;
            }
        }
        return multiplier;
    }

    public float GetBonusCritChance()
    {
        float bonus = 0f;
        foreach (var relic in collectedRelics)
        {
            if (relic == null || string.IsNullOrEmpty(relic.relicName)) continue;
            if (relic.effectType == RelicEffectType.StatBoost)
            {
                if (relic.relicName.Contains("Gambler"))
                    bonus += relic.effectValue;
                else if (relic.relicName.Contains("Executioner") || relic.relicName.Contains("Axe"))
                    bonus += 0.10f;
            }
        }
        return bonus;
    }

    public float GetFireRateBonus()
    {
        float bonus = 0f;
        foreach (var relic in collectedRelics)
        {
            if (relic == null || string.IsNullOrEmpty(relic.relicName)) continue;
            if (relic.effectType == RelicEffectType.StatBoost &&
                (relic.relicName.Contains("Chrono") || relic.relicName.Contains("Hourglass")))
            {
                bonus += relic.effectValue;
            }
        }
        return bonus;
    }

    public float GetFirePassiveBonus()
    {
        float bonus = 0f;
        foreach (var relic in collectedRelics)
        {
            if (relic == null || string.IsNullOrEmpty(relic.relicName)) continue;
            if (relic.effectType == RelicEffectType.StatBoost && relic.relicName.Contains("Lighter"))
            {
                bonus += relic.effectValue;
            }
        }
        return bonus;
    }

    private void HandleDiceMerged(Dice owner, Dice mergedInto)
    {
        foreach (var relic in collectedRelics)
        {
            if (relic == null) continue;
            if (relic.effectType == RelicEffectType.OnDiceMerge)
            {
                ApplyEffect(relic);
            }
        }
    }

    // Duplicator-specific tracking
    private int duplicatorMergeCount = 0;
    private const int DUPLICATOR_MERGE_THRESHOLD = 6;

    /// <summary>
    /// Increment merge counter for Duplicator relic
    /// </summary>
    public void IncrementDuplicatorCounter()
    {
        if (!HasDuplicator()) return;
        
        duplicatorMergeCount++;
        UpdateDuplicatorUI();
        
        Debug.Log($"🪞 Duplicator progress: {duplicatorMergeCount}/{DUPLICATOR_MERGE_THRESHOLD}");
    }

    /// <summary>
    /// Check if Duplicator is ready to trigger
    /// </summary>
    public bool IsDuplicatorReady()
    {
        return HasDuplicator() && duplicatorMergeCount >= DUPLICATOR_MERGE_THRESHOLD;
    }

    /// <summary>
    /// Reset Duplicator counter (after use or when board+inventory full)
    /// </summary>
    public void ResetDuplicatorCounter()
    {
        duplicatorMergeCount = 0;
        UpdateDuplicatorUI();
    }

    /// <summary>
    /// Check if player has Duplicator relic (not checking if ready)
    /// </summary>
    public bool HasDuplicator()
    {
        foreach (var relic in collectedRelics)
        {
            if (relic == null || string.IsNullOrEmpty(relic.relicName)) continue;
            if (relic.relicName.Contains("Duplicator"))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Get current progress string for Duplicator
    /// </summary>
    public string GetDuplicatorProgress()
    {
        if (!HasDuplicator()) return "";
        return $"{duplicatorMergeCount}/{DUPLICATOR_MERGE_THRESHOLD}";
    }

    /// <summary>
    /// Update the UI counter text for Duplicator relic
    /// </summary>
    private void UpdateDuplicatorUI()
    {
        // Find all RelicIconUI instances and update the one with Duplicator
        RelicIconUI[] relicIcons = FindObjectsByType<RelicIconUI>();
        foreach (var icon in relicIcons)
        {
            icon.UpdateCounterText();
        }
    }
}
