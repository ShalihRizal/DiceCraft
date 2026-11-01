using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Authoritative presenter for the end-of-run summary modal across both Victory and Defeat.
/// Grounded in real telemetry (damage, kills, merges, relics, dice loadout, soul shards).
/// </summary>
public class RunSummaryManager : MonoBehaviour
{
    private static RunSummaryManager _instance;
    private static GameObject _activeSummaryModal;
    private static bool _isSummaryActive = false;

    public static bool IsSummaryActive => _isSummaryActive;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _isSummaryActive = false;
        _activeSummaryModal = null;
    }

    /// <summary>
    /// Displays the unified Run Summary modal for Victory or Defeat.
    /// Handles duplicate guards, audio cues, pause management, and loadout inspection.
    /// </summary>
    public static void ShowRunSummary(bool isVictory)
    {
        if (_isSummaryActive && _activeSummaryModal != null) return;
        _isSummaryActive = true;

        Canvas canvas = FindMainCanvas();
        if (canvas == null)
        {
            Debug.LogWarning("[RunSummaryManager] No Canvas found in scene to mount summary modal.");
            _isSummaryActive = false;
            return;
        }

        // Award soul shards via meta progression
        int shardsEarned = MetaProgressionManager.Instance != null
            ? MetaProgressionManager.Instance.AwardRunEndShards(isVictory)
            : 0;
        int totalShards = MetaProgressionManager.Instance != null
            ? MetaProgressionManager.Instance.Data.soulShards
            : shardsEarned;

        int plane = MapManager.Instance != null ? MapManager.Instance.currentPlane : 1;
        int maxPlanes = MapManager.MaxPlanes;
        int stage = MapManager.Instance != null ? (MapManager.Instance.currentLayerIndex + 1) : 1;
        int totalStages = (MapManager.Instance != null && MapManager.Instance.currentMap != null) ? MapManager.Instance.currentMap.Count : 8;

        float damageDealt = CombatEventBus.Telemetry.TotalDamageDealt;
        float damageTaken = CombatEventBus.Telemetry.TotalDamageTaken;
        int kills = CombatEventBus.Telemetry.EnemiesDefeated > 0 
            ? CombatEventBus.Telemetry.EnemiesDefeated 
            : (MetaProgressionManager.Instance != null ? MetaProgressionManager.Instance.RunKills : 0);
        int merges = CombatEventBus.Telemetry.DiceMerged > 0 
            ? CombatEventBus.Telemetry.DiceMerged 
            : (MetaProgressionManager.Instance != null ? MetaProgressionManager.Instance.RunMerges : 0);
        int relicsCount = RelicManager.Instance != null ? RelicManager.Instance.collectedRelics.Count : 0;
        int gold = PlayerCurrency.Instance != null ? PlayerCurrency.Instance.CurrentGold : 0;
        int mutations = CombatEventBus.Telemetry.MutationsOvercome;

        // Inspect active board dice
        Dice[] activeDice = Object.FindObjectsByType<Dice>(FindObjectsInactive.Exclude);
        List<Dice> boardDice = new List<Dice>();
        if (activeDice != null)
        {
            foreach (var d in activeDice)
            {
                if (d != null && d.gameObject.activeInHierarchy && d.diceData != null)
                {
                    boardDice.Add(d);
                }
            }
        }

        // Destroy any existing modal
        if (_activeSummaryModal != null)
        {
            Destroy(_activeSummaryModal);
        }

        // SFX cue
        AudioManager.Play(isVictory ? SFXType.Victory : SFXType.GameOver, 0f);

        // 1. Root Overlay
        _activeSummaryModal = new GameObject("RunSummaryModal", typeof(RectTransform), typeof(Image), typeof(Canvas), typeof(GraphicRaycaster));
        _activeSummaryModal.transform.SetParent(canvas.transform, false);
        _activeSummaryModal.transform.SetAsLastSibling();

        Canvas modalCanvas = _activeSummaryModal.GetComponent<Canvas>();
        modalCanvas.overrideSorting = true;
        modalCanvas.sortingOrder = 1000;

        RectTransform rootRect = _activeSummaryModal.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        _activeSummaryModal.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.06f, 0.92f);

        // 2. Main Card
        GameObject card = new GameObject("SummaryCard", typeof(RectTransform), typeof(Image), typeof(Outline));
        card.transform.SetParent(_activeSummaryModal.transform, false);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(620f, 490f);
        card.GetComponent<Image>().color = new Color(0.09f, 0.12f, 0.18f, 0.98f);

        Outline outline = card.GetComponent<Outline>();
        outline.effectColor = isVictory
            ? new Color(1f, 0.82f, 0.22f, 0.95f)
            : new Color(0.92f, 0.28f, 0.34f, 0.95f);
        outline.effectDistance = new Vector2(3f, -3f);

        // 3. Header Banner
        GameObject headerGO = new GameObject("Header", typeof(RectTransform), typeof(TextMeshProUGUI));
        headerGO.transform.SetParent(card.transform, false);
        RectTransform headerRect = headerGO.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = new Vector2(0f, -18f);
        headerRect.sizeDelta = new Vector2(-40f, 44f);

        TextMeshProUGUI headerTmp = headerGO.GetComponent<TextMeshProUGUI>();
        headerTmp.text = isVictory ? "VICTORY! ALL PLANES CONQUERED!" : "DEFEAT - RUN SUMMARY";
        headerTmp.fontSize = 26f;
        headerTmp.fontStyle = FontStyles.Bold;
        headerTmp.alignment = TextAlignmentOptions.Center;
        headerTmp.color = isVictory ? new Color(1f, 0.88f, 0.35f) : new Color(1f, 0.45f, 0.50f);

        // Subtitle
        GameObject subGO = new GameObject("Subtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        subGO.transform.SetParent(card.transform, false);
        RectTransform subRect = subGO.GetComponent<RectTransform>();
        subRect.anchorMin = new Vector2(0f, 1f);
        subRect.anchorMax = new Vector2(1f, 1f);
        subRect.pivot = new Vector2(0.5f, 1f);
        subRect.anchoredPosition = new Vector2(0f, -62f);
        subRect.sizeDelta = new Vector2(-40f, 26f);

        TextMeshProUGUI subTmp = subGO.GetComponent<TextMeshProUGUI>();
        subTmp.text = isVictory
            ? $"Completed all {maxPlanes} Planes of the Gauntlet!"
            : $"Fell in Plane {plane}/{maxPlanes} | Stage {stage}/{totalStages}";
        subTmp.fontSize = 15f;
        subTmp.alignment = TextAlignmentOptions.Center;
        subTmp.color = new Color(0.75f, 0.82f, 0.95f);

        // 4. Stats Content Grid
        GameObject statsGO = new GameObject("StatsGrid", typeof(RectTransform), typeof(TextMeshProUGUI));
        statsGO.transform.SetParent(card.transform, false);
        RectTransform statsRect = statsGO.GetComponent<RectTransform>();
        statsRect.anchorMin = new Vector2(0f, 0.42f);
        statsRect.anchorMax = new Vector2(1f, 0.84f);
        statsRect.offsetMin = new Vector2(30f, 0f);
        statsRect.offsetMax = new Vector2(-30f, 0f);

        TextMeshProUGUI statsTmp = statsGO.GetComponent<TextMeshProUGUI>();
        statsTmp.fontSize = 15.5f;
        statsTmp.richText = true;
        statsTmp.lineSpacing = 16f;
        statsTmp.alignment = TextAlignmentOptions.Center;
        statsTmp.text =
            $"<color=#88CCFF>Total Damage Dealt:</color> <b>{NumberFormatter.FormatNumber(damageDealt)}</b>      |      <color=#88CCFF>Damage Taken:</color> <b>{NumberFormatter.FormatNumber(damageTaken)}</b>\n" +
            $"<color=#88CCFF>Enemies Defeated:</color> <b>{kills}</b>      |      <color=#88CCFF>Dice Merged:</color> <b>{merges}</b>\n" +
            $"<color=#88CCFF>Relics Collected:</color> <b>{relicsCount}</b>      |      <color=#88CCFF>Gold Remaining:</color> <b>{gold}g</b>" +
            (mutations > 0 ? $"      |      <color=#FF8899>Adaptations Beaten:</color> <b>{mutations}</b>\n\n" : "\n\n") +
            $"<size=20><color=#FFD700><b>SkillDice Earned: +{shardsEarned}</b></color></size>  <size=14><color=#77BBDD>(Total: {totalShards})</color></size>";

        // 5. Active Dice Loadout Section
        GameObject loadoutTitleGO = new GameObject("LoadoutTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        loadoutTitleGO.transform.SetParent(card.transform, false);
        RectTransform ltRect = loadoutTitleGO.GetComponent<RectTransform>();
        ltRect.anchorMin = new Vector2(0f, 0.36f);
        ltRect.anchorMax = new Vector2(1f, 0.36f);
        ltRect.pivot = new Vector2(0.5f, 0.5f);
        ltRect.anchoredPosition = new Vector2(0f, 0f);
        ltRect.sizeDelta = new Vector2(-40f, 24f);

        TextMeshProUGUI ltTmp = loadoutTitleGO.GetComponent<TextMeshProUGUI>();
        ltTmp.text = $"FINAL LOADOUT ({boardDice.Count} Active Dice):";
        ltTmp.fontSize = 14f;
        ltTmp.fontStyle = FontStyles.Bold;
        ltTmp.alignment = TextAlignmentOptions.Center;
        ltTmp.color = new Color(0.85f, 0.92f, 1f);

        // Loadout list text
        GameObject loadoutListGO = new GameObject("LoadoutList", typeof(RectTransform), typeof(TextMeshProUGUI));
        loadoutListGO.transform.SetParent(card.transform, false);
        RectTransform llRect = loadoutListGO.GetComponent<RectTransform>();
        llRect.anchorMin = new Vector2(0f, 0.20f);
        llRect.anchorMax = new Vector2(1f, 0.34f);
        llRect.offsetMin = new Vector2(30f, 0f);
        llRect.offsetMax = new Vector2(-30f, 0f);

        TextMeshProUGUI llTmp = loadoutListGO.GetComponent<TextMeshProUGUI>();
        llTmp.fontSize = 13.5f;
        llTmp.alignment = TextAlignmentOptions.Center;
        llTmp.color = new Color(0.78f, 0.85f, 0.95f);

        if (boardDice.Count == 0)
        {
            llTmp.text = "<color=#888888>(No active dice on board at end of run)</color>";
        }
        else
        {
            List<string> entries = new List<string>();
            foreach (var d in boardDice)
            {
                int lvl = d.runtimeStats != null ? d.runtimeStats.upgradeLevel : 0;
                int pips = lvl + 1;
                string name = d.diceData != null ? d.diceData.diceName : "Dice";
                entries.Add($"<b>{name}</b> <color=#FFD700>[{pips}*]</color>");
            }
            llTmp.text = string.Join("   *   ", entries);
        }

        // 6. Action Buttons Container
        GameObject btnContainer = new GameObject("BtnContainer", typeof(RectTransform));
        btnContainer.transform.SetParent(card.transform, false);
        RectTransform bcRect = btnContainer.GetComponent<RectTransform>();
        bcRect.anchorMin = new Vector2(0f, 0f);
        bcRect.anchorMax = new Vector2(1f, 0f);
        bcRect.pivot = new Vector2(0.5f, 0f);
        bcRect.anchoredPosition = new Vector2(0f, 18f);
        bcRect.sizeDelta = new Vector2(-40f, 54f);

        // Button 1: Play Again
        CreateButton(
            btnContainer.transform,
            "PlayAgainBtn",
            "PLAY AGAIN",
            new Vector2(-130f, 0f),
            new Vector2(230f, 46f),
            new Color(0.18f, 0.68f, 0.36f, 1f),
            () =>
            {
                AudioManager.Play(SFXType.ButtonClick);
                CloseSummaryModal();
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.StartFreshRunImmediate();
                }
            }
        );

        // Button 2: Main Menu & Workshop
        CreateButton(
            btnContainer.transform,
            "MainMenuBtn",
            "MENU & WORKSHOP",
            new Vector2(130f, 0f),
            new Vector2(230f, 46f),
            new Color(0.24f, 0.34f, 0.52f, 1f),
            () =>
            {
                AudioManager.Play(SFXType.ButtonClick);
                CloseSummaryModal();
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

        Time.timeScale = 0f;
    }

    public static void CloseSummaryModal()
    {
        _isSummaryActive = false;
        if (_activeSummaryModal != null)
        {
            Destroy(_activeSummaryModal);
            _activeSummaryModal = null;
        }

        if (GameManager.Instance != null)
        {
            Time.timeScale = GameManager.Instance.ActiveGameSpeed;
        }
        else
        {
            Time.timeScale = 1f;
        }
    }

    private static void CreateButton(
        Transform parent,
        string goName,
        string label,
        Vector2 anchoredPos,
        Vector2 size,
        Color bgColor,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnGO = new GameObject(goName, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        btnGO.transform.SetParent(parent, false);

        RectTransform rt = btnGO.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        btnGO.GetComponent<Image>().color = bgColor;

        Outline outline = btnGO.GetComponent<Outline>();
        outline.effectColor = new Color(0.05f, 0.08f, 0.15f, 0.95f);
        outline.effectDistance = new Vector2(2f, -2f);

        Button btn = btnGO.GetComponent<Button>();
        btn.onClick.AddListener(onClick);

        GameObject txtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGO.transform.SetParent(btnGO.transform, false);
        RectTransform txtRect = txtGO.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = Vector2.zero;
        txtRect.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = txtGO.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 17f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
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
