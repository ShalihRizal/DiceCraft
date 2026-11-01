using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Modal user interface and controller for the run-based Procedural Skill Tree.
/// Provides a spacious, high-readability tiered visualization where players
/// drag SkillDice from their inventory or header tray to sockets to roll & amplify passive nodes.
/// </summary>
public class SkillTreeUI : MonoBehaviour
{
    private static SkillTreeUI _instance;
    public static SkillTreeUI Instance => _instance;

    private GameObject modalRoot;
    private RectTransform treeContainer;
    private RectTransform linesLayer;
    private RectTransform nodesLayer;
    private RectTransform inventoryDock;
    private TextMeshProUGUI diceCounterText;
    private GameObject hudButtonObj;
    private TextMeshProUGUI hudButtonText;
    private Image hudButtonImage;

    // Inventory Docking Cache
    private Transform originalInventoryParent;
    private Vector2 originalInventoryAnchoredPos;
    private Vector2 originalInventorySizeDelta;
    private Vector2 originalInventoryAnchorMin;
    private Vector2 originalInventoryAnchorMax;
    private Vector2 originalInventoryPivot;
    private int originalInventorySiblingIndex;
    private bool isInventoryDocked = false;

    private readonly List<SkillTreeNodeUI> nodeViews = new List<SkillTreeNodeUI>();
    private readonly List<GameObject> connectorLines = new List<GameObject>();

