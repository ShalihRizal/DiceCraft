using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public enum AdaptiveMutationType
{
    None,
    MoltenCarapace,  // Counters Fire
    GlacialSunder,   // Counters Ice / Shield
    AntitoxinGlands, // Counters Poison
    IronPlating,     // Counters Crit / Assassin
    KineticMesh      // Counters Swarm / Rapid-Fire
}

/// <summary>
/// Dynamic non-mainstream Ascension/Heat mechanic.
/// Rather than static numerical enemy buffs, this engine analyzes the player's active dice board
/// and breeds telegraphed enemy counter-mutations if the player is forcing a monolithic build (>35% dominance).
/// Overcoming mutated encounters awards bonus SkillDice & gold.
/// </summary>
public class DarwinianAdaptationManager : MonoBehaviour
{
    private static DarwinianAdaptationManager _instance;
    public static DarwinianAdaptationManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<DarwinianAdaptationManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("DarwinianAdaptationManager");
                    _instance = go.AddComponent<DarwinianAdaptationManager>();
                }
            }
            return _instance;
        }
    }

    public AdaptiveMutationType ActiveMutation { get; private set; } = AdaptiveMutationType.None;
    public string CurrentMutationDescription { get; private set; } = "";

    public static event Action<AdaptiveMutationType, string> OnMutationActive;
    private GameObject hudMutationBanner;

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

    private void OnEnable()
    {
        GameEvents.OnCombatStarted += EvaluateAndMutate;
        GameEvents.OnCombatEnded += HandleCombatEnded;
    }

    private void OnDisable()
    {
        GameEvents.OnCombatStarted -= EvaluateAndMutate;
        GameEvents.OnCombatEnded -= HandleCombatEnded;
    }

    /// <summary>
    /// Evaluates the player's active dice composition and triggers counter-mutations if build-forcing is detected.
    /// </summary>
    public void EvaluateAndMutate()
    {
        ActiveMutation = AdaptiveMutationType.None;
        CurrentMutationDescription = "";

        // Check if difficulty or stage warrants adaptation
        int stage = MapManager.Instance != null ? (MapManager.Instance.currentLayerIndex + 1) : 1;
        int diffLevel = DifficultyManager.Instance != null ? DifficultyManager.Instance.currentLevel : 1;
        if (stage < 2 && diffLevel <= 1)
        {
            HideMutationBanner();
            return;
        }

        Dice[] activeDice = FindObjectsByType<Dice>(FindObjectsInactive.Exclude);
        if (activeDice == null || activeDice.Length == 0)
        {
            HideMutationBanner();
            return;
        }

        int totalDice = 0;
        int fireCount = 0;
        int iceCount = 0;
        int poisonCount = 0;
        int critCount = 0;
        int rapidCount = 0;

        foreach (var d in activeDice)
        {
            if (d == null || !d.gameObject.activeInHierarchy || d.diceData == null) continue;
            totalDice++;

            var passive = d.diceData.passive;
            if (passive is FirePassive) fireCount++;
            else if (passive is IcePassive) iceCount++;
            else if (passive is PoisonPassive) poisonCount++;
            else if (passive is AssassinPassive || (d.runtimeStats != null && d.runtimeStats.critChance >= 0.25f)) critCount++;

            if (d.runtimeStats != null && d.runtimeStats.fireInterval <= 0.6f) rapidCount++;
        }

        if (totalDice == 0)
        {
            HideMutationBanner();
            return;
        }

        float fireRatio = (float)fireCount / totalDice;
        float iceRatio = (float)iceCount / totalDice;
        float poisonRatio = (float)poisonCount / totalDice;
        float critRatio = (float)critCount / totalDice;
        float rapidRatio = (float)rapidCount / totalDice;

        // Threshold for mutation: >= 35% dominance in any single archetype
        const float threshold = 0.35f;

        if (fireRatio >= threshold)
        {
            ActiveMutation = AdaptiveMutationType.MoltenCarapace;
            CurrentMutationDescription = "Molten Carapace: Enemies absorb 35% Fire DMG and singe attackers.";
        }
        else if (iceRatio >= threshold)
        {
            ActiveMutation = AdaptiveMutationType.GlacialSunder;
            CurrentMutationDescription = "Glacial Sunder: Enemy attacks deal +2 bonus damage to shields.";
        }
        else if (poisonRatio >= threshold)
        {
            ActiveMutation = AdaptiveMutationType.AntitoxinGlands;
            CurrentMutationDescription = "Antitoxin Glands: Poison DoT reduced by 50% & capped at 4 stacks.";
        }
        else if (critRatio >= threshold)
        {
            ActiveMutation = AdaptiveMutationType.IronPlating;
            CurrentMutationDescription = "Iron Plating: Hardened armor neutralizes critical strike bonus damage.";
        }
        else if (rapidRatio >= threshold && totalDice >= 3)
        {
            ActiveMutation = AdaptiveMutationType.KineticMesh;
            CurrentMutationDescription = "Kinetic Mesh: High-impact dispersion absorbs 1 flat DMG per attack.";
        }

        if (ActiveMutation != AdaptiveMutationType.None)
        {
            ShowMutationBanner(ActiveMutation, CurrentMutationDescription);
            OnMutationActive?.Invoke(ActiveMutation, CurrentMutationDescription);
            AudioManager.Play(SFXType.BossAlert, 0.15f);
            Debug.Log($"🧬 [Darwinian Adaptation] Enemy counter-mutation triggered: {ActiveMutation} ({CurrentMutationDescription})");
        }
        else
        {
            HideMutationBanner();
        }
    }

    /// <summary>
    /// Modifies incoming projectile or passive damage dealt to enemies.
    /// </summary>
    public float ApplyDamageMitigation(Enemy target, Dice sourceDice, float originalDamage, bool isCrit, CombatDamageType type)
    {
        if (ActiveMutation == AdaptiveMutationType.None || originalDamage <= 0f) return originalDamage;

        float result = originalDamage;

        if (ActiveMutation == AdaptiveMutationType.MoltenCarapace)
        {
            if (type == CombatDamageType.Fire || (sourceDice != null && sourceDice.diceData != null && sourceDice.diceData.passive is FirePassive))
            {
                result *= 0.65f; // -35% Fire damage
            }
        }
        else if (ActiveMutation == AdaptiveMutationType.IronPlating)
        {
            if (isCrit)
            {
                result *= 0.5f; // Removes the 2.0x crit multiplier bonus
            }
        }
        else if (ActiveMutation == AdaptiveMutationType.KineticMesh)
        {
            result = Mathf.Max(1f, result - 1f); // Flat -1 damage reduction
        }

        return result;
    }

    /// <summary>
    /// Modifies poison tick damage and stack cap if Antitoxin Glands is active.
    /// </summary>
    public float ApplyPoisonMitigation(float dotDamage, ref int currentStacks)
    {
        if (ActiveMutation == AdaptiveMutationType.AntitoxinGlands)
        {
            currentStacks = Mathf.Min(currentStacks, 4);
            return Mathf.Max(1f, Mathf.Round(dotDamage * 0.5f));
        }
        return dotDamage;
    }

    /// <summary>
    /// Modifies enemy attack damage dealt to player shields if Glacial Sunder is active.
    /// </summary>
    public float ApplyEnemyShieldBonusDamage(float baseDamage)
    {
        if (ActiveMutation == AdaptiveMutationType.GlacialSunder)
        {
            return baseDamage + 2f;
        }
        return baseDamage;
    }

    private void HandleCombatEnded()
    {
        // If the player overcame an adapted mutation encounter, award evolutionary breakthrough bonus!
        if (ActiveMutation != AdaptiveMutationType.None)
        {
            if (PlayerHealth.Instance != null && PlayerHealth.Instance.currentHealth > 0)
            {
                CombatEventBus.Telemetry.RecordMutationOvercome();

                // Award 1 SkillDice
                if (InventoryManager.Instance != null)
                {
                    InventoryManager.Instance.AddSkillDice(1);
                }

                // Award bonus gold
                if (PlayerCurrency.Instance != null)
                {
                    PlayerCurrency.Instance.AddGold(10);
                }

                Debug.Log($"🏆 [Darwinian Adaptation] Overcame {ActiveMutation}! Awarded +1 SkillDice & 10g.");
            }
        }

        HideMutationBanner();
        ActiveMutation = AdaptiveMutationType.None;
    }

    // =========================================================================
    // PRESENTATION BANNER (Sleek telegraphed combat notification)
    // =========================================================================
    private void ShowMutationBanner(AdaptiveMutationType mutation, string desc)
    {
        Canvas canvas = FindMainCanvas();
        if (canvas == null) return;

        if (hudMutationBanner == null)
        {
            hudMutationBanner = new GameObject("HUD_DarwinianBanner", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Outline));
            hudMutationBanner.transform.SetParent(canvas.transform, false);

            RectTransform rt = hudMutationBanner.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -60f);
            rt.sizeDelta = new Vector2(520f, 32f);

            hudMutationBanner.GetComponent<UnityEngine.UI.Image>().color = new Color(0.18f, 0.08f, 0.12f, 0.95f);
            UnityEngine.UI.Outline outline = hudMutationBanner.GetComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(0.95f, 0.28f, 0.38f, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);

            GameObject tGO = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            tGO.transform.SetParent(hudMutationBanner.transform, false);
            RectTransform trt = tGO.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8f, 0f);
            trt.offsetMax = new Vector2(-8f, 0f);

            TextMeshProUGUI tmp = tGO.GetComponent<TextMeshProUGUI>();
            tmp.fontSize = 12f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.82f, 0.85f);
        }

        hudMutationBanner.SetActive(true);
        TextMeshProUGUI text = hudMutationBanner.GetComponentInChildren<TextMeshProUGUI>();
        if (text != null)
        {
            text.text = $"🧬 <color=#FF4466>ADAPTATION:</color> {desc}";
        }
    }

    private void HideMutationBanner()
    {
        if (hudMutationBanner != null)
        {
            hudMutationBanner.SetActive(false);
        }
    }

    private static Canvas FindMainCanvas()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
        if (canvases == null || canvases.Length == 0) return null;

        foreach (var c in canvases)
        {
            if (c.isRootCanvas && c.renderMode != RenderMode.WorldSpace)
                return c;
        }
        return canvases[0];
    }
}
