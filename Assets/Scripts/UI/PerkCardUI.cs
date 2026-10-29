using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class PerkCardUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Image iconImage;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI descText;
    public Button selectButton;

    private RewardManager.RewardOption option;

    public void Setup(RewardManager.RewardOption option)
    {
        this.option = option;
        if (option == null) return;

        // Name
        if (nameText != null)
        {
            if (option.type == RewardManager.RewardType.Dice) nameText.text = option.dice != null ? option.dice.diceName : "Unknown Dice";
            else if (option.type == RewardManager.RewardType.Relic) nameText.text = option.relic != null ? option.relic.relicName : "Unknown Relic";
            else if (option.type == RewardManager.RewardType.Skill) nameText.text = option.perk != null ? option.perk.perkName : "Unknown Skill";
            nameText.enableAutoSizing = true;
            nameText.fontSizeMin = 18f;
            nameText.fontSizeMax = 30f;
        }
        
        // Description
        if (descText != null)
        {
            descText.text = option.description;
            descText.enableAutoSizing = true;
            descText.fontSizeMin = 14f;
            descText.fontSizeMax = 22f;
            descText.alignment = TextAlignmentOptions.Center;
        }
        
        // Icon
        if (iconImage != null)
        {
            iconImage.preserveAspect = true;
            Sprite resolved = null;

            if (option.type == RewardManager.RewardType.Dice && option.dice != null)
            {
                resolved = DiceVFXManager.GetDiceSprite(option.dice, 0);
            }
            else if (option.type == RewardManager.RewardType.Relic && option.relic != null)
            {
                resolved = DiceVFXManager.GetRelicSprite(option.relic);
            }
            else if (option.type == RewardManager.RewardType.Skill && option.perk != null)
            {
                if (option.perk is DicePerk dp && dp.diceToGive != null)
                    resolved = DiceVFXManager.GetDiceSprite(dp.diceToGive, 0);
                else if (option.perk.icon != null)
                    resolved = option.perk.icon;
                else
                    resolved = DiceVFXManager.LoadSprite("Sprites/VFX/VFX_Upgrade_Crown");
            }

            if (resolved == null) resolved = option.icon;

            if (resolved != null)
            {
                iconImage.sprite = resolved;
                iconImage.color = Color.white;
                iconImage.enabled = true;
            }
            else
            {
                iconImage.sprite = DiceVFXManager.LoadSprite("Sprites/VFX/VFX_Star_Sparkle");
                iconImage.color = new Color(0.25f, 0.55f, 0.95f, 0.95f);
                iconImage.enabled = true;
            }
        }

        if (selectButton != null)
        {
            selectButton.onClick.RemoveAllListeners();
            selectButton.onClick.AddListener(OnSelect);
        }
    }

    void OnSelect()
    {
        if (RewardManager.Instance != null)
        {
            RewardManager.Instance.SelectReward(option);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (option == null || TooltipManager.Instance == null) return;

        if (option.type == RewardManager.RewardType.Dice && option.dice != null)
        {
            TooltipManager.Instance.ShowTooltip(option.dice, transform.position);
        }
        else if (option.type == RewardManager.RewardType.Relic && option.relic != null)
        {
            TooltipManager.Instance.ShowTooltip(option.relic, transform.position);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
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
}
