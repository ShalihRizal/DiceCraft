using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class BossHealthBarUI : MonoBehaviour
{
    [Header("UI References")]
    public GameObject healthBarPanel;
    public Image healthFillImage;
    public Slider healthSlider;
    public TextMeshProUGUI bossNameText;
    public TextMeshProUGUI healthText;
    public Transform traitContainer;
    public GameObject traitPrefab;

    private float maxHealth;
    private Enemy trackedEnemy;
    private readonly List<TraitUI> activeTraitUIs = new List<TraitUI>();

    private void OnEnable()
    {
        GameEvents.OnCombatEnded += Hide;
    }

    private void OnDisable()
    {
        GameEvents.OnCombatEnded -= Hide;
    }

    public Enemy TrackedEnemy => trackedEnemy;

    public void Setup(Enemy boss)
    {
        if (boss == null || boss.enemyData == null) return;

        trackedEnemy = boss;
        EnemyData data = boss.enemyData;
        this.maxHealth = Mathf.Max(1f, boss.MaxHealth > 0f ? boss.MaxHealth : boss.health);

        ConfigureTopCenterLayout(data.enemyType);

        if (healthBarPanel != null) healthBarPanel.SetActive(true);

        if (bossNameText != null)
        {
            string prefix = data.enemyType == EnemyType.Boss ? "[BOSS] " : "[ELITE] ";
            string lvl = DifficultyManager.Instance != null ? $" ({DifficultyManager.Instance.GetLevelDisplay()})" : "";
            bossNameText.text = $"{prefix}{data.enemyName.ToUpperInvariant()}{lvl}";
            bossNameText.color = data.enemyType == EnemyType.Boss
                ? new Color(1f, 0.38f, 0.38f, 1f)
                : new Color(1f, 0.86f, 0.25f, 1f);
        }

        if (healthSlider != null)
        {
            healthSlider.minValue = 0f;
            healthSlider.maxValue = 1f;
            healthSlider.value = 1f;
            healthSlider.interactable = false;

            // Hide slider handle knob if present
            if (healthSlider.handleRect != null)
            {
                healthSlider.handleRect.gameObject.SetActive(false);
            }
            Transform handleTr = healthSlider.transform.Find("Handle Slide Area");
            if (handleTr != null) handleTr.gameObject.SetActive(false);
        }

        if (healthFillImage != null)
        {
            healthFillImage.color = data.enemyType == EnemyType.Boss
                ? new Color(0.88f, 0.16f, 0.22f, 1f)
                : new Color(0.92f, 0.62f, 0.12f, 1f);
        }

        // Populate Trait HUD Badges
        activeTraitUIs.Clear();
        if (traitContainer != null)
        {
            for (int i = traitContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(traitContainer.GetChild(i).gameObject);
            }

            if (data.traits != null)
            {
                foreach (var trait in data.traits)
                {
                    if (trait == null) continue;
                    GameObject go = traitPrefab != null
                        ? Instantiate(traitPrefab, traitContainer)
                        : new GameObject($"TraitBadge_{trait.traitName}", typeof(RectTransform));

                    if (traitPrefab == null)
                        go.transform.SetParent(traitContainer, false);

                    TraitUI ui = go.GetComponent<TraitUI>();
                    if (ui == null) ui = go.AddComponent<TraitUI>();
                    ui.Setup(trait);
                    activeTraitUIs.Add(ui);
                }
            }
        }

        UpdateHealth(boss.health, boss.currentShield);
    }

    private void ConfigureTopCenterLayout(EnemyType type)
    {
        RectTransform panelRect = (healthBarPanel != null ? healthBarPanel : gameObject).GetComponent<RectTransform>();
        if (panelRect != null)
        {
            panelRect.anchorMin = new Vector2(0.5f, 1f);
            panelRect.anchorMax = new Vector2(0.5f, 1f);
            panelRect.pivot = new Vector2(0.5f, 1f);
            panelRect.anchoredPosition = new Vector2(0f, -34f);
            panelRect.sizeDelta = new Vector2(480f, 30f);
        }

        Image panelBg = (healthBarPanel != null ? healthBarPanel : gameObject).GetComponent<Image>();
        if (panelBg != null)
        {
            panelBg.color = new Color(0.06f, 0.08f, 0.14f, 0.92f);
        }

        if (bossNameText != null)
        {
            RectTransform nameRect = bossNameText.GetComponent<RectTransform>();
            if (nameRect != null)
            {
                nameRect.anchorMin = new Vector2(0f, 1f);
                nameRect.anchorMax = new Vector2(1f, 1f);
                nameRect.pivot = new Vector2(0.5f, 0f);
                nameRect.anchoredPosition = new Vector2(0f, 3f);
                nameRect.sizeDelta = new Vector2(0f, 24f);
            }
            bossNameText.fontSize = 16f;
            bossNameText.fontStyle = FontStyles.Bold;
            bossNameText.alignment = TextAlignmentOptions.Center;
            bossNameText.raycastTarget = false;
        }

        if (healthText != null)
        {
            healthText.fontSize = 15f;
            healthText.fontStyle = FontStyles.Bold;
            healthText.alignment = TextAlignmentOptions.Center;
            healthText.color = Color.white;
            healthText.raycastTarget = false;
        }

        if (traitContainer != null)
        {
            RectTransform tcRect = traitContainer.GetComponent<RectTransform>();
            if (tcRect != null)
            {
                tcRect.anchorMin = new Vector2(0f, 0f);
                tcRect.anchorMax = new Vector2(1f, 0f);
                tcRect.pivot = new Vector2(0.5f, 1f);
                tcRect.anchoredPosition = new Vector2(0f, -6f);
                tcRect.sizeDelta = new Vector2(0f, 36f);
            }

            HorizontalLayoutGroup hlg = traitContainer.GetComponent<HorizontalLayoutGroup>();
            if (hlg == null) hlg = traitContainer.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.UpperCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
        }
    }

    public void UpdateHealth(float currentHealth, float currentShield = 0f)
    {
        float safeMax = Mathf.Max(1f, maxHealth);
        float ratio = Mathf.Clamp01(currentHealth / safeMax);

        if (healthSlider != null)
        {
            healthSlider.DOKill();
            healthSlider.DOValue(ratio, 0.25f).SetEase(Ease.OutCubic).SetLink(healthSlider.gameObject);
        }
        if (healthFillImage != null)
        {
            healthFillImage.DOKill();
            if (healthFillImage.type == Image.Type.Filled)
            {
                healthFillImage.DOFillAmount(ratio, 0.25f).SetEase(Ease.OutCubic).SetLink(healthFillImage.gameObject);
            }
        }

        if (healthText != null)
        {
            string hpStr = $"{NumberFormatter.FormatHP(Mathf.Max(0f, currentHealth))} / {NumberFormatter.FormatHP(safeMax)}";
            if (currentShield > 0f)
            {
                hpStr += $"  <color=#55CCFF>[+{NumberFormatter.FormatNumber(currentShield)} SHIELD]</color>";
            }
            healthText.text = hpStr;
        }
    }

    public void NotifyTraitTriggered(EnemyTrait triggeredTrait)
    {
        if (triggeredTrait == null) return;
        foreach (var ui in activeTraitUIs)
        {
            if (ui != null && ui.Trait == triggeredTrait)
            {
                ui.PulseTriggered();
            }
        }
    }

    public void Hide()
    {
        trackedEnemy = null;
        if (healthBarPanel != null) healthBarPanel.SetActive(false);
    }

    public void ShowImmune()
    {
        if (healthText != null) healthText.text = "<color=#55EEFF>IMMUNE (DEFEAT PAWNS FIRST)</color>";
        if (healthBarPanel != null)
        {
            healthBarPanel.transform.DOKill();
            healthBarPanel.transform.DOShakePosition(0.3f, 4f).SetLink(healthBarPanel);
        }
    }

    private void OnDestroy()
    {
        if (healthSlider != null) healthSlider.DOKill();
        if (healthFillImage != null) healthFillImage.DOKill();
    }
}