    public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        CreateHUDButtonIfMissing();
    }

    private void OnEnable()
    {
        ProceduralSkillTreeManager.OnSkillTreeChanged += RefreshUI;
        GameEvents.OnCombatStarted += HandleCombatStarted;
        GameEvents.OnCombatEnded += HandleCombatEnded;
        GameEvents.OnPreparationPhaseStarted += HandlePrepStarted;
    }

    private void OnDisable()
    {
        UndockInventory();
        ProceduralSkillTreeManager.OnSkillTreeChanged -= RefreshUI;
        GameEvents.OnCombatStarted -= HandleCombatStarted;
        GameEvents.OnCombatEnded -= HandleCombatEnded;
        GameEvents.OnPreparationPhaseStarted -= HandlePrepStarted;
    }

    private void OnDestroy()
    {
        UndockInventory();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.T))
        {
            ToggleSkillTree();
        }
        else if (Input.GetKeyDown(KeyCode.Escape) && IsOpen)
        {
            CloseSkillTree();
        }

        // Periodically refresh available SkillDice count in HUD button
        if (Time.frameCount % 20 == 0)
        {
            UpdateHUDButtonState();
        }
    }

    private void HandleCombatStarted()
    {
        if (IsOpen) CloseSkillTree();
        SetHUDButtonInteractive(false);
    }

    private void HandleCombatEnded()
    {
        SetHUDButtonInteractive(true);
        UpdateHUDButtonState();
    }

    private void HandlePrepStarted()
    {
        SetHUDButtonInteractive(true);
        UpdateHUDButtonState();
    }

    private void SetHUDButtonInteractive(bool interactive)
    {
        if (hudButtonObj != null)
        {
            Button btn = hudButtonObj.GetComponent<Button>();
            if (btn != null) btn.interactable = interactive;
            CanvasGroup cg = hudButtonObj.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = interactive ? 1f : 0.45f;
        }
    }

    private void CreateHUDButtonIfMissing()
    {
        if (hudButtonObj != null) return;

        Canvas canvas = FindMainCanvas();
        if (canvas == null) return;

        Transform existing = canvas.transform.Find("SkillTreeHUDButton");
        if (existing != null)
        {
            hudButtonObj = existing.gameObject;
            hudButtonText = hudButtonObj.GetComponentInChildren<TextMeshProUGUI>();
            hudButtonImage = hudButtonObj.GetComponent<Image>();
            return;
        }

        hudButtonObj = new GameObject("SkillTreeHUDButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline), typeof(CanvasGroup));
        hudButtonObj.transform.SetParent(canvas.transform, false);

        RectTransform rt = hudButtonObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(175f, -14f);
        rt.sizeDelta = new Vector2(150f, 32f);

        hudButtonImage = hudButtonObj.GetComponent<Image>();
        hudButtonImage.color = new Color(0.14f, 0.20f, 0.32f, 0.95f);

        Outline outline = hudButtonObj.GetComponent<Outline>();
        outline.effectColor = new Color(0.35f, 0.65f, 0.95f, 0.9f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        GameObject txtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGO.transform.SetParent(hudButtonObj.transform, false);
        RectTransform trt = txtGO.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        hudButtonText = txtGO.GetComponent<TextMeshProUGUI>();
        hudButtonText.fontSize = 12f;
        hudButtonText.fontStyle = FontStyles.Bold;
        hudButtonText.alignment = TextAlignmentOptions.Center;
        hudButtonText.color = Color.white;

        hudButtonObj.GetComponent<Button>().onClick.AddListener(() =>
        {
            AudioManager.Play(SFXType.ButtonClick);
            ToggleSkillTree();
        });

        UpdateHUDButtonState();
    }

    public void EnsureSkillTreeHUDButton()
    {
        CreateHUDButtonIfMissing();
    }

    private void UpdateHUDButtonState()
    {
        if (hudButtonText == null) return;

        int available = InventoryManager.Instance != null ? InventoryManager.Instance.GetTotalSkillDice() : 0;
        if (available > 0)
        {
            hudButtonText.text = $"SKILL TREE <color=#FFD700>[SD: {available}]</color>";
            if (hudButtonImage != null)
                hudButtonImage.color = new Color(0.18f, 0.28f, 0.45f, 0.98f);
        }
        else
        {
            hudButtonText.text = "SKILL TREE";
            if (hudButtonImage != null)
                hudButtonImage.color = new Color(0.12f, 0.16f, 0.24f, 0.92f);
        }
    }

    public void ToggleSkillTree()
    {
        if (IsOpen) CloseSkillTree();
        else OpenSkillTree();
    }

    public void OpenSkillTree()
    {
        Canvas canvas = FindMainCanvas();
        if (canvas == null) return;

        if (modalRoot == null)
        {
            BuildSkillTreeModal(canvas);
        }

        modalRoot.transform.SetAsLastSibling();
        modalRoot.SetActive(true);
        DockInventory();
        RefreshUI();
        TooltipManager.Instance?.HideTooltip();
    }

    public void CloseSkillTree()
    {
        UndockInventory();
        if (modalRoot != null)
        {
            modalRoot.SetActive(false);
        }
        TooltipManager.Instance?.HideTooltip();
        AudioManager.Play(SFXType.ButtonClick, 0f);
    }

    private void DockInventory()
    {
        if (isInventoryDocked) return;

        InventoryUI invUI = InventoryManager.Instance != null ? InventoryManager.Instance.inventoryUI : null;
        if (invUI == null)
        {
            invUI = FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
        }
        if (invUI == null) return;

        RectTransform invRect = invUI.GetComponent<RectTransform>();
        if (invRect == null || inventoryDock == null) return;

        // Cache original hierarchy & transforms
        originalInventoryParent = invRect.parent;
        originalInventoryAnchoredPos = invRect.anchoredPosition;
        originalInventorySizeDelta = invRect.sizeDelta;
        originalInventoryAnchorMin = invRect.anchorMin;
        originalInventoryAnchorMax = invRect.anchorMax;
        originalInventoryPivot = invRect.pivot;
        originalInventorySiblingIndex = invRect.GetSiblingIndex();

        // Reparent into satchel dock inside the modal
        invRect.SetParent(inventoryDock, false);
        invRect.anchorMin = new Vector2(0.5f, 0.5f);
        invRect.anchorMax = new Vector2(0.5f, 0.5f);
        invRect.pivot = new Vector2(0.5f, 0.5f);
        invRect.anchoredPosition = new Vector2(0f, 15f);
        invRect.sizeDelta = new Vector2(340f, 340f);
        invRect.localScale = Vector3.one * 1.25f;

        invUI.gameObject.SetActive(true);
        invUI.UpdateUI();
        isInventoryDocked = true;
    }

    private void UndockInventory()
    {
        if (!isInventoryDocked) return;

        InventoryUI invUI = InventoryManager.Instance != null ? InventoryManager.Instance.inventoryUI : null;
        if (invUI == null)
        {
            invUI = FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
        }

        if (invUI != null && originalInventoryParent != null)
        {
            RectTransform invRect = invUI.GetComponent<RectTransform>();
            if (invRect != null)
            {
                invRect.SetParent(originalInventoryParent, false);
                invRect.anchorMin = originalInventoryAnchorMin;
                invRect.anchorMax = originalInventoryAnchorMax;
                invRect.pivot = originalInventoryPivot;
                invRect.anchoredPosition = originalInventoryAnchoredPos;
                invRect.sizeDelta = originalInventorySizeDelta;
                invRect.localScale = Vector3.one;
                invRect.SetSiblingIndex(originalInventorySiblingIndex);
                invUI.UpdateUI();
            }
        }

        isInventoryDocked = false;
    }

    private void BuildSkillTreeModal(Canvas canvas)
    {
        // 1. Full-screen atmospheric modal backdrop that cleanly separates the UI and blocks all gameplay raycasts
        modalRoot = new GameObject("SkillTreeModal", typeof(RectTransform), typeof(Image));
        modalRoot.transform.SetParent(canvas.transform, false);
        modalRoot.transform.SetAsLastSibling();

        RectTransform rootRect = modalRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        Image bgImg = modalRoot.GetComponent<Image>();
        bgImg.color = new Color(0.03f, 0.05f, 0.09f, 0.94f); // Deep frosted dark veil
        bgImg.raycastTarget = true; // Blocks clicks and hovers to board dice and enemies!

        // 2. Master Unified Workbench Station (2360x1340, fills ~92% of 2560x1440 canvas)
        GameObject workbench = new GameObject("WorkbenchContainer", typeof(RectTransform), typeof(Image), typeof(Outline));
        workbench.transform.SetParent(modalRoot.transform, false);
        RectTransform wbRect = workbench.GetComponent<RectTransform>();
        wbRect.anchorMin = new Vector2(0.5f, 0.5f);
        wbRect.anchorMax = new Vector2(0.5f, 0.5f);
        wbRect.pivot = new Vector2(0.5f, 0.5f);
        wbRect.anchoredPosition = Vector2.zero;
        wbRect.sizeDelta = new Vector2(2360f, 1340f);

        Image wbImg = workbench.GetComponent<Image>();
        wbImg.color = new Color(0.06f, 0.08f, 0.13f, 0.98f);
        wbImg.raycastTarget = true;

        Outline wbOutline = workbench.GetComponent<Outline>();
        wbOutline.effectColor = new Color(0.25f, 0.45f, 0.75f, 0.9f);
        wbOutline.effectDistance = new Vector2(3f, -3f);

        // 3. Master Top Header & Subtitle
        GameObject headerGO = new GameObject("Header", typeof(RectTransform), typeof(TextMeshProUGUI));
        headerGO.transform.SetParent(workbench.transform, false);
        RectTransform hRect = headerGO.GetComponent<RectTransform>();
        hRect.anchorMin = new Vector2(0f, 1f);
        hRect.anchorMax = new Vector2(1f, 1f);
        hRect.pivot = new Vector2(0.5f, 1f);
        hRect.anchoredPosition = new Vector2(0f, -16f);
        hRect.sizeDelta = new Vector2(-60f, 38f);

        TextMeshProUGUI hTmp = headerGO.GetComponent<TextMeshProUGUI>();
        hTmp.text = "ARCANE SKILL FORGE";
        hTmp.fontSize = 32f;
        hTmp.fontStyle = FontStyles.Bold;
        hTmp.alignment = TextAlignmentOptions.Center;
        hTmp.color = new Color(0.98f, 0.88f, 0.40f);

        GameObject subGO = new GameObject("Subtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        subGO.transform.SetParent(workbench.transform, false);
        RectTransform sRect = subGO.GetComponent<RectTransform>();
        sRect.anchorMin = new Vector2(0f, 1f);
        sRect.anchorMax = new Vector2(1f, 1f);
        sRect.pivot = new Vector2(0.5f, 1f);
        sRect.anchoredPosition = new Vector2(0f, -56f);
        sRect.sizeDelta = new Vector2(-60f, 26f);

        TextMeshProUGUI sTmp = subGO.GetComponent<TextMeshProUGUI>();
        sTmp.text = "Socket SkillDice from your Satchel into the Tree to empower your abilities for this run.";
        sTmp.fontSize = 17f;
        sTmp.alignment = TextAlignmentOptions.Center;
        sTmp.color = new Color(0.75f, 0.85f, 0.95f);

        // 4. Currency Badge + Quick Draggable SkillDice Token
        GameObject diceBadgeGO = new GameObject("DiceBadge", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(SkillDiceDragToken));
        diceBadgeGO.transform.SetParent(workbench.transform, false);
        RectTransform dRect = diceBadgeGO.GetComponent<RectTransform>();
        dRect.anchorMin = new Vector2(0.5f, 1f);
        dRect.anchorMax = new Vector2(0.5f, 1f);
        dRect.pivot = new Vector2(0.5f, 1f);
        dRect.anchoredPosition = new Vector2(0f, -88f);
        dRect.sizeDelta = new Vector2(480f, 36f);

        diceBadgeGO.GetComponent<Image>().color = new Color(0.12f, 0.17f, 0.28f, 0.98f);
        Outline dOutline = diceBadgeGO.GetComponent<Outline>();
        dOutline.effectColor = new Color(1f, 0.85f, 0.25f, 0.9f);
        dOutline.effectDistance = new Vector2(1.5f, -1.5f);

        GameObject dtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        dtGO.transform.SetParent(diceBadgeGO.transform, false);
        RectTransform dtRect = dtGO.GetComponent<RectTransform>();
        dtRect.anchorMin = Vector2.zero;
        dtRect.anchorMax = Vector2.one;
        dtRect.offsetMin = Vector2.zero;
        dtRect.offsetMax = Vector2.zero;

        diceCounterText = dtGO.GetComponent<TextMeshProUGUI>();
        diceCounterText.fontSize = 16f;
        diceCounterText.fontStyle = FontStyles.Bold;
        diceCounterText.alignment = TextAlignmentOptions.Center;
        diceCounterText.color = Color.white;
        diceCounterText.raycastTarget = false;

        // 5. Left Pane: Dice Satchel Dock (Seamlessly houses the 4x4 Inventory)
        GameObject satchelDockGO = new GameObject("SatchelDock", typeof(RectTransform), typeof(Image), typeof(Outline));
        satchelDockGO.transform.SetParent(workbench.transform, false);
        inventoryDock = satchelDockGO.GetComponent<RectTransform>();
        inventoryDock.anchorMin = new Vector2(0f, 0f);
        inventoryDock.anchorMax = new Vector2(0f, 1f);
        inventoryDock.pivot = new Vector2(0f, 0.5f);
        inventoryDock.anchoredPosition = new Vector2(35f, -25f);
        inventoryDock.sizeDelta = new Vector2(480f, -130f);

        Image dockImg = satchelDockGO.GetComponent<Image>();
        dockImg.color = new Color(0.08f, 0.11f, 0.17f, 0.96f);
        dockImg.raycastTarget = true;

        Outline dockOutline = satchelDockGO.GetComponent<Outline>();
        dockOutline.effectColor = new Color(0.28f, 0.46f, 0.72f, 0.8f);
        dockOutline.effectDistance = new Vector2(2f, -2f);

        // Satchel Header
        GameObject satchelHeaderGO = new GameObject("SatchelHeader", typeof(RectTransform), typeof(TextMeshProUGUI));
        satchelHeaderGO.transform.SetParent(satchelDockGO.transform, false);
        RectTransform shRect = satchelHeaderGO.GetComponent<RectTransform>();
        shRect.anchorMin = new Vector2(0f, 1f);
        shRect.anchorMax = new Vector2(1f, 1f);
        shRect.pivot = new Vector2(0.5f, 1f);
        shRect.anchoredPosition = new Vector2(0f, -16f);
        shRect.sizeDelta = new Vector2(-20f, 54f);

        TextMeshProUGUI shText = satchelHeaderGO.GetComponent<TextMeshProUGUI>();
        shText.text = "<b><color=#FFD700>[ DICE SATCHEL ]</color></b>\n<size=15><color=#7A8FA8>4x4 Inventory Container</color></size>";
        shText.fontSize = 22f;
        shText.alignment = TextAlignmentOptions.Center;
        shText.lineSpacing = -8f;

        // Satchel Instruction Box
        GameObject satchelHintGO = new GameObject("SatchelHint", typeof(RectTransform), typeof(Image), typeof(Outline));
        satchelHintGO.transform.SetParent(satchelDockGO.transform, false);
        RectTransform shintRect = satchelHintGO.GetComponent<RectTransform>();
        shintRect.anchorMin = new Vector2(0.5f, 0f);
        shintRect.anchorMax = new Vector2(0.5f, 0f);
        shintRect.pivot = new Vector2(0.5f, 0f);
        shintRect.anchoredPosition = new Vector2(0f, 20f);
        shintRect.sizeDelta = new Vector2(440f, 85f);

        satchelHintGO.GetComponent<Image>().color = new Color(0.05f, 0.12f, 0.20f, 0.9f);
        Outline shintOutline = satchelHintGO.GetComponent<Outline>();
        shintOutline.effectColor = new Color(0.35f, 0.70f, 0.95f, 0.7f);
        shintOutline.effectDistance = new Vector2(1.5f, -1.5f);

        GameObject shintTextGO = new GameObject("HintText", typeof(RectTransform), typeof(TextMeshProUGUI));
        shintTextGO.transform.SetParent(satchelHintGO.transform, false);
        RectTransform shtRect = shintTextGO.GetComponent<RectTransform>();
        shtRect.anchorMin = Vector2.zero;
        shtRect.anchorMax = Vector2.one;
        shtRect.offsetMin = new Vector2(12f, 8f);
        shtRect.offsetMax = new Vector2(-12f, -8f);

        TextMeshProUGUI shtText = shintTextGO.GetComponent<TextMeshProUGUI>();
        shtText.text = "<b><color=#55CCFF>DRAG SKILLDICE →</color></b>\n<size=14><color=#A8C6E8>Drop onto any READY socket to roll 1-6 pip & permanently amplify your stats!</color></size>";
        shtText.fontSize = 15f;
        shtText.alignment = TextAlignmentOptions.Center;

        // 6. Connective Visual Conduit (Between Satchel and Forge)
        GameObject conduitGO = new GameObject("ConduitBridge", typeof(RectTransform), typeof(TextMeshProUGUI));
        conduitGO.transform.SetParent(workbench.transform, false);
        RectTransform cRect = conduitGO.GetComponent<RectTransform>();
        cRect.anchorMin = new Vector2(0f, 0.5f);
        cRect.anchorMax = new Vector2(0f, 0.5f);
        cRect.pivot = new Vector2(0.5f, 0.5f);
        cRect.anchoredPosition = new Vector2(530f, 0f);
        cRect.sizeDelta = new Vector2(30f, 400f);

        TextMeshProUGUI cText = conduitGO.GetComponent<TextMeshProUGUI>();
        cText.text = ">\n>\n>\n>\n>\n>\n>";
        cText.fontSize = 28f;
        cText.fontStyle = FontStyles.Bold;
        cText.alignment = TextAlignmentOptions.Center;
        cText.color = new Color(0.35f, 0.75f, 1f, 0.85f);

        // 7. Right Pane: Skill Tree Forge Area
        GameObject canvasArea = new GameObject("NodeCanvas", typeof(RectTransform));
        canvasArea.transform.SetParent(workbench.transform, false);
        treeContainer = canvasArea.GetComponent<RectTransform>();
        treeContainer.anchorMin = new Vector2(0f, 0f);
        treeContainer.anchorMax = new Vector2(1f, 1f);
        treeContainer.offsetMin = new Vector2(560f, 65f);
        treeContainer.offsetMax = new Vector2(-35f, -130f);

        // Category Legend
        GameObject legendGO = new GameObject("CategoryLegend", typeof(RectTransform), typeof(TextMeshProUGUI));
        legendGO.transform.SetParent(treeContainer, false);
        RectTransform legRect = legendGO.GetComponent<RectTransform>();
        legRect.anchorMin = new Vector2(0.5f, 1f);
        legRect.anchorMax = new Vector2(0.5f, 1f);
        legRect.pivot = new Vector2(0.5f, 1f);
        legRect.anchoredPosition = new Vector2(0f, -8f);
        legRect.sizeDelta = new Vector2(800f, 30f);

        TextMeshProUGUI legTmp = legendGO.GetComponent<TextMeshProUGUI>();
        legTmp.text = "<color=#40A0FF><b>[STAT]</b></color>    <color=#FF8C30><b>[ELEMENTAL]</b></color>    <color=#33E075><b>[UTILITY]</b></color>    <color=#D060FF><b>[KEYSTONE]</b></color>";
        legTmp.fontSize = 16f;
        legTmp.alignment = TextAlignmentOptions.Center;

        // Layer 0: Connector Lines Layer
        GameObject linesLayerGO = new GameObject("LinesLayer", typeof(RectTransform));
        linesLayerGO.transform.SetParent(treeContainer, false);
        linesLayer = linesLayerGO.GetComponent<RectTransform>();
        linesLayer.anchorMin = Vector2.zero;
        linesLayer.anchorMax = Vector2.one;
        linesLayer.offsetMin = Vector2.zero;
        linesLayer.offsetMax = Vector2.zero;

        // Layer 1: Nodes Layer
        GameObject nodesLayerGO = new GameObject("NodesLayer", typeof(RectTransform));
        nodesLayerGO.transform.SetParent(treeContainer, false);
        nodesLayer = nodesLayerGO.GetComponent<RectTransform>();
        nodesLayer.anchorMin = Vector2.zero;
        nodesLayer.anchorMax = Vector2.one;
        nodesLayer.offsetMin = Vector2.zero;
        nodesLayer.offsetMax = Vector2.zero;

        // 8. Close / Return Button
        GameObject closeBtn = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        closeBtn.transform.SetParent(workbench.transform, false);
        RectTransform cbRect = closeBtn.GetComponent<RectTransform>();
        cbRect.anchorMin = new Vector2(0.5f, 0f);
        cbRect.anchorMax = new Vector2(0.5f, 0f);
        cbRect.pivot = new Vector2(0.5f, 0f);
        cbRect.anchoredPosition = new Vector2(0f, 16f);
        cbRect.sizeDelta = new Vector2(320f, 48f);

        closeBtn.GetComponent<Image>().color = new Color(0.18f, 0.24f, 0.35f, 0.95f);
        Outline cOutline = closeBtn.GetComponent<Outline>();
        cOutline.effectColor = new Color(0.65f, 0.72f, 0.85f, 0.8f);
        cOutline.effectDistance = new Vector2(1.5f, -1.5f);

        GameObject cbtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        cbtGO.transform.SetParent(closeBtn.transform, false);
        RectTransform cbtRect = cbtGO.GetComponent<RectTransform>();
        cbtRect.anchorMin = Vector2.zero;
        cbtRect.anchorMax = Vector2.one;

        TextMeshProUGUI cbText = cbtGO.GetComponent<TextMeshProUGUI>();
        cbText.fontSize = 18f;
        cbText.fontStyle = FontStyles.Bold;
        cbText.alignment = TextAlignmentOptions.Center;
        cbText.text = "RETURN TO COMBAT (ESC)";

        closeBtn.GetComponent<Button>().onClick.AddListener(CloseSkillTree);
    }

    public void RefreshUI()
    {
        if (modalRoot == null || !modalRoot.activeSelf) return;

        int available = InventoryManager.Instance != null ? InventoryManager.Instance.GetTotalSkillDice() : 0;
        if (diceCounterText != null)
        {
            if (available > 0)
            {
                diceCounterText.text = $"SkillDice: <color=#FFD700><b>[{available}]</b></color>  <size=11><color=#88FFAA>(DRAG TOKEN TO SOCKET)</color></size>";
            }
            else
            {
                diceCounterText.text = "SkillDice: <color=#99AACC>[0 Available]</color>";
            }
        }

        UpdateHUDButtonState();
        if (InventoryManager.Instance != null && InventoryManager.Instance.inventoryUI != null)
        {
            InventoryManager.Instance.inventoryUI.UpdateUI();
        }

        if (ProceduralSkillTreeManager.Instance == null) return;
        ProceduralSkillTreeManager.Instance.InitializeTreeIfEmpty();

        var nodes = ProceduralSkillTreeManager.Instance.treeNodes;
        if (nodes == null || nodes.Count == 0) return;

        // Clear previous lines
        foreach (var line in connectorLines)
        {
            if (line != null) Destroy(line);
        }
        connectorLines.Clear();

        // 1. Spawn/Update Node Views inside nodesLayer
        Transform parentForNodes = nodesLayer != null ? nodesLayer : treeContainer;
        while (nodeViews.Count < nodes.Count)
        {
            GameObject nGO = new GameObject("SkillNodeView", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            nGO.transform.SetParent(parentForNodes, false);
            SkillTreeNodeUI view = nGO.AddComponent<SkillTreeNodeUI>();
            nodeViews.Add(view);
        }

        for (int i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            var view = nodeViews[i];
            view.gameObject.SetActive(true);

            RectTransform nrt = view.GetComponent<RectTransform>();
            nrt.anchoredPosition = node.uiPosition;

            view.Initialize(node, this);
        }

        for (int i = nodes.Count; i < nodeViews.Count; i++)
        {
            nodeViews[i].gameObject.SetActive(false);
        }

        // 2. Draw Connector Lines between Prerequisites and Nodes inside linesLayer
        Dictionary<string, SkillTreeNode> nodeMap = new Dictionary<string, SkillTreeNode>();
        foreach (var n in nodes) nodeMap[n.id] = n;

        foreach (var node in nodes)
        {
            if (node.prerequisiteIds == null) continue;

            foreach (var reqId in node.prerequisiteIds)
            {
                if (nodeMap.TryGetValue(reqId, out var reqNode))
                {
                    DrawConnectorLine(reqNode, node);
                }
            }
        }
    }

    private void DrawConnectorLine(SkillTreeNode from, SkillTreeNode to)
    {
        Transform parentForLines = linesLayer != null ? linesLayer : treeContainer;
        if (parentForLines == null) return;

        GameObject lineGO = new GameObject($"Line_{from.id}_to_{to.id}", typeof(RectTransform), typeof(Image));
        lineGO.transform.SetParent(parentForLines, false);

        RectTransform lrt = lineGO.GetComponent<RectTransform>();
        Vector2 start = from.uiPosition;
        Vector2 end = to.uiPosition;
        Vector2 dir = end - start;
        float dist = dir.magnitude;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        lrt.anchorMin = new Vector2(0.5f, 0.5f);
        lrt.anchorMax = new Vector2(0.5f, 0.5f);
        lrt.pivot = new Vector2(0.5f, 0.5f);
        lrt.sizeDelta = new Vector2(dist, 4.5f);
        lrt.anchoredPosition = start + dir * 0.5f;
        lrt.localRotation = Quaternion.Euler(0f, 0f, angle);

        Image img = lineGO.GetComponent<Image>();
        img.raycastTarget = false;

        if (from.isUnlocked && to.isUnlocked)
        {
            img.color = new Color(1f, 0.85f, 0.25f, 0.95f); // Bright Gold Active Connection
        }
        else if (from.isUnlocked)
        {
            img.color = new Color(0.30f, 0.75f, 1f, 0.85f); // Cyan Accessible Connection
        }
        else
        {
            img.color = new Color(0.18f, 0.24f, 0.35f, 0.55f); // Subdued Inaccessible Line
        }

        connectorLines.Add(lineGO);
    }

    private static Canvas FindMainCanvas()
    {
        Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
        if (canvases == null || canvases.Length == 0) return null;

        foreach (var c in canvases)
        {
            if (c.isRootCanvas && c.renderMode != RenderMode.WorldSpace)
                return c;
        }
        return canvases[0];
    }
}

/// <summary>
/// Allows dragging a SkillDice directly from the Skill Tree modal header
/// into any available node socket to unlock and roll it.
/// </summary>
public class SkillDiceDragToken : MonoBehaviour, UnityEngine.EventSystems.IBeginDragHandler, UnityEngine.EventSystems.IDragHandler, UnityEngine.EventSystems.IEndDragHandler, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
{
    private Canvas rootCanvas;
    private GameObject dragVisual;
    private Outline badgeOutline;

    private void Awake()
    {
        badgeOutline = GetComponent<Outline>();
    }

    public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData eventData)
    {
        int available = InventoryManager.Instance != null ? InventoryManager.Instance.GetTotalSkillDice() : 0;
        if (available > 0 && badgeOutline != null)
        {
            badgeOutline.effectColor = new Color(0.4f, 1f, 0.6f, 1f);
        }
    }

    public void OnPointerExit(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (badgeOutline != null)
        {
            badgeOutline.effectColor = new Color(1f, 0.85f, 0.25f, 0.85f);
        }
    }

    public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData eventData)
    {
        int available = InventoryManager.Instance != null ? InventoryManager.Instance.GetTotalSkillDice() : 0;
        if (available <= 0) return;

        if (rootCanvas == null)
            rootCanvas = GetComponentInParent<Canvas>();

        if (rootCanvas == null) return;

        AudioManager.Play(SFXType.ButtonClick, 0.1f);

        // Create floating drag token visual
        dragVisual = new GameObject("SkillDiceDragGhost", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(Outline));
        dragVisual.transform.SetParent(rootCanvas.transform, false);
        dragVisual.transform.SetAsLastSibling();

        RectTransform rt = dragVisual.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(44f, 44f);
        rt.position = Input.mousePosition;

        Image img = dragVisual.GetComponent<Image>();
        img.color = new Color(0.12f, 0.18f, 0.32f, 0.95f);
        img.raycastTarget = false;

        Outline outline = dragVisual.GetComponent<Outline>();
        outline.effectColor = new Color(1f, 0.85f, 0.25f, 1f);
        outline.effectDistance = new Vector2(2f, -2f);

        CanvasGroup cg = dragVisual.GetComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        cg.alpha = 0.88f;

        GameObject txtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGO.transform.SetParent(dragVisual.transform, false);
        RectTransform trt = txtGO.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = txtGO.GetComponent<TextMeshProUGUI>();
        tmp.text = "SD";
        tmp.fontSize = 18f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.92f, 0.40f);
        tmp.raycastTarget = false;
    }

    public void OnDrag(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (dragVisual != null)
        {
            dragVisual.transform.position = Input.mousePosition;
        }
    }

    public void OnEndDrag(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (dragVisual != null)
        {
            Destroy(dragVisual);
        }

        if (eventData.hovered != null)
        {
            var nodeTarget = eventData.hovered.Find(g => g != null && g.GetComponentInParent<SkillTreeNodeUI>() != null)?.GetComponentInParent<SkillTreeNodeUI>();
            if (nodeTarget != null)
            {
                nodeTarget.OnDrop(eventData);
            }
        }
    }
}
