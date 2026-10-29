using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using DG.Tweening;

/// <summary>
/// Displays an individual Enemy Trait badge (Icon + Name + Border + Hover Tooltip + Trigger Pulse) in the Enemy Trait HUD.
/// </summary>
public class TraitUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public EnemyTrait Trait => trait;
    private EnemyTrait trait;
    private Image bgImage;
    private Image iconImage;
    private TextMeshProUGUI labelText;
    private Outline borderOutline;

    public void Setup(EnemyTrait traitData)
    {
        this.trait = traitData;
        if (trait == null) return;

        RectTransform rt = GetComponent<RectTransform>();
        if (rt == null) rt = gameObject.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(165f, 32f);

        LayoutElement le = GetComponent<LayoutElement>();
        if (le == null) le = gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = 165f;
        le.preferredHeight = 32f;

        // Background pill
        bgImage = GetComponent<Image>();
        if (bgImage == null) bgImage = gameObject.AddComponent<Image>();
        bgImage.sprite = null;
        bgImage.color = new Color(0.10f, 0.13f, 0.20f, 0.94f);
        bgImage.raycastTarget = true;

        borderOutline = GetComponent<Outline>();
        if (borderOutline == null) borderOutline = gameObject.AddComponent<Outline>();
        borderOutline.effectColor = new Color(0.95f, 0.75f, 0.25f, 0.85f);
        borderOutline.effectDistance = new Vector2(1.5f, -1.5f);

        // Clear any old children before building clean icon + label
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }

        // Trait Icon
        GameObject iconGO = new GameObject("TraitIcon", typeof(RectTransform), typeof(Image));
        iconGO.transform.SetParent(transform, false);
        RectTransform iconRect = iconGO.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(6f, 0f);
        iconRect.sizeDelta = new Vector2(22f, 22f);

        iconImage = iconGO.GetComponent<Image>();
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;

        Sprite resolvedIcon = ResolveTraitSprite(trait);
        if (resolvedIcon != null)
        {
            iconImage.sprite = resolvedIcon;
            iconImage.color = Color.white;
        }
        else
        {
            iconImage.color = new Color(1f, 0.8f, 0.25f, 1f);
        }

        // Trait Name Label
        GameObject textGO = new GameObject("TraitName", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGO.transform.SetParent(transform, false);
        RectTransform textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(32f, 2f);
        textRect.offsetMax = new Vector2(-6f, -2f);

        labelText = textGO.GetComponent<TextMeshProUGUI>();
        labelText.text = trait.traitName;
        labelText.fontSize = 12.5f;
        labelText.fontStyle = FontStyles.Bold;
        labelText.color = new Color(1f, 0.94f, 0.78f, 1f);
        labelText.alignment = TextAlignmentOptions.MidlineLeft;
        labelText.textWrappingMode = TextWrappingModes.NoWrap;
        labelText.overflowMode = TextOverflowModes.Ellipsis;
        labelText.raycastTarget = false;
    }

    public static Sprite ResolveTraitSprite(EnemyTrait trait)
    {
        if (trait == null) return null;
        if (trait.icon != null) return trait.icon;

        string n = trait.traitName != null ? trait.traitName.ToLowerInvariant() : "";
        Sprite resolved = null;
        if (trait is RegenerationTrait || n.Contains("alucard") || n.Contains("regen"))
            resolved = DiceVFXManager.LoadSprite("Sprites/Enemies/Traits/Trait_Regen");
        else if (trait is TrollsSacrificeTrait || n.Contains("sacrifice"))
            resolved = DiceVFXManager.LoadSprite("Sprites/Enemies/Traits/Trait_Sacrifice");
        else if (trait is SummonMinionsTrait || n.Contains("resolve") || n.Contains("summon"))
            resolved = DiceVFXManager.LoadSprite("Sprites/Enemies/Traits/Trait_Summon");
        else if (trait is BerserkerTrait || trait is EnrageTrait || n.Contains("berserk") || n.Contains("rage"))
            resolved = DiceVFXManager.LoadSprite("Sprites/Enemies/Traits/Trait_Berserker");
        else if (trait is VampiricTrait || n.Contains("vampir"))
            resolved = DiceVFXManager.LoadSprite("Sprites/Enemies/Traits/Trait_Vampiric");
        else if (trait is FortifyTrait || n.Contains("bastion") || n.Contains("fortif"))
            resolved = DiceVFXManager.LoadSprite("Sprites/Enemies/Traits/Trait_Fortify");
        else if (trait is ArcaneBarrierTrait || n.Contains("barrier") || n.Contains("ward") || n.Contains("aegis") || n.Contains("bark") || n.Contains("shell"))
            resolved = DiceVFXManager.LoadSprite("Sprites/Enemies/Traits/Trait_Barrier");
        else if (trait is RapidVolleyTrait || n.Contains("volley") || n.Contains("rush") || n.Contains("flurry") || n.Contains("tempest") || n.Contains("barrage"))
            resolved = DiceVFXManager.LoadSprite("Sprites/Enemies/Traits/Trait_Volley");
        else
            resolved = DiceVFXManager.LoadSprite("Sprites/Enemies/Traits/Trait_Berserker");

        if (resolved != null) trait.icon = resolved;
        return resolved;
    }

    public void PulseTriggered()
    {
        transform.DOKill();
        transform.localScale = Vector3.one;
        transform.DOPunchScale(Vector3.one * 0.22f, 0.35f, 6, 0.5f).SetLink(gameObject);

        if (bgImage != null)
        {
            bgImage.DOKill();
            bgImage.color = new Color(0.95f, 0.72f, 0.15f, 1f);
            bgImage.DOColor(new Color(0.10f, 0.13f, 0.20f, 0.94f), 0.45f).SetLink(gameObject);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        transform.DOScale(Vector3.one * 1.06f, 0.12f).SetLink(gameObject);
        if (trait != null && TooltipManager.Instance != null)
        {
            TooltipManager.Instance.ShowTooltip(trait, transform.position);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        transform.DOScale(Vector3.one, 0.12f).SetLink(gameObject);
        if (TooltipManager.Instance != null)
        {
            TooltipManager.Instance.HideTooltip();
        }
    }

    private void OnDestroy()
    {
        transform.DOKill();
        if (bgImage != null) bgImage.DOKill();
    }
}
