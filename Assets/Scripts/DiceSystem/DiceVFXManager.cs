using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using DG.Tweening;

public class DiceVFXManager : MonoBehaviour
{
    private static DiceVFXManager _instance;
    private static bool _isShuttingDown;
    private static readonly Dictionary<string, Sprite> _cachedSprites = new Dictionary<string, Sprite>();

    public static bool HasInstance => _instance != null && !_isShuttingDown;

    public static DiceVFXManager Instance
    {
        get
        {
            if (_isShuttingDown || !Application.isPlaying) return _instance;
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<DiceVFXManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("DiceVFXManager");
                    _instance = go.AddComponent<DiceVFXManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return _instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _isShuttingDown = false;
    }

    public struct DiceVisualTheme
    {
        public Color primaryColor;
        public Color secondaryColor;
        public Sprite projectileSprite;
        public bool spinProjectile;
        public float trailWidth;
    }

    private Sprite ringSprite;
    private Sprite starSprite;
    private Sprite crownSprite;
    private Sprite crosshairSprite;
    private Sprite poisonSkullSprite;
    private Sprite softGlowSprite;

    private readonly Dictionary<string, Sprite> projSprites = new Dictionary<string, Sprite>();
    private Material defaultLineMaterial;

    private float _lastUpgradeVfxTime = -10f;
    private Vector3 _lastUpgradeVfxPos;

    void Awake()
    {
        _isShuttingDown = false;
        DOTween.SetTweensCapacity(1250, 250);
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        if (Application.isPlaying)
        {
            DontDestroyOnLoad(gameObject);
        }
        LoadSprites();
    }

    void OnEnable()
    {
        CombatEventBus.OnDamageDealt += HandleCombatDamageDealt;
        CombatEventBus.OnDamageReceived += HandleCombatDamageReceived;
        CombatEventBus.OnDamageBlocked += HandleCombatDamageBlocked;
        CombatEventBus.OnUnitHealed += HandleCombatHealed;
        CombatEventBus.OnShieldGained += HandleCombatShieldGained;
        CombatEventBus.OnShieldAbsorbed += HandleCombatShieldAbsorbed;
        CombatEventBus.OnPoisonApplied += HandleCombatPoisonApplied;
        CombatEventBus.OnPoisonTick += HandleCombatPoisonTick;
        CombatEventBus.OnGoldGained += HandleCombatGoldGained;
    }

    void OnDisable()
    {
        CombatEventBus.OnDamageDealt -= HandleCombatDamageDealt;
        CombatEventBus.OnDamageReceived -= HandleCombatDamageReceived;
        CombatEventBus.OnDamageBlocked -= HandleCombatDamageBlocked;
        CombatEventBus.OnUnitHealed -= HandleCombatHealed;
        CombatEventBus.OnShieldGained -= HandleCombatShieldGained;
        CombatEventBus.OnShieldAbsorbed -= HandleCombatShieldAbsorbed;
        CombatEventBus.OnPoisonApplied -= HandleCombatPoisonApplied;
        CombatEventBus.OnPoisonTick -= HandleCombatPoisonTick;
        CombatEventBus.OnGoldGained -= HandleCombatGoldGained;
    }

    private void HandleCombatDamageDealt(CombatEventPayload p)
    {
        Color textCol = p.isCrit ? new Color(1f, 0.28f, 0.22f) : Color.white;
        switch (p.damageType)
        {
            case CombatDamageType.Fire: textCol = p.isCrit ? new Color(1f, 0.35f, 0.15f) : new Color(1f, 0.55f, 0.20f); break;
            case CombatDamageType.Ice: textCol = new Color(0.40f, 0.88f, 1f); break;
            case CombatDamageType.Electro: textCol = new Color(0.82f, 0.52f, 1f); break;
            case CombatDamageType.Poison: textCol = new Color(0.45f, 0.98f, 0.25f); break;
            case CombatDamageType.Dark: textCol = new Color(0.95f, 0.35f, 0.65f); break;
        }

        string text = p.isCrit ? $"CRIT! {NumberFormatter.FormatNumber(p.amount)}" : NumberFormatter.FormatNumber(p.amount);
        int size = p.isCrit ? 36 : 28;
        SpawnFloatingTextAt(p.worldPosition + Vector3.up * 0.18f, text, textCol, size, p.isCrit);
    }

    private void HandleCombatDamageReceived(CombatEventPayload p)
    {
        SpawnFloatingTextAt(p.worldPosition + Vector3.up * 0.25f, $"-{NumberFormatter.FormatNumber(p.amount)}", new Color(1f, 0.25f, 0.25f), 28, false);
    }

    private void HandleCombatDamageBlocked(CombatEventPayload p)
    {
        SpawnFloatingTextAt(p.worldPosition + Vector3.up * 0.25f, "IMMUNE", new Color(0.55f, 0.9f, 1f), 26, false);
    }

    private void HandleCombatHealed(CombatEventPayload p)
    {
        SpawnFloatingTextAt(p.worldPosition + Vector3.up * 0.35f, $"+{NumberFormatter.FormatHP(p.amount)} HP", new Color(0.35f, 1f, 0.55f), 28, false);
    }

    private void HandleCombatShieldGained(CombatEventPayload p)
    {
        SpawnFloatingTextAt(p.worldPosition + Vector3.up * 0.40f, $"+{NumberFormatter.FormatNumber(p.amount)} SHIELD", new Color(0.40f, 0.85f, 1f), 28, false);
    }

    private void HandleCombatShieldAbsorbed(CombatEventPayload p)
    {
        SpawnFloatingTextAt(p.worldPosition + Vector3.up * 0.35f, $"ABSORB {NumberFormatter.FormatNumber(p.amount)}", new Color(0.65f, 0.92f, 1f), 24, false);
    }

    private void HandleCombatPoisonApplied(CombatEventPayload p)
    {
        SpawnFloatingTextAt(p.worldPosition + Vector3.up * 0.35f, $"+PSN ({p.stacks})", new Color(0.55f, 1f, 0.25f), 24, false);
    }

    private void HandleCombatPoisonTick(CombatEventPayload p)
    {
        SpawnFloatingTextAt(p.worldPosition + Vector3.up * 0.20f, $"[PSN] {NumberFormatter.FormatNumber(p.amount)}", new Color(0.50f, 0.95f, 0.22f), 25, false);
    }

    private void HandleCombatGoldGained(CombatEventPayload p)
    {
        SpawnFloatingTextAt(p.worldPosition + Vector3.up * 0.50f, $"+{p.amount}g", new Color(1f, 0.88f, 0.22f), 28, false);
    }

    void OnApplicationQuit()
    {
        _isShuttingDown = true;
    }

    void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    /// <summary>
    /// Loads a Sprite from Resources, falling back to Texture2D -> Sprite.Create or disk PNG if Unity Editor has not refreshed Sprite import mode yet.
    /// </summary>
    public static Sprite LoadSprite(string resourcePath, float ppu = 100f)
    {
        if (string.IsNullOrEmpty(resourcePath)) return null;
        if (_cachedSprites.TryGetValue(resourcePath, out Sprite cached) && cached != null)
        {
            return cached;
        }

        Sprite s = Resources.Load<Sprite>(resourcePath);
        if (s != null)
        {
            _cachedSprites[resourcePath] = s;
            return s;
        }

        Texture2D tex = Resources.Load<Texture2D>(resourcePath);
        if (tex != null)
        {
            s = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu);
            s.name = tex.name;
            _cachedSprites[resourcePath] = s;
            return s;
        }

        // Disk fallback for newly generated/updated PNGs while Editor is running
        string diskPath = Path.Combine(Application.dataPath, "Resources", resourcePath + ".png");
        if (!File.Exists(diskPath))
        {
            diskPath = Path.Combine(Application.dataPath, resourcePath + ".png");
        }
        if (File.Exists(diskPath))
        {
            byte[] bytes = File.ReadAllBytes(diskPath);
            Texture2D diskTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (diskTex.LoadImage(bytes))
            {
                diskTex.filterMode = FilterMode.Bilinear;
                s = Sprite.Create(diskTex, new Rect(0f, 0f, diskTex.width, diskTex.height), new Vector2(0.5f, 0.5f), ppu);
                s.name = Path.GetFileNameWithoutExtension(diskPath);
                _cachedSprites[resourcePath] = s;
                return s;
            }
        }

        return null;
    }

