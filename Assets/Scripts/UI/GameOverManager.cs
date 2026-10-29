using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class GameOverManager : MonoBehaviour
{
    public GameObject gameOverPanel;
    private GameObject runtimeSummaryModal;

    void Start()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        GameEvents.OnPlayerDied += ShowGameOver;
    }

    void OnDestroy()
    {
        GameEvents.OnPlayerDied -= ShowGameOver;
    }

    void ShowGameOver()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false); // Replace legacy panel with rich Run Summary modal
        }

        BuildAndShowRunSummaryModal();
        Time.timeScale = 0f;
    }

    private void BuildAndShowRunSummaryModal()
    {
        if (runtimeSummaryModal != null)
        {
            Destroy(runtimeSummaryModal);
        }

        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            if (gameOverPanel != null) gameOverPanel.SetActive(true);
            return;
        }

        int shardsEarned = MetaProgressionManager.Instance != null
            ? MetaProgressionManager.Instance.AwardRunEndShards(false)
            : 0;
        int totalShards = MetaProgressionManager.Instance != null
            ? MetaProgressionManager.Instance.Data.soulShards
            : shardsEarned;
        int plane = MapManager.Instance != null ? MapManager.Instance.currentPlane : 1;
        int stage = MapManager.Instance != null ? (MapManager.Instance.currentLayerIndex + 1) : 1;
        int kills = MetaProgressionManager.Instance != null ? MetaProgressionManager.Instance.RunKills : 0;
        int merges = MetaProgressionManager.Instance != null ? MetaProgressionManager.Instance.RunMerges : 0;
        int relics = RelicManager.Instance != null ? RelicManager.Instance.collectedRelics.Count : 0;
        int gold = PlayerCurrency.Instance != null ? PlayerCurrency.Instance.CurrentGold : 0;

        runtimeSummaryModal = new GameObject("DefeatRunSummaryModal", typeof(RectTransform), typeof(Image));
        runtimeSummaryModal.transform.SetParent(canvas.transform, false);
        runtimeSummaryModal.transform.SetAsLastSibling();

        RectTransform rootRect = runtimeSummaryModal.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        runtimeSummaryModal.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.08f, 0.90f);

        GameObject card = new GameObject("SummaryCard", typeof(RectTransform), typeof(Image), typeof(Outline));
        card.transform.SetParent(runtimeSummaryModal.transform, false);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(540f, 410f);
        card.GetComponent<Image>().color = new Color(0.11f, 0.14f, 0.22f, 0.99f);

        Outline outline = card.GetComponent<Outline>();
        outline.effectColor = new Color(0.92f, 0.28f, 0.34f, 0.95f);
        outline.effectDistance = new Vector2(3f, -3f);

        // Title
        GameObject titleGO = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleGO.transform.SetParent(card.transform, false);
        RectTransform titleRect = titleGO.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -22f);
        titleRect.sizeDelta = new Vector2(-40f, 46f);

        TextMeshProUGUI titleTmp = titleGO.GetComponent<TextMeshProUGUI>();
        titleTmp.text = "DEFEAT - RUN SUMMARY";
        titleTmp.fontSize = 30f;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color = new Color(1f, 0.35f, 0.38f, 1f);

        // Body stats
        GameObject bodyGO = new GameObject("StatsBody", typeof(RectTransform), typeof(TextMeshProUGUI));
        bodyGO.transform.SetParent(card.transform, false);
        RectTransform bodyRect = bodyGO.GetComponent<RectTransform>();
        bodyRect.anchorMin = new Vector2(0f, 0.34f);
        bodyRect.anchorMax = new Vector2(1f, 0.80f);
        bodyRect.offsetMin = new Vector2(36f, 0f);
        bodyRect.offsetMax = new Vector2(-36f, 0f);

        TextMeshProUGUI bodyTmp = bodyGO.GetComponent<TextMeshProUGUI>();
        bodyTmp.fontSize = 18f;
        bodyTmp.alignment = TextAlignmentOptions.Center;
        bodyTmp.color = new Color(0.90f, 0.94f, 1f, 1f);
        bodyTmp.text =
            $"<color=#A8C8FF>Reached:</color> <b>Plane {plane} - Stage {stage}</b>\n" +
            $"<color=#A8C8FF>Enemies Defeated:</color> <b>{kills}</b>   |   <color=#A8C8FF>Dice Merged:</color> <b>{merges}</b>\n" +
            $"<color=#A8C8FF>Relics Collected:</color> <b>{relics}</b>   |   <color=#A8C8FF>Final Gold:</color> <b>{gold}g</b>\n\n" +
            $"<size=21><color=#FFD700><b>Soul Shards Earned: +{shardsEarned}</b></color></size>\n" +
            $"<size=14><color=#88CCFF>(Total Soul Shards: {totalShards} - Spend in Main Menu Workshop!)</color></size>";

        // Buttons
        CreateActionBtn(card.transform, "TryAgainBtn", "TRY AGAIN (NEW RUN)", new Color(0.18f, 0.68f, 0.36f, 1f), new Vector2(0f, 82f), () =>
        {
            AudioManager.Play(SFXType.ButtonClick);
            if (runtimeSummaryModal != null) Destroy(runtimeSummaryModal);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartFreshRunImmediate();
            }
            else
            {
                RestartGame();
            }
        });

        CreateActionBtn(card.transform, "MainMenuBtn", "MAIN MENU & WORKSHOP", new Color(0.24f, 0.38f, 0.58f, 1f), new Vector2(0f, 22f), () =>
        {
            AudioManager.Play(SFXType.ButtonClick);
            if (runtimeSummaryModal != null) Destroy(runtimeSummaryModal);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ReloadToMainMenu();
            }
            else
            {
                ReturnToMainMenu();
            }
        });
    }

    private void CreateActionBtn(Transform parent, string name, string label, Color bgCol, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnGO = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        btnGO.transform.SetParent(parent, false);
        RectTransform rt = btnGO.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(380f, 46f);

        btnGO.GetComponent<Image>().color = bgCol;
        Outline ol = btnGO.GetComponent<Outline>();
        ol.effectColor = new Color(0f, 0f, 0f, 0.65f);
        ol.effectDistance = new Vector2(2f, -2f);

        btnGO.GetComponent<Button>().onClick.AddListener(onClick);

        GameObject txtGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGO.transform.SetParent(btnGO.transform, false);
        RectTransform tr = txtGO.GetComponent<RectTransform>();
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = txtGO.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 18f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ReloadToMainMenu();
            return;
        }

        GameManager.ResetPersistentState();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        GameManager.ResetPersistentState();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
