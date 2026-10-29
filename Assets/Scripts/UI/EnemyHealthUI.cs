using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class EnemyHealthUI : MonoBehaviour
{
    [Header("UI References")]
    public GameObject canvasGO;
    public Image fillImage;
    public UnityEngine.UI.Slider healthSlider;
    public TMPro.TextMeshProUGUI healthText;
    
    // Offset for the overhead health bar
    public Vector3 offset = new Vector3(0, 0.95f, 0);

    private float maxHealth = 100f;
    private float currentHealth = 100f;
    private float currentShield = 0f;
    private RectTransform traitContainer;
    private readonly Dictionary<EnemyTrait, Image> traitBadgeMap = new Dictionary<EnemyTrait, Image>();

    public void Setup(float maxHealth, Enemy owner = null)
    {
        this.maxHealth = Mathf.Max(1f, maxHealth);
        this.currentHealth = this.maxHealth;
        this.currentShield = owner != null ? owner.currentShield : 0f;
        
        if (healthSlider != null)
        {
            healthSlider.wholeNumbers = false;
            healthSlider.minValue = 0f;
            healthSlider.maxValue = this.maxHealth;
            healthSlider.value = this.maxHealth;
        }

        if (fillImage != null)
        {
            fillImage.color = new Color(0.92f, 0.24f, 0.28f, 1f);
        }

        UpdateHealth(this.maxHealth, this.currentShield);

        if (owner != null && owner.enemyData != null && owner.enemyData.traits != null && owner.enemyData.traits.Count > 0)
        {
            BuildOverheadTraitBadges(owner.enemyData.traits);
        }
    }

    private void BuildOverheadTraitBadges(List<EnemyTrait> traits)
    {
        Canvas canvas = GetComponentInChildren<Canvas>();
        if (canvas == null) return;

        if (traitContainer != null)
        {
            Destroy(traitContainer.gameObject);
        }
        traitBadgeMap.Clear();

        GameObject containerGO = new GameObject("OverheadTraitBadges", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        containerGO.transform.SetParent(canvas.transform, false);
        traitContainer = containerGO.GetComponent<RectTransform>();
        traitContainer.anchorMin = new Vector2(0.5f, 1f);
        traitContainer.anchorMax = new Vector2(0.5f, 1f);
        traitContainer.pivot = new Vector2(0.5f, 0f);
        traitContainer.anchoredPosition = new Vector2(0f, 6f);
        traitContainer.sizeDelta = new Vector2(120f, 22f);

        HorizontalLayoutGroup hlg = containerGO.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 4f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        foreach (var trait in traits)
        {
            if (trait == null) continue;

            GameObject badgeGO = new GameObject($"Badge_{trait.traitName}", typeof(RectTransform), typeof(Image));
            badgeGO.transform.SetParent(traitContainer, false);
            RectTransform rt = badgeGO.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(20f, 20f);

            Image bg = badgeGO.GetComponent<Image>();
            bg.color = new Color(0.1f, 0.12f, 0.18f, 0.9f);
            bg.raycastTarget = false;

            GameObject iconGO = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGO.transform.SetParent(badgeGO.transform, false);
            RectTransform iconRT = iconGO.GetComponent<RectTransform>();
            iconRT.anchorMin = new Vector2(0.1f, 0.1f);
            iconRT.anchorMax = new Vector2(0.9f, 0.9f);
            iconRT.offsetMin = Vector2.zero;
            iconRT.offsetMax = Vector2.zero;

            Image iconImg = iconGO.GetComponent<Image>();
            iconImg.raycastTarget = false;
            iconImg.preserveAspect = true;
            Sprite resolved = TraitUI.ResolveTraitSprite(trait);
            if (resolved != null)
            {
                iconImg.sprite = resolved;
                iconImg.color = Color.white;
            }
            else
            {
                iconImg.color = new Color(1f, 0.78f, 0.25f, 1f);
            }

            traitBadgeMap[trait] = bg;
        }
    }

    public void PulseTraitBadge(EnemyTrait trait)
    {
        if (trait == null) return;
        if (traitBadgeMap.TryGetValue(trait, out Image badge) && badge != null)
        {
            badge.transform.DOKill();
            badge.transform.localScale = Vector3.one;
            badge.transform.DOPunchScale(Vector3.one * 0.45f, 0.35f, 6, 0.7f).SetLink(badge.gameObject);
        }
    }

    public void UpdateHealth(float currentHealth, float shield = -1f)
    {
        this.currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        if (shield >= 0f)
        {
            this.currentShield = shield;
        }

        if (fillImage != null)
        {
            float fill = maxHealth > 0f ? this.currentHealth / maxHealth : 0f;
            if (fillImage.type == Image.Type.Filled)
            {
                fillImage.DOKill();
                fillImage.DOFillAmount(fill, 0.22f).SetEase(Ease.OutQuad).SetLink(fillImage.gameObject);
            }
            fillImage.color = this.currentShield > 0f
                ? new Color(0.32f, 0.78f, 0.98f, 1f)
                : new Color(0.92f, 0.24f, 0.28f, 1f);
        }
        
        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.DOKill();
            healthSlider.DOValue(this.currentHealth, 0.22f).SetEase(Ease.OutQuad).SetLink(healthSlider.gameObject);
        }
        
        if (healthText != null)
        {
            if (this.currentShield > 0f)
            {
                healthText.text = $"{NumberFormatter.FormatHP(this.currentHealth)} <color=#66E0FF>(+{NumberFormatter.FormatHP(this.currentShield)})</color>";
            }
            else
            {
                healthText.text = $"{NumberFormatter.FormatHP(this.currentHealth)}/{NumberFormatter.FormatHP(maxHealth)}";
            }
        }
    }

    public void ShowImmune()
    {
        if (healthText != null) healthText.text = "<color=#FFD94D>IMMUNE</color>";
        if (fillImage != null)
        {
            fillImage.transform.DOKill();
            fillImage.transform.DOShakePosition(0.35f, 2f).SetLink(fillImage.gameObject);
        }
    }

    private void OnDestroy()
    {
        if (fillImage != null) fillImage.DOKill();
        if (healthSlider != null) healthSlider.DOKill();
    }
}
