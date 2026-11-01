using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class Enemy : MonoBehaviour
{
    [Header("Runtime Data")]
    public EnemyData enemyData;
    
    public float health = 60f;
    public float currentShield = 0f;
    public bool isPreScaled = false;
    public bool isMinion = false;

    public float MaxHealth { get; private set; }
    private EnemyHealthUI healthUI;

    public GameObject projectilePrefab;
    public GameObject healthBarPrefab;
    public float fireInterval = 1.8f;
    public float projectileDamage = 4f;

    private bool isDead = false;
    public bool IsDead => isDead;

    private float timer;
    
    // Trait trigger flags
    private bool triggered50Percent = false;
    private bool triggered25Percent = false;
    private bool triggered1Percent = false;
    
    // Immunity Logic
    private List<Enemy> linkedMinions = new List<Enemy>();
    public bool immuneWhileMinionsAlive = false;

    private SpriteRenderer spriteRenderer;
    private Color baseColor = Color.white;
    private Vector3 baseScale = Vector3.one;
    private Tween idleTween;

    public void RegisterLinkedMinion(Enemy minion)
    {
        if (minion != null)
        {
            linkedMinions.Add(minion);
            immuneWhileMinionsAlive = true;
            if (healthUI != null) healthUI.ShowImmune();
            UpdateBossHUDIfActive(true);
            Debug.Log($"{name} is now protected by {minion.name}!");
        }
    }

    public bool IsCurrentlyImmune()
    {
        if (!immuneWhileMinionsAlive) return false;
        linkedMinions.RemoveAll(m => m == null || m.IsDead);
        if (linkedMinions.Count == 0)
        {
            immuneWhileMinionsAlive = false;
            return false;
        }
        return true;
    }

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        InitializeFromData();
        ApplyVisualAppearance();

        // Apply difficulty scaling FIRST (unless pre-scaled summon/minion)
        if (!isPreScaled && DifficultyManager.Instance != null)
        {
            DifficultyManager.Instance.ScaleEnemy(this);
        }
        
        // Set MaxHealth after scaling
        MaxHealth = Mathf.Max(1f, health);
        
        // Initialize overhead health UI for every enemy
        InitializeHealthUI();

        // Also wire top-center Boss/Elite HUD if this is a Boss or Elite
        if (enemyData != null && (enemyData.enemyType == EnemyType.Boss || enemyData.enemyType == EnemyType.Elite))
        {
            BossHealthBarUI bossUI = FindAnyObjectByType<BossHealthBarUI>(FindObjectsInactive.Include);
            if (bossUI != null)
            {
                bool shouldSetup = enemyData.enemyType == EnemyType.Boss;
                if (!shouldSetup)
                {
                    // Setup for Elite if no Boss is currently alive
                    bool anyBossAlive = false;
                    foreach (var active in EnemySpawner.activeEnemies)
                    {
                        if (active != null && active.enemyData != null && active.enemyData.enemyType == EnemyType.Boss)
                        {
                            anyBossAlive = true;
                            break;
                        }
                    }
                    shouldSetup = !anyBossAlive;
                }

                if (shouldSetup)
                {
                    bossUI.Setup(this);
                }
            }
        }

        if (ObjectPooler.Instance != null && projectilePrefab != null)
        {
            string poolTag = projectilePrefab.name;
            if (!ObjectPooler.Instance.poolDictionary.ContainsKey(poolTag))
            {
                ObjectPooler.Instance.CreatePool(poolTag, projectilePrefab, 10);
            }
        }

        // Trigger OnSpawned traits
        TriggerTraits(EnemyEventTrigger.OnSpawned);
        
        // Ensure collider for mouse hover & projectile collisions
        CircleCollider2D col = GetComponent<CircleCollider2D>();
        if (col == null && GetComponent<Collider2D>() == null)
        {
            col = gameObject.AddComponent<CircleCollider2D>();
        }
        if (col != null)
        {
            col.radius = 0.55f;
        }
    }

    private void ApplyVisualAppearance()
    {
        EnemyType type = enemyData != null ? enemyData.enemyType : EnemyType.Normal;

        if (spriteRenderer != null)
        {
            Sprite targetSprite = enemyData != null ? enemyData.icon : null;
            if (targetSprite == null)
            {
                if (isMinion)
                    targetSprite = DiceVFXManager.LoadSprite("Sprites/Enemies/Enemy_Minion");
                else if (type == EnemyType.Boss)
                    targetSprite = DiceVFXManager.LoadSprite("Sprites/Enemies/Enemy_Boss");
                else if (type == EnemyType.Elite)
                    targetSprite = DiceVFXManager.LoadSprite("Sprites/Enemies/Enemy_Elite");
                else
                    targetSprite = DiceVFXManager.LoadSprite("Sprites/Enemies/Enemy_Normal");

                if (enemyData != null && !isMinion && targetSprite != null)
                {
                    enemyData.icon = targetSprite;
                }
            }

            if (targetSprite != null)
            {
                spriteRenderer.sprite = targetSprite;
            }
            spriteRenderer.color = Color.white;
            baseColor = spriteRenderer.color;
        }

        float scaleVal = 1.0f;
        if (isMinion) scaleVal = 0.78f;
        else if (type == EnemyType.Elite) scaleVal = 1.22f;
        else if (type == EnemyType.Boss) scaleVal = 1.45f;

        baseScale = Vector3.one * scaleVal;
        transform.localScale = Vector3.zero;
        transform.DOScale(baseScale, 0.32f).SetEase(Ease.OutBack).SetLink(gameObject).OnComplete(() =>
        {
            if (this != null && !isDead)
            {
                idleTween = transform.DOScale(new Vector3(baseScale.x * 1.04f, baseScale.y * 0.96f, baseScale.z), Random.Range(0.9f, 1.2f))
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine)
                    .SetLink(gameObject);
            }
        });
    }

    void InitializeHealthUI()
    {
        if (healthBarPrefab != null)
        {
            GameObject hpObj = Instantiate(healthBarPrefab, transform);
            hpObj.transform.localPosition = Vector3.zero;
            
            healthUI = hpObj.GetComponent<EnemyHealthUI>();
            if (healthUI == null) healthUI = hpObj.GetComponentInChildren<EnemyHealthUI>();
            
            if (healthUI != null)
            {
                float yOffset = healthUI.offset.y;
                if (enemyData != null && enemyData.enemyType == EnemyType.Boss) yOffset = 1.15f;
                else if (enemyData != null && enemyData.enemyType == EnemyType.Elite) yOffset = 1.05f;
                hpObj.transform.localPosition = new Vector3(0f, yOffset, 0f);
                healthUI.Setup(MaxHealth, this);
            }
        }
        else
        {
            healthUI = gameObject.AddComponent<EnemyHealthUI>();
            healthUI.Setup(MaxHealth, this);
        }
    }

    void OnMouseEnter()
    {
        if (TooltipManager.IsAnyModalOverlayActive()) return;
        if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()) return;

        if (TooltipManager.Instance != null)
        {
            TooltipManager.Instance.ShowTooltip(this, transform.position);
        }
    }

    void OnMouseExit()
    {
        if (TooltipManager.Instance != null)
        {
            TooltipManager.Instance.HideTooltip();
        }
    }

    void OnDisable()
    {
        if (TooltipManager.Instance != null)
        {
            TooltipManager.Instance.HideTooltip();
        }
    }

    void InitializeFromData()
    {
        if (enemyData != null)
        {
            health = enemyData.maxHealth;
            projectileDamage = enemyData.damage;
            fireInterval = Mathf.Max(0.4f, enemyData.attackInterval);
            gameObject.name = string.IsNullOrEmpty(enemyData.enemyName) ? gameObject.name : enemyData.enemyName;
            
            // Apply all traits
            if (enemyData.traits != null)
            {
                foreach (var trait in enemyData.traits)
                {
                    if (trait != null)
                    {
                        trait.OnApplied(this);
                    }
                }
            }
        }
    }

    public void Heal(float amount)
    {
        if (isDead || amount <= 0f) return;

        float prev = health;
        health = Mathf.Min(health + amount, MaxHealth);
        float actualHealed = health - prev;
        
        if (healthUI != null)
        {
            healthUI.UpdateHealth(health, currentShield);
        }

        UpdateBossHUDIfActive(false);

        if (actualHealed >= 1f)
        {
            CombatEventBus.RaiseHeal(this, transform.position + new Vector3(0f, 0.45f, 0f), actualHealed);
        }
    }

    public void TakeDamage(float amount)
    {
        if (isDead || amount <= 0f) return;

        // Immunity Check
        if (IsCurrentlyImmune())
        {
            if (healthUI != null) healthUI.ShowImmune();
            UpdateBossHUDIfActive(true);
            CombatEventBus.RaiseDamageBlocked(this, transform.position + Vector3.up * 0.25f, amount);
            return;
        }

        // Hit flash & punch
        PlayHitFeedback();

        // Absorb with shield first
        float remainingDamage = amount;
        if (currentShield > 0f)
        {
            float absorbed = Mathf.Min(currentShield, remainingDamage);
            currentShield -= absorbed;
            remainingDamage -= absorbed;
            CombatEventBus.RaiseShieldAbsorbed(this, transform.position + Vector3.up * 0.35f, absorbed);
        }

        health = Mathf.Max(0f, health - remainingDamage);

        if (healthUI != null) 
        {
            healthUI.UpdateHealth(health, currentShield);
        }
        
        UpdateBossHUDIfActive(false);

        // Trigger OnDamaged traits
        TriggerTraits(EnemyEventTrigger.OnDamaged);

        // Check HP thresholds
        float healthPercent = MaxHealth > 0f ? (health / MaxHealth) * 100f : 0f;
        
        if (!triggered50Percent && healthPercent <= 50f)
        {
            triggered50Percent = true;
            TriggerTraits(EnemyEventTrigger.On50Percent);
        }
        
        if (!triggered25Percent && healthPercent <= 25f)
        {
            triggered25Percent = true;
            TriggerTraits(EnemyEventTrigger.On25Percent);
        }
        
        if (!triggered1Percent && healthPercent <= 1f)
        {
            triggered1Percent = true;
            TriggerTraits(EnemyEventTrigger.On1Percent);
        }

        if (health <= 0f)
        {
            Die();
        }
    }

    private void PlayHitFeedback()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.DOKill();
            spriteRenderer.color = new Color(1f, 0.45f, 0.45f, 1f);
            spriteRenderer.DOColor(baseColor, 0.16f).SetLink(gameObject);
        }

        transform.DOKill();
        transform.localScale = baseScale;
        transform.DOPunchScale(baseScale * 0.14f, 0.16f, 6, 0.6f).SetLink(gameObject).OnComplete(() =>
        {
            if (this != null && !isDead)
            {
                idleTween = transform.DOScale(new Vector3(baseScale.x * 1.04f, baseScale.y * 0.96f, baseScale.z), 1.0f)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine)
                    .SetLink(gameObject);
            }
        });
    }

    public void AddShield(float amount)
    {
        if (isDead || amount <= 0f) return;
        currentShield += amount;

        if (healthUI != null)
        {
            healthUI.UpdateHealth(health, currentShield);
        }
        UpdateBossHUDIfActive(false);

        if (DiceVFXManager.Instance != null)
        {
            DiceVFXManager.Instance.SpawnFloatingTextAt(
                transform.position + new Vector3(0f, 0.55f, 0f),
                $"+{NumberFormatter.FormatHP(amount)} SHIELD",
                new Color(0.4f, 0.88f, 1f),
                28
            );
        }

        TriggerTraits(EnemyEventTrigger.OnShielded);
    }

    public void AddBuff()
    {
        if (isDead) return;
        TriggerTraits(EnemyEventTrigger.OnBuffed);
    }

    private void UpdateBossHUDIfActive(bool showImmune)
    {
        if (enemyData != null && (enemyData.enemyType == EnemyType.Boss || enemyData.enemyType == EnemyType.Elite))
        {
            BossHealthBarUI bossUI = FindAnyObjectByType<BossHealthBarUI>(FindObjectsInactive.Include);
            if (bossUI != null)
            {
                if (showImmune) bossUI.ShowImmune();
                else bossUI.UpdateHealth(health);
            }
        }
    }

    public int coinDropAmount = 10;

    public void Die()
    {
        if (isDead) return;
        isDead = true;

        idleTween?.Kill();
        transform.DOKill();
        if (spriteRenderer != null) spriteRenderer.DOKill();
        
        // Trigger OnDeath traits BEFORE cleanup
        TriggerTraits(EnemyEventTrigger.OnDeath);

        if (enemyData != null && (enemyData.enemyType == EnemyType.Boss || enemyData.enemyType == EnemyType.Elite))
        {
            BossHealthBarUI bossUI = FindAnyObjectByType<BossHealthBarUI>(FindObjectsInactive.Include);
            if (bossUI != null) bossUI.Hide();
        }
        
        GameEvents.RaiseEnemyKilled();
        CombatEventBus.RaiseEnemyKilled(null, this, transform.position);

        // Award SkillTree bonus gold
        float bonusGold = ProceduralSkillTreeManager.Instance != null
            ? ProceduralSkillTreeManager.Instance.GetTotalBonus(SkillEffectType.GoldOnKill)
            : 0f;
        if (bonusGold > 0f && PlayerCurrency.Instance != null)
        {
            PlayerCurrency.Instance.AddGold(Mathf.RoundToInt(bonusGold));
        }

        // Award SkillDice on Elite / Boss defeat into existing inventory slots
        if (enemyData != null && InventoryManager.Instance != null)
        {
            if (enemyData.enemyType == EnemyType.Boss)
            {
                InventoryManager.Instance.AddSkillDice(2);
                if (DiceVFXManager.HasInstance)
                {
                    DiceVFXManager.Instance.SpawnFloatingTextAt(transform.position + Vector3.up * 0.7f, "+2 SKILLDICE!", new Color(1f, 0.85f, 0.2f), 32, true);
                }
            }
            else if (enemyData.enemyType == EnemyType.Elite)
            {
                InventoryManager.Instance.AddSkillDice(1);
                if (DiceVFXManager.HasInstance)
                {
                    DiceVFXManager.Instance.SpawnFloatingTextAt(transform.position + Vector3.up * 0.7f, "+1 SKILLDICE!", new Color(1f, 0.85f, 0.2f), 30, true);
                }
            }
        }
        
        // Drop loot
        DropLoot();
        
        // Drop legacy coins if no loot table
        if (enemyData == null || enemyData.lootTable == null)
        {
            if (PlayerCurrency.Instance != null)
            {
                PlayerCurrency.Instance.AddGold(coinDropAmount);
            }
        }
        
        // Unregister BEFORE notifying spawner so activeEnemies.Count is accurate for wave progress
        EnemySpawner.UnregisterEnemy(this);

        // Notify spawner for wave progress
        EnemySpawner spawner = FindAnyObjectByType<EnemySpawner>();
        if (spawner != null)
        {
            spawner.OnEnemyKilled();
        }
        
        Destroy(gameObject);
    }

    void DropLoot()
    {
        if (enemyData == null || enemyData.lootTable == null) return;

        List<LootDrop> drops = enemyData.lootTable.RollLoot();
        
        foreach (var drop in drops)
        {
            SpawnLootPickup(drop);
        }
    }

    void SpawnLootPickup(LootDrop drop)
    {
        Vector3 spawnPos = transform.position + new Vector3(
            Random.Range(-0.5f, 0.5f),
            Random.Range(-0.5f, 0.5f),
            0f
        );

        GameObject lootObj;
        LootPickup pickup;

        if (drop.prefab != null)
        {
            lootObj = Instantiate(drop.prefab, spawnPos, Quaternion.identity);
            pickup = lootObj.GetComponent<LootPickup>();
            if (pickup == null) pickup = lootObj.AddComponent<LootPickup>();
        }
        else
        {
            lootObj = new GameObject($"Loot_{drop.type}");
            lootObj.transform.position = spawnPos;
            pickup = lootObj.AddComponent<LootPickup>();
        }
        
        pickup.lootDrop = drop;
    }

    void TriggerTraits(EnemyEventTrigger trigger)
    {
        if (enemyData == null) return;

        var traits = enemyData.GetTraitsForEvent(trigger);
        if (traits == null || traits.Count == 0) return;

        BossHealthBarUI bossUI = null;
        if (enemyData.enemyType == EnemyType.Boss || enemyData.enemyType == EnemyType.Elite)
        {
            bossUI = FindAnyObjectByType<BossHealthBarUI>(FindObjectsInactive.Include);
        }

        foreach (var trait in traits)
        {
            if (trait != null)
            {
                trait.ExecuteEffect(this);
                if (healthUI != null) healthUI.PulseTraitBadge(trait);
                if (bossUI != null) bossUI.NotifyTraitTriggered(trait);

                // Show trait callout on major threshold/spawn triggers
                if (trigger != EnemyEventTrigger.OnAttack && DiceVFXManager.Instance != null)
                {
                    DiceVFXManager.Instance.SpawnFloatingTextAt(
                        transform.position + new Vector3(0f, 0.85f, 0f),
                        $"{trait.traitName.ToUpper()}!",
                        new Color(1f, 0.82f, 0.28f),
                        30
                    );
                }
            }
        }
    }

    void Update()
    {
        if (isDead) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsCombatActive) return;
        if (PlayerHealth.Instance != null && PlayerHealth.Instance.currentHealth <= 0) return;

        timer += Time.deltaTime;

        if (timer >= fireInterval)
        {
            ShootAtPlayer();
            timer = 0f;
        }
    }

    void ShootAtPlayer()
    {
        if (isDead || projectilePrefab == null) return;

        if (ObjectPooler.Instance == null) return;

        // Trigger OnAttack traits
        TriggerTraits(EnemyEventTrigger.OnAttack);

        Vector3 spawnPos = transform.position + Vector3.down * 0.85f; 
        
        string poolTag = projectilePrefab.name;
        GameObject projectile = ObjectPooler.Instance.SpawnFromPool(poolTag, spawnPos, Quaternion.identity);

        if (projectile != null)
        {
            Projectile proj = projectile.GetComponent<Projectile>();
            if (proj == null)
            {
                proj = projectile.AddComponent<Projectile>();
            }

            if (proj != null)
            {
                proj.owner = ProjectileOwner.Enemy;
                proj.damage = projectileDamage;
                proj.direction = Vector3.down;
                proj.validToDamage = true;
            }
        }
    }

    private void OnDestroy()
    {
        idleTween?.Kill();
        transform.DOKill();
        if (spriteRenderer != null) spriteRenderer.DOKill();
    }
}
