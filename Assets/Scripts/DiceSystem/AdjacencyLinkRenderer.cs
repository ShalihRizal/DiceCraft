using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Adjacency tile/slot highlight renderer.
/// Replaces beam/line renderers with glowing tile/grid-cell highlights beneath adjacent dice
/// that share synergies (Anemo attack speed, Assassin crit, Fire burn, Ice frost) during the preparation phase.
/// Automatically hides during combat to preserve battle clarity.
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

    private class TileHighlight
    {
        public GameObject gameObject;
        public SpriteRenderer spriteRenderer;
        public Transform transform;
        public Color baseColor;
    }

    private readonly List<TileHighlight> activeHighlights = new List<TileHighlight>();
    private readonly List<TileHighlight> highlightPool = new List<TileHighlight>();
    private static Sprite s_TileFrameSprite;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
        EnsureTileFrameSprite();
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
        ClearAllHighlights();
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsCombatActive)
        {
            if (activeHighlights.Count > 0) ClearAllHighlights();
            return;
        }

        // Pulse the tile highlight borders (subtle breathing energy glow)
        float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 3.5f);
        for (int i = 0; i < activeHighlights.Count; i++)
        {
            var h = activeHighlights[i];
            if (h != null && h.gameObject.activeSelf)
            {
                Color c = h.baseColor;
                c.a = h.baseColor.a * pulse;
                h.spriteRenderer.color = c;
            }
        }

        // Periodically refresh highlights if dice configuration changes
        if (Time.frameCount % 12 == 0)
        {
            RefreshAdjacencyLinks();
        }
    }

    public void RefreshAdjacencyLinks()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsCombatActive)
        {
            ClearAllHighlights();
            return;
        }

        Dice[] allDice = FindObjectsByType<Dice>(FindObjectsInactive.Exclude);
        if (allDice == null || allDice.Length == 0)
        {
            ClearAllHighlights();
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

        Dictionary<Vector2Int, Color> highlightedCellCoords = new Dictionary<Vector2Int, Color>();

        // Check each pair of adjacent dice for synergies
        for (int i = 0; i < boardDice.Count; i++)
        {
            Dice diceA = boardDice[i];
            Vector3 posA = diceA.transform.position;
            Vector2Int coordA = new Vector2Int(Mathf.RoundToInt(posA.x * 10f), Mathf.RoundToInt(posA.y * 10f));

            for (int j = i + 1; j < boardDice.Count; j++)
            {
                Dice diceB = boardDice[j];
                Vector3 posB = diceB.transform.position;
                Vector2Int coordB = new Vector2Int(Mathf.RoundToInt(posB.x * 10f), Mathf.RoundToInt(posB.y * 10f));

                float dist = Vector2.Distance(posA, posB);
                if (dist <= 1.55f) // Adjacent neighbor distance
                {
                    if (HasSynergy(diceA, diceB, out Color synergyColor))
                    {
                        // Mark both cells for highlight
                        highlightedCellCoords[coordA] = BlendColor(highlightedCellCoords.GetValueOrDefault(coordA, Color.clear), synergyColor);
                        highlightedCellCoords[coordB] = BlendColor(highlightedCellCoords.GetValueOrDefault(coordB, Color.clear), synergyColor);
                    }
                }
            }
        }

        // Render highlights at cell positions
        int hlIndex = 0;
        foreach (var d in boardDice)
        {
            Vector3 pos = d.transform.position;
            Vector2Int coord = new Vector2Int(Mathf.RoundToInt(pos.x * 10f), Mathf.RoundToInt(pos.y * 10f));

            if (highlightedCellCoords.TryGetValue(coord, out Color color))
            {
                Vector3 cellPos = new Vector3(pos.x, pos.y, 0f);
                SetOrCreateHighlight(hlIndex++, cellPos, color);
            }
        }

        // Return unused highlights to pool
        for (int k = hlIndex; k < activeHighlights.Count; k++)
        {
            if (activeHighlights[k] != null)
            {
                activeHighlights[k].gameObject.SetActive(false);
                highlightPool.Add(activeHighlights[k]);
            }
        }
        if (hlIndex < activeHighlights.Count)
        {
            activeHighlights.RemoveRange(hlIndex, activeHighlights.Count - hlIndex);
        }
    }

    private Color BlendColor(Color existing, Color newColor)
    {
        if (existing == Color.clear) return newColor;
        return Color.Lerp(existing, newColor, 0.5f);
    }

    private void SetOrCreateHighlight(int index, Vector3 position, Color color)
    {
        TileHighlight hl;
        if (index < activeHighlights.Count)
        {
            hl = activeHighlights[index];
        }
        else if (highlightPool.Count > 0)
        {
            hl = highlightPool[highlightPool.Count - 1];
            highlightPool.RemoveAt(highlightPool.Count - 1);
            activeHighlights.Add(hl);
        }
        else
        {
            hl = CreateNewHighlight();
            activeHighlights.Add(hl);
        }

        hl.gameObject.SetActive(true);
        hl.transform.position = position;
        hl.baseColor = color;
        hl.spriteRenderer.color = color;
    }

    private TileHighlight CreateNewHighlight()
    {
        GameObject go = new GameObject("TileSynergyHighlight", typeof(SpriteRenderer));
        go.transform.SetParent(transform, false);
        go.transform.localScale = new Vector3(1.12f, 1.12f, 1f);

        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = s_TileFrameSprite;
        sr.sortingLayerName = "Default";
        sr.sortingOrder = 1; // Just above the grid cell (0), beneath the die (2+)

        return new TileHighlight
        {
            gameObject = go,
            spriteRenderer = sr,
            transform = go.transform,
            baseColor = Color.white
        };
    }

    private void ClearAllHighlights()
    {
        for (int i = 0; i < activeHighlights.Count; i++)
        {
            if (activeHighlights[i] != null)
            {
                activeHighlights[i].gameObject.SetActive(false);
                highlightPool.Add(activeHighlights[i]);
            }
        }
        activeHighlights.Clear();
    }

    private void HandleCombatStarted()
    {
        ClearAllHighlights();
    }

    private void HandlePreparationPhaseStarted()
    {
        RefreshAdjacencyLinks();
    }

    private void HandleDiceChanged(Dice a, Dice b)
    {
        RefreshAdjacencyLinks();
    }

    private bool HasSynergy(Dice a, Dice b, out Color linkColor)
    {
        linkColor = Color.clear;
        if (a == null || b == null || a.diceData == null || b.diceData == null) return false;

        var passA = a.diceData.passive;
        var passB = b.diceData.passive;

        // 1. Anemo (Attack Speed Synergy -> Glowing Cyan/Teal)
        if (passA is AnemoPassive || passB is AnemoPassive)
        {
            linkColor = new Color(0.18f, 0.90f, 0.85f, 0.80f);
            return true;
        }

        // 2. Assassin (Crit Chance Synergy -> Crimson/Magenta)
        if (passA is AssassinPassive || passB is AssassinPassive)
        {
            linkColor = new Color(0.95f, 0.22f, 0.55f, 0.80f);
            return true;
        }

        // 3. Fire synergy (Warm Flame Amber)
        if (passA is FirePassive && passB is FirePassive)
        {
            linkColor = new Color(1f, 0.60f, 0.15f, 0.80f);
            return true;
        }

        // 4. Ice / Shield synergy (Frost Blue)
        if (passA is IcePassive && passB is IcePassive)
        {
            linkColor = new Color(0.35f, 0.78f, 1f, 0.80f);
            return true;
        }

        // 5. Electric / Poison synergies
        if (passA is ElectroPassive && passB is ElectroPassive)
        {
            linkColor = new Color(1f, 0.90f, 0.25f, 0.80f);
            return true;
        }

        if (passA is PoisonPassive && passB is PoisonPassive)
        {
            linkColor = new Color(0.30f, 0.95f, 0.35f, 0.80f);
            return true;
        }

        return false;
    }

    private static void EnsureTileFrameSprite()
    {
        if (s_TileFrameSprite != null) return;

        // Generate a crisp glowing rounded frame border for the tile
        int size = 64;
        int border = 7;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool isBorder = x < border || x >= size - border || y < border || y >= size - border;
                if (isBorder)
                {
                    // Soft falloff from border edge
                    float distToOuterEdge = Mathf.Min(x, Mathf.Min(size - 1 - x, Mathf.Min(y, size - 1 - y)));
                    float alpha = Mathf.Clamp01(distToOuterEdge / 2.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Max(alpha, 0.5f)));
                }
                else
                {
                    // Subtle translucent interior fill
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.08f));
                }
            }
        }
        tex.Apply();

        s_TileFrameSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
    }
}
