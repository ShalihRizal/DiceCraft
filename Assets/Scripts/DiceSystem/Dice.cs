using System.Collections;
using DG.Tweening;
using UnityEngine;
using System.Collections.Generic;


public enum VFXType { Idle, Spawn, Destroy, Sold, Bought, Drag, Drop, Merge, Passive }

public class Dice : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject projectilePrefab;
    public GameObject floatingTextPrefab_Normal;
    public GameObject floatingTextPrefab_Crit;
    public GameObject floatingTextPrefab_Multicast;
    public GameObject tooltipPrefab;

    public GameObject vfxPassive;
    public GameObject vfxHighlight; // 💡 Visual for adjacency feedback

    public int currentRolledValue { get; private set; } = 1;
    public float CooldownProgress { get; private set; } = 0f;

    [Header("Data")]
    [SerializeField] private DiceData _diceData;
    public DiceData diceData
    {
        get => _diceData;
        set
        {
            _diceData = value;
            if (_diceData != null)
            {
                // ✅ Ensure runtimeStats is always initialized when diceData is assigned
                runtimeStats = new RuntimeDiceData(_diceData);
            }
        }
    }

    public RuntimeDiceData runtimeStats;

    private DiceTooltip tooltipInstance;
    private Coroutine fireRoutine;
    private SpriteRenderer spriteRenderer;
    private Vector3 originalScale;
    private Tween highlightTween;
    private Tween rollRotateTween;
    private Tween rollScaleTween;
    private TMPro.TextMeshPro levelBadgeText;

    void Awake()
    {
        // ✅ Initialize runtimeStats if diceData already exists
        if (diceData != null && runtimeStats == null)
            runtimeStats = new RuntimeDiceData(diceData);

        // ✅ Ensure Collider for Mouse Events
        if (GetComponent<Collider2D>() == null)
        {
            BoxCollider2D col = gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true; // Trigger to avoid physics collisions
            col.size = new Vector2(1f, 1f); // Default size
        }

        // ✅ The Bazaar Cooldown Sweep Indicator
        if (GetComponent<DiceCooldownGauge>() == null)
        {
            gameObject.AddComponent<DiceCooldownGauge>();
        }
    }

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        originalScale = transform.localScale;

        // Apply passive if exists — trigger OnDiceSpawn
        if (diceData?.passive != null)
        {
            diceData.passive.DebugTrigger(this, "OnDiceSpawn");
            diceData.passive.OnDiceSpawn(this, runtimeStats);
        }

        if (diceData != null) PlayVFX(VFXType.Spawn);
        StartCoroutine(IdleVFXLoop());

        UpdateVisuals();

        // Notify neighbors of spawn
        foreach (var neighbor in GetNeighbors())
        {
            neighbor.diceData?.passive?.OnNeighborSpawn(neighbor, this);
        }
    }

    /// <summary>
    /// Update visual sprite based on current upgrade level (pips represent the level, no Lv.x text).
    /// </summary>
    public void UpdateVisuals()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        
        int level = runtimeStats != null ? runtimeStats.upgradeLevel : 0;
        if (diceData != null && spriteRenderer != null)
        {
            Sprite resolved = DiceVFXManager.GetDiceSprite(diceData, level);
            if (resolved != null)
            {
                spriteRenderer.sprite = resolved;
            }
        }

        // Remove any legacy LevelBadge child ("Lv.x" text)
        if (levelBadgeText != null)
        {
            Destroy(levelBadgeText.gameObject);
            levelBadgeText = null;
        }
        else
        {
            Transform existing = transform.Find("LevelBadge");
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }
        }
    }

    private void OnEnable()
    {
        GameEvents.OnCombatStarted += HandleCombatStart;
        GameEvents.OnCombatEnded += HandleCombatEnd;

        if (GameManager.Instance != null && GameManager.Instance.IsCombatActive)
            HandleCombatStart();
    }

    private void OnDisable()
    {
        GameEvents.OnCombatStarted -= HandleCombatStart;
        GameEvents.OnCombatEnded -= HandleCombatEnd;

        StopFiring();
    }

    private void HandleCombatStart()
    {
        // Trigger OnCombatStart passives first
        diceData?.passive?.OnCombatStart(this);

        // Start firing AFTER stats are modified
        StartFiring();
    }

    private void HandleCombatEnd()
    {
        // Trigger OnCombatEnd passives to reset stats
        diceData?.passive?.OnCombatEnd(this);

        StopFiring();
    }

    private bool isRemoved = false;

    public void NotifyRemoval(Vector3 atPosition)
    {
        if (isRemoved) return;
        isRemoved = true;

        // Temporarily move to the correct position so GetNeighbors() works for passives
        Vector3 originalPos = transform.position;
        transform.position = atPosition;

        var neighbors = GetNeighbors(atPosition);

        // Notify neighbors of removal at the specific position
        foreach (var neighbor in neighbors)
        {
            neighbor.diceData?.passive?.OnNeighborRemoved(neighbor, this);
        }

        diceData?.passive?.OnDiceRemoved(this);
        
        // Restore position (though it will be destroyed soon)
        transform.position = originalPos;

        if (diceData != null) PlayVFX(VFXType.Destroy);
    }

    void OnDestroy()
    {
        if (highlightTween != null)
            highlightTween.Kill();
        if (rollRotateTween != null)
            rollRotateTween.Kill();
        if (rollScaleTween != null)
            rollScaleTween.Kill();

        if (isRemoved) return; // Already handled manually

        // Avoid spawning VFX or physics queries during scene teardown / quit
        if (!Application.isPlaying || !gameObject.scene.isLoaded) return;

        foreach (var neighbor in GetNeighbors())
        {
            neighbor.diceData?.passive?.OnNeighborRemoved(neighbor, this);
        }

        diceData?.passive?.OnDiceRemoved(this);
    }

    public void StartFiring()
    {
        if (runtimeStats == null || diceData == null || fireRoutine != null) return;
        if (!diceData.canAttack) return;

        fireRoutine = StartCoroutine(FireLoop());
    }

    IEnumerator FireLoop()
    {
        while (true)
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsCombatActive)
            {
                yield return null;
                continue;
            }

            if (PlayerHealth.Instance != null && PlayerHealth.Instance.currentHealth <= 0)
            {
                yield return null;
                continue;
            }

            // 🛑 Wait if no enemies are present
            if (EnemySpawner.activeEnemies.Count == 0)
            {
                yield return null;
                continue;
            }

            float fireRate = runtimeStats.fireInterval;
            float rateBonus = (GameManager.Instance != null ? GameManager.Instance.globalFireRateMultiplier : 0f)
                + (RelicManager.Instance != null ? RelicManager.Instance.GetFireRateBonus() : 0f);
            fireRate /= Mathf.Max(0.2f, 1f + rateBonus);
            fireRate = Mathf.Max(0.05f, fireRate);

            float rollDuration = Mathf.Clamp(fireRate * 0.28f, 0.08f, 0.32f);
            float waitBeforeRoll = Mathf.Max(0.01f, fireRate - rollDuration);
            
            float timer = 0f;
            while (timer < waitBeforeRoll)
            {
                if (GameManager.Instance != null && !GameManager.Instance.IsCombatActive)
                {
                    yield return null;
                    continue;
                }

                if (EnemySpawner.activeEnemies.Count == 0)
                {
                    yield return null;
                    continue;
                }

                timer += Time.deltaTime;
                CooldownProgress = Mathf.Clamp01(timer / waitBeforeRoll);
                yield return null;
            }

            // Double check before rolling & firing
            if (EnemySpawner.activeEnemies.Count > 0 && (GameManager.Instance == null || GameManager.Instance.IsCombatActive))
            {
                AudioManager.Play(SFXType.DiceRoll, 0.08f);
                int rolledValue = Random.Range(1, Mathf.Max(2, runtimeStats.diceSides + 1));
                yield return StartCoroutine(PlayRollAnimationAndFire(rolledValue, rollDuration, fireRate));
            }
        }
    }

    private IEnumerator PlayRollAnimationAndFire(int rolledValue, float rollDuration, float fireRate)
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        if (rollRotateTween != null) rollRotateTween.Kill();
        if (rollScaleTween != null) rollScaleTween.Kill();

        transform.localRotation = Quaternion.identity;
        transform.localScale = originalScale;

        // Keep the dice's own upgrade-level sprite steady (no flickering between other level sprites)
        UpdateVisuals();

        rollRotateTween = transform.DOLocalRotate(new Vector3(0f, 0f, 360f), rollDuration, RotateMode.FastBeyond360)
            .SetEase(Ease.OutCubic)
            .SetLink(gameObject);
        rollScaleTween = transform.DOPunchScale(originalScale * 0.22f, rollDuration, 6, 0.5f)
            .SetLink(gameObject);

        if (DiceVFXManager.Instance != null)
        {
            DiceVFXManager.Instance.PlayRollStartVFX(this, rollDuration);
        }

        yield return new WaitForSeconds(rollDuration);

        transform.localRotation = Quaternion.identity;
        transform.localScale = originalScale;

        if (DiceVFXManager.Instance != null)
        {
            DiceVFXManager.Instance.PlayRollLandVFX(this, rolledValue);
        }

        if (EnemySpawner.activeEnemies.Count > 0)
        {
            CooldownProgress = 1f;
            FireProjectile(rolledValue);
        }

        float holdTime = Mathf.Clamp(fireRate * 0.2f, 0.05f, 0.22f);
        yield return new WaitForSeconds(holdTime);
        CooldownProgress = 0f;
    }

    public void PlayVFX(VFXType type)
    {
        if (diceData == null) return;
        GameObject prefab = type switch
        {
            VFXType.Idle => diceData.vfxIdle,
            VFXType.Spawn => diceData.vfxSpawn,
            VFXType.Destroy => diceData.vfxDestroy,
            VFXType.Sold => diceData.vfxSold,
            VFXType.Bought => diceData.vfxBought,
            VFXType.Drag => diceData.vfxDrag,
            VFXType.Drop => diceData.vfxDrop,
            VFXType.Merge => diceData.vfxMerge,
            VFXType.Passive => diceData.vfxPassive,
            _ => null
        };

        if (prefab != null)
        {
            GameObject vfxObj = Instantiate(prefab, transform.position, Quaternion.identity);

            // Make these play only once, except Idle
            if (type != VFXType.Idle)
            {
                ParticleSystem ps = vfxObj.GetComponent<ParticleSystem>();
                if (ps != null)
                {
                    var main = ps.main;
                    main.loop = false; // Force play once
                    Destroy(vfxObj, main.duration + main.startLifetime.constantMax + 0.1f);
                }
                else
                {
                    // Fallback for non-particle VFX: Destroy after 2 seconds
                    Destroy(vfxObj, 2f); 
                }
            }
        }

        // Always trigger procedural/sprite VFX from DiceVFXManager for consistent visual feedback
        if (Application.isPlaying && DiceVFXManager.Instance != null)
        {
            if (type == VFXType.Spawn || type == VFXType.Drop || type == VFXType.Bought)
            {
                DiceVFXManager.Instance.PlayDropVFX(transform.position, diceData);
            }
            else if (type == VFXType.Merge)
            {
                int lvl = runtimeStats != null ? runtimeStats.upgradeLevel : 0;
                DiceVFXManager.Instance.PlayUpgradeVFX(transform.position, diceData, lvl);
            }
        }
    }

    public void PlayUpgradeCelebration()
    {
        if (originalScale == Vector3.zero) originalScale = transform.localScale;
        transform.DOKill();
        transform.localScale = originalScale;
        transform.DOPunchScale(originalScale * 0.32f, 0.38f, 8, 0.6f).SetLink(gameObject);
    }

    private IEnumerator IdleVFXLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(3f, 5f));
            PlayVFX(VFXType.Idle);
        }
    }

    private static readonly Collider2D[] s_NeighborHits = new Collider2D[24];

    public List<Dice> GetNeighbors(float radius = 1.5f)
    {
        return GetNeighbors(transform.position, radius);
    }

    public List<Dice> GetNeighbors(Vector3 center, float radius = 1.5f)
    {
        List<Dice> neighbors = new List<Dice>();
        int count = Physics2D.OverlapCircle(center, radius, ContactFilter2D.noFilter, s_NeighborHits);
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = s_NeighborHits[i];
            if (hit == null) continue;
            Dice d = hit.GetComponent<Dice>();
            if (d != null && d != this)
            {
                neighbors.Add(d);
            }
        }
        return neighbors;
    }

    public void OnMove(Vector3 oldPosition)
    {
        // 1. Handle Old Neighbors (Leaving)
        foreach (var neighbor in GetNeighbors(oldPosition))
        {
            // Neighbor reacts to me leaving
            neighbor.diceData?.passive?.OnNeighborRemoved(neighbor, this);
            
            // I react to neighbor leaving
            diceData?.passive?.OnNeighborRemoved(this, neighbor);
        }

        // 2. Handle New Neighbors (Arriving)
        foreach (var neighbor in GetNeighbors(transform.position))
        {
            // Neighbor reacts to me arriving
            neighbor.diceData?.passive?.OnNeighborSpawn(neighbor, this);
            
            // I react to neighbor arriving
            diceData?.passive?.OnNeighborSpawn(this, neighbor);
        }
    }

    // =========================
    // 🔹 Adjacency Visualization
    // =========================
    private void OnMouseEnter()
    {
        // 🛑 Block interaction if any modal overlay (Skill Tree, Map, Reward/Perk, Run Summary) is active
        if (TooltipManager.IsAnyModalOverlayActive()) return;

        // 🛑 Block interaction if mouse is over UI (e.g. Reward Screen, Inventory, Skill Tree)
        if (UnityEngine.EventSystems.EventSystem.current != null)
        {
            if (UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()) return;

            // Don't show tooltips during Reward Phase (focus on rewards)
            if (GameManager.Instance != null && GameManager.Instance.IsRewardPhaseActive)
            {
                return;
            }

            UnityEngine.EventSystems.PointerEventData pointerData = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
            {
                position = UnityEngine.Input.mousePosition
            };

            System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult> results = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointerData, results);

            if (results.Count > 0)
            {
                // Check if any result is a blocking UI element (Layer 5 is usually UI)
                foreach (var result in results)
                {
                    if (result.gameObject.layer == 5) // UI Layer
                    {
                        // 🛑 Ignore specific UI elements that shouldn't block tooltips
                        if (!result.gameObject.activeInHierarchy) continue;

                        bool isIgnored = false;
                        Transform current = result.gameObject.transform;
                        
                        // Traverse up the hierarchy to check if any parent is in the ignore list
                        while (current != null)
                        {
                            string currentName = current.name;
                            
                            if (currentName == "StartCombatButton" || 
                                currentName == "CombatUI" || 
                                currentName == "WaveProgressUI" || 
                                currentName == "HealthBar" || 
                                currentName == "ShieldBar" || 
                                currentName == "CurrencyUI" || 
                                currentName == "DayHourUI" ||
                                currentName == "RerollButton" || 
                                currentName.Contains("FloatingText")) // Ignore floating damage numbers
                            {
                                isIgnored = true;
                                break;
                            }
                            // Stop if we hit the Canvas to avoid going too far up
                            if (current.GetComponent<Canvas>() != null) break;
                            current = current.parent;
                        }

                        if (isIgnored) continue;

                        return;
                    }
                }
            }
        }

        // Highlight neighbors
        if (diceData?.passive != null)
        {
            var affected = diceData.passive.GetAffectedNeighbors(this);
            foreach (var d in affected)
            {
                d.ShowHighlight(true);
            }
        }

        // Show Tooltip
        if (TooltipManager.Instance != null)
        {
            TooltipManager.Instance.ShowTooltip(this, transform.position);
        }
    }

    private void OnMouseExit()
    {
        // Clear all highlights
        var allDice = FindObjectsByType<Dice>();
        foreach (var d in allDice)
        {
            d.ShowHighlight(false);
        }

        // Hide Tooltip
        if (TooltipManager.Instance != null)
        {
            TooltipManager.Instance.HideTooltip();
        }
    }

    public void ShowHighlight(bool show)
    {
        if (vfxHighlight != null)
        {
            vfxHighlight.SetActive(show);
        }
        else
        {
            // Fallback: Scale Pulse (Breathing)
            if (show)
            {
                if (highlightTween == null || !highlightTween.IsActive())
                {
                    highlightTween = transform.DOScale(originalScale * 1.1f, 0.6f)
                        .SetLoops(-1, LoopType.Yoyo)
                        .SetEase(Ease.InOutSine)
                        .SetLink(gameObject);
                }
            }
            else
            {
                if (highlightTween != null)
                {
                    highlightTween.Kill();
                    transform.localScale = originalScale;
                }
            }
        }
    }

    public void PlayEffect(GameObject effectPrefab)
    {
        if (effectPrefab != null)
        {
            Instantiate(effectPrefab, transform.position, Quaternion.identity);
        }
    }

    public void StopFiring()
    {
        CooldownProgress = 0f;
        if (fireRoutine != null)
        {
            StopCoroutine(fireRoutine);
            fireRoutine = null;
        }
        if (rollRotateTween != null) rollRotateTween.Kill();
        if (rollScaleTween != null) rollScaleTween.Kill();
        transform.localRotation = Quaternion.identity;
        if (originalScale != Vector3.zero) transform.localScale = originalScale;
        UpdateVisuals();
    }

    void FireProjectile(int preRolledValue = -1)
    {
        if (runtimeStats == null) return;

        int rolledValue = preRolledValue > 0 ? preRolledValue : Random.Range(1, runtimeStats.diceSides + 1);
        if (ProceduralSkillTreeManager.Instance != null)
        {
            rolledValue = Mathf.Max(rolledValue, ProceduralSkillTreeManager.Instance.GetMinRollFloor());
        }
        currentRolledValue = rolledValue;

        // --- NORMALIZED DAMAGE FORMULA ---
        // 1. Base damage strictly equals rolled value (1 to 6)
        float baseDamage = (float)rolledValue;

        // 2. Flat damage bonuses from upgrades / tier progression & Skill Tree
        float flatBonus = runtimeStats.flatDamageBonus;
        if (ProceduralSkillTreeManager.Instance != null)
        {
            flatBonus += ProceduralSkillTreeManager.Instance.GetTotalBonus(SkillEffectType.FlatDamage);
        }

        // 3. Percentage modifiers from GameManager, Relics, and Skill Tree
        float percentModifier = (GameManager.Instance != null ? GameManager.Instance.globalDamageMultiplier : 0f);
        if (RelicManager.Instance != null)
        {
            percentModifier += (RelicManager.Instance.GetDamageMultiplier() - 1f);
        }
        if (ProceduralSkillTreeManager.Instance != null)
        {
            percentModifier += ProceduralSkillTreeManager.Instance.GetTotalBonus(SkillEffectType.PercentDamage);
        }

        // 4. Multipliers (Critical strikes)
        float bonusCrit = (GameManager.Instance != null ? GameManager.Instance.globalCritChance : 0f)
            + (RelicManager.Instance != null ? RelicManager.Instance.GetBonusCritChance() : 0f)
            + (ProceduralSkillTreeManager.Instance != null ? ProceduralSkillTreeManager.Instance.GetTotalBonus(SkillEffectType.CritChance) : 0f);
        bool isCrit = Random.value < (runtimeStats.critChance + bonusCrit);
        float critMultiplier = isCrit ? 2f : 1f;

        // Final calculated damage: (Base + Flat) * (1 + Percent) * Multiplier
        float amount = (baseDamage + flatBonus) * (1f + percentModifier) * critMultiplier;

        int multicastCount = 1;
        while (Random.value < runtimeStats.multicastChance)
        {
            multicastCount++;
        }

        for (int i = 0; i < multicastCount; i++)
        {
            bool skipProjectile = false;
            float finalDamage = amount;

            diceData?.passive?.OnDiceFire(this, ref finalDamage, ref skipProjectile);

            // Trigger neighbor passives
            foreach (var neighbor in GetNeighbors())
            {
                neighbor.diceData?.passive?.OnNeighborFire(neighbor, this, ref finalDamage, ref skipProjectile);
            }

            // Trigger Global Passives
            if (GameManager.Instance != null)
            {
                foreach (var gp in GameManager.Instance.globalPassives)
                {
                    if (gp != null)
                        gp.OnDiceFire(this, ref finalDamage, ref skipProjectile);
                }
            }

            if (skipProjectile) continue;

            if (projectilePrefab == null) return;

            Vector3 spawnOffset = multicastCount > 1
                ? new Vector3((i - (multicastCount - 1) * 0.5f) * 0.22f, 0f, 0f)
                : Vector3.zero;
            Vector3 spawnPos = transform.position + spawnOffset;
            GameObject projObj = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);

            Projectile proj = projObj.GetComponent<Projectile>();
            if (proj == null)
            {
                proj = projObj.AddComponent<Projectile>();
            }

            proj.owner = ProjectileOwner.Player;
            proj.damage = finalDamage;
            proj.isCrit = isCrit;
            proj.isMulticast = multicastCount > 1;
            proj.isHoming = true; // Dice projectiles are homing
            proj.target = (diceData != null && diceData.passive is SniperPassive)
                ? GetHighestHPEnemy()
                : EnemySpawner.GetRandomEnemy();
            proj.speed = Mathf.Max(6.5f, runtimeStats.projectileSpeed); // Smooth responsive projectile speed
            proj.validToDamage = true;
            proj.sourceDice = this;

            if (DiceVFXManager.Instance != null)
            {
                DiceVFXManager.Instance.ConfigureProjectile(proj, this, isCrit, multicastCount > 1);
            }
        }
    }

    private Enemy GetHighestHPEnemy()
    {
        Enemy best = null;
        float bestHP = -1f;
        foreach (var e in EnemySpawner.activeEnemies)
        {
            if (e != null && !e.IsDead && e.health > bestHP)
            {
                bestHP = e.health;
                best = e;
            }
        }
        return best != null ? best : EnemySpawner.GetRandomEnemy();
    }

    public void SpawnFloatingText(float amount, bool isCrit, bool isMulticast, bool isHeal = false, bool isShield = false)
    {
        if (floatingTextPrefab_Normal == null) return;

        Vector3 spawnPos = transform.position + Vector3.up * 0.1f;
        GameObject textGO = Instantiate(floatingTextPrefab_Normal, spawnPos, Quaternion.identity);
        FloatingText text = textGO.GetComponent<FloatingText>();

        if (text != null)
        {
            string symbol = isHeal || isShield ? "+" : "";
            string displayText = symbol + Mathf.RoundToInt(amount);

            Color color = Color.white;
            int fontSize = 30;

            if (isShield && isCrit) { color = Color.blue; fontSize = 36; }
            else if (isShield) { color = new Color(0.4f, 0.6f, 1f); fontSize = 30; }
            else if (isHeal && isCrit) { color = Color.yellow; fontSize = 36; }
            else if (isHeal) { color = Color.green; fontSize = 30; }
            else if (isCrit) { color = Color.red; fontSize = 36; }
            else if (isMulticast) { color = Color.cyan; fontSize = 30; }

            text.Show(displayText, color, fontSize);
        }
    }
}
