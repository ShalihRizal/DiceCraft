using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DiceSpawner : MonoBehaviour
{
    [Header("References")]
    public GridSpawner gridGenerator;

    private List<Transform> gridCells = new List<Transform>();
    private HashSet<Transform> occupiedCells = new HashSet<Transform>();
    public int OccupiedCellCount => occupiedCells.Count;
    public DicePool dicePool; // Reference to your ScriptableObject pool

    [Header("Starting Dice")]
    public int startWithDiceCount = 1;

    void Start()
    {
        StartCoroutine(InitializeAfterGridReady());
    }

    IEnumerator InitializeAfterGridReady()
    {
        // wait one frame so gridGenerator can populate children
        yield return null;

        if (gridGenerator == null || dicePool == null)
        {
            Debug.LogError("DiceSpawner is missing references (gridGenerator or dicePool)!");
            yield break;
        }

        ContentExpansionManager.Instance?.EnsureAllContentRegistered();

        gridCells.Clear();
        foreach (Transform child in gridGenerator.transform)
        {
            gridCells.Add(child);
        }

        // Apply Starter Deck & Workshop starting Gold
        bool spawnedDeckDice = false;
        if (MetaProgressionManager.Instance != null)
        {
            MetaProgressionManager.Instance.ResetRunTracking();
            int bonusGold = MetaProgressionManager.Instance.GetBonusStartingGold();
            if (bonusGold > 0 && PlayerCurrency.Instance != null)
            {
                PlayerCurrency.Instance.AddGold(bonusGold);
            }

            StarterDeckDef deck = MetaProgressionManager.Instance.GetSelectedDeck();
            if (deck.starterDiceNames != null && deck.starterDiceNames.Length > 0)
            {
                foreach (string targetName in deck.starterDiceNames)
                {
                    DiceData found = FindDiceByName(targetName);
                    if (found != null && TrySpawnSpecificDice(found) != null)
                    {
                        spawnedDeckDice = true;
                    }
                }
            }
            else
            {
                int count = Mathf.Max(2, startWithDiceCount);
                for (int i = 0; i < count; i++)
                {
                    SpawnDiceOnRandomFreeCell();
                }
                spawnedDeckDice = true;
            }
        }

        if (!spawnedDeckDice)
        {
            for (int i = 0; i < startWithDiceCount; i++)
            {
                SpawnDiceOnRandomFreeCell();
            }
        }

        // Award 1 starting SkillDice so player can unlock their first root skill node
        if (InventoryManager.Instance != null && InventoryManager.Instance.GetTotalSkillDice() == 0)
        {
            InventoryManager.Instance.AddSkillDice(1);
        }

        // Ensure SkillTreeUI exists to attach HUD button
        if (SkillTreeUI.Instance == null)
        {
            GameObject stGO = new GameObject("SkillTreeUI");
            stGO.AddComponent<SkillTreeUI>();
        }

        // Ensure AdjacencyLinkRenderer & DarwinianAdaptationManager exist
        _ = AdjacencyLinkRenderer.Instance;
        _ = DarwinianAdaptationManager.Instance;
    }

    private DiceData FindDiceByName(string diceName)
    {
        if (dicePool == null || dicePool.allDice == null || string.IsNullOrEmpty(diceName)) return null;
        string lower = diceName.ToLowerInvariant();
        foreach (var d in dicePool.allDice)
        {
            if (d != null && !string.IsNullOrEmpty(d.diceName) && d.diceName.ToLowerInvariant() == lower)
            {
                return d;
            }
        }
        return null;
    }

    public void SpawnDiceOnRandomFreeCell()
    {
        if (dicePool == null) return;

        List<Transform> availableCells = new List<Transform>();
        foreach (var cell in gridCells)
        {
            if (!occupiedCells.Contains(cell))
                availableCells.Add(cell);
        }

        if (availableCells.Count == 0) return;

        Transform chosenCell = availableCells[Random.Range(0, availableCells.Count)];
        DiceData randomDiceData = dicePool.GetRandomDice();
        if (randomDiceData == null) return;

        GameObject dice = Instantiate(randomDiceData.prefab, chosenCell.position, Quaternion.identity);
        dice.transform.SetParent(chosenCell);
        occupiedCells.Add(chosenCell);

        DiceDrag drag = dice.GetComponent<DiceDrag>();
        if (drag != null)
        {
            drag.SetOriginalPosition(chosenCell.position);
            drag.SetParentCell(chosenCell);
        }

        Dice diceScript = dice.GetComponent<Dice>();
        if (diceScript != null)
        {
            diceScript.diceData = randomDiceData; // Assign DiceData
        }
    }

    public Dice TrySpawnSpecificDice(DiceData data)
    {
        if (data == null) return null;

        List<Transform> availableCells = new List<Transform>();
        foreach (var cell in gridCells)
        {
            if (!occupiedCells.Contains(cell))
                availableCells.Add(cell);
        }

        if (availableCells.Count == 0)
        {
            return null;
        }

        Transform chosenCell = availableCells[Random.Range(0, availableCells.Count)];
        GameObject dice = Instantiate(data.prefab, chosenCell.position, Quaternion.identity);
        dice.transform.SetParent(chosenCell);
        occupiedCells.Add(chosenCell);

        DiceDrag drag = dice.GetComponent<DiceDrag>();
        if (drag != null)
        {
            drag.SetOriginalPosition(chosenCell.position);
            drag.SetParentCell(chosenCell);
        }

        Dice diceScript = dice.GetComponent<Dice>();
        if (diceScript != null)
        {
            diceScript.diceData = data; // Assign DiceData
        }

        return diceScript;
    }

    public Dice SpawnDiceAt(DiceData data, Transform cell)
    {
        if (data == null || cell == null) return null;

        if (occupiedCells.Contains(cell))
        {
            return null;
        }

        GameObject dice = Instantiate(data.prefab, cell.position, Quaternion.identity);
        dice.transform.SetParent(cell);
        occupiedCells.Add(cell);

        DiceDrag drag = dice.GetComponent<DiceDrag>();
        if (drag != null)
        {
            drag.SetOriginalPosition(cell.position);
            drag.SetParentCell(cell);
        }

        Dice diceScript = dice.GetComponent<Dice>();
        if (diceScript != null)
        {
            diceScript.diceData = data;
        }

        return diceScript;
    }

    public void ReleaseCell(Transform cell)
    {
        occupiedCells.Remove(cell);
    }

    public bool IsCellOccupied(Transform cell)
    {
        return occupiedCells.Contains(cell);
    }

    public void OccupyCell(Transform cell)
    {
        occupiedCells.Add(cell);
    }

    public Transform GetNearestFreeCell(Vector3 pos)
    {
        Transform best = null;
        float minDist = float.MaxValue;

        foreach (var cell in gridCells)
        {
            float dist = Vector3.Distance(pos, cell.position);
            if (dist < minDist && !occupiedCells.Contains(cell))
            {
                minDist = dist;
                best = cell;
            }
        }

        return best;
    }

    /// <summary>
    /// Get nearest cell regardless of occupation status (for merging)
    /// </summary>
    public Transform GetNearestCell(Vector3 pos, float maxDistance = 1.0f)
    {
        Transform best = null;
        float minDist = float.MaxValue;

        foreach (var cell in gridCells)
        {
            float dist = Vector3.Distance(pos, cell.position);
            if (dist < maxDistance && dist < minDist)
            {
                minDist = dist;
                best = cell;
            }
        }

        return best;
    }
}
