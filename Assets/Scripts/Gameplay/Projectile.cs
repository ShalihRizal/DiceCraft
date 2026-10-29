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
            if (DiceVFXManager.Instance != null)
            {
                DiceVFXManager.Instance.SpawnFloatingTextAt(
                    transform.position + Vector3.up * 0.25f,
                    $"-{NumberFormatter.FormatNumber(damage)}",
                    new Color(1f, 0.28f, 0.28f),
                    28,
                    false
                );
            }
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

        // 2. Deal damage to the enemy
        bool wasImmune = hitEnemy.IsCurrentlyImmune();
        hitEnemy.TakeDamage(damageDealt);
        AudioManager.Play(isCrit ? SFXType.HitCrit : SFXType.HitNormal, 0.06f);

        // 3. Play per-dice elemental impact VFX & spawn damage popup AT THE IMPACT LOCATION
        if (DiceVFXManager.Instance != null)
        {
            DiceVFXManager.Instance.PlayImpactVFX(impactPos, sourceDice, isCrit);

            if (wasImmune)
            {
                DiceVFXManager.Instance.SpawnFloatingTextAt(
                    hitEnemy.transform.position + Vector3.up * 0.25f,
                    "IMMUNE",
                    new Color(0.55f, 0.9f, 1f),
                    28,
                    false
                );
            }
            else
            {
                DiceVFXManager.DiceVisualTheme theme = sourceDice != null
                    ? DiceVFXManager.Instance.GetTheme(sourceDice.diceData)
                    : default;

                Color textCol = isCrit
                    ? new Color(1f, 0.3f, 0.25f)
                    : (isMulticast ? new Color(0.35f, 0.95f, 1f) : (sourceDice != null ? Color.Lerp(Color.white, theme.primaryColor, 0.35f) : Color.white));

                string suffix = isCrit ? "!" : "";
                string display = $"{NumberFormatter.FormatNumber(damageDealt)}{suffix}";
                int size = isCrit ? 38 : 30;

                DiceVFXManager.Instance.SpawnFloatingTextAt(
                    impactPos + Vector3.up * 0.18f,
                    display,
                    textCol,
                    size,
                    isCrit
                );
            }
        }

        if (hitEffectPrefab != null)
        {
            Instantiate(hitEffectPrefab, impactPos, Quaternion.identity);
        }

        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
