using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum ProjectileOwner
{
    Enemy,
    Player
}

public class Projectile : MonoBehaviour
{
    [Header("Settings")]
    public ProjectileOwner owner = ProjectileOwner.Enemy;
    public float speed = 7f;
    public float damage = 1f;
    public bool isCrit = false;
    public bool isMulticast = false;
    
    [Header("Homing (Player Only)")]
    public bool isHoming = false;
    public float turnSpeed = 720f;
    public Enemy target;

    [Header("Visuals")]
    public GameObject hitEffectPrefab;
    public bool spinVisual = false;
    public Color primaryColor = Color.white;
    public Color secondaryColor = Color.white;

    public Vector3 direction = Vector3.up;
    public bool validToDamage = true;

    [Header("Source")]
    public Dice sourceDice;

    void Update()
    {
        // Clean up in-flight projectiles immediately once combat ends
        if (GameManager.Instance != null && !GameManager.Instance.IsCombatActive)
        {
            gameObject.SetActive(false);
            return;
        }

        if (spinVisual)
        {
            transform.Rotate(0f, 0f, 540f * Time.deltaTime);
        }

        if (owner == ProjectileOwner.Player && isHoming)
        {
            HandleHomingMovement();
        }
        else
        {
            HandleStraightMovement();
        }

        if (Mathf.Abs(transform.position.y) > 20f || Mathf.Abs(transform.position.x) > 20f)
        {
            gameObject.SetActive(false);
        }
    }

    void HandleStraightMovement()
    {
        transform.Translate(direction * speed * Time.deltaTime, Space.World);
    }

    void HandleHomingMovement()
    {
        // If current target died in mid-air, smoothly retarget another alive enemy if one exists
        if (target == null || target.IsDead)
        {
            target = EnemySpawner.GetRandomEnemy();
            if (target == null || target.IsDead)
            {
                Destroy(gameObject);
                return;
            }
        }

        Vector3 targetPos = target.transform.position;
        Vector3 toTarget = targetPos - transform.position;
        float dist = toTarget.magnitude;

        // Direct hit check when very close so fast projectiles never overshoot
        if (dist <= speed * Time.deltaTime * 1.15f)
        {
            transform.position = targetPos;
            ImpactEnemy(target);
            return;
        }

        Vector3 dir = toTarget.normalized;
        if (!spinVisual)
        {
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Quaternion targetRotation = Quaternion.Euler(0, 0, angle - 90f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }

        transform.position = Vector3.MoveTowards(transform.position, targetPos, speed * Time.deltaTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!validToDamage) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsCombatActive) return;

        if (other.GetComponent<Projectile>() != null) return;

        if (owner == ProjectileOwner.Enemy)
        {
            HandleEnemyProjectileCollision(other);
        }
        else if (owner == ProjectileOwner.Player)
        {
            HandlePlayerProjectileCollision(other);
        }
    }

    void HandleEnemyProjectileCollision(Collider2D other)
    {
        if (other.GetComponentInParent<Enemy>() != null) return;

        PlayerHealth player = other.GetComponent<PlayerHealth>();
        if (player == null) player = other.GetComponentInParent<PlayerHealth>();

        if (player != null)
        {
            validToDamage = false;
            player.TakeDamage(damage);
            gameObject.SetActive(false);
        }
    }

    void HandlePlayerProjectileCollision(Collider2D other)
    {
        if (other.CompareTag("Player") || other.GetComponentInParent<PlayerHealth>() != null) return;

        Enemy hitEnemy = other.GetComponent<Enemy>();
        if (hitEnemy == null) hitEnemy = other.GetComponentInParent<Enemy>();

        if (hitEnemy != null && !hitEnemy.IsDead)
        {
            ImpactEnemy(hitEnemy);
        }
    }

    private void ImpactEnemy(Enemy hitEnemy)
    {
        if (!validToDamage || hitEnemy == null || hitEnemy.IsDead) return;
        validToDamage = false;

        Vector3 impactPos = transform.position;
        float damageDealt = damage;

        // 1. Trigger source dice & neighbor OnHit passives (may modify damageDealt or apply secondary effects)
        if (sourceDice != null && sourceDice.diceData != null && sourceDice.diceData.passive != null)
        {
            sourceDice.diceData.passive.OnEnemyHit(sourceDice, hitEnemy, ref damageDealt);
        }

        if (sourceDice != null)
        {
            foreach (var neighbor in sourceDice.GetNeighbors())
            {
                neighbor.diceData?.passive?.OnNeighborHit(neighbor, hitEnemy, ref damageDealt);
            }
        }

        // 2. Determine damage type
        CombatDamageType dmgType = CombatDamageType.Physical;
        if (sourceDice != null && sourceDice.diceData != null && sourceDice.diceData.passive != null)
        {
            if (sourceDice.diceData.passive is FirePassive) dmgType = CombatDamageType.Fire;
            else if (sourceDice.diceData.passive is IcePassive) dmgType = CombatDamageType.Ice;
            else if (sourceDice.diceData.passive is ElectroPassive) dmgType = CombatDamageType.Electro;
            else if (sourceDice.diceData.passive is PoisonPassive) dmgType = CombatDamageType.Poison;
            else if (sourceDice.diceData.passive is VampirePassive || sourceDice.diceData.passive is AssassinPassive) dmgType = CombatDamageType.Dark;
        }

        // 3. Apply Darwinian Adaptation mitigation if enemy counter-mutated
        if (DarwinianAdaptationManager.Instance != null)
        {
            damageDealt = DarwinianAdaptationManager.Instance.ApplyDamageMitigation(hitEnemy, sourceDice, damageDealt, isCrit, dmgType);
        }

        // 4. Deal damage to the enemy
        bool wasImmune = hitEnemy.IsCurrentlyImmune();
        hitEnemy.TakeDamage(damageDealt);
        AudioManager.Play(isCrit ? SFXType.HitCrit : SFXType.HitNormal, 0.06f);

        // 4. Emit combat events for presentation & telemetry
        if (wasImmune)
        {
            CombatEventBus.RaiseDamageBlocked(hitEnemy, hitEnemy.transform.position + Vector3.up * 0.25f, damageDealt);
        }
        else
        {
            CombatEventBus.RaiseDamageDealt(sourceDice, hitEnemy, impactPos, damageDealt, dmgType, isCrit);
        }

        // 5. Impact visual effect
        if (DiceVFXManager.Instance != null)
        {
            DiceVFXManager.Instance.PlayImpactVFX(impactPos, sourceDice, isCrit);
        }

        if (hitEffectPrefab != null)
        {
            Instantiate(hitEffectPrefab, impactPos, Quaternion.identity);
        }

        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