    /// <summary>
    /// Resolves the correct sprite for a DiceData and upgradeLevel (0 = 1 pip, 5 = 6 pips, -1 = base icon 0.png),
    /// ensuring newly centered 1.png sprites and any unrefreshed references always render cleanly.
    /// </summary>
    public static Sprite GetDiceSprite(DiceData data, int upgradeLevel)
    {
        if (data == null) return null;

        string folder = GetDiceFolderName(data);
        int fileIndex = Mathf.Clamp(upgradeLevel + 1, 0, 6); // -1 -> 0.png, 0 -> 1.png, ..., 5 -> 6.png

        // Always prefer freshly centered disk/resource 1.png for level 0 on newly generated dice
        if (fileIndex == 1 && (folder == "Heal Dice" || folder == "Joker Dice" || folder == "Poison Dice" || folder == "Sniper Dice"
            || folder == "Vampire Dice" || folder == "Gold Dice" || folder == "Nova Dice" || folder == "Assassin Dice"))
        {
            string disk1 = $"Sprites/{folder}/1";
            if (!_cachedSprites.ContainsKey(disk1))
            {
                string fullDisk = Path.Combine(Application.dataPath, "Sprites", folder, "1.png");
                if (File.Exists(fullDisk))
                {
                    byte[] bytes = File.ReadAllBytes(fullDisk);
                    Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (tex.LoadImage(bytes))
                    {
                        tex.filterMode = FilterMode.Bilinear;
                        Sprite fresh = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                        fresh.name = $"{folder}_1";
                        _cachedSprites[disk1] = fresh;
                        return fresh;
                    }
                }
            }
            else if (_cachedSprites[disk1] != null)
            {
                return _cachedSprites[disk1];
            }
        }

        if (upgradeLevel >= 0 && data.upgradeSprites != null && data.upgradeSprites.Length > 0)
        {
            int idx = Mathf.Clamp(upgradeLevel, 0, data.upgradeSprites.Length - 1);
            if (data.upgradeSprites[idx] != null)
            {
                return data.upgradeSprites[idx];
            }
        }

        if (!string.IsNullOrEmpty(folder))
        {
            Sprite fallback = LoadSprite($"Sprites/Dice/{folder}/{fileIndex}");
            if (fallback != null) return fallback;
        }

        return (data.upgradeSprites != null && data.upgradeSprites.Length > 0) ? data.upgradeSprites[0] : null;
    }

