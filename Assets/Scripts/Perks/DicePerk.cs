using UnityEngine;

[CreateAssetMenu(menuName = "Perks/Dice Perk")]
public class DicePerk : PerkData
{
    public DiceData diceToGive;

    public override bool Apply()
    {
        if (diceToGive == null) return false;

        var spawner = FindAnyObjectByType<DiceSpawner>();
        if (spawner != null)
        {
            Dice d = spawner.TrySpawnSpecificDice(diceToGive);
            if (d != null) return true;
        }

        if (InventoryManager.Instance != null)
        {
            if (InventoryManager.Instance.AddDice(diceToGive))
            {
                return true;
            }
        }
        return false;
    }
}
