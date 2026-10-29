using UnityEngine;

[CreateAssetMenu(fileName = "JokerPassive", menuName = "Game/Dice/Passives/Joker")]
public class JokerPassive : DicePassive
{
    public override void OnSwap(Dice thisDice, Dice otherDice)
    {
        if (thisDice == null || otherDice == null || otherDice.diceData == null) return;

        // Do not transform if swapping with another identical dice (e.g. another Joker)
        if (thisDice.diceData == otherDice.diceData) return;

        Debug.Log($"🃏 Joker activated! Transforming into {otherDice.diceData.diceName}");

        // Store the other dice's data and level
        DiceData targetData = otherDice.diceData;
        int targetLevel = otherDice.runtimeStats != null ? otherDice.runtimeStats.upgradeLevel : 0;

        // Notify current neighbors that old passive/stats are being replaced
        foreach (var neighbor in thisDice.GetNeighbors())
        {
            neighbor.diceData?.passive?.OnNeighborRemoved(neighbor, thisDice);
            thisDice.diceData?.passive?.OnNeighborRemoved(thisDice, neighbor);
        }

        // Transform this dice into the other dice (diceData setter initializes runtimeStats)
        thisDice.diceData = targetData;
        thisDice.runtimeStats.upgradeLevel = targetLevel;

        // Update visual sprite
        thisDice.UpdateVisuals();

        // Trigger new passive spawn logic & neighbor adjacency buffs
        thisDice.diceData.passive?.OnDiceSpawn(thisDice, thisDice.runtimeStats);
        foreach (var neighbor in thisDice.GetNeighbors())
        {
            neighbor.diceData?.passive?.OnNeighborSpawn(neighbor, thisDice);
            thisDice.diceData?.passive?.OnNeighborSpawn(thisDice, neighbor);
        }

        // Play VFX
        thisDice.PlayVFX(VFXType.Merge);
        if (DiceVFXManager.Instance != null)
        {
            DiceVFXManager.Instance.PlayJokerTransformVFX(thisDice.transform.position);
        }

        Debug.Log($"✨ Joker transformed into {targetData.diceName} Lv.{targetLevel}!");
    }
}