    /// <summary>
    /// Resolves the correct sprite for a RelicData, guaranteeing all 13 relics render their distinct high-res icons.
    /// </summary>
    public static Sprite GetRelicSprite(RelicData relic)
    {
        if (relic == null) return null;
        string n = (relic.relicName ?? "").ToLowerInvariant();

        Sprite s = null;
        if (n.Contains("wallet") || n.Contains("merchant")) s = LoadSprite("Sprites/Relics/MerchantsWallet");
        else if (n.Contains("titan") || n.Contains("heart")) s = LoadSprite("Sprites/Relics/TitansHeart");
        else if (n.Contains("potion") || n.Contains("heal")) s = LoadSprite("Sprites/Relics/HealingPotion");
        else if (n.Contains("gambler")) s = LoadSprite("Sprites/Relics/GamblersDice");
        else if (n.Contains("vampire") || n.Contains("fang")) s = LoadSprite("Sprites/Relics/VampiresFang");
        else if (n.Contains("aegis") || n.Contains("buckler")) s = LoadSprite("Sprites/Relics/AegisBuckler");
        else if (n.Contains("chrono") || n.Contains("hourglass")) s = LoadSprite("Sprites/Relics/ChronoHourglass");
        else if (n.Contains("alchemist") || n.Contains("stone")) s = LoadSprite("Sprites/Relics/AlchemistsStone");
        else if (n.Contains("executioner") || n.Contains("axe")) s = LoadSprite("Sprites/Relics/ExecutionersAxe");
        else if (n.Contains("coin") || n.Contains("lucky")) s = LoadSprite("Sprites/Relics/LuckyCoin");
        else if (n.Contains("lighter")) s = LoadSprite("Sprites/Relics/AncientLighter");
        else if (n.Contains("duplicator")) s = LoadSprite("Sprites/Relics/DuplicatorDice");
        else s = LoadSprite("Sprites/Relics/WarriorsRing");

        if (s == null && relic.icon != null) s = relic.icon;
        if (s != null) relic.icon = s;
        return s;
    }

    private static string GetDiceFolderName(DiceData data)
    {
        if (data == null) return "";
        string n = (data.diceName ?? "").ToLowerInvariant();
        DicePassive p = data.passive;
        if (p is FirePassive || n.Contains("fire")) return "Fire Dice";
        if (p is IcePassive || n.Contains("ice")) return "Ice Dice";
        if (p is ElectroPassive || n.Contains("electro") || n.Contains("lightning")) return "Electro Dice";
        if (p is AnemoPassive || n.Contains("anemo") || n.Contains("wind")) return "Anemo Dice";
        if (p is HealPassive || n.Contains("heal")) return "Heal Dice";
        if (p is JokerPassive || n.Contains("joker")) return "Joker Dice";
        if (p is PoisonPassive || n.Contains("poison")) return "Poison Dice";
        if (p is SniperPassive || n.Contains("sniper")) return "Sniper Dice";
        if (p is VampirePassive || n.Contains("vampire")) return "Vampire Dice";
        if (p is GoldPassive || n.Contains("gold")) return "Gold Dice";
        if (p is NovaPassive || n.Contains("nova")) return "Nova Dice";
        if (p is AssassinPassive || n.Contains("assassin")) return "Assassin Dice";
        return "";
    }

    private void LoadSprites()
    {
        if (ringSprite != null) return;

        ringSprite = LoadSprite("Sprites/VFX/VFX_Ring_Shockwave");
        starSprite = LoadSprite("Sprites/VFX/VFX_Star_Sparkle");
        crownSprite = LoadSprite("Sprites/VFX/VFX_Upgrade_Crown");
        crosshairSprite = LoadSprite("Sprites/VFX/VFX_Crosshair_Lock");
        poisonSkullSprite = LoadSprite("Sprites/VFX/VFX_Poison_Skull");
        softGlowSprite = LoadSprite("Sprites/VFX/VFX_Soft_Glow");

        string[] keys = { "Fire", "Ice", "Electro", "Anemo", "Heal", "Joker", "Poison", "Sniper", "Vampire", "Gold", "Nova", "Assassin" };
        foreach (string k in keys)
        {
            Sprite s = LoadSprite($"Sprites/VFX/Proj_{k}");
            if (s != null) projSprites[k] = s;
        }

        Shader spriteShader = Shader.Find("Sprites/Default");
        if (spriteShader != null)
        {
            defaultLineMaterial = new Material(spriteShader);
        }
    }

