using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MapManager : MonoBehaviour
{
    public static MapManager Instance { get; private set; }

    [Header("References")]
    public MapGenerator mapGenerator;
    public MapConfig mapConfig;

    [Header("State")]
    [System.NonSerialized]
    public List<List<MapNode>> currentMap;
    public MapNode currentNode;
    public int currentLayerIndex = 0;
    
    public int currentPlane = 1;
    public const int MaxPlanes = 3;

    private GameObject activeModalObj;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        if (currentMap == null || currentMap.Count == 0)
        {
            StartNewRun();
        }
    }

    public void ResetMap()
    {
        currentPlane = 1;
        currentLayerIndex = 0;
        currentNode = null;
        currentMap = null;
        CloseActiveModal();
    }

    public void StartNewRun()
    {
        CloseActiveModal();

        if (mapGenerator == null)
        {
            mapGenerator = GetComponent<MapGenerator>();
            if (mapGenerator == null)
                mapGenerator = FindAnyObjectByType<MapGenerator>();
        }

        if (mapGenerator == null)
        {
            Debug.LogError("MapGenerator not found on MapManager!");
            return;
        }

        currentMap = mapGenerator.GenerateMap(currentPlane);
        currentLayerIndex = 0;
        currentNode = null;
        
        if (currentMap != null && currentMap.Count > 0)
        {
            foreach (var node in currentMap[0])
            {
                node.isAvailable = true;
                node.isLocked = false;
            }
        }
        
        GameEvents.RaiseMapGenerated();
        
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ShowMap();
        }
    }

    public void SelectNode(MapNode node)
    {
        if (node == null || node.isLocked || !node.isAvailable) return;

        AudioManager.Play(SFXType.ButtonClick);
        currentNode = node;
        currentLayerIndex = node.layerIndex;
        node.isCompleted = true;

        if (currentMap != null && node.layerIndex < currentMap.Count)
        {
            foreach (var n in currentMap[node.layerIndex])
            {
                n.isAvailable = false;
            }
        }
        
        if (currentMap != null && node.layerIndex > 0 && (node.layerIndex - 1) < currentMap.Count)
        {
            foreach (var n in currentMap[node.layerIndex - 1])
            {
                n.isAvailable = false;
            }
        }

        if (currentMap != null && node.outgoingConnections != null)
        {
            foreach (var connection in node.outgoingConnections)
            {
                if (connection.targetLayer < currentMap.Count)
                {
                    var targetLayer = currentMap[connection.targetLayer];
                    if (connection.targetIndex < targetLayer.Count)
                    {
                        MapNode nextNode = targetLayer[connection.targetIndex];
                        nextNode.isLocked = false;
                        nextNode.isAvailable = true;
                    }
                }
            }
        }

        LoadNodeScene(node.nodeType);
    }

    private void HideMapUI()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.IsMapActive = false;
            GameManager.Instance.IsCombatActive = false;
        }
        MapUI mapUI = FindAnyObjectByType<MapUI>(FindObjectsInactive.Include);
        if (mapUI != null) mapUI.Hide();
    }

    private void LoadNodeScene(NodeType type)
    {
        switch (type)
        {
            case NodeType.Combat:
            case NodeType.Elite:
            case NodeType.Boss:
                if (GameManager.Instance != null)
                    GameManager.Instance.StartPreparationPhase();
                break;

            case NodeType.Shop:
                if (ShopManager.Instance != null)
                {
                    HideMapUI();
                    ShopManager.Instance.ShowShop();
                }
                else
                {
                    CompleteCurrentNode();
                }
                break;

            case NodeType.Reward:
                if (RewardManager.Instance != null)
                {
                    HideMapUI();
                    RewardManager.Instance.GenerateRewards(RewardManager.RewardType.Relic);
                }
                else
                {
                    CompleteCurrentNode();
                }
                break;

            case NodeType.Campfire:
                HideMapUI();
                ShowCampfireModal();
                break;

            case NodeType.Event:
                HideMapUI();
                ShowEventModal();
                break;
        }
    }

    public void CompleteCurrentNode()
    {
        CloseActiveModal();

        MetaProgressionManager.Instance?.NotifyNodeCleared(currentPlane);

        if (DifficultyManager.Instance != null)
        {
            DifficultyManager.Instance.OnNodeCompleted();
        }
        
        if (currentNode != null && currentNode.nodeType == NodeType.Boss)
        {
            OnBossCompleted();
        }
        else if (GameManager.Instance != null)
        {
            GameManager.Instance.ShowMap();
        }
    }
    
    private void OnBossCompleted()
    {
        MetaProgressionManager.Instance?.NotifyPlaneCleared(currentPlane);

        if (currentPlane < MaxPlanes)
        {
            currentPlane++;
            StartNewRun(); 
        }
        else
        {
            HideMapUI();
            ShowVictoryModal();
        }
    }

    private Canvas FindMainCanvas()
    {
        MapUI mapUI = FindAnyObjectByType<MapUI>(FindObjectsInactive.Include);
        if (mapUI != null)
        {
            Canvas c = mapUI.GetComponentInParent<Canvas>();
            if (c != null) return c;
        }
        return FindAnyObjectByType<Canvas>();
    }

    private void CloseActiveModal()
    {
        if (activeModalObj != null)
        {
            Destroy(activeModalObj);
            activeModalObj = null;
        }
    }

    private bool UpgradeRandomPlayerDice()
    {
        Dice[] boardDice = FindObjectsByType<Dice>();
        List<Dice> upgradeable = new List<Dice>();
        foreach (var d in boardDice)
        {
            if (d != null && d.runtimeStats != null && d.diceData != null && d.runtimeStats.upgradeLevel < d.diceData.maxUpgradeLevel)
            {
                upgradeable.Add(d);
            }
        }

        if (upgradeable.Count > 0)
        {
            Dice chosen = upgradeable[Random.Range(0, upgradeable.Count)];
            chosen.runtimeStats.upgradeLevel++;
            chosen.UpdateVisuals();
            chosen.PlayUpgradeCelebration();
            MetaProgressionManager.Instance?.NotifyDiceUpgradedToLevel(chosen.runtimeStats.upgradeLevel);
            AudioManager.Play(SFXType.DiceMerge);
            return true;
        }
        return false;
    }

    // =========================================================
    // CAMPFIRE MODAL + INTERACTIVE FORGE DICE PICKER
    // =========================================================
    private void ShowCampfireModal()
    {
        CloseActiveModal();
        Canvas canvas = FindMainCanvas();
        if (canvas == null)
        {
            CompleteCurrentNode();
            return;
        }

        PlayerHealth ph = PlayerHealth.Instance != null ? PlayerHealth.Instance : FindAnyObjectByType<PlayerHealth>();
        int healAmt = ph != null ? Mathf.Max(15, Mathf.RoundToInt(ph.maxHealth * 0.35f)) : 35;

        activeModalObj = CreateModalCard(
            canvas.transform,
            "CAMPFIRE REST SITE",
            new Color(1f, 0.65f, 0.2f, 1f),
            "The warm embers crackle softly. Rest your wounds by the fire, or choose any dice from your Board or Bag to temper at the Forge.",
            $"Rest by the Fire (Heal +{healAmt} HP)",
            new Color(0.18f, 0.65f, 0.35f, 1f),
            () =>
            {
                AudioManager.Play(SFXType.ButtonClick);
                if (ph != null) ph.Heal(healAmt);
                CompleteCurrentNode();
            },
            "Forge Dice (Choose a Dice +1 Pip)",
            new Color(0.22f, 0.52f, 0.88f, 1f),
            () =>
            {
                AudioManager.Play(SFXType.ButtonClick);
                ShowCampfireForgePickerModal();
            }
        );
    }

    private struct ForgeCandidate
    {
        public Dice boardDice;
        public RuntimeDiceData inventoryDice;
        public DiceData data;
        public int currentLevel;
        public bool isBoard;
    }

    private void ShowCampfireForgePickerModal()
    {
        CloseActiveModal();
        Canvas canvas = FindMainCanvas();
        if (canvas == null)
        {
            CompleteCurrentNode();
            return;
        }

        List<ForgeCandidate> candidates = new List<ForgeCandidate>();
        Dice[] boardDice = FindObjectsByType<Dice>();
        foreach (var d in boardDice)
        {
            if (d != null && d.diceData != null && d.runtimeStats != null && d.runtimeStats.upgradeLevel < d.diceData.maxUpgradeLevel)
            {
                candidates.Add(new ForgeCandidate
                {
                    boardDice = d,
                    data = d.diceData,
                    currentLevel = d.runtimeStats.upgradeLevel,
                    isBoard = true
                });
            }
        }

        if (InventoryManager.Instance != null && InventoryManager.Instance.inventoryDice != null)
        {
            foreach (var invD in InventoryManager.Instance.inventoryDice)
            {
                if (invD != null && invD.baseData != null && invD.upgradeLevel < invD.baseData.maxUpgradeLevel)
                {
                    candidates.Add(new ForgeCandidate
                    {
                        inventoryDice = invD,
                        data = invD.baseData,
                        currentLevel = invD.upgradeLevel,
                        isBoard = false
                    });
                }
            }
        }

        if (candidates.Count == 0)
        {
            activeModalObj = CreateModalCard(
                canvas.transform,
                "CAMPFIRE FORGE",
                new Color(1f, 0.78f, 0.25f, 1f),
                "All of your dice are already at MAX Tier (6 Pips), or you have no upgradeable dice! You may salvage +45 Gold from the forge instead.",
                "Salvage Forge Ingots (+45 Gold)",
                new Color(0.78f, 0.58f, 0.18f, 1f),
                () =>
                {
                    AudioManager.Play(SFXType.ButtonClick);
                    PlayerCurrency.Instance?.AddGold(45);
                    CompleteCurrentNode();
                },
                "Back to Campfire",
                new Color(0.28f, 0.36f, 0.50f, 1f),
                () =>
                {
                    AudioManager.Play(SFXType.ButtonClick);
                    ShowCampfireModal();
                }
            );
            return;
        }

        GameObject root = new GameObject("CampfireForgeModal", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(canvas.transform, false);
        root.transform.SetAsLastSibling();
        activeModalObj = root;

        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        root.GetComponent<Image>().color = new Color(0.03f, 0.05f, 0.09f, 0.88f);

        GameObject card = new GameObject("ForgeCard", typeof(RectTransform), typeof(Image), typeof(Outline));
        card.transform.SetParent(root.transform, false);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(680f, 470f);
        card.GetComponent<Image>().color = new Color(0.11f, 0.15f, 0.23f, 0.99f);

        Outline cardOutline = card.GetComponent<Outline>();
        cardOutline.effectColor = new Color(1f, 0.72f, 0.24f, 0.95f);
        cardOutline.effectDistance = new Vector2(2.5f, -2.5f);

        // Header
        GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleObj.transform.SetParent(card.transform, false);
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -18f);
        titleRect.sizeDelta = new Vector2(-40f, 38f);

        TextMeshProUGUI titleTmp = titleObj.GetComponent<TextMeshProUGUI>();
        titleTmp.text = "CAMPFIRE FORGE - SELECT A DICE TO UPGRADE (+1 PIP)";
        titleTmp.fontSize = 21f;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.color = new Color(1f, 0.80f, 0.28f, 1f);
        titleTmp.alignment = TextAlignmentOptions.Center;

        // Grid Container
        GameObject gridObj = new GameObject("DiceGrid", typeof(RectTransform), typeof(GridLayoutGroup));
        gridObj.transform.SetParent(card.transform, false);
        RectTransform gridRect = gridObj.GetComponent<RectTransform>();
        gridRect.anchorMin = new Vector2(0f, 0f);
        gridRect.anchorMax = new Vector2(1f, 1f);
        gridRect.offsetMin = new Vector2(24f, 72f);
        gridRect.offsetMax = new Vector2(-24f, -66f);

        GridLayoutGroup glg = gridObj.GetComponent<GridLayoutGroup>();
        glg.cellSize = new Vector2(200f, 72f);
        glg.spacing = new Vector2(14f, 10f);
        glg.childAlignment = TextAnchor.UpperCenter;
        glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = 3;

        int maxShown = Mathf.Min(candidates.Count, 12);
        for (int i = 0; i < maxShown; i++)
        {
            ForgeCandidate cand = candidates[i];
            CreateForgeDiceOptionButton(gridObj.transform, cand);
        }

        // Back Button
        CreateModalButton(card.transform, "Back to Campfire", new Color(0.28f, 0.36f, 0.50f, 1f), new Vector2(0f, 16f), () =>
        {
            AudioManager.Play(SFXType.ButtonClick);
            ShowCampfireModal();
        });
    }

    private void CreateForgeDiceOptionButton(Transform parent, ForgeCandidate cand)
    {
        GameObject btnGO = new GameObject($"ForgeOpt_{cand.data.diceName}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        btnGO.transform.SetParent(parent, false);

        Image bg = btnGO.GetComponent<Image>();
        bg.color = new Color(0.16f, 0.22f, 0.34f, 0.98f);

        Outline ol = btnGO.GetComponent<Outline>();
        ol.effectColor = new Color(0.35f, 0.65f, 0.95f, 0.85f);
        ol.effectDistance = new Vector2(1.5f, -1.5f);

        // Dice Icon
        GameObject iconGO = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconGO.transform.SetParent(btnGO.transform, false);
        RectTransform iconRect = iconGO.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(10f, 0f);
        iconRect.sizeDelta = new Vector2(48f, 48f);

        Image iconImg = iconGO.GetComponent<Image>();
        iconImg.sprite = DiceVFXManager.GetDiceSprite(cand.data, cand.currentLevel);
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        // Label
        GameObject txtGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGO.transform.SetParent(btnGO.transform, false);
        RectTransform txtRect = txtGO.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = new Vector2(64f, 6f);
        txtRect.offsetMax = new Vector2(-8f, -6f);

        int curPips = cand.currentLevel + 1;
        int nextPips = curPips + 1;
        string locBadge = cand.isBoard ? "<color=#88D8FF>[Board]</color>" : "<color=#FFD580>[Bag]</color>";
        string nextLabel = nextPips >= 6 ? "6 Pips [MAX]" : $"{nextPips} Pips";

        TextMeshProUGUI tmp = txtGO.GetComponent<TextMeshProUGUI>();
        tmp.text = $"<b>{cand.data.diceName}</b> <size=11>{locBadge}</size>\n<size=12.5><color=#CCCCCC>{curPips} Pips</color> -> <color=#4DFF88><b>{nextLabel}</b></color></size>";
        tmp.fontSize = 13.5f;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.raycastTarget = false;

        btnGO.GetComponent<Button>().onClick.AddListener(() =>
        {
            int newLevel = cand.currentLevel + 1;
            if (cand.isBoard && cand.boardDice != null && cand.boardDice.runtimeStats != null)
            {
                cand.boardDice.runtimeStats.upgradeLevel = newLevel;
                cand.boardDice.UpdateVisuals();
                cand.boardDice.PlayUpgradeCelebration();
                DiceVFXManager.Instance?.PlayUpgradeVFX(cand.boardDice.transform.position, cand.data, newLevel);

                foreach (var neighbor in cand.boardDice.GetNeighbors())
                {
                    neighbor.diceData?.passive?.OnNeighborSpawn(neighbor, cand.boardDice);
                }
            }
            else if (!cand.isBoard && cand.inventoryDice != null)
            {
                cand.inventoryDice.upgradeLevel = newLevel;
                if (InventoryManager.Instance != null && InventoryManager.Instance.inventoryUI != null)
                {
                    InventoryManager.Instance.inventoryUI.UpdateUI();
                }
            }

            MetaProgressionManager.Instance?.NotifyDiceUpgradedToLevel(newLevel);
            AudioManager.Play(SFXType.DiceMerge);
            CompleteCurrentNode();
        });
    }

    // =========================================================
    // EVENTS & VICTORY MODALS
    // =========================================================
    private void ShowEventModal()
    {
        CloseActiveModal();
        Canvas canvas = FindMainCanvas();
        if (canvas == null)
        {
            CompleteCurrentNode();
            return;
        }

        PlayerHealth ph = PlayerHealth.Instance != null ? PlayerHealth.Instance : FindAnyObjectByType<PlayerHealth>();
        int eventRoll = Random.Range(0, 4);

        switch (eventRoll)
        {
            case 0:
                activeModalObj = CreateModalCard(
                    canvas.transform,
                    "SHRINE OF CRIMSON FATE",
                    new Color(0.95f, 0.35f, 0.45f, 1f),
                    "An ancient obsidian altar hums with forgotten power. A crimson inscription offers an artifact in exchange for vitality.",
                    "Offer Vitality (-15 HP -> Gain Random Relic)",
                    new Color(0.75f, 0.22f, 0.32f, 1f),
                    () =>
                    {
                        AudioManager.Play(SFXType.ButtonClick);
                        if (ph != null && ph.currentHealth > 15f)
                        {
                            ph.TakeDamage(15f);
                        }
                        List<RelicData> relics = ContentExpansionManager.Instance != null
                            ? ContentExpansionManager.Instance.GetCombinedRelicPool()
                            : new List<RelicData>(Resources.LoadAll<RelicData>("Relics"));
                        relics.RemoveAll(r => r == null);
                        if (relics.Count > 0 && RelicManager.Instance != null)
                        {
                            RelicData r = relics[Random.Range(0, relics.Count)];
                            RelicManager.Instance.AddRelic(r);
                        }
                        CompleteCurrentNode();
                    },
                    "Pray Quietly (Heal +12 HP)",
                    new Color(0.22f, 0.58f, 0.42f, 1f),
                    () =>
                    {
                        AudioManager.Play(SFXType.ButtonClick);
                        if (ph != null) ph.Heal(12f);
                        CompleteCurrentNode();
                    }
                );
                break;

            case 1:
                activeModalObj = CreateModalCard(
                    canvas.transform,
                    "THE MASKED GAMBLER",
                    new Color(0.75f, 0.45f, 1f, 1f),
                    "A cloaked figure rattles a golden cup along the path. \"Care to test your luck, traveller? One toss of the cup!\"",
                    "Accept Wager (-40g -> Spawn Random Dice)",
                    new Color(0.55f, 0.28f, 0.85f, 1f),
                    () =>
                    {
                        AudioManager.Play(SFXType.ButtonClick);
                        if (PlayerCurrency.Instance != null && PlayerCurrency.Instance.SpendGold(40))
                        {
                            var spawner = FindAnyObjectByType<DiceSpawner>();
                            if (spawner != null && spawner.dicePool != null)
                            {
                                ContentExpansionManager.Instance?.EnsureAllContentRegistered();
                                DiceData d = spawner.dicePool.GetRandomDice();
                                if (d != null)
                                {
                                    if (spawner.TrySpawnSpecificDice(d) == null && InventoryManager.Instance != null)
                                        InventoryManager.Instance.AddDice(d);
                                }
                            }
                        }
                        else if (PlayerCurrency.Instance != null)
                        {
                            PlayerCurrency.Instance.AddGold(25);
                        }
                        CompleteCurrentNode();
                    },
                    "Decline Politely (Gain +30 Gold)",
                    new Color(0.25f, 0.55f, 0.78f, 1f),
                    () =>
                    {
                        AudioManager.Play(SFXType.ButtonClick);
                        PlayerCurrency.Instance?.AddGold(30);
                        CompleteCurrentNode();
                    }
                );
                break;

            case 2:
                activeModalObj = CreateModalCard(
                    canvas.transform,
                    "THE ALCHEMIST'S CRUCIBLE",
                    new Color(0.35f, 0.9f, 0.65f, 1f),
                    "You discover an abandoned arcane workshop still glowing with transmutation runes.",
                    "Channel Runes (Upgrade Random Dice +1 Pip)",
                    new Color(0.20f, 0.65f, 0.45f, 1f),
                    () =>
                    {
                        AudioManager.Play(SFXType.ButtonClick);
                        if (!UpgradeRandomPlayerDice())
                            PlayerCurrency.Instance?.AddGold(45);
                        CompleteCurrentNode();
                    },
                    "Salvage Gold Ingots (Gain +45 Gold)",
                    new Color(0.78f, 0.58f, 0.18f, 1f),
                    () =>
                    {
                        AudioManager.Play(SFXType.ButtonClick);
                        PlayerCurrency.Instance?.AddGold(45);
                        CompleteCurrentNode();
                    }
                );
                break;

            default:
                activeModalObj = CreateModalCard(
                    canvas.transform,
                    "FOUNTAIN OF CELESTIAL DEW",
                    new Color(0.35f, 0.82f, 1f, 1f),
                    "Crystal-clear starlight water cascades into a marble basin.",
                    "Drink Deep (+15 Max HP & Heal +15 HP)",
                    new Color(0.18f, 0.62f, 0.85f, 1f),
                    () =>
                    {
                        AudioManager.Play(SFXType.ButtonClick);
                        if (ph != null)
                        {
                            ph.IncreaseMaxHealth(15f);
                            ph.Heal(15f);
                        }
                        CompleteCurrentNode();
                    },
                    "Gather Sunken Coins (Gain +40 Gold)",
                    new Color(0.78f, 0.58f, 0.18f, 1f),
                    () =>
                    {
                        AudioManager.Play(SFXType.ButtonClick);
                        PlayerCurrency.Instance?.AddGold(40);
                        CompleteCurrentNode();
                    }
                );
                break;
        }
    }

    private void ShowVictoryModal()
    {
        CloseActiveModal();
        AudioManager.Play(SFXType.Victory, 0f);

        Canvas canvas = FindMainCanvas();
        if (canvas == null)
        {
            GameEvents.RaiseGameOver();
            return;
        }

        int shardsEarned = MetaProgressionManager.Instance != null
            ? MetaProgressionManager.Instance.AwardRunEndShards(true)
            : 0;
        int totalShards = MetaProgressionManager.Instance != null
            ? MetaProgressionManager.Instance.Data.soulShards
            : shardsEarned;
        int gold = PlayerCurrency.Instance != null ? PlayerCurrency.Instance.CurrentGold : 0;
        int relics = RelicManager.Instance != null ? RelicManager.Instance.collectedRelics.Count : 0;
        int kills = MetaProgressionManager.Instance != null ? MetaProgressionManager.Instance.RunKills : 0;

        activeModalObj = CreateModalCard(
            canvas.transform,
            "VICTORY! ALL PLANES CLEARED!",
            new Color(1f, 0.84f, 0.2f, 1f),
            $"You conquered all {MaxPlanes} Planes of DiceCraft!\n\n" +
            $"<color=#A8D8FF>Enemies Defeated:</color> <b>{kills}</b>   |   <color=#A8D8FF>Relics:</color> <b>{relics}</b>   |   <color=#A8D8FF>Gold:</color> <b>{gold}g</b>\n" +
            $"<size=21><color=#FFD700><b>Soul Shards Earned: +{shardsEarned}</b></color></size> <size=14><color=#88CCFF>(Total: {totalShards})</color></size>",
            "Play Again (New Run)",
            new Color(0.18f, 0.68f, 0.36f, 1f),
            () =>
            {
                AudioManager.Play(SFXType.ButtonClick);
                CloseActiveModal();
                if (GameManager.Instance != null)
                    GameManager.Instance.StartFreshRunImmediate();
            },
            "Main Menu & Workshop",
            new Color(0.28f, 0.36f, 0.52f, 1f),
            () =>
            {
                AudioManager.Play(SFXType.ButtonClick);
                CloseActiveModal();
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.ReloadToMainMenu();
                }
                else
                {
                    GameManager.ResetPersistentState();
                    UnityEngine.SceneManagement.SceneManager.LoadScene(
                        UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
                }
            }
        );
    }

    private GameObject CreateModalCard(
        Transform canvasTransform,
        string title,
        Color titleColor,
        string bodyText,
        string optionALabel,
        Color optionAColor,
        UnityEngine.Events.UnityAction onOptionA,
        string optionBLabel,
        Color optionBColor,
        UnityEngine.Events.UnityAction onOptionB)
    {
        GameObject root = new GameObject("MapEventModal", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(canvasTransform, false);
        root.transform.SetAsLastSibling();

        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        Image dimBg = root.GetComponent<Image>();
        dimBg.color = new Color(0.03f, 0.05f, 0.09f, 0.88f);

        GameObject card = new GameObject("Card", typeof(RectTransform), typeof(Image), typeof(Outline));
        card.transform.SetParent(root.transform, false);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(620f, 390f);

        Image cardImg = card.GetComponent<Image>();
        cardImg.color = new Color(0.11f, 0.15f, 0.22f, 0.99f);

        Outline cardOl = card.GetComponent<Outline>();
        cardOl.effectColor = new Color(titleColor.r, titleColor.g, titleColor.b, 0.85f);
        cardOl.effectDistance = new Vector2(2.5f, -2.5f);

        // Title
        GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleObj.transform.SetParent(card.transform, false);
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -24f);
        titleRect.sizeDelta = new Vector2(-40f, 44f);

        TextMeshProUGUI titleTmp = titleObj.GetComponent<TextMeshProUGUI>();
        titleTmp.text = title;
        titleTmp.fontSize = 28f;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.color = titleColor;
        titleTmp.alignment = TextAlignmentOptions.Center;

        // Body
        GameObject bodyObj = new GameObject("Body", typeof(RectTransform), typeof(TextMeshProUGUI));
        bodyObj.transform.SetParent(card.transform, false);
        RectTransform bodyRect = bodyObj.GetComponent<RectTransform>();
        bodyRect.anchorMin = new Vector2(0f, 0.36f);
        bodyRect.anchorMax = new Vector2(1f, 0.80f);
        bodyRect.offsetMin = new Vector2(36f, 0f);
        bodyRect.offsetMax = new Vector2(-36f, 0f);

        TextMeshProUGUI bodyTmp = bodyObj.GetComponent<TextMeshProUGUI>();
        bodyTmp.text = bodyText;
        bodyTmp.fontSize = 18.5f;
        bodyTmp.color = new Color(0.9f, 0.94f, 1f, 1f);
        bodyTmp.alignment = TextAlignmentOptions.Center;

        // Option A Button
        CreateModalButton(card.transform, optionALabel, optionAColor, new Vector2(0f, 82f), onOptionA);

        // Option B Button
        CreateModalButton(card.transform, optionBLabel, optionBColor, new Vector2(0f, 24f), onOptionB);

        return root;
    }

    private void CreateModalButton(Transform parent, string label, Color color, Vector2 anchoredPos, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject("ChoiceButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        btnObj.transform.SetParent(parent, false);
        RectTransform btnRect = btnObj.GetComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0.5f, 0f);
        btnRect.anchorMax = new Vector2(0.5f, 0f);
        btnRect.pivot = new Vector2(0.5f, 0f);
        btnRect.anchoredPosition = anchoredPos;
        btnRect.sizeDelta = new Vector2(480f, 46f);

        Image btnImg = btnObj.GetComponent<Image>();
        btnImg.color = color;

        Outline ol = btnObj.GetComponent<Outline>();
        ol.effectColor = new Color(0f, 0f, 0f, 0.6f);
        ol.effectDistance = new Vector2(2f, -2f);

        Button btn = btnObj.GetComponent<Button>();
        btn.onClick.AddListener(onClick);

        GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(btnObj.transform, false);
        RectTransform txtRect = txtObj.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = new Vector2(12f, 2f);
        txtRect.offsetMax = new Vector2(-12f, -2f);

        TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 18f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
    }
}
