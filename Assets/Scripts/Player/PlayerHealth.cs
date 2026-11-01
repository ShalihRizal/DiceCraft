using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using DG.Tweening;

public class PlayerHealth : MonoBehaviour
{
    public float maxHealth = 30f;
    public float currentHealth;

    public Slider healthSlider;
    public TextMeshProUGUI percentageText;

    public float regenAmount = 0f;
    public float regenInterval = 1f;
    private Coroutine regenRoutine;

    public Slider shieldSlider;

    public static PlayerHealth Instance;

    private float currentShield = 0f;
    public float CurrentShield => currentShield;
    private bool isDead = false;
    private RectTransform barRectTransform;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        if (MetaProgressionManager.Instance != null)
        {
            maxHealth += MetaProgressionManager.Instance.GetBonusMaxHP();
        }

        currentHealth = maxHealth;
        currentShield = 0f;
        isDead = false;
        
        if (shieldSlider != null)
        {
            shieldSlider.minValue = 0f;
            shieldSlider.maxValue = 1f;
            shieldSlider.value = 0f;
        }

        StyleHealthHUD();
        UpdateUI();
        GameEvents.OnCombatStarted += OnCombatStartedHandler;
    }

    void OnDestroy()
    {
        GameEvents.OnCombatStarted -= OnCombatStartedHandler;
        if (healthSlider != null) DOTween.Kill(healthSlider);
        if (shieldSlider != null) DOTween.Kill(shieldSlider);
    }

    private void StyleHealthHUD()
    {
        if (healthSlider != null)
        {
            barRectTransform = healthSlider.GetComponent<RectTransform>();
            if (barRectTransform != null)
            {
                barRectTransform.anchorMin = new Vector2(0.5f, 0f);
                barRectTransform.anchorMax = new Vector2(0.5f, 0f);
                barRectTransform.pivot = new Vector2(0.5f, 0f);
                barRectTransform.anchoredPosition = new Vector2(0f, 12f);
                barRectTransform.sizeDelta = new Vector2(480f, 28f);
            }

            Image bgImg = healthSlider.GetComponentInChildren<Image>();
            if (bgImg != null && bgImg.gameObject != healthSlider.fillRect?.gameObject)
            {
                bgImg.color = new Color(0.10f, 0.13f, 0.20f, 0.96f);
            }

            Outline outline = healthSlider.GetComponent<Outline>();
            if (outline == null) outline = healthSlider.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.04f, 0.06f, 0.10f, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);

            if (healthSlider.fillRect != null)
            {
                Image fillImg = healthSlider.fillRect.GetComponent<Image>();
                if (fillImg != null)
                {
                    fillImg.color = new Color(0.84f, 0.18f, 0.24f, 1f);
                }
            }
        }

        if (shieldSlider != null && barRectTransform != null)
        {
            RectTransform sRect = shieldSlider.GetComponent<RectTransform>();
            if (sRect != null && sRect.parent == barRectTransform.parent)
            {
                sRect.anchorMin = new Vector2(0.5f, 0f);
                sRect.anchorMax = new Vector2(0.5f, 0f);
                sRect.pivot = new Vector2(0.5f, 0f);
                sRect.anchoredPosition = new Vector2(0f, 12f);
                sRect.sizeDelta = new Vector2(480f, 28f);
            }
        }

        if (percentageText != null)
        {
            percentageText.fontSize = 15.5f;
            percentageText.fontStyle = FontStyles.Bold;
            percentageText.color = Color.white;
            percentageText.alignment = TextAlignmentOptions.Center;
            percentageText.richText = true;
            percentageText.raycastTarget = false;
        }
    }
    
    void OnCombatStartedHandler()
    {
        currentShield = 0f;
        UpdateUI();

        float treeShield = ProceduralSkillTreeManager.Instance != null
            ? ProceduralSkillTreeManager.Instance.GetTotalBonus(SkillEffectType.StartShield)
            : 0f;
        if (treeShield > 0f)
        {
            AddShield(treeShield);
        }
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;

        float damage = amount;

        if (currentShield > 0)
        {
            if (DarwinianAdaptationManager.Instance != null)
            {
                damage = DarwinianAdaptationManager.Instance.ApplyEnemyShieldBonusDamage(damage);
            }

            float absorbed = Mathf.Min(currentShield, damage);
            currentShield -= absorbed;
            damage -= absorbed;

            GameEvents.RaiseLostShield(absorbed);
            CombatEventBus.RaiseShieldAbsorbed(this, transform.position + Vector3.up * 0.4f, absorbed);
        }

        if (damage > 0)
        {
            currentHealth -= damage;
            currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
            AudioManager.Play(SFXType.HitNormal, 0.05f);
            CombatEventBus.RaiseDamageReceived(null, this, transform.position + Vector3.up * 0.2f, damage);

            if (barRectTransform != null)
            {
                barRectTransform.DOKill();
                barRectTransform.localScale = Vector3.one;
                barRectTransform.DOPunchScale(new Vector3(0.04f, 0.14f, 0f), 0.22f, 8, 0.6f).SetLink(barRectTransform.gameObject);
            }
        }

        if (currentHealth <= 0.05f)
        {
            currentHealth = 0f;
            UpdateUI();
            Die();
        }
        else
        {
            UpdateUI();
        }
    }

    public void AddShield(float amount)
    {
        if (isDead) return;

        float previous = currentShield;
        currentShield += amount;
        float gained = currentShield - previous;

        if (gained > 0f)
        {
            GameEvents.RaiseGainShield(gained);
            CombatEventBus.RaiseShieldGained(this, transform.position + Vector3.up * 0.4f, gained);
        }

        UpdateUI();
    }

    public void Heal(float amount)
    {
        if (isDead || amount <= 0f) return;

        float prev = currentHealth;
        currentHealth += amount;

        if (currentHealth > maxHealth)
        {
            float overheal = currentHealth - maxHealth;
            currentHealth = maxHealth;

            GameEvents.RaiseOverHeal(overheal);
        }

        float actualHealed = currentHealth - prev;
        if (actualHealed > 0f)
        {
            AudioManager.Play(SFXType.Heal, 0.04f);
            CombatEventBus.RaiseHeal(this, transform.position + Vector3.up * 0.35f, actualHealed);
        }

        UpdateUI();
    }

    public void Regen(float amount)
    {
        if (isDead) return;

        currentHealth += amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        UpdateUI();
    }

    public void IncreaseMaxHealth(float amount)
    {
        if (isDead || amount <= 0f) return;
        maxHealth += amount;
        currentHealth += amount;
        UpdateUI();
    }

    void UpdateUI()
    {
        float healthRatio = maxHealth > 0 ? currentHealth / maxHealth : 0f;
        float shieldRatio = maxHealth > 0 ? Mathf.Clamp01(currentShield / maxHealth) : 0f;

        if (healthSlider != null)
        {
            healthSlider.DOKill();
            healthSlider.DOValue(healthRatio, 0.25f).SetEase(Ease.OutQuad).SetLink(healthSlider.gameObject);
        }
        if (shieldSlider != null)
        {
            shieldSlider.DOKill();
            shieldSlider.DOValue(shieldRatio, 0.25f).SetEase(Ease.OutQuad).SetLink(shieldSlider.gameObject);
        }

        if (percentageText != null)
        {
            int curHp = Mathf.CeilToInt(currentHealth);
            int maxHp = Mathf.CeilToInt(maxHealth);
            if (currentHealth > 0f && curHp <= 0) curHp = 1;
            int sh = Mathf.RoundToInt(currentShield);
            string curHpStr = curHp.ToString();
            string maxHpStr = NumberFormatter.FormatHP(maxHealth);
            if (sh > 0)
            {
                string shStr = NumberFormatter.FormatHP(currentShield);
                percentageText.text = $"HP: {curHpStr} / {maxHpStr}  <color=#66E0FF>(+{shStr} SHIELD)</color>";
            }
            else
            {
                percentageText.text = $"HP: {curHpStr} / {maxHpStr}";
            }
        }
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;
        currentHealth = 0f;

        // Immediately stop combat so dice and enemies cease firing
        if (GameManager.Instance != null)
        {
            GameManager.Instance.IsCombatActive = false;
        }

        StopRegen();
        AudioManager.Play(SFXType.GameOver, 0f);
        GameEvents.RaisePlayerDied();
        GameEvents.RaiseGameOver();

        RunSummaryManager.ShowRunSummary(false);
    }
    
    IEnumerator RegenLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(regenInterval);
            Regen(regenAmount);
        }
    }

    public void StartRegen()
    {
        if (regenAmount > 0f && regenRoutine == null)
            regenRoutine = StartCoroutine(RegenLoop());
    }

    public void StopRegen()
    {
        if (regenRoutine != null)
        {
            StopCoroutine(regenRoutine);
            regenRoutine = null;
        }
    }

    void OnEnable()
    {
        GameEvents.OnCombatStarted += StartRegen;
        GameEvents.OnCombatEnded += StopRegen;
    }

    void OnDisable()
    {
        GameEvents.OnCombatStarted -= StartRegen;
        GameEvents.OnCombatEnded -= StopRegen;
    }
}
