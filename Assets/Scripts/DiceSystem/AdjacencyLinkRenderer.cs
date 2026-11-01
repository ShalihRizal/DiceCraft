using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The Bazaar-style adjacency connection renderer.
/// Renders subtle glowing energy link beams between adjacent dice that provide or receive
/// neighbor passives (e.g. Anemo attack speed, Assassin crit chance, Fire synergy) during the preparation phase.
/// Automatically hides during combat to preserve visual clarity.
/// </summary>
public class AdjacencyLinkRenderer : MonoBehaviour
{
    private static AdjacencyLinkRenderer _instance;
    public static AdjacencyLinkRenderer Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<AdjacencyLinkRenderer>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("AdjacencyLinkRenderer");
                    _instance = go.AddComponent<AdjacencyLinkRenderer>();
                }
            }
            return _instance;
        }
    }

    private readonly List<LineRenderer> activeLines = new List<LineRenderer>();
    private readonly List<LineRenderer> linePool = new List<LineRenderer>();
    private Material lineMaterial;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
        InitializeMaterial();
    }

    private void InitializeMaterial()
    {
        if (lineMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            lineMaterial = new Material(shader != null ? shader : Shader.Find("Hidden/InternalErrorShader"));
        }
    }

    private void OnEnable()
    {
        GameEvents.OnCombatStarted += HandleCombatStarted;
        GameEvents.OnPreparationPhaseStarted += HandlePreparationPhaseStarted;
        GameEvents.OnDiceMerged += HandleDiceChanged;
    }

    private void OnDisable()
    {
        GameEvents.OnCombatStarted -= HandleCombatStarted;
        GameEvents.OnPreparationPhaseStarted -= HandlePreparationPhaseStarted;
        GameEvents.OnDiceMerged -= HandleDiceChanged;
        ClearAllLines();
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsCombatActive)
        {
            if (activeLines.Count > 0) ClearAllLines();
            return;
        }

        // Pulse the line widths subtly (The Bazaar style breathing glow)
        float pulseWidth = 0.05f + 0.015f * Mathf.Sin(Time.time * 3.5f);
        for (int i = 0; i < activeLines.Count; i++)
        {
            if (activeLines[i] != null && activeLines[i].gameObject.activeSelf)
            {
                activeLines[i].startWidth = pulseWidth;
                activeLines[i].endWidth = pulseWidth;
            }
        }

        // Periodically refresh links if dice count changes or moves
        if (Time.frameCount % 10 == 0)
        {
            RefreshAdjacencyLinks();
        }
    }

    public void RefreshAdjacencyLinks()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsCombatActive)
        {
            ClearAllLines();
            return;
        }

        Dice[] allDice = FindObjectsByType<Dice>(FindObjectsInactive.Exclude);
        if (allDice == null || allDice.Length < 2)
        {
            ClearAllLines();
            return;
        }

        List<Dice> boardDice = new List<Dice>();
        foreach (var d in allDice)
        {
            if (d != null && d.gameObject.activeInHierarchy && d.diceData != null)
            {
                boardDice.Add(d);
            }
        }

        HashSet<(int, int)> linkedPairs = new HashSet<(int, int)>();
        int lineIndex = 0;

        for (int i = 0; i < boardDice.Count; i++)
        {
            Dice diceA = boardDice[i];
            Vector3 posA = diceA.transform.position;

            for (int j = i + 1; j < boardDice.Count; j++)
            {
                Dice diceB = boardDice[j];
                Vector3 posB = diceB.transform.position;

                float dist = Vector2.Distance(posA, posB);
                if (dist <= 1.55f) // Adjacent neighbor distance
                {
                    Color linkColor;
                    if (HasSynergy(diceA, diceB, out linkColor))
                    {
                        var key = (diceA.GetHashCode(), diceB.GetHashCode());
                        if (!linkedPairs.Contains(key))
                        {
                            linkedPairs.Add(key);
                            DrawOrUpdateLine(lineIndex++, posA, posB, linkColor);
                        }
                    }
                }
            }
        }

        // Return unused lines to pool
        for (int k = lineIndex; k < activeLines.Count; k++)
        {
            if (activeLines[k] != null)
            {
                activeLines[k].gameObject.SetActive(false);
                linePool.Add(activeLines[k]);
            }
        }
        if (lineIndex < activeLines.Count)
        {
            activeLines.RemoveRange(lineIndex, activeLines.Count - lineIndex);
        }
    }

    private bool HasSynergy(Dice a, Dice b, out Color linkColor)
    {
        linkColor = Color.clear;
        if (a == null || b == null || a.diceData == null || b.diceData == null) return false;

        var passA = a.diceData.passive;
        var passB = b.diceData.passive;

        // 1. Anemo (Attack Speed Beam -> Cyan/Teal)
        if (passA is AnemoPassive || passB is AnemoPassive)
        {
            linkColor = new Color(0.25f, 0.95f, 0.85f, 0.85f);
            return true;
        }

        // 2. Assassin (Crit Chance Beam -> Crimson/Magenta)
        if (passA is AssassinPassive || passB is AssassinPassive)
        {
            linkColor = new Color(0.95f, 0.25f, 0.55f, 0.85f);
            return true;
        }

        // 3. Fire synergy (Warm Flame Gold)
        if (passA is FirePassive && passB is FirePassive)
        {
            linkColor = new Color(1f, 0.65f, 0.20f, 0.85f);
            return true;
        }

        // 4. Ice / Shield synergy (Frost Blue)
        if (passA is IcePassive && passB is IcePassive)
        {
            linkColor = new Color(0.40f, 0.80f, 1f, 0.85f);
            return true;
        }

        // 5. Poison synergy (Toxic Emerald)
        if (passA is PoisonPassive && passB is PoisonPassive)
        {
            linkColor = new Color(0.35f, 0.95f, 0.40f, 0.85f);
            return true;
        }

        // 6. Generic neighbor passive
        if (passA != null && passA.GetAffectedNeighbors(a).Contains(b))
        {
            linkColor = new Color(0.55f, 0.75f, 1f, 0.75f);
            return true;
        }
        if (passB != null && passB.GetAffectedNeighbors(b).Contains(a))
        {
            linkColor = new Color(0.55f, 0.75f, 1f, 0.75f);
            return true;
        }

        return false;
    }

    private void DrawOrUpdateLine(int index, Vector3 start, Vector3 end, Color color)
    {
        LineRenderer lr;
        if (index < activeLines.Count)
        {
            lr = activeLines[index];
        }
        else if (linePool.Count > 0)
        {
            lr = linePool[linePool.Count - 1];
            linePool.RemoveAt(linePool.Count - 1);
            activeLines.Add(lr);
        }
        else
        {
            GameObject go = new GameObject($"AdjacencyLine_{activeLines.Count}", typeof(LineRenderer));
            go.transform.SetParent(transform, false);
            lr = go.GetComponent<LineRenderer>();
            lr.sharedMaterial = lineMaterial;
            lr.sortingLayerName = "Default";
            lr.sortingOrder = 1; // Under dice (dice are order 2-5)
            lr.positionCount = 2;
            lr.useWorldSpace = true;
            activeLines.Add(lr);
        }

        lr.gameObject.SetActive(true);
        lr.SetPosition(0, new Vector3(start.x, start.y, -0.05f));
        lr.SetPosition(1, new Vector3(end.x, end.y, -0.05f));
        lr.startColor = color;
        lr.endColor = color;
        lr.startWidth = 0.05f;
        lr.endWidth = 0.05f;
    }

    private void ClearAllLines()
    {
        for (int i = 0; i < activeLines.Count; i++)
        {
            if (activeLines[i] != null)
            {
                activeLines[i].gameObject.SetActive(false);
                linePool.Add(activeLines[i]);
            }
        }
        activeLines.Clear();
    }

    private void HandleCombatStarted()
    {
        ClearAllLines();
    }

    private void HandlePreparationPhaseStarted()
    {
        RefreshAdjacencyLinks();
    }

    private void HandleDiceChanged(Dice a, Dice b)
    {
        RefreshAdjacencyLinks();
    }
}
