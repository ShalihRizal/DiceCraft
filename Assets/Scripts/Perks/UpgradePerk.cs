using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Perks/Upgrade Perk")]
public class UpgradePerk : PerkData
{
    public int amountToUpgrade = 1;

    public override bool Apply()
    {
        List<Dice> boardDice = new List<Dice>(FindObjectsByType<Dice>());
        boardDice.RemoveAll(d => d == null || d.runtimeStats == null || d.diceData == null || d.runtimeStats.upgradeLevel >= d.diceData.maxUpgradeLevel);

        if (boardDice.Count == 0)
        {
            Debug.LogWarning("No eligible dice to upgrade!");
            return true;
        }

        for (int i = 0; i < amountToUpgrade; i++)
        {
            if (boardDice.Count == 0) break;

            Dice randomDice = boardDice[Random.Range(0, boardDice.Count)];
            if (randomDice != null && randomDice.runtimeStats != null)
            {
                randomDice.runtimeStats.upgradeLevel++;
                randomDice.UpdateVisuals();
                randomDice.PlayUpgradeCelebration();
                Debug.Log($"^ Perk Applied: Upgraded {randomDice.name}");
            }
            boardDice.Remove(randomDice);
        }
        return true;
    }
}
