using UnityEngine;

public enum ShopItemType
{
    Dice,
    Relic,
    Service // Heal, etc.
}

[System.Serializable]
public class ShopItem
{
    public ShopItemType itemType;
    public DiceData diceData; // used if itemType == Dice
    public RelicData relicData; // used if itemType == Relic
    public string title;
    public string rarityLabel;
    public string description;
    public Sprite icon;
    public int cost;
    public int originalCost; // For sale display
    public bool isOnSale;
    public bool isLocked;

    public ShopItem(DiceData dice)
    {
        itemType = ShopItemType.Dice;
        diceData = dice;
        cost = dice.cost > 0 ? dice.cost : 100;
        originalCost = cost;
        title = dice.diceName;
        rarityLabel = dice.rarity.ToString();
        icon = (dice.upgradeSprites != null && dice.upgradeSprites.Length > 0) ? dice.upgradeSprites[0] : null;
        string effectText = !string.IsNullOrEmpty(dice.description)
            ? dice.description
            : (dice.passive != null ? dice.passive.description : $"{dice.sides} sides");
        description = $"<b>{title}</b> <size=85%><color=#FFD700>({rarityLabel})</color></size>\n<size=85%>{effectText}</size>";
    }

    public ShopItem(RelicData relic)
    {
        itemType = ShopItemType.Relic;
        relicData = relic;
        cost = relic.cost > 0 ? relic.cost : 100;
        originalCost = cost;
        title = relic.relicName;
        rarityLabel = relic.rarity.ToString();
        icon = relic.icon;
        description = $"<b>{title}</b> <size=85%><color=#FFD700>({rarityLabel})</color></size>\n<size=85%>{relic.GetDescription()}</size>";
    }

    public ShopItem(ShopItemType type, string desc, int price)
    {
        itemType = type;
        title = desc;
        rarityLabel = "";
        description = desc;
        cost = price;
        originalCost = price;
    }
}
