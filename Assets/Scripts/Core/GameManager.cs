using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    private static bool _skipMainMenuOnReload = false;
    private static float _savedGameSpeed = 1f;

    public bool IsCombatActive { get; set; } = false;
    public bool IsRewardPhaseActive { get; set; } = false;
    public bool IsMapActive { get; set; } = false;

    public float ActiveGameSpeed { get; private set; } = 1f;

    public int currentDay { get; private set; } = 1;
    public int currentHour { get; private set; } = 1;
    private const int maxHoursPerDay = 10;

    [Header("Global Stats")]
    public float globalDamageMultiplier = 1f;
    public float globalFireRateMultiplier = 1f;
    public float globalCritChance = 0f;

    public List<DicePassive> globalPassives = new List<DicePassive>();

    // HUD & Main Menu UI references
    private TextMeshProUGUI speedButtonText;
    private Image speedButtonImage;

    private GameObject mainMenuOverlay;
    private GameObject howToPlayPanel;
    private GameObject workshopPanel;
    private GameObject achievementsPanel;
    private GameObject settingsPanel;

    private TextMeshProUGUI menuShardsText;
    private TextMeshProUGUI deckSelectorText;
    private Image deckSelectorBg;
    private int _browsedDeckIndex = 0;

    private Transform workshopListRoot;
    private Transform achievementsListRoot;
    private TextMeshProUGUI achievementsStatsHeader;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticFlags()
    {
        _skipMainMenuOnReload = false;
        _savedGameSpeed = 1f;
    }

    public void AddGlobalPassive(DicePassive passive)
    {
        if (passive != null && !globalPassives.Contains(passive))
        {
            globalPassives.Add(passive);
        }
    }

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        // Bootstrap persistent expansion systems
        _ = AudioManager.Instance;
        _ = MetaProgressionManager.Instance;
        ContentExpansionManager.Instance?.EnsureAllContentRegistered();

        ActiveGameSpeed = Mathf.Clamp(_savedGameSpeed, 1f, 3f);
        Time.timeScale = ActiveGameSpeed;

        GameEvents.OnDiceMerged += HandleDiceMerged;
        MetaProgressionManager.OnMetaChanged += RefreshMainMenuDynamicUI;
    }

    void Start()
    {
        ContentExpansionManager.Instance?.EnsureAllContentRegistered();

        if (MetaProgressionManager.Instance != null)
        {
            globalDamageMultiplier += MetaProgressionManager.Instance.GetBonusDamageMultiplier();
            globalFireRateMultiplier += MetaProgressionManager.Instance.GetBonusFireRateMultiplier();
            _browsedDeckIndex = MetaProgressionManager.Instance.Data.selectedDeckIndex;
        }

        TidyGameplayHUD();

        if (MapManager.Instance != null && (MapManager.Instance.currentMap == null || MapManager.Instance.currentMap.Count == 0))
        {
            MapManager.Instance.StartNewRun();
        }

        if (!_skipMainMenuOnReload)
        {
            ShowMainMenuOverlay();
        }
        else
        {
            _skipMainMenuOnReload = false;
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            GameEvents.OnDiceMerged -= HandleDiceMerged;
            MetaProgressionManager.OnMetaChanged -= RefreshMainMenuDynamicUI;
        }
    }

    public static void ResetPersistentState()
    {
        CombatEventBus.Telemetry.ResetRunTelemetry();
        if (DifficultyManager.Instance != null)
            DifficultyManager.Instance.ResetDifficulty();
        if (RelicManager.Instance != null)
            RelicManager.Instance.ResetRelics();
        if (MapManager.Instance != null)
            MapManager.Instance.ResetMap();
        if (ShopManager.Instance != null)
            ShopManager.Instance.ClearLocks();
        if (ProceduralSkillTreeManager.Instance != null)
            ProceduralSkillTreeManager.Instance.GenerateNewTree(UnityEngine.Random.Range(1000, 999999));
    }

    // =========================================================
    // COMBAT SPEED TOGGLE (1x / 2x / 3x)
    // =========================================================
    public void CycleGameSpeed()
    {
        AudioManager.Play(SFXType.ButtonClick);
        if (ActiveGameSpeed < 1.5f) ActiveGameSpeed = 2f;
        else if (ActiveGameSpeed < 2.5f) ActiveGameSpeed = 3f;
        else ActiveGameSpeed = 1f;

        _savedGameSpeed = ActiveGameSpeed;
        if (Time.timeScale > 0.05f)
        {
            Time.timeScale = ActiveGameSpeed;
        }
        UpdateSpeedButtonVisuals();
    }

    private void UpdateSpeedButtonVisuals()
    {
        int spd = Mathf.RoundToInt(ActiveGameSpeed);
        if (speedButtonText != null)
        {
            speedButtonText.text = $"SPEED: {spd}x";
        }
        if (speedButtonImage != null)
        {
            speedButtonImage.color = spd switch
            {
                2 => new Color(0.18f, 0.52f, 0.82f, 0.96f),
                3 => new Color(0.75f, 0.42f, 0.14f, 0.96f),
                _ => new Color(0.20f, 0.28f, 0.40f, 0.95f)
            };
        }
    }

    // =========================================================
    // HUD TIDY-UP & IN-GAME MAIN MENU OVERLAY
    // =========================================================
    private void TidyGameplayHUD()
    {
        Canvas mainCanvas = FindMainCanvas();
        if (mainCanvas == null) return;

        // 1. Top-Left MENU button + SPEED button + Stage Info Banner
        Transform existingMenuBtn = mainCanvas.transform.Find("HUD_MenuButton");
        if (existingMenuBtn == null)
        {
            GameObject btnGO = CreateStyledButton(mainCanvas.transform, "HUD_MenuButton", "MENU", new Color(0.18f, 0.24f, 0.36f, 0.95f), 15f);
            RectTransform rt = btnGO.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(18f, -14f);
            rt.sizeDelta = new Vector2(88f, 34f);
            btnGO.GetComponent<Button>().onClick.AddListener(() =>
            {
                AudioManager.Play(SFXType.ButtonClick);
                ShowMainMenuOverlay();
            });
        }

        Transform existingSpeedBtn = mainCanvas.transform.Find("HUD_SpeedButton");
        if (existingSpeedBtn == null)
        {
            GameObject spdGO = CreateStyledButton(mainCanvas.transform, "HUD_SpeedButton", "SPEED: 1x", new Color(0.20f, 0.28f, 0.40f, 0.95f), 14.5f);
            RectTransform rt = spdGO.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(114f, -14f);
            rt.sizeDelta = new Vector2(106f, 34f);
            speedButtonImage = spdGO.GetComponent<Image>();
            speedButtonText = spdGO.GetComponentInChildren<TextMeshProUGUI>();
            spdGO.GetComponent<Button>().onClick.AddListener(CycleGameSpeed);
        }
        else
        {
            speedButtonImage = existingSpeedBtn.GetComponent<Image>();
            speedButtonText = existingSpeedBtn.GetComponentInChildren<TextMeshProUGUI>();
        }
        UpdateSpeedButtonVisuals();

        if (SkillTreeUI.Instance == null)
        {
            GameObject stGO = new GameObject("SkillTreeUI");
            stGO.AddComponent<SkillTreeUI>();
        }
        else
        {
            SkillTreeUI.Instance.EnsureSkillTreeHUDButton();
        }

        DayHourUI dayHourUI = FindAnyObjectByType<DayHourUI>(FindObjectsInactive.Include);
        if (dayHourUI != null && dayHourUI.dayHourText != null)
        {
            RectTransform dhRect = dayHourUI.dayHourText.GetComponent<RectTransform>();
            if (dhRect != null)
            {
                dhRect.anchorMin = new Vector2(0f, 1f);
                dhRect.anchorMax = new Vector2(0f, 1f);
                dhRect.pivot = new Vector2(0f, 1f);
                dhRect.anchoredPosition = new Vector2(234f, -18f);
                dhRect.sizeDelta = new Vector2(360f, 28f);
            }
            dayHourUI.dayHourText.fontSize = 16f;
            dayHourUI.dayHourText.fontStyle = FontStyles.Bold;
            dayHourUI.dayHourText.alignment = TextAlignmentOptions.MidlineLeft;
            dayHourUI.dayHourText.color = new Color(0.88f, 0.94f, 1f, 0.95f);
        }

        // 2. Top-Right Gold Display
        CurrencyUI currencyUI = FindAnyObjectByType<CurrencyUI>(FindObjectsInactive.Include);
        if (currencyUI != null && currencyUI.currencyText != null)
        {
            RectTransform curRect = currencyUI.currencyText.GetComponent<RectTransform>();
            if (curRect != null)
            {
                curRect.anchorMin = new Vector2(1f, 1f);
                curRect.anchorMax = new Vector2(1f, 1f);
                curRect.pivot = new Vector2(1f, 1f);
                curRect.anchoredPosition = new Vector2(-24f, -16f);
                curRect.sizeDelta = new Vector2(220f, 32f);
            }
            currencyUI.currencyText.fontSize = 20f;
            currencyUI.currencyText.fontStyle = FontStyles.Bold;
            currencyUI.currencyText.alignment = TextAlignmentOptions.MidlineRight;
            currencyUI.currencyText.color = new Color(1f, 0.86f, 0.25f, 1f);
        }

        // 3. Left-Side Inventory Panel
        InventoryUI invUI = FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
        if (invUI != null)
        {
            RectTransform invRect = invUI.GetComponent<RectTransform>();
            if (invRect != null)
            {
                invRect.anchorMin = new Vector2(0f, 0.5f);
                invRect.anchorMax = new Vector2(0f, 0.5f);
                invRect.pivot = new Vector2(0f, 0.5f);
                invRect.anchoredPosition = new Vector2(18f, 20f);
                invRect.sizeDelta = new Vector2(236f, 150f);
            }
            Image invBg = invUI.GetComponent<Image>();
            if (invBg != null)
            {
                invBg.color = new Color(0.09f, 0.13f, 0.21f, 0.92f);
            }
            Outline invOutline = invUI.GetComponent<Outline>();
            if (invOutline == null) invOutline = invUI.gameObject.AddComponent<Outline>();
            invOutline.effectColor = new Color(0.28f, 0.42f, 0.65f, 0.8f);
            invOutline.effectDistance = new Vector2(2f, -2f);
        }

        // 4. Bottom-Left Trash / Sell Zone
        TrashUI trashUI = FindAnyObjectByType<TrashUI>(FindObjectsInactive.Include);
        if (trashUI != null)
        {
            RectTransform trashRect = trashUI.GetComponent<RectTransform>();
            if (trashRect != null)
            {
                trashRect.anchorMin = new Vector2(0f, 0f);
                trashRect.anchorMax = new Vector2(0f, 0f);
                trashRect.pivot = new Vector2(0f, 0f);
                trashRect.anchoredPosition = new Vector2(24f, 44f);
                trashRect.sizeDelta = new Vector2(92f, 104f);
            }
            Image trashImg = trashUI.GetComponent<Image>();
            if (trashImg != null)
            {
                trashImg.preserveAspect = true;
                trashImg.color = new Color(0.85f, 0.22f, 0.28f, 0.88f);
            }
        }

        // 5. Fight Button
        CombatUI combatUI = FindAnyObjectByType<CombatUI>(FindObjectsInactive.Include);
        if (combatUI != null && combatUI.startCombatButton != null)
        {
            Button fightBtn = combatUI.startCombatButton;
            RectTransform btnRect = fightBtn.GetComponent<RectTransform>();
            if (btnRect != null)
            {
                btnRect.sizeDelta = new Vector2(130f, 46f);
            }
            Image btnImg = fightBtn.GetComponent<Image>();
            if (btnImg != null)
            {
                btnImg.color = new Color(0.18f, 0.68f, 0.36f, 1f);
            }
            Outline btnOutline = fightBtn.GetComponent<Outline>();
            if (btnOutline == null) btnOutline = fightBtn.gameObject.AddComponent<Outline>();
            btnOutline.effectColor = new Color(0.08f, 0.32f, 0.16f, 0.9f);
            btnOutline.effectDistance = new Vector2(2f, -2f);

            TextMeshProUGUI tmp = fightBtn.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null)
            {
                tmp.text = "FIGHT";
                tmp.fontSize = 20f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = Color.white;
            }
            Text legacyTxt = fightBtn.GetComponentInChildren<Text>();
            if (legacyTxt != null)
            {
                legacyTxt.text = "FIGHT";
                legacyTxt.fontStyle = FontStyle.Bold;
                legacyTxt.color = Color.white;
            }
        }
    }

    // =========================================================
    // MAIN MENU OVERLAY + WORKSHOP / ACHIEVEMENTS / SETTINGS
    // =========================================================
    public void ShowMainMenuOverlay()
    {
        Canvas mainCanvas = FindMainCanvas();
        if (mainCanvas == null) return;

        if (mainMenuOverlay == null)
        {
            BuildMainMenuOverlay(mainCanvas.transform);
        }

        CloseAllMenuSubPanels();
        if (MetaProgressionManager.Instance != null)
        {
            _browsedDeckIndex = MetaProgressionManager.Instance.Data.selectedDeckIndex;
        }
        RefreshMainMenuDynamicUI();

        mainMenuOverlay.SetActive(true);
        mainMenuOverlay.transform.SetAsLastSibling();
    }

    public void HideMainMenuOverlay()
    {
        AudioManager.Play(SFXType.ButtonClick);
        if (mainMenuOverlay != null)
        {
            mainMenuOverlay.SetActive(false);
        }
        Time.timeScale = ActiveGameSpeed;
    }

    private void CloseAllMenuSubPanels()
    {
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        if (workshopPanel != null) workshopPanel.SetActive(false);
        if (achievementsPanel != null) achievementsPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    private void BuildMainMenuOverlay(Transform canvasTransform)
    {
        mainMenuOverlay = new GameObject("MainMenuOverlay", typeof(RectTransform), typeof(Image));
        mainMenuOverlay.transform.SetParent(canvasTransform, false);
        RectTransform rootRect = mainMenuOverlay.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        mainMenuOverlay.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.14f, 0.96f);

        // Center Card
        GameObject card = new GameObject("MenuCard", typeof(RectTransform), typeof(Image), typeof(Outline));
        card.transform.SetParent(mainMenuOverlay.transform, false);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(610f, 560f);

        card.GetComponent<Image>().color = new Color(0.10f, 0.14f, 0.23f, 0.98f);
        Outline cardOutline = card.GetComponent<Outline>();
        cardOutline.effectColor = new Color(0.95f, 0.78f, 0.25f, 0.9f);
        cardOutline.effectDistance = new Vector2(3f, -3f);

        // Soul Shards Top-Right Pill
        GameObject shardsBadge = new GameObject("SoulShardsBadge", typeof(RectTransform), typeof(Image), typeof(Outline));
        shardsBadge.transform.SetParent(card.transform, false);
        RectTransform sbRect = shardsBadge.GetComponent<RectTransform>();
        sbRect.anchorMin = new Vector2(1f, 1f);
        sbRect.anchorMax = new Vector2(1f, 1f);
        sbRect.pivot = new Vector2(1f, 1f);
        sbRect.anchoredPosition = new Vector2(-16f, -14f);
        sbRect.sizeDelta = new Vector2(185f, 30f);
        shardsBadge.GetComponent<Image>().color = new Color(0.16f, 0.13f, 0.28f, 0.96f);
        shardsBadge.GetComponent<Outline>().effectColor = new Color(0.75f, 0.55f, 1f, 0.85f);

        GameObject sbTxtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        sbTxtGO.transform.SetParent(shardsBadge.transform, false);
        RectTransform sbtRect = sbTxtGO.GetComponent<RectTransform>();
        sbtRect.anchorMin = Vector2.zero;
        sbtRect.anchorMax = Vector2.one;
        sbtRect.offsetMin = new Vector2(8f, 0f);
        sbtRect.offsetMax = new Vector2(-8f, 0f);
        menuShardsText = sbTxtGO.GetComponent<TextMeshProUGUI>();
        menuShardsText.fontSize = 13.5f;
        menuShardsText.fontStyle = FontStyles.Bold;
        menuShardsText.alignment = TextAlignmentOptions.Center;
        menuShardsText.color = new Color(0.88f, 0.75f, 1f, 1f);

        // Title
        GameObject titleGO = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleGO.transform.SetParent(card.transform, false);
        RectTransform titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -38f);
        titleRect.sizeDelta = new Vector2(-40f, 56f);

        TextMeshProUGUI titleTmp = titleGO.GetComponent<TextMeshProUGUI>();
        titleTmp.text = "DICECRAFT";
        titleTmp.fontSize = 46f;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color = new Color(1f, 0.86f, 0.28f, 1f);

        // Subtitle
        GameObject subGO = new GameObject("Subtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        subGO.transform.SetParent(card.transform, false);
        RectTransform subRect = subGO.GetComponent<RectTransform>();
        subRect.anchorMin = new Vector2(0f, 1f);
        subRect.anchorMax = new Vector2(1f, 1f);
        subRect.pivot = new Vector2(0.5f, 1f);
        subRect.anchoredPosition = new Vector2(0f, -94f);
        subRect.sizeDelta = new Vector2(-40f, 26f);

        TextMeshProUGUI subTmp = subGO.GetComponent<TextMeshProUGUI>();
        subTmp.text = "TACTICAL DICE ROGUELIKE";
        subTmp.fontSize = 15f;
        subTmp.fontStyle = FontStyles.Bold;
        subTmp.alignment = TextAlignmentOptions.Center;
        subTmp.color = new Color(0.68f, 0.82f, 1f, 0.9f);

        // Decorative Dice Row (6 Dice Icons including new dice)
        GameObject iconRow = new GameObject("DiceShowcaseRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        iconRow.transform.SetParent(card.transform, false);
        RectTransform rowRect = iconRow.GetComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0.5f, 1f);
        rowRect.anchorMax = new Vector2(0.5f, 1f);
        rowRect.pivot = new Vector2(0.5f, 1f);
        rowRect.anchoredPosition = new Vector2(0f, -126f);
        rowRect.sizeDelta = new Vector2(420f, 46f);

        HorizontalLayoutGroup hlg = iconRow.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 12f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;

        string[] showcaseFolders = { "Fire Dice", "Ice Dice", "Vampire Dice", "Gold Dice", "Nova Dice", "Assassin Dice" };
        for (int i = 0; i < showcaseFolders.Length; i++)
        {
            Sprite sp = DiceVFXManager.LoadSprite($"Sprites/Dice/{showcaseFolders[i]}/{i + 1}");
            if (sp != null)
            {
                GameObject dIcon = new GameObject($"MenuDice_{i}", typeof(RectTransform), typeof(Image));
                dIcon.transform.SetParent(iconRow.transform, false);
                dIcon.GetComponent<RectTransform>().sizeDelta = new Vector2(42f, 42f);
                Image img = dIcon.GetComponent<Image>();
                img.sprite = sp;
                img.preserveAspect = true;
            }
        }

        // Starter Deck Selector Row
        BuildStarterDeckSelector(card.transform);

        // Play / Continue Button
        GameObject playBtn = CreateStyledButton(card.transform, "PlayButton", "PLAY / CONTINUE RUN", new Color(0.18f, 0.68f, 0.36f, 1f), 19f);
        RectTransform playRect = playBtn.GetComponent<RectTransform>();
        playRect.anchorMin = new Vector2(0.5f, 0.5f);
        playRect.anchorMax = new Vector2(0.5f, 0.5f);
        playRect.pivot = new Vector2(0.5f, 0.5f);
        playRect.anchoredPosition = new Vector2(0f, -24f);
        playRect.sizeDelta = new Vector2(440f, 48f);
        playBtn.GetComponent<Button>().onClick.AddListener(HideMainMenuOverlay);

        // Start Fresh Run Button
        GameObject newRunBtn = CreateStyledButton(card.transform, "NewRunButton", "START FRESH RUN (APPLY DECK & WORKSHOP)", new Color(0.20f, 0.48f, 0.82f, 1f), 15.5f);
        RectTransform newRunRect = newRunBtn.GetComponent<RectTransform>();
        newRunRect.anchorMin = new Vector2(0.5f, 0.5f);
        newRunRect.anchorMax = new Vector2(0.5f, 0.5f);
        newRunRect.pivot = new Vector2(0.5f, 0.5f);
        newRunRect.anchoredPosition = new Vector2(0f, -80f);
        newRunRect.sizeDelta = new Vector2(440f, 44f);
        newRunBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            AudioManager.Play(SFXType.ButtonClick);
            StartFreshRunImmediate();
        });

        // Row 1 of Sub-Panels: WORKSHOP | ACHIEVEMENTS
        GameObject workshopBtn = CreateStyledButton(card.transform, "WorkshopButton", "WORKSHOP UPGRADES", new Color(0.48f, 0.28f, 0.72f, 1f), 15f);
        PositionMenuSubButton(workshopBtn, new Vector2(-114f, -134f), new Vector2(212f, 42f));
        workshopBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            AudioManager.Play(SFXType.ButtonClick);
            CloseAllMenuSubPanels();
            RebuildWorkshopList();
            if (workshopPanel != null) workshopPanel.SetActive(true);
        });

        GameObject achBtn = CreateStyledButton(card.transform, "AchievementsButton", "ACHIEVEMENTS", new Color(0.68f, 0.48f, 0.14f, 1f), 15f);
        PositionMenuSubButton(achBtn, new Vector2(114f, -134f), new Vector2(212f, 42f));
        achBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            AudioManager.Play(SFXType.ButtonClick);
            CloseAllMenuSubPanels();
            RebuildAchievementsList();
            if (achievementsPanel != null) achievementsPanel.SetActive(true);
        });

        // Row 2 of Sub-Panels: SETTINGS | HOW TO PLAY | QUIT
        GameObject setBtn = CreateStyledButton(card.transform, "SettingsButton", "SETTINGS", new Color(0.25f, 0.34f, 0.48f, 1f), 14.5f);
        PositionMenuSubButton(setBtn, new Vector2(-150f, -186f), new Vector2(140f, 40f));
        setBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            AudioManager.Play(SFXType.ButtonClick);
            CloseAllMenuSubPanels();
            if (settingsPanel != null) settingsPanel.SetActive(true);
        });

        GameObject helpBtn = CreateStyledButton(card.transform, "HowToPlayButton", "HOW TO PLAY", new Color(0.25f, 0.34f, 0.48f, 1f), 14.5f);
        PositionMenuSubButton(helpBtn, new Vector2(0f, -186f), new Vector2(140f, 40f));
        helpBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            AudioManager.Play(SFXType.ButtonClick);
            CloseAllMenuSubPanels();
            if (howToPlayPanel != null) howToPlayPanel.SetActive(true);
        });

        GameObject quitBtn = CreateStyledButton(card.transform, "QuitButton", "QUIT GAME", new Color(0.68f, 0.22f, 0.26f, 1f), 14.5f);
        PositionMenuSubButton(quitBtn, new Vector2(150f, -186f), new Vector2(140f, 40f));
        quitBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            AudioManager.Play(SFXType.ButtonClick);
            #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
            #else
                Application.Quit();
            #endif
        });

        // Build all 4 sub-modals inside MenuCard
        BuildHowToPlaySubModal(card.transform);
        BuildWorkshopSubModal(card.transform);
        BuildAchievementsSubModal(card.transform);
        BuildSettingsSubModal(card.transform);
    }

    private void PositionMenuSubButton(GameObject btn, Vector2 pos, Vector2 size)
    {
        RectTransform rt = btn.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private void BuildStarterDeckSelector(Transform cardTransform)
    {
        GameObject prevBtn = CreateStyledButton(cardTransform, "PrevDeckBtn", "<", new Color(0.22f, 0.30f, 0.44f, 1f), 18f);
        PositionMenuSubButton(prevBtn, new Vector2(-202f, 42f), new Vector2(36f, 54f));
        prevBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            if (MetaProgressionManager.Instance == null) return;
            var decks = MetaProgressionManager.Instance.GetAllDecks();
            _browsedDeckIndex = (_browsedDeckIndex - 1 + decks.Length) % decks.Length;
            AudioManager.Play(SFXType.ButtonClick);
            RefreshMainMenuDynamicUI();
        });

        GameObject deckBtn = CreateStyledButton(cardTransform, "DeckSelectCard", "Starter Deck", new Color(0.15f, 0.22f, 0.34f, 1f), 13.5f);
        PositionMenuSubButton(deckBtn, new Vector2(0f, 42f), new Vector2(354f, 54f));
        deckSelectorBg = deckBtn.GetComponent<Image>();
        deckSelectorText = deckBtn.GetComponentInChildren<TextMeshProUGUI>();
        deckBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            if (MetaProgressionManager.Instance == null) return;
            MetaProgressionManager.Instance.SelectOrUnlockDeck(_browsedDeckIndex);
            RefreshMainMenuDynamicUI();
        });

        GameObject nextBtn = CreateStyledButton(cardTransform, "NextDeckBtn", ">", new Color(0.22f, 0.30f, 0.44f, 1f), 18f);
        PositionMenuSubButton(nextBtn, new Vector2(202f, 42f), new Vector2(36f, 54f));
        nextBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            if (MetaProgressionManager.Instance == null) return;
            var decks = MetaProgressionManager.Instance.GetAllDecks();
            _browsedDeckIndex = (_browsedDeckIndex + 1) % decks.Length;
            AudioManager.Play(SFXType.ButtonClick);
            RefreshMainMenuDynamicUI();
        });
    }

    private void RefreshMainMenuDynamicUI()
    {
        if (MetaProgressionManager.Instance == null) return;

        int shards = MetaProgressionManager.Instance.Data.soulShards;
        if (menuShardsText != null)
        {
            menuShardsText.text = $"SOUL SHARDS: {shards}";
        }

        if (deckSelectorText != null)
        {
            var decks = MetaProgressionManager.Instance.GetAllDecks();
            _browsedDeckIndex = Mathf.Clamp(_browsedDeckIndex, 0, decks.Length - 1);
            var d = decks[_browsedDeckIndex];
            bool unlocked = MetaProgressionManager.Instance.IsDeckUnlocked(_browsedDeckIndex);
            bool equipped = MetaProgressionManager.Instance.Data.selectedDeckIndex == _browsedDeckIndex;

            string statusTag;
            if (equipped) statusTag = "<color=#4DFF88>[EQUIPPED]</color>";
            else if (unlocked) statusTag = "<color=#88D8FF>[CLICK TO EQUIP]</color>";
            else statusTag = shards >= d.unlockCost
                ? $"<color=#FFD700>[UNLOCK: {d.unlockCost} Shards]</color>"
                : $"<color=#FF7777>[LOCKED: {d.unlockCost} Shards]</color>";

            deckSelectorText.text = $"<b>{d.name}</b>  {statusTag}\n<size=12><color=#C8D8F0>{d.description}</color></size>";
            if (deckSelectorBg != null)
            {
                deckSelectorBg.color = equipped
                    ? new Color(0.14f, 0.32f, 0.28f, 1f)
                    : (unlocked ? new Color(0.16f, 0.24f, 0.38f, 1f) : new Color(0.18f, 0.16f, 0.26f, 1f));
            }
        }

        if (workshopPanel != null && workshopPanel.activeSelf)
        {
            RebuildWorkshopList();
        }
        if (achievementsPanel != null && achievementsPanel.activeSelf)
        {
            RebuildAchievementsList();
        }
    }

    private GameObject CreateMenuSubModalFrame(Transform cardTransform, string objName, string headerTitle, Color accentColor, out Transform contentArea)
    {
        GameObject modal = new GameObject(objName, typeof(RectTransform), typeof(Image), typeof(Outline));
        modal.transform.SetParent(cardTransform, false);
        RectTransform rt = modal.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(14f, 14f);
        rt.offsetMax = new Vector2(-14f, -14f);

        modal.GetComponent<Image>().color = new Color(0.08f, 0.11f, 0.19f, 0.99f);
        modal.GetComponent<Outline>().effectColor = accentColor;

        GameObject titleGO = new GameObject("Header", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleGO.transform.SetParent(modal.transform, false);
        RectTransform tr = titleGO.GetComponent<RectTransform>();
        tr.anchorMin = new Vector2(0f, 1f);
        tr.anchorMax = new Vector2(1f, 1f);
        tr.pivot = new Vector2(0.5f, 1f);
        tr.anchoredPosition = new Vector2(0f, -14f);
        tr.sizeDelta = new Vector2(-32f, 34f);

        TextMeshProUGUI tmp = titleGO.GetComponent<TextMeshProUGUI>();
        tmp.text = headerTitle;
        tmp.fontSize = 22f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = accentColor;

        GameObject contentGO = new GameObject("Content", typeof(RectTransform));
        contentGO.transform.SetParent(modal.transform, false);
        RectTransform cr = contentGO.GetComponent<RectTransform>();
        cr.anchorMin = Vector2.zero;
        cr.anchorMax = Vector2.one;
        cr.offsetMin = new Vector2(20f, 64f);
        cr.offsetMax = new Vector2(-20f, -54f);
        contentArea = contentGO.transform;

        GameObject closeBtn = CreateStyledButton(modal.transform, "CloseBtn", "BACK TO MENU", new Color(0.22f, 0.56f, 0.36f, 1f), 16f);
        RectTransform cbr = closeBtn.GetComponent<RectTransform>();
        cbr.anchorMin = new Vector2(0.5f, 0f);
        cbr.anchorMax = new Vector2(0.5f, 0f);
        cbr.pivot = new Vector2(0.5f, 0f);
        cbr.anchoredPosition = new Vector2(0f, 14f);
        cbr.sizeDelta = new Vector2(200f, 40f);
        closeBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            AudioManager.Play(SFXType.ButtonClick);
            modal.SetActive(false);
        });

        modal.SetActive(false);
        return modal;
    }

    private void BuildHowToPlaySubModal(Transform cardTransform)
    {
        howToPlayPanel = CreateMenuSubModalFrame(cardTransform, "HowToPlayModal", "HOW TO PLAY DICECRAFT", new Color(0.4f, 0.8f, 1f, 0.95f), out Transform content);

        GameObject txtGO = new GameObject("RulesText", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGO.transform.SetParent(content, false);
        RectTransform tr = txtGO.GetComponent<RectTransform>();
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = txtGO.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = 14.5f;
        tmp.color = new Color(0.92f, 0.95f, 1f, 1f);
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.text =
            "1. <b>Navigate 3 Planes:</b> Pick Combat, Elite, Shop, Campfire, or Event nodes up to each Plane Boss.\n\n" +
            "2. <b>Merge & Upgrade:</b> Drag two identical dice of the same pip tier together to merge them (+120% Base DMG & faster Fire Rate, up to 6 Pips).\n\n" +
            "3. <b>Synergies & Positioning:</b> Place <b>Anemo Dice</b> (+Atk Speed) and <b>Assassin Dice</b> (+Crit%) next to carry dice. Swap <b>Joker Dice</b> onto any dice to copy it!\n\n" +
            "4. <b>Shop Lock & Campfire Forge:</b> Click <b>LOCK</b> on Shop cards to save offers across rerolls & visits, and pick the exact dice you want to upgrade at Campfires.\n\n" +
            "5. <b>Soul Shards & Workshop:</b> Earn Soul Shards every run and from Achievements to unlock permanent Workshop upgrades and Starter Decks!";
    }

    private void BuildWorkshopSubModal(Transform cardTransform)
    {
        workshopPanel = CreateMenuSubModalFrame(cardTransform, "WorkshopModal", "SOUL SHARD WORKSHOP", new Color(0.82f, 0.62f, 1f, 0.95f), out Transform content);
        VerticalLayoutGroup vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 10f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        workshopListRoot = content;
    }

    private void RebuildWorkshopList()
    {
        if (workshopListRoot == null || MetaProgressionManager.Instance == null) return;
        for (int i = workshopListRoot.childCount - 1; i >= 0; i--)
        {
            Destroy(workshopListRoot.GetChild(i).gameObject);
        }

        // Balance banner
        GameObject balGO = new GameObject("ShardBalance", typeof(RectTransform), typeof(TextMeshProUGUI));
        balGO.transform.SetParent(workshopListRoot, false);
        balGO.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 26f);
        TextMeshProUGUI balTmp = balGO.GetComponent<TextMeshProUGUI>();
        balTmp.text = $"Available Soul Shards: <color=#FFD700><b>{MetaProgressionManager.Instance.Data.soulShards}</b></color>  <size=12><color=#A8C8FF>(Applies on Start Fresh Run)</color></size>";
        balTmp.fontSize = 15f;
        balTmp.alignment = TextAlignmentOptions.Center;
        balTmp.color = Color.white;

        var upgrades = MetaProgressionManager.Instance.GetWorkshopUpgrades();
        int shards = MetaProgressionManager.Instance.Data.soulShards;

        foreach (var upg in upgrades)
        {
            GameObject row = new GameObject($"Upg_{upg.index}", typeof(RectTransform), typeof(Image), typeof(Outline));
            row.transform.SetParent(workshopListRoot, false);
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 76f);
            row.GetComponent<Image>().color = new Color(0.13f, 0.18f, 0.29f, 0.98f);
            row.GetComponent<Outline>().effectColor = new Color(0.32f, 0.45f, 0.68f, 0.8f);

            GameObject infoGO = new GameObject("Info", typeof(RectTransform), typeof(TextMeshProUGUI));
            infoGO.transform.SetParent(row.transform, false);
            RectTransform ir = infoGO.GetComponent<RectTransform>();
            ir.anchorMin = Vector2.zero;
            ir.anchorMax = Vector2.one;
            ir.offsetMin = new Vector2(14f, 6f);
            ir.offsetMax = new Vector2(-175f, -6f);

            TextMeshProUGUI infoTmp = infoGO.GetComponent<TextMeshProUGUI>();
            infoTmp.text = $"<b>{upg.name}</b>  <color=#FFD700>[Lv.{upg.currentLevel}/{upg.maxLevel}]</color>\n<size=13><color=#B8D4F8>{upg.effectPerLevel}</color></size>";
            infoTmp.fontSize = 15.5f;
            infoTmp.alignment = TextAlignmentOptions.MidlineLeft;
            infoTmp.color = Color.white;

            bool maxed = upg.currentLevel >= upg.maxLevel;
            bool canAfford = !maxed && shards >= upg.nextCost;
            string btnLabel = maxed ? "MAXED" : $"UPGRADE ({upg.nextCost})";
            Color btnCol = maxed
                ? new Color(0.25f, 0.30f, 0.38f, 1f)
                : (canAfford ? new Color(0.48f, 0.26f, 0.78f, 1f) : new Color(0.26f, 0.24f, 0.34f, 1f));

            GameObject buyBtn = CreateStyledButton(row.transform, "BuyBtn", btnLabel, btnCol, 13.5f);
            RectTransform br = buyBtn.GetComponent<RectTransform>();
            br.anchorMin = new Vector2(1f, 0.5f);
            br.anchorMax = new Vector2(1f, 0.5f);
            br.pivot = new Vector2(1f, 0.5f);
            br.anchoredPosition = new Vector2(-12f, 0f);
            br.sizeDelta = new Vector2(150f, 44f);

            int capturedIdx = upg.index;
            Button b = buyBtn.GetComponent<Button>();
            b.interactable = canAfford;
            b.onClick.AddListener(() =>
            {
                MetaProgressionManager.Instance?.TryPurchaseWorkshopUpgrade(capturedIdx);
            });
        }
    }

    private void BuildAchievementsSubModal(Transform cardTransform)
    {
        achievementsPanel = CreateMenuSubModalFrame(cardTransform, "AchievementsModal", "ACHIEVEMENTS & RECORDS", new Color(1f, 0.82f, 0.28f, 0.95f), out Transform content);

        GameObject statsGO = new GameObject("LifetimeStats", typeof(RectTransform), typeof(TextMeshProUGUI));
        statsGO.transform.SetParent(content, false);
        RectTransform sr = statsGO.GetComponent<RectTransform>();
        sr.anchorMin = new Vector2(0f, 1f);
        sr.anchorMax = new Vector2(1f, 1f);
        sr.pivot = new Vector2(0.5f, 1f);
        sr.anchoredPosition = Vector2.zero;
        sr.sizeDelta = new Vector2(0f, 28f);
        achievementsStatsHeader = statsGO.GetComponent<TextMeshProUGUI>();
        achievementsStatsHeader.fontSize = 13.5f;
        achievementsStatsHeader.alignment = TextAlignmentOptions.Center;
        achievementsStatsHeader.color = new Color(0.85f, 0.92f, 1f, 1f);

        GameObject gridGO = new GameObject("AchGrid", typeof(RectTransform), typeof(GridLayoutGroup));
        gridGO.transform.SetParent(content, false);
        RectTransform gr = gridGO.GetComponent<RectTransform>();
        gr.anchorMin = Vector2.zero;
        gr.anchorMax = Vector2.one;
        gr.offsetMin = Vector2.zero;
        gr.offsetMax = new Vector2(0f, -34f);

        GridLayoutGroup glg = gridGO.GetComponent<GridLayoutGroup>();
        glg.cellSize = new Vector2(262f, 82f);
        glg.spacing = new Vector2(12f, 10f);
        glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = 2;
        achievementsListRoot = gridGO.transform;
    }

    private void RebuildAchievementsList()
    {
        if (achievementsListRoot == null || MetaProgressionManager.Instance == null) return;
        for (int i = achievementsListRoot.childCount - 1; i >= 0; i--)
        {
            Destroy(achievementsListRoot.GetChild(i).gameObject);
        }

        var d = MetaProgressionManager.Instance.Data;
        if (achievementsStatsHeader != null)
        {
            achievementsStatsHeader.text =
                $"Runs: <b>{d.totalRuns}</b>  |  Victories: <b>{d.totalVictories}</b>  |  Best Plane: <b>{d.highestPlane}</b>  |  Kills: <b>{d.totalKills}</b>  |  Merges: <b>{d.totalMerges}</b>";
        }

        foreach (var ach in MetaProgressionManager.Instance.GetAllAchievements())
        {
            bool unlocked = MetaProgressionManager.Instance.IsAchievementUnlocked(ach.id);
            GameObject card = new GameObject($"Ach_{ach.id}", typeof(RectTransform), typeof(Image), typeof(Outline));
            card.transform.SetParent(achievementsListRoot, false);
            card.GetComponent<Image>().color = unlocked
                ? new Color(0.12f, 0.26f, 0.22f, 0.98f)
                : new Color(0.13f, 0.16f, 0.24f, 0.98f);
            card.GetComponent<Outline>().effectColor = unlocked
                ? new Color(0.30f, 0.90f, 0.52f, 0.9f)
                : new Color(0.28f, 0.34f, 0.46f, 0.8f);

            GameObject txtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGO.transform.SetParent(card.transform, false);
            RectTransform tr = txtGO.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(10f, 6f);
            tr.offsetMax = new Vector2(-10f, -6f);

            string badge = unlocked
                ? "<color=#4DFF88>[UNLOCKED]</color>"
                : $"<color=#FFD700>[+{ach.shardReward} Shards]</color>";

            TextMeshProUGUI tmp = txtGO.GetComponent<TextMeshProUGUI>();
            tmp.text = $"<b>{ach.title}</b> {badge}\n<size=12><color=#C0D0E8>{ach.description}</color></size>";
            tmp.fontSize = 13.5f;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.color = Color.white;
        }
    }

    private void BuildSettingsSubModal(Transform cardTransform)
    {
        settingsPanel = CreateMenuSubModalFrame(cardTransform, "SettingsModal", "AUDIO & DISPLAY SETTINGS", new Color(0.55f, 0.85f, 1f, 0.95f), out Transform content);

        VerticalLayoutGroup vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 18f;
        vlg.padding = new RectOffset(16, 16, 16, 16);
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        float masterVal = AudioManager.Instance != null ? AudioManager.Instance.MasterVolume : 0.85f;
        float sfxVal = AudioManager.Instance != null ? AudioManager.Instance.SFXVolume : 0.80f;
        float bgmVal = AudioManager.Instance != null ? AudioManager.Instance.BGMVolume : 0.30f;

        CreateVolumeSliderRow(content, "Master Volume", masterVal, v => AudioManager.Instance?.SetMasterVolume(v));
        CreateVolumeSliderRow(content, "SFX Volume", sfxVal, v =>
        {
            AudioManager.Instance?.SetSFXVolume(v);
            AudioManager.Play(SFXType.ButtonClick);
        });
        CreateVolumeSliderRow(content, "Ambient BGM Volume", bgmVal, v => AudioManager.Instance?.SetBGMVolume(v));

        // Fullscreen Toggle Row
        GameObject fsBtn = CreateStyledButton(content, "FullscreenToggle",
            $"FULLSCREEN: {(Screen.fullScreen ? "ON" : "OFF")}",
            new Color(0.20f, 0.36f, 0.56f, 1f), 15.5f);
        fsBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 44f);
        TextMeshProUGUI fsTxt = fsBtn.GetComponentInChildren<TextMeshProUGUI>();
        fsBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            bool nextState = !Screen.fullScreen;
            Screen.fullScreen = nextState;
            AudioManager.Play(SFXType.ButtonClick);
            if (fsTxt != null) fsTxt.text = $"FULLSCREEN: {(nextState ? "ON" : "OFF")}";
        });
    }

    private void CreateVolumeSliderRow(Transform parent, string label, float initialVal, Action<float> onChanged)
    {
        GameObject row = new GameObject($"SliderRow_{label}", typeof(RectTransform), typeof(Image));
        row.transform.SetParent(parent, false);
        row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 58f);
        row.GetComponent<Image>().color = new Color(0.13f, 0.18f, 0.28f, 0.95f);

        GameObject lblGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        lblGO.transform.SetParent(row.transform, false);
        RectTransform lr = lblGO.GetComponent<RectTransform>();
        lr.anchorMin = new Vector2(0f, 0.5f);
        lr.anchorMax = new Vector2(0.45f, 0.5f);
        lr.offsetMin = new Vector2(14f, -20f);
        lr.offsetMax = new Vector2(0f, 20f);

        TextMeshProUGUI tmp = lblGO.GetComponent<TextMeshProUGUI>();
        tmp.text = $"{label}: <b>{Mathf.RoundToInt(initialVal * 100f)}%</b>";
        tmp.fontSize = 15f;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.color = Color.white;

        // Build clean Unity Slider
        GameObject sliderGO = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
        sliderGO.transform.SetParent(row.transform, false);
        RectTransform sr = sliderGO.GetComponent<RectTransform>();
        sr.anchorMin = new Vector2(0.46f, 0.5f);
        sr.anchorMax = new Vector2(1f, 0.5f);
        sr.offsetMin = new Vector2(8f, -12f);
        sr.offsetMax = new Vector2(-18f, 12f);

        GameObject bgGO = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bgGO.transform.SetParent(sliderGO.transform, false);
        RectTransform bgr = bgGO.GetComponent<RectTransform>();
        bgr.anchorMin = new Vector2(0f, 0.25f);
        bgr.anchorMax = new Vector2(1f, 0.75f);
        bgr.offsetMin = Vector2.zero;
        bgr.offsetMax = Vector2.zero;
        bgGO.GetComponent<Image>().color = new Color(0.06f, 0.08f, 0.14f, 1f);

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderGO.transform, false);
        RectTransform far = fillArea.GetComponent<RectTransform>();
        far.anchorMin = new Vector2(0f, 0.25f);
        far.anchorMax = new Vector2(1f, 0.75f);
        far.offsetMin = Vector2.zero;
        far.offsetMax = Vector2.zero;

        GameObject fillGO = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGO.transform.SetParent(fillArea.transform, false);
        RectTransform fr = fillGO.GetComponent<RectTransform>();
        fr.anchorMin = Vector2.zero;
        fr.anchorMax = Vector2.one;
        fr.offsetMin = Vector2.zero;
        fr.offsetMax = Vector2.zero;
        fillGO.GetComponent<Image>().color = new Color(0.25f, 0.72f, 0.98f, 1f);

        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderGO.transform, false);
        RectTransform har = handleArea.GetComponent<RectTransform>();
        har.anchorMin = Vector2.zero;
        har.anchorMax = Vector2.one;
        har.offsetMin = Vector2.zero;
        har.offsetMax = Vector2.zero;

        GameObject handleGO = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleGO.transform.SetParent(handleArea.transform, false);
        RectTransform hr = handleGO.GetComponent<RectTransform>();
        hr.sizeDelta = new Vector2(16f, 24f);
        Image handleImg = handleGO.GetComponent<Image>();
        handleImg.color = new Color(1f, 0.88f, 0.30f, 1f);

        Slider slider = sliderGO.GetComponent<Slider>();
        slider.fillRect = fr;
        slider.handleRect = hr;
        slider.targetGraphic = handleImg;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.SetValueWithoutNotify(initialVal);

        slider.onValueChanged.AddListener(val =>
        {
            tmp.text = $"{label}: <b>{Mathf.RoundToInt(val * 100f)}%</b>";
            onChanged?.Invoke(val);
        });
    }

    private GameObject CreateStyledButton(Transform parent, string name, string label, Color bgColor, float fontSize)
    {
        GameObject btnGO = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        btnGO.transform.SetParent(parent, false);

        Image img = btnGO.GetComponent<Image>();
        img.color = bgColor;

        Outline outline = btnGO.GetComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.65f);
        outline.effectDistance = new Vector2(2f, -2f);

        GameObject txtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGO.transform.SetParent(btnGO.transform, false);
        RectTransform txtRect = txtGO.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = new Vector2(6f, 2f);
        txtRect.offsetMax = new Vector2(-6f, -2f);

        TextMeshProUGUI tmp = txtGO.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;

        return btnGO;
    }

    private Canvas FindMainCanvas()
    {
        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj != null)
        {
            Canvas c = canvasObj.GetComponent<Canvas>();
            if (c != null) return c;
        }
        return FindAnyObjectByType<Canvas>();
    }

    // =========================================================
    // CORE GAMEPLAY LOOP & SCENE TRANSITIONS
    // =========================================================
    public void StartPreparationPhase()
    {
        IsCombatActive = false;
        IsMapActive = false;
        Time.timeScale = ActiveGameSpeed;
        
        MapUI mapUI = FindAnyObjectByType<MapUI>(FindObjectsInactive.Include);
        if (mapUI != null) mapUI.Hide();
        
        GameEvents.RaisePreparationPhaseStarted();
    }

    public void StartCombat()
    {
        if (IsMapActive)
        {
            Debug.LogWarning("Cannot start combat: Map Phase is active!");
            return;
        }

        DiceSpawner spawner = FindAnyObjectByType<DiceSpawner>();
        if (spawner != null && spawner.OccupiedCellCount == 0)
        {
            Debug.LogWarning("Cannot start combat: No dice on the board!");
            return;
        }

        AudioManager.Play(SFXType.ButtonClick);
        IsCombatActive = true;
        IsMapActive = false;
        Time.timeScale = ActiveGameSpeed;
        
        MapUI mapUI = FindAnyObjectByType<MapUI>(FindObjectsInactive.Include);
        if (mapUI != null) mapUI.Hide();

        if (ShopManager.Instance != null) ShopManager.Instance.HideShop();
        
        GameEvents.RaiseCombatStarted();
    }

    public void EndCombat()
    {
        IsCombatActive = false;
        GameEvents.RaiseCombatEnded();
        
        if (RewardManager.Instance != null)
        {
            RewardManager.RewardType rewardType = RewardManager.RewardType.Dice;
            
            if (MapManager.Instance != null && MapManager.Instance.currentNode != null)
            {
                NodeType nodeType = MapManager.Instance.currentNode.nodeType;
                if (nodeType == NodeType.Elite) rewardType = RewardManager.RewardType.Relic;
                else if (nodeType == NodeType.Boss) rewardType = RewardManager.RewardType.Skill;
            }
            
            RewardManager.Instance.GenerateRewards(rewardType);
        }
        else
        {
            FinishCombatPhase();
        }
    }

    public void FinishCombatPhase()
    {
        AdvanceTime();
        
        if (MapManager.Instance != null && MapManager.Instance.currentMap != null)
        {
            MapManager.Instance.CompleteCurrentNode();
        }
        else
        {
            GameEvents.RaisePreparationPhaseStarted();
        }
    }

    private void HandleDiceMerged(Dice owner, Dice mergedInto)
    {
        if (mergedInto == null) return;

        mergedInto.diceData?.passive?.OnDiceMerged(owner, mergedInto);

        if (mergedInto.diceData != null)
            mergedInto.PlayVFX(VFXType.Merge);

        int mergedLevel = mergedInto.runtimeStats != null ? mergedInto.runtimeStats.upgradeLevel : 0;
        ProcessDuplicatorOnMerge(mergedInto.diceData, mergedLevel);
    }

    public void ProcessDuplicatorOnMerge(DiceData mergedData, int mergedLevel)
    {
        if (RelicManager.Instance == null || mergedData == null) return;

        RelicManager.Instance.IncrementDuplicatorCounter();

        if (RelicManager.Instance.IsDuplicatorReady())
        {
            RuntimeDiceData duplicateData = new RuntimeDiceData(mergedData);
            duplicateData.upgradeLevel = mergedLevel;

            bool duplicated = false;

            DiceSpawner spawner = FindAnyObjectByType<DiceSpawner>();
            if (spawner != null)
            {
                Dice duplicatedDice = spawner.TrySpawnSpecificDice(mergedData);

                if (duplicatedDice != null)
                {
                    duplicatedDice.runtimeStats.upgradeLevel = mergedLevel;
                    duplicatedDice.UpdateVisuals();
                    duplicated = true;
                }
            }

            if (!duplicated && InventoryManager.Instance != null)
            {
                if (InventoryManager.Instance.AddDice(duplicateData))
                {
                    duplicated = true;
                }
            }

            RelicManager.Instance.ResetDuplicatorCounter();
        }
    }

    void AdvanceTime()
    {
        currentHour++;
        if (currentHour > maxHoursPerDay)
        {
            currentHour = 1;
            currentDay++;
        }

        GameEvents.OnTimeChanged?.Invoke(currentDay, currentHour);
    }

    public void StartFreshRunImmediate()
    {
        _skipMainMenuOnReload = true;
        Restart();
    }

    public void ReloadToMainMenu()
    {
        _skipMainMenuOnReload = false;
        Restart();
    }

    public void Restart()
    {
        Time.timeScale = ActiveGameSpeed;
        currentDay = 1;
        currentHour = 1;
        IsCombatActive = false;

        ResetPersistentState();

        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    public void GameOver()
    {
        IsCombatActive = false;
        Time.timeScale = 0f;
        GameEvents.RaiseGameOver();
    }

    public void ShowMap()
    {
        IsCombatActive = false;
        IsRewardPhaseActive = false;
        IsMapActive = true;
        Time.timeScale = ActiveGameSpeed;
        
        MapUI mapUI = FindAnyObjectByType<MapUI>(FindObjectsInactive.Include);
        if (mapUI != null)
        {
            mapUI.Show();
        }
        else
        {
            Debug.LogError("MapUI not found!");
        }
    }
}