    public DiceVisualTheme GetTheme(DiceData data)
    {
        LoadSprites();

        string name = data != null && !string.IsNullOrEmpty(data.diceName) ? data.diceName.ToLowerInvariant() : "";
        DicePassive passive = data != null ? data.passive : null;

        if (passive is FirePassive || name.Contains("fire"))
        {
            return new DiceVisualTheme
            {
                primaryColor = new Color(1f, 0.42f, 0.1f, 1f),
                secondaryColor = new Color(1f, 0.9f, 0.25f, 1f),
                projectileSprite = GetProjSprite("Fire"),
                spinProjectile = false,
                trailWidth = 0.28f
            };
        }
        if (passive is IcePassive || name.Contains("ice"))
        {
            return new DiceVisualTheme
            {
                primaryColor = new Color(0.25f, 0.82f, 1f, 1f),
                secondaryColor = new Color(0.85f, 0.97f, 1f, 1f),
                projectileSprite = GetProjSprite("Ice"),
                spinProjectile = false,
                trailWidth = 0.24f
            };
        }
        if (passive is ElectroPassive || name.Contains("electro"))
        {
            return new DiceVisualTheme
            {
                primaryColor = new Color(0.75f, 0.32f, 1f, 1f),
                secondaryColor = new Color(0.45f, 0.95f, 1f, 1f),
                projectileSprite = GetProjSprite("Electro"),
                spinProjectile = true,
                trailWidth = 0.26f
            };
        }
        if (passive is AnemoPassive || name.Contains("anemo"))
        {
            return new DiceVisualTheme
            {
                primaryColor = new Color(0.25f, 0.96f, 0.72f, 1f),
                secondaryColor = new Color(0.82f, 1f, 0.92f, 1f),
                projectileSprite = GetProjSprite("Anemo"),
                spinProjectile = true,
                trailWidth = 0.26f
            };
        }
        if (passive is HealPassive || name.Contains("heal"))
        {
            return new DiceVisualTheme
            {
                primaryColor = new Color(0.2f, 0.92f, 0.45f, 1f),
                secondaryColor = new Color(0.85f, 1f, 0.65f, 1f),
                projectileSprite = GetProjSprite("Heal"),
                spinProjectile = true,
                trailWidth = 0.24f
            };
        }
        if (passive is JokerPassive || name.Contains("joker"))
        {
            return new DiceVisualTheme
            {
                primaryColor = new Color(1f, 0.35f, 0.88f, 1f),
                secondaryColor = new Color(1f, 0.88f, 0.25f, 1f),
                projectileSprite = GetProjSprite("Joker"),
                spinProjectile = true,
                trailWidth = 0.26f
            };
        }
        if (passive is PoisonPassive || name.Contains("poison"))
        {
            return new DiceVisualTheme
            {
                primaryColor = new Color(0.48f, 0.96f, 0.16f, 1f),
                secondaryColor = new Color(0.68f, 0.25f, 0.9f, 1f),
                projectileSprite = GetProjSprite("Poison"),
                spinProjectile = false,
                trailWidth = 0.25f
            };
        }
        if (passive is SniperPassive || name.Contains("sniper"))
        {
            return new DiceVisualTheme
            {
                primaryColor = new Color(1f, 0.18f, 0.32f, 1f),
                secondaryColor = new Color(1f, 0.88f, 0.32f, 1f),
                projectileSprite = GetProjSprite("Sniper"),
                spinProjectile = false,
                trailWidth = 0.18f
            };
        }
        if (passive is VampirePassive || name.Contains("vampire"))
        {
            return new DiceVisualTheme
            {
                primaryColor = new Color(0.92f, 0.12f, 0.30f, 1f),
                secondaryColor = new Color(1f, 0.55f, 0.72f, 1f),
                projectileSprite = GetProjSprite("Vampire"),
                spinProjectile = false,
                trailWidth = 0.24f
            };
        }
        if (passive is GoldPassive || name.Contains("gold"))
        {
            return new DiceVisualTheme
            {
                primaryColor = new Color(1f, 0.84f, 0.18f, 1f),
                secondaryColor = new Color(1f, 0.98f, 0.72f, 1f),
                projectileSprite = GetProjSprite("Gold"),
                spinProjectile = true,
                trailWidth = 0.25f
            };
        }
        if (passive is NovaPassive || name.Contains("nova"))
        {
            return new DiceVisualTheme
            {
                primaryColor = new Color(1f, 0.45f, 0.12f, 1f),
                secondaryColor = new Color(1f, 0.25f, 0.75f, 1f),
                projectileSprite = GetProjSprite("Nova"),
                spinProjectile = true,
                trailWidth = 0.30f
            };
        }
        if (passive is AssassinPassive || name.Contains("assassin"))
        {
            return new DiceVisualTheme
            {
                primaryColor = new Color(0.58f, 0.28f, 0.95f, 1f),
                secondaryColor = new Color(0.35f, 0.95f, 0.92f, 1f),
                projectileSprite = GetProjSprite("Assassin"),
                spinProjectile = false,
                trailWidth = 0.20f
            };
        }

        return new DiceVisualTheme
        {
            primaryColor = new Color(0.9f, 0.9f, 1f, 1f),
            secondaryColor = Color.white,
            projectileSprite = GetProjSprite("Fire"),
            spinProjectile = false,
            trailWidth = 0.22f
        };
    }

    public void PlayNovaBlastVFX(Vector3 center, float radius)
    {
        LoadSprites();
        Color c1 = new Color(1f, 0.52f, 0.15f, 0.95f);
        Color c2 = new Color(1f, 0.25f, 0.72f, 0.85f);
        float ringScale = Mathf.Clamp(radius * 0.75f, 1.4f, 2.8f);
        SpawnShockwaveRing(center, c1, 0.35f, ringScale, 0.32f, 22);
        SpawnShockwaveRing(center, c2, 0.20f, ringScale * 0.82f, 0.26f, 23);
        SpawnRadialSparks(center, c1, c2, 10, radius * 0.55f, 0.34f, 0.30f);
    }

    private Sprite GetProjSprite(string key)
    {
        return projSprites.TryGetValue(key, out Sprite s) ? s : starSprite;
    }

