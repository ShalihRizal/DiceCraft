using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance;

    public List<RuntimeDiceData> inventoryDice = new List<RuntimeDiceData>();
    public int maxSlots = 12;

    public InventoryUI inventoryUI;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    void Start()
    {
        if (inventoryUI != null)
            inventoryUI.UpdateUI();
    }

    public bool AddDice(DiceData diceData)
    {
        if (inventoryDice.Count >= maxSlots)
        {
            Debug.Log("Inventory Full!");
            return false;
        }

        inventoryDice.Add(new RuntimeDiceData(diceData));
        inventoryUI.UpdateUI();
        return true;
    }

    public bool AddSkillDice(int count = 1)
    {
        if (count <= 0) return false;

        // Try to stack into existing SkillDice slot
        for (int i = 0; i < inventoryDice.Count; i++)
        {
            if (inventoryDice[i] != null && inventoryDice[i].isSkillDice)
            {
                inventoryDice[i].stackCount += count;
                if (inventoryUI != null) inventoryUI.UpdateUI();
                return true;
            }
        }

        // Add to new slot if space available
        if (inventoryDice.Count >= maxSlots)
        {
            Debug.Log("Inventory Full! Could not store SkillDice.");
            return false;
        }

        inventoryDice.Add(RuntimeDiceData.CreateSkillDice(count));
        if (inventoryUI != null) inventoryUI.UpdateUI();
        return true;
    }

    public int GetTotalSkillDice()
    {
        int total = 0;
        foreach (var d in inventoryDice)
        {
            if (d != null && d.isSkillDice)
                total += d.stackCount;
        }
        return total;
    }

    public bool ConsumeSkillDice(int count = 1)
    {
        int needed = count;
        for (int i = inventoryDice.Count - 1; i >= 0; i--)
        {
            var d = inventoryDice[i];
            if (d != null && d.isSkillDice)
            {
                if (d.stackCount > needed)
                {
                    d.stackCount -= needed;
                    if (inventoryUI != null) inventoryUI.UpdateUI();
                    return true;
                }
                else
                {
                    needed -= d.stackCount;
                    inventoryDice.RemoveAt(i);
                    if (needed <= 0)
                    {
                        if (inventoryUI != null) inventoryUI.UpdateUI();
                        return true;
                    }
                }
            }
        }
        if (inventoryUI != null) inventoryUI.UpdateUI();
        return needed <= 0;
    }

    public bool AddDice(RuntimeDiceData dice)
    {
        if (inventoryDice.Count >= maxSlots)
        {
            Debug.Log("Inventory Full!");
            return false;
        }

        inventoryDice.Add(dice);
        inventoryUI.UpdateUI();
        return true;
    }

    public void RemoveDice(RuntimeDiceData dice)
    {
        if (inventoryDice.Contains(dice))
        {
            inventoryDice.Remove(dice);
            inventoryUI.UpdateUI();
        }
    }

    public void RemoveDiceAt(int index)
    {
        if (index >= 0 && index < inventoryDice.Count)
        {
            inventoryDice.RemoveAt(index);
            inventoryUI.UpdateUI();
        }
    }

    public void SetMaxSlots(int newSize)
    {
        if (newSize < 0) return;
        
        maxSlots = newSize;
        
        // Optional: Handle case where newSize < inventoryDice.Count
        // For now, we keep the dice but they won't be shown if UI doesn't support pagination
        // Or UI will just show what it can.
        // InventoryUI loop is based on maxSlots, so it will truncate the view.
        
        if (inventoryUI != null)
            inventoryUI.UpdateUI();
            
        Debug.Log($"Inventory size updated to {maxSlots}");
    }

    void OnValidate()
    {
        if (inventoryUI != null)
        {
            // Delay update to avoid errors during serialization
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += () => 
            {
                if (this != null && inventoryUI != null)
                    inventoryUI.UpdateUI();
            };
            #endif
        }
    }
}