    // =========================================================
    // 1. DICE ROLL VFX (Per-Element Spin Aura + Land Burst)
    // =========================================================
    public void PlayRollStartVFX(Dice dice, float rollDuration)
    {
        if (dice == null || dice.diceData == null) return;
        LoadSprites();

        DiceVisualTheme theme = GetTheme(dice.diceData);
        Vector3 pos = dice.transform.position;

        if (softGlowSprite != null)
        {
            GameObject glow = CreateSpriteFX("RollAura", softGlowSprite, pos, new Vector3(0.4f, 0.4f, 1f),
                new Color(theme.primaryColor.r, theme.primaryColor.g, theme.primaryColor.b, 0.65f), 4);
            glow.transform.SetParent(dice.transform, true);
            glow.transform.localPosition = Vector3.zero;

            SpriteRenderer sr = glow.GetComponent<SpriteRenderer>();
            glow.transform.DOScale(new Vector3(1.15f, 1.15f, 1f), rollDuration).SetEase(Ease.OutQuad).SetLink(glow);
            if (sr != null) sr.DOFade(0f, rollDuration).SetEase(Ease.InQuad).SetLink(glow);
            Destroy(glow, rollDuration + 0.05f);
        }

        SpawnRadialSparks(pos, theme.primaryColor, theme.secondaryColor, 3, 0.45f, rollDuration + 0.1f, 0.22f);
    }

    public void PlayRollLandVFX(Dice dice, int rolledValue)
    {
        if (dice == null || dice.diceData == null) return;
        LoadSprites();

        DiceVisualTheme theme = GetTheme(dice.diceData);
        Vector3 pos = dice.transform.position;
        bool isMaxRoll = (dice.runtimeStats != null && rolledValue >= dice.runtimeStats.diceSides);

        Color ringCol = isMaxRoll ? theme.secondaryColor : theme.primaryColor;
        float targetScale = isMaxRoll ? 1.25f : 0.9f;

        SpawnShockwaveRing(pos, ringCol, 0.35f, targetScale, 0.25f, 12);

        if (isMaxRoll)
        {
            SpawnRadialSparks(pos, theme.secondaryColor, theme.primaryColor, 6, 0.7f, 0.32f, 0.28f);
        }
    }

    // =========================================================
    // 2. PER-DICE PROJECTILE & IMPACT VFX
    // =========================================================
    public void ConfigureProjectile(Projectile proj, Dice sourceDice, bool isCrit, bool isMulticast)
    {
        if (proj == null || sourceDice == null || sourceDice.diceData == null) return;
        LoadSprites();

        DiceVisualTheme theme = GetTheme(sourceDice.diceData);

        SpriteRenderer sr = proj.GetComponent<SpriteRenderer>();
        if (sr == null) sr = proj.GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
        {
            if (theme.projectileSprite != null)
            {
                sr.sprite = theme.projectileSprite;
            }
            sr.color = Color.white;
            sr.sortingOrder = 18;
        }

        float baseScale = isCrit ? 0.62f : 0.48f;
        proj.transform.localScale = new Vector3(baseScale, baseScale, 1f);
        proj.spinVisual = theme.spinProjectile;
        proj.primaryColor = theme.primaryColor;
        proj.secondaryColor = theme.secondaryColor;

        TrailRenderer trail = proj.GetComponent<TrailRenderer>();
        if (trail == null) trail = proj.gameObject.AddComponent<TrailRenderer>();

        trail.time = (sourceDice.diceData.passive is SniperPassive) ? 0.16f : 0.22f;
        trail.minVertexDistance = 0.05f;
        trail.sortingOrder = 16;

        AnimationCurve widthCurve = new AnimationCurve();
        float startW = theme.trailWidth * (isCrit ? 1.3f : 1.0f);
        widthCurve.AddKey(0f, startW);
        widthCurve.AddKey(1f, 0f);
        trail.widthCurve = widthCurve;

        Gradient grad = new Gradient();
        Color c0 = isCrit ? new Color(1f, 0.92f, 0.35f, 1f) : theme.primaryColor;
        Color c1 = theme.secondaryColor;
        grad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(c0, 0f), new GradientColorKey(c1, 0.5f), new GradientColorKey(c0, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.45f, 0.5f), new GradientAlphaKey(0f, 1f) }
        );
        trail.colorGradient = grad;

        if (defaultLineMaterial != null)
        {
            trail.sharedMaterial = defaultLineMaterial;
        }

        if (sourceDice.diceData.passive is SniperPassive && proj.target != null && crosshairSprite != null)
        {
            SpawnTargetLockOn(proj.target.transform, theme.primaryColor);
        }
    }

    public void PlayImpactVFX(Vector3 impactPos, Dice sourceDice, bool isCrit)
    {
        LoadSprites();
        DiceVisualTheme theme = sourceDice != null ? GetTheme(sourceDice.diceData) : GetTheme(null);

        float endScale = isCrit ? 1.35f : 0.9f;
        SpawnShockwaveRing(impactPos, theme.primaryColor, 0.2f, endScale, 0.24f, 22);

        if (isCrit)
        {
            SpawnShockwaveRing(impactPos, new Color(1f, 0.9f, 0.25f, 0.95f), 0.15f, endScale * 1.25f, 0.3f, 23);
        }

        int sparkCount = isCrit ? 9 : 5;
        float sparkRadius = isCrit ? 0.95f : 0.6f;
        SpawnRadialSparks(impactPos, theme.primaryColor, theme.secondaryColor, sparkCount, sparkRadius, 0.28f, isCrit ? 0.32f : 0.22f);
    }

    // =========================================================
    // 3. SUPPORT ORB VFX (Heal & Ice Shield Projectiles)
    // =========================================================
    public void PlaySupportOrbVFX(Dice sourceDice, bool isHeal, float amount, bool isCrit)
    {
        if (sourceDice == null) return;
        LoadSprites();

        DiceVisualTheme theme = GetTheme(sourceDice.diceData);
        Vector3 startPos = sourceDice.transform.position;
        Vector3 targetPos = new Vector3(Mathf.Clamp(startPos.x * 0.35f, -2f, 2f), -4.55f, 0f);

        Sprite orbSprite = isHeal ? GetProjSprite("Heal") : GetProjSprite("Ice");
        GameObject orb = CreateSpriteFX("SupportOrb", orbSprite, startPos, new Vector3(0.45f, 0.45f, 1f), Color.white, 20);

        TrailRenderer trail = orb.AddComponent<TrailRenderer>();
        trail.time = 0.22f;
        trail.minVertexDistance = 0.05f;
        trail.sortingOrder = 19;
        trail.startWidth = 0.22f;
        trail.endWidth = 0f;
        if (defaultLineMaterial != null) trail.sharedMaterial = defaultLineMaterial;

        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(theme.primaryColor, 0f), new GradientColorKey(theme.secondaryColor, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        trail.colorGradient = grad;

        Vector3 midPoint = (startPos + targetPos) * 0.5f + new Vector3(startPos.x >= 0 ? 0.8f : -0.8f, 0.6f, 0f);
        float flyTime = 0.28f;

        orb.transform.DOPath(new Vector3[] { startPos, midPoint, targetPos }, flyTime, PathType.CatmullRom)
            .SetEase(Ease.InQuad)
            .SetLink(orb)
            .OnComplete(() =>
            {
                SpawnShockwaveRing(targetPos, theme.primaryColor, 0.25f, 1.1f, 0.28f, 22);
                SpawnRadialSparks(targetPos, theme.primaryColor, theme.secondaryColor, 6, 0.7f, 0.3f, 0.24f);

                string prefix = isHeal ? "+HP " : "+SHIELD ";
                Color textCol = isHeal
                    ? (isCrit ? new Color(1f, 0.95f, 0.3f) : new Color(0.3f, 1f, 0.5f))
                    : (isCrit ? new Color(0.5f, 0.95f, 1f) : new Color(0.35f, 0.78f, 1f));
                SpawnFloatingTextAt(targetPos + Vector3.up * 0.35f, $"{prefix}{NumberFormatter.FormatNumber(amount)}", textCol, isCrit ? 34 : 28, isCrit);

                if (orb != null) Destroy(orb);
            });
    }

    // =========================================================
    // 4. PASSIVE SPECIAL VFX (Electro, Poison, Sniper)
    // =========================================================
    public void PlayElectroChainVFX(Vector3 fromPos, Vector3 toPos)
    {
        LoadSprites();

        GameObject boltGO = new GameObject("ElectroChainBolt");
        LineRenderer lr = boltGO.AddComponent<LineRenderer>();
        lr.positionCount = 6;
        lr.startWidth = 0.14f;
        lr.endWidth = 0.06f;
        lr.sortingOrder = 24;
        if (defaultLineMaterial != null) lr.sharedMaterial = defaultLineMaterial;

        Color cStart = new Color(0.8f, 0.4f, 1f, 1f);
        Color cEnd = new Color(0.4f, 0.95f, 1f, 1f);
        lr.startColor = cStart;
        lr.endColor = cEnd;

        for (int i = 0; i < 6; i++)
        {
            float t = i / 5f;
            Vector3 p = Vector3.Lerp(fromPos, toPos, t);
            if (i > 0 && i < 5)
            {
                p += new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(-0.22f, 0.22f), 0f);
            }
            lr.SetPosition(i, p);
        }

        SpawnShockwaveRing(toPos, cEnd, 0.15f, 0.75f, 0.2f, 23);
        SpawnRadialSparks(toPos, cStart, cEnd, 5, 0.55f, 0.22f, 0.2f);

        DOTween.To(() => lr != null ? lr.startWidth : 0f, w => { if (lr != null) { lr.startWidth = w; lr.endWidth = w * 0.5f; } }, 0f, 0.2f)
            .SetLink(boltGO)
            .OnComplete(() => { if (boltGO != null) Destroy(boltGO); });
        Destroy(boltGO, 0.25f);
    }

    public void PlayPoisonStatusVFX(Vector3 enemyPos, int stacks)
    {
        LoadSprites();
        if (poisonSkullSprite != null)
        {
            Vector3 spawnPos = enemyPos + new Vector3(Random.Range(-0.2f, 0.2f), 0.25f, 0f);
            GameObject skull = CreateSpriteFX("PoisonSkullVFX", poisonSkullSprite, spawnPos, new Vector3(0.32f, 0.32f, 1f),
                new Color(0.55f, 1f, 0.2f, 0.92f), 23);
            SpriteRenderer sr = skull.GetComponent<SpriteRenderer>();
            skull.transform.DOMoveY(spawnPos.y + 0.55f, 0.45f).SetEase(Ease.OutQuad).SetLink(skull);
            skull.transform.DOScale(new Vector3(0.45f, 0.45f, 1f), 0.45f).SetLink(skull);
            if (sr != null) sr.DOFade(0f, 0.45f).SetEase(Ease.InQuad).SetLink(skull);
            Destroy(skull, 0.5f);
        }
    }

    private void SpawnTargetLockOn(Transform targetTr, Color col)
    {
        if (targetTr == null || crosshairSprite == null) return;
        GameObject lockGO = CreateSpriteFX("SniperLockOn", crosshairSprite, targetTr.position, new Vector3(1.25f, 1.25f, 1f), col, 24);
        lockGO.transform.SetParent(targetTr, true);
        lockGO.transform.localPosition = Vector3.zero;

        SpriteRenderer sr = lockGO.GetComponent<SpriteRenderer>();
        lockGO.transform.DOScale(new Vector3(0.58f, 0.58f, 1f), 0.22f).SetEase(Ease.OutBack).SetLink(lockGO);
        lockGO.transform.DORotate(new Vector3(0f, 0f, 90f), 0.22f, RotateMode.Fast).SetLink(lockGO);
        if (sr != null) sr.DOFade(0f, 0.15f).SetDelay(0.18f).SetLink(lockGO);
        Destroy(lockGO, 0.36f);
    }

    // =========================================================
    // 5. ON DRAG, ON DROP, ON SWAP & ON UPGRADE / MERGE VFX
    // =========================================================
    public GameObject CreateDragAura(Dice dice)
    {
        if (dice == null) return null;
        LoadSprites();
        if (ringSprite == null) return null;

        DiceVisualTheme theme = GetTheme(dice.diceData);
        GameObject aura = CreateSpriteFX("DragAura", ringSprite, dice.transform.position, new Vector3(0.85f, 0.85f, 1f),
            new Color(theme.primaryColor.r, theme.primaryColor.g, theme.primaryColor.b, 0.75f), 9);
        aura.transform.SetParent(dice.transform, false);
        aura.transform.localPosition = Vector3.zero;

        aura.transform.DOScale(new Vector3(1.12f, 1.12f, 1f), 0.38f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(aura);
        aura.transform.DORotate(new Vector3(0f, 0f, 360f), 2.2f, RotateMode.FastBeyond360).SetLoops(-1, LoopType.Restart).SetEase(Ease.Linear).SetLink(aura);
        return aura;
    }

    public void EmitDragTrailSpark(Vector3 pos, DiceData data)
    {
        LoadSprites();
        if (starSprite == null) return;

        DiceVisualTheme theme = GetTheme(data);
        Vector3 jitter = new Vector3(Random.Range(-0.18f, 0.18f), Random.Range(-0.18f, 0.18f), 0f);
        Color col = Random.value > 0.5f ? theme.primaryColor : theme.secondaryColor;

        GameObject spark = CreateSpriteFX("DragSpark", starSprite, pos + jitter, new Vector3(0.22f, 0.22f, 1f), col, 9);
        SpriteRenderer sr = spark.GetComponent<SpriteRenderer>();
        spark.transform.DOScale(Vector3.zero, 0.28f).SetEase(Ease.InQuad).SetLink(spark);
        spark.transform.DORotate(new Vector3(0f, 0f, 120f), 0.28f).SetLink(spark);
        if (sr != null) sr.DOFade(0f, 0.28f).SetLink(spark);
        Destroy(spark, 0.3f);
    }

    public void PlayDropVFX(Vector3 pos, DiceData data)
    {
        LoadSprites();
        DiceVisualTheme theme = GetTheme(data);
        SpawnShockwaveRing(pos, theme.primaryColor, 0.35f, 1.05f, 0.22f, 8);
        SpawnRadialSparks(pos, theme.primaryColor, theme.secondaryColor, 5, 0.55f, 0.24f, 0.2f);
    }

    public void PlayJokerTransformVFX(Vector3 pos)
    {
        LoadSprites();
        Color c1 = new Color(1f, 0.3f, 0.85f, 1f);
        Color c2 = new Color(1f, 0.88f, 0.2f, 1f);
        Color c3 = new Color(0.25f, 0.95f, 1f, 1f);

        SpawnShockwaveRing(pos, c1, 0.25f, 1.45f, 0.35f, 20);
        SpawnShockwaveRing(pos, c3, 0.15f, 1.15f, 0.28f, 21);
        SpawnRadialSparks(pos, c1, c2, 12, 1.05f, 0.4f, 0.32f);
        SpawnFloatingTextAt(pos + Vector3.up * 0.45f, "JOKER COPY!", c2, 30, true);
    }

    public void PlayUpgradeVFX(Vector3 pos, DiceData data, int newUpgradeLevel)
    {
        // Debounce guard so simultaneous callers cannot spawn duplicate popups
        if (Time.unscaledTime - _lastUpgradeVfxTime < 0.35f)
        {
            return;
        }
        _lastUpgradeVfxTime = Time.unscaledTime;
        _lastUpgradeVfxPos = pos;

        LoadSprites();
        DiceVisualTheme theme = GetTheme(data);
        Color gold = new Color(1f, 0.86f, 0.22f, 1f);

        SpawnShockwaveRing(pos, theme.primaryColor, 0.25f, 1.55f, 0.36f, 21);
        SpawnShockwaveRing(pos, gold, 0.15f, 1.25f, 0.3f, 22);
        SpawnRadialSparks(pos, gold, theme.primaryColor, 12, 1.15f, 0.45f, 0.34f);

        if (crownSprite != null)
        {
            Vector3 startP = pos + new Vector3(0f, 0.2f, 0f);
            GameObject crown = CreateSpriteFX("UpgradeCrown", crownSprite, startP, new Vector3(0.45f, 0.45f, 1f), Color.white, 25);
            SpriteRenderer sr = crown.GetComponent<SpriteRenderer>();
            crown.transform.DOMoveY(startP.y + 0.75f, 0.55f).SetEase(Ease.OutCubic).SetLink(crown);
            crown.transform.DOPunchScale(new Vector3(0.2f, 0.2f, 0f), 0.35f, 6, 0.5f).SetLink(crown);
            if (sr != null) sr.DOFade(0f, 0.25f).SetDelay(0.3f).SetLink(crown);
            Destroy(crown, 0.6f);
        }

        int displayTier = newUpgradeLevel + 1;
        string tierLabel = displayTier >= 6 ? "MAX TIER!" : "LEVEL UP!";
        SpawnFloatingTextAt(pos + Vector3.up * 0.55f, tierLabel, gold, 32, true);
    }

    // =========================================================
    // 6. FLOATING DAMAGE / STATUS POPUP AT IMPACT LOCATION
    // =========================================================
    public void SpawnFloatingTextAt(Vector3 worldPos, string textContent, Color color, int fontSize = 30, bool isCrit = false)
    {
        if (_isShuttingDown || !Application.isPlaying) return;

        Vector3 jitter = new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(-0.08f, 0.16f), 0f);
        Vector3 finalPos = worldPos + jitter;

        GameObject textGO = new GameObject("FloatingDamagePopup");
        textGO.transform.position = finalPos;

        TMPro.TextMeshPro tmp = textGO.AddComponent<TMPro.TextMeshPro>();
        tmp.text = textContent;
        tmp.color = color;
        tmp.fontSize = fontSize * 0.11f;
        tmp.fontStyle = TMPro.FontStyles.Bold;
        tmp.alignment = TMPro.TextAlignmentOptions.Center;
        tmp.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        tmp.sortingOrder = 35;

        RectTransform rt = textGO.GetComponent<RectTransform>();
        if (rt != null) rt.sizeDelta = new Vector2(4f, 1.2f);

        float duration = isCrit ? 0.85f : 0.65f;
        float floatDist = isCrit ? 0.85f : 0.6f;

        if (isCrit)
        {
            textGO.transform.localScale = Vector3.one * 0.6f;
            textGO.transform.DOScale(Vector3.one * 1.25f, 0.16f).SetEase(Ease.OutBack).SetLink(textGO)
                .OnComplete(() => { if (textGO != null) textGO.transform.DOScale(Vector3.one, 0.15f).SetLink(textGO); });
        }
        else
        {
            textGO.transform.localScale = Vector3.one * 0.75f;
            textGO.transform.DOScale(Vector3.one, 0.12f).SetEase(Ease.OutQuad).SetLink(textGO);
        }

        textGO.transform.DOMoveY(finalPos.y + floatDist, duration).SetEase(Ease.OutCubic).SetLink(textGO);
        DOTween.To(() => tmp != null ? tmp.alpha : 0f, a => { if (tmp != null) tmp.alpha = a; }, 0f, duration * 0.45f)
            .SetDelay(duration * 0.55f)
            .SetEase(Ease.InQuad)
            .SetLink(textGO);

        Destroy(textGO, duration + 0.05f);
    }

    // =========================================================
    // INTERNAL HELPERS
    // =========================================================
    private void SpawnShockwaveRing(Vector3 pos, Color color, float startScale, float endScale, float duration, int sortOrder)
    {
        if (ringSprite == null || _isShuttingDown) return;
        GameObject ring = CreateSpriteFX("ShockwaveRing", ringSprite, pos, new Vector3(startScale, startScale, 1f), color, sortOrder);
        SpriteRenderer sr = ring.GetComponent<SpriteRenderer>();
        ring.transform.DOScale(new Vector3(endScale, endScale, 1f), duration).SetEase(Ease.OutCubic).SetLink(ring);
        if (sr != null) sr.DOFade(0f, duration).SetEase(Ease.InQuad).SetLink(ring);
        Destroy(ring, duration + 0.05f);
    }

    private void SpawnRadialSparks(Vector3 pos, Color colA, Color colB, int count, float radius, float duration, float startScale)
    {
        if (starSprite == null || _isShuttingDown) return;
        int sparkCount = Mathf.Clamp(count, 3, 6);
        float angleStep = 360f / sparkCount;

        for (int i = 0; i < sparkCount; i++)
        {
            float angleDeg = i * angleStep + Random.Range(-15f, 15f);
            float rad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f);
            float dist = radius * Random.Range(0.7f, 1.15f);

            Color c = (i % 2 == 0) ? colA : colB;
            GameObject spark = CreateSpriteFX("Spark", starSprite, pos, new Vector3(startScale, startScale, 1f), c, 23);
            SpriteRenderer sr = spark.GetComponent<SpriteRenderer>();

            spark.transform.DOMove(pos + dir * dist, duration).SetEase(Ease.OutCubic).SetLink(spark);
            spark.transform.DOScale(Vector3.zero, duration).SetEase(Ease.InQuad).SetLink(spark);
            spark.transform.DORotate(new Vector3(0f, 0f, Random.Range(90f, 240f)), duration, RotateMode.FastBeyond360).SetLink(spark);
            if (sr != null) sr.DOFade(0f, duration).SetEase(Ease.InQuad).SetLink(spark);
            Destroy(spark, duration + 0.05f);
        }
    }

    private GameObject CreateSpriteFX(string name, Sprite sprite, Vector3 pos, Vector3 scale, Color color, int sortingOrder)
    {
        GameObject go = new GameObject(name);
        go.transform.position = pos;
        go.transform.localScale = scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        return go;
    }
}
