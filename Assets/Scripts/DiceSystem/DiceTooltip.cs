using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DiceTooltip : MonoBehaviour
{
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI fireRateText;
    public TextMeshProUGUI damageText;
    public TextMeshProUGUI sidesText;

    public RectTransform rectTransform;

    public TextMeshProUGUI passiveNameText;
    public TextMeshProUGUI passiveDescText;

    private Image bgImage;
    private Outline borderOutline;
    private bool isStyled = false;

    private void EnsureStyled()
    {
        if (isStyled) return;
        isStyled = true;

        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();

        bgImage = GetComponent<Image>();
        if (bgImage != null)
        {
            bgImage.color = new Color(0.07f, 0.09f, 0.14f, 0.96f);
            bgImage.raycastTarget = false;
        }

        borderOutline = GetComponent<Outline>();
        if (borderOutline == null) borderOutline = gameObject.AddComponent<Outline>();
        borderOutline.effectColor = new Color(0.35f, 0.55f, 0.85f, 0.9f);
        borderOutline.effectDistance = new Vector2(2f, -2f);

        VerticalLayoutGroup vlg = GetComponent<VerticalLayoutGroup>();
        if (vlg != null)
        {
            vlg.padding = new RectOffset(14, 14, 12, 12);
            vlg.spacing = 6f;
        }

        ConfigureTextElement(nameText, 17f, FontStyles.Bold, 280f);
        ConfigureTextElement(damageText, 14.5f, FontStyles.Normal, 280f);
        ConfigureTextElement(fireRateText, 14f, FontStyles.Normal, 280f);
        ConfigureTextElement(sidesText, 13.5f, FontStyles.Normal, 280f);
        ConfigureTextElement(passiveNameText, 15f, FontStyles.Bold, 280f);
        ConfigureTextElement(passiveDescText, 13.5f, FontStyles.Normal, 280f);
    }

    private void ConfigureTextElement(TextMeshProUGUI tmp, float fontSize, FontStyles style, float maxWidth)
    {
        if (tmp == null) return;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.raycastTarget = false;
        tmp.richText = true;
        tmp.textWrappingMode = TextWrappingModes.Normal;

        LayoutElement le = tmp.GetComponent<LayoutElement>();
        if (le == null) le = tmp.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = maxWidth;
    }

    public void SetBorderColor(Color c)
    {
        EnsureStyled();
        if (borderOutline != null) borderOutline.effectColor = c;
    }

    public void SetInfo(Dice dice)
    {
        if (dice == null) return;
        EnsureStyled();

        if (dice.runtimeStats != null)
        {
            SetInfo(dice.runtimeStats, dice);
        }
        else
        {
            SetInfo(dice.diceData);
        }
    }

    public void SetInfo(RuntimeDiceData runtime, Dice ownerDice = null)
    {
        if (runtime == null) return;
        if (runtime.isSkillDice)
        {
            SetSkillDiceInfo(runtime);
            return;
        }
        SetInfo(runtime.baseData, runtime.upgradeLevel, runtime, ownerDice);
    }

    public void SetSkillDiceInfo(RuntimeDiceData sd)
    {
        EnsureStyled();
        SetBorderColor(new Color(1f, 0.85f, 0.25f, 0.95f));

        if (nameText != null)
        {
            nameText.text = $"SkillDice <color=#FFE066>[Currency]</color>";
            nameText.color = new Color(1f, 0.92f, 0.4f);
        }

        if (fireRateText != null) fireRateText.gameObject.SetActive(false);
        if (damageText != null) damageText.gameObject.SetActive(false);
        if (sidesText != null) sidesText.gameObject.SetActive(false);

        if (passiveNameText != null)
        {
            passiveNameText.text = $"Stack: <b>x{sd.stackCount}</b>";
            passiveNameText.color = new Color(1f, 0.88f, 0.35f);
            passiveNameText.gameObject.SetActive(true);
        }

        if (passiveDescText != null)
        {
            passiveDescText.text = "Acquired from elite battles, boss clears, and node rewards.\n\nSlot into the <b>Procedural Skill Tree</b> to roll and permanently amplify passive nodes with rolled pips (1-6)!";
            passiveDescText.gameObject.SetActive(true);
        }
    }

    public void SetInfo(DiceData data, int level = 0, RuntimeDiceData runtime = null, Dice ownerDice = null)
    {
        if (data == null) return;
        EnsureStyled();

        Color rarityColor = GetRarityColor(data.rarity);
        SetBorderColor(rarityColor);

        int displayTier = level + 1;
        string tierBadge = displayTier >= 6 ? "<color=#FFD700>[MAX]</color>" : $"<color=#FFE066>[{displayTier} Pips]</color>";
        string rarityHex = ColorUtility.ToHtmlStringRGB(rarityColor);

        if (nameText != null)
        {
            nameText.text = $"{data.diceName} {tierBadge} <size=12><color=#{rarityHex}>[{data.rarity}]</color></size>";
            nameText.color = Color.white;
        }

        float currentInterval = GetEffectiveFireInterval(data, level, runtime);
        float currentCrit = GetEffectiveCritChance(data, level, runtime);

        if (fireRateText != null)
        {
            fireRateText.text = $"Fire Rate: <b>{currentInterval:F2}s</b>  |  Crit: <b>{Mathf.RoundToInt(currentCrit * 100f)}%</b>";
            fireRateText.color = new Color(0.85f, 0.92f, 1f);
            fireRateText.gameObject.SetActive(true);
        }

        if (damageText != null)
        {
            if (data.passive is HealPassive healPassive)
            {
                float healVal = healPassive.GetScaledHeal(level);
                damageText.text = $"Heal per Roll: <b>+{NumberFormatter.FormatNumber(healVal)} HP</b>";
                damageText.color = new Color(0.35f, 1f, 0.55f);
                damageText.gameObject.SetActive(true);
            }
            else if (data.passive is IcePassive icePassive)
            {
                float shieldVal = icePassive.GetScaledShield(level);
                damageText.text = $"Shield per Roll: <b>+{NumberFormatter.FormatNumber(shieldVal)} Shield</b>";
                damageText.color = new Color(0.45f, 0.85f, 1f);
                damageText.gameObject.SetActive(true);
            }
            else if (data.canAttack)
            {
                int sides = runtime != null ? runtime.diceSides : data.sides;
                float minDmg = GetProjectedDamageForPip(1, data, level, runtime, ownerDice);
                float maxDmg = GetProjectedDamageForPip(Mathf.Max(1, sides), data, level, runtime, ownerDice);
                float flat = GetFlatDamageBonus(data, level, runtime);

                string flatBonusStr = flat > 0f ? $" <color=#88DDFF>(+{flat:F0})</color>" : "";
                damageText.text = $"Damage per Roll: <b>{minDmg:F0} - {maxDmg:F0}</b>{flatBonusStr}";
                damageText.color = flat > 0f ? new Color(0.45f, 0.95f, 1f) : Color.white;
                damageText.gameObject.SetActive(true);
            }
            else
            {
                damageText.gameObject.SetActive(false);
            }
        }

        if (sidesText != null)
        {
            int sides = runtime != null ? runtime.diceSides : data.sides;
            string tagsStr = (data.tags != null && data.tags.Count > 0) ? "  |  " + string.Join(", ", data.tags) : "";
            sidesText.text = $"Roll Range: <b>1-{sides}</b>{tagsStr}";
            sidesText.color = new Color(0.78f, 0.82f, 0.9f);
            sidesText.gameObject.SetActive(true);
        }

        string nextTierFooter = BuildCompactUpgradeHint(data, level);

        if (data.passive != null)
        {
            if (passiveNameText != null)
            {
                passiveNameText.text = $"Passive: {data.passive.passiveName}";
                passiveNameText.color = new Color(1f, 0.86f, 0.35f);
                passiveNameText.gameObject.SetActive(true);
            }
            if (passiveDescText != null)
            {
                string desc = data.passive.GetDescription();
                passiveDescText.text = string.IsNullOrEmpty(nextTierFooter)
                    ? desc
                    : $"{desc}\n\n{nextTierFooter}";
                passiveDescText.color = new Color(0.9f, 0.92f, 0.96f);
                passiveDescText.gameObject.SetActive(true);
            }
        }
        else
        {
            if (passiveNameText != null) passiveNameText.gameObject.SetActive(false);
            if (passiveDescText != null)
            {
                passiveDescText.text = nextTierFooter;
                passiveDescText.gameObject.SetActive(!string.IsNullOrEmpty(nextTierFooter));
            }
        }
    }

    /// <summary>
    /// Displays a rich side-by-side Upgrade Comparison Tooltip highlighting every stat that changes when merging/upgrading.
    /// </summary>
    public void SetUpgradePreview(DiceData data, int currentLevel, RuntimeDiceData currentRuntime = null, Dice targetDice = null)
    {
        if (data == null) return;
        EnsureStyled();

        int nextLevel = Mathf.Min(currentLevel + 1, data.maxUpgradeLevel);
        int curDisp = currentLevel + 1;
        int nextDisp = nextLevel + 1;

        SetBorderColor(new Color(1f, 0.85f, 0.2f, 1f));

        if (nameText != null)
        {
            string nextLabel = nextDisp >= 6 ? "MAX (6 Pips)" : $"{nextDisp} Pips";
            nameText.text = $"<color=#FFD700>[MERGE UPGRADE PREVIEW]</color>\n{data.diceName}: <color=#CCCCCC>{curDisp} Pips</color> -> <color=#4DFF88><b>{nextLabel}</b></color>";
            nameText.color = Color.white;
        }

        RuntimeDiceData simCur = currentRuntime != null ? currentRuntime : new RuntimeDiceData(data) { upgradeLevel = currentLevel };
        RuntimeDiceData simNext = new RuntimeDiceData(data) { upgradeLevel = nextLevel };

        if (damageText != null)
        {
            if (data.passive is HealPassive healPassive)
            {
                float curH = healPassive.GetScaledHeal(currentLevel);
                float nextH = healPassive.GetScaledHeal(nextLevel);
                float diff = nextH - curH;
                damageText.text = $"Heal: <color=#CCCCCC>{NumberFormatter.FormatNumber(curH)}</color> -> <color=#4DFF88><b>{NumberFormatter.FormatNumber(nextH)} (+{NumberFormatter.FormatNumber(diff)})</b></color>";
                damageText.color = Color.white;
                damageText.gameObject.SetActive(true);
            }
            else if (data.passive is IcePassive icePassive)
            {
                float curS = icePassive.GetScaledShield(currentLevel);
                float nextS = icePassive.GetScaledShield(nextLevel);
                float diff = nextS - curS;
                damageText.text = $"Shield: <color=#CCCCCC>{NumberFormatter.FormatNumber(curS)}</color> -> <color=#4DFF88><b>{NumberFormatter.FormatNumber(nextS)} (+{NumberFormatter.FormatNumber(diff)})</b></color>";
                damageText.color = Color.white;
                damageText.gameObject.SetActive(true);
            }
            else if (data.canAttack)
            {
                int sides = simNext.diceSides;
                float curMin = GetProjectedDamageForPip(1, data, currentLevel, simCur, targetDice);
                float curMax = GetProjectedDamageForPip(sides, data, currentLevel, simCur, targetDice);
                float nextMin = GetProjectedDamageForPip(1, data, nextLevel, simNext, targetDice);
                float nextMax = GetProjectedDamageForPip(sides, data, nextLevel, simNext, targetDice);

                damageText.text =
                    $"Roll 1: <color=#CCCCCC>{curMin:F0}</color> -> <color=#4DFF88><b>{nextMin:F0}</b></color>\n" +
                    $"Roll {sides}: <color=#CCCCCC>{curMax:F0}</color> -> <color=#FFD700><b>{nextMax:F0}</b></color>";
                damageText.color = Color.white;
                damageText.gameObject.SetActive(true);
            }
            else
            {
                damageText.gameObject.SetActive(false);
            }
        }

        if (fireRateText != null)
        {
            float curRate = GetEffectiveFireInterval(data, currentLevel, simCur);
            float nextRate = GetEffectiveFireInterval(data, nextLevel, simNext);
            float rateDiff = curRate - nextRate;

            int curCrit = Mathf.RoundToInt(GetEffectiveCritChance(data, currentLevel, simCur) * 100f);
            int nextCrit = Mathf.RoundToInt(GetEffectiveCritChance(data, nextLevel, simNext) * 100f);
            int critDiff = nextCrit - curCrit;

            string rateLine = rateDiff > 0.001f
                ? $"Fire Rate: <color=#CCCCCC>{curRate:F2}s</color> -> <color=#4DFF88><b>{nextRate:F2}s (-{rateDiff:F2}s faster)</b></color>"
                : $"Fire Rate: <b>{nextRate:F2}s</b>";

            string critLine = critDiff > 0
                ? $"Crit Chance: <color=#CCCCCC>{curCrit}%</color> -> <color=#4DFF88><b>{nextCrit}% (+{critDiff}%)</b></color>"
                : $"Crit Chance: <b>{nextCrit}%</b>";

            fireRateText.text = $"{rateLine}\n{critLine}";
            fireRateText.color = Color.white;
            fireRateText.gameObject.SetActive(true);
        }

        if (sidesText != null)
        {
            if (data.canAttack)
            {
                float curDps = GetAverageDPS(data, currentLevel, simCur, targetDice);
                float nextDps = GetAverageDPS(data, nextLevel, simNext, targetDice);
                float pctGain = curDps > 0.01f ? ((nextDps - curDps) / curDps) * 100f : 120f;
                sidesText.text = $"Avg DPS: <color=#CCCCCC>{NumberFormatter.FormatNumber(curDps)}/s</color> -> <color=#FFD700><b>{NumberFormatter.FormatNumber(nextDps)}/s (+{Mathf.RoundToInt(pctGain)}%)</b></color>";
            }
            else
            {
                sidesText.text = $"Dice Face: <color=#CCCCCC>{curDisp} Pips</color> -> <color=#4DFF88><b>{nextDisp} Pips</b></color>";
            }
            sidesText.color = Color.white;
            sidesText.gameObject.SetActive(true);
        }

        if (data.passive != null)
        {
            if (passiveNameText != null)
            {
                passiveNameText.text = $"Passive: {data.passive.passiveName}";
                passiveNameText.color = new Color(1f, 0.86f, 0.35f);
                passiveNameText.gameObject.SetActive(true);
            }
            if (passiveDescText != null)
            {
                string extraPassiveDiff = "";
                if (data.passive is ElectroPassive elec)
                {
                    int cPct = Mathf.RoundToInt((elec.chainDamageRatio + currentLevel * 0.05f) * 100f);
                    int nPct = Mathf.RoundToInt((elec.chainDamageRatio + nextLevel * 0.05f) * 100f);
                    extraPassiveDiff = $"\nChain DMG: <color=#CCCCCC>{cPct}%</color> -> <color=#4DFF88><b>{nPct}% (+5%)</b></color>";
                }
                else if (data.passive is VampirePassive vamp)
                {
                    extraPassiveDiff = $"\nLifesteal: <color=#CCCCCC>{vamp.GetScaledLifesteal(currentLevel):F1} HP</color> -> <color=#4DFF88><b>{vamp.GetScaledLifesteal(nextLevel):F1} HP</b></color>";
                }
                else if (data.passive is NovaPassive nova)
                {
                    int cPct = Mathf.RoundToInt(nova.GetSplashRatio(currentLevel) * 100f);
                    int nPct = Mathf.RoundToInt(nova.GetSplashRatio(nextLevel) * 100f);
                    extraPassiveDiff = $"\nSplash DMG: <color=#CCCCCC>{cPct}%</color> -> <color=#4DFF88><b>{nPct}%</b></color>";
                }
                else if (data.passive is GoldPassive goldP)
                {
                    int cGold = goldP.baseGoldPerProc + currentLevel * goldP.goldPerLevel;
                    int nGold = goldP.baseGoldPerProc + nextLevel * goldP.goldPerLevel;
                    extraPassiveDiff = $"\nMint Gold: <color=#CCCCCC>+{cGold}g</color> -> <color=#4DFF88><b>+{nGold}g</b></color>";
                }
                passiveDescText.text = $"{data.passive.GetDescription()}{extraPassiveDiff}\n<color=#4DFF88><b>[Release mouse to Merge & Upgrade!]</b></color>";
                passiveDescText.gameObject.SetActive(true);
            }
        }
        else
        {
            if (passiveNameText != null) passiveNameText.gameObject.SetActive(false);
            if (passiveDescText != null)
            {
                passiveDescText.text = "<color=#4DFF88><b>[Release mouse to Merge & Upgrade!]</b></color>";
                passiveDescText.gameObject.SetActive(true);
            }
        }
    }

    public void SetJokerSwapPreview(Dice targetDice)
    {
        if (targetDice == null || targetDice.diceData == null) return;
        EnsureStyled();

        SetBorderColor(new Color(1f, 0.35f, 0.9f, 1f));
        int targetLevel = targetDice.runtimeStats != null ? targetDice.runtimeStats.upgradeLevel : 0;
        int dispTier = targetLevel + 1;

        if (nameText != null)
        {
            nameText.text = $"<color=#FF66EE>[JOKER SWAP PREVIEW]</color>\nJoker Dice -> <color=#4DFF88><b>{targetDice.diceData.diceName} ({dispTier} Pips)</b></color>";
            nameText.color = Color.white;
        }

        if (damageText != null)
        {
            damageText.text = $"Copies Type: <b>{targetDice.diceData.diceName}</b> ({dispTier} Pips)";
            damageText.color = new Color(1f, 0.9f, 0.35f);
            damageText.gameObject.SetActive(true);
        }

        if (fireRateText != null) fireRateText.gameObject.SetActive(false);
        if (sidesText != null) sidesText.gameObject.SetActive(false);
        if (passiveNameText != null) passiveNameText.gameObject.SetActive(false);

        if (passiveDescText != null)
        {
            passiveDescText.text = "<color=#4DFF88><b>[Release mouse to Swap & Transform Joker!]</b></color>";
            passiveDescText.gameObject.SetActive(true);
        }
    }

    public void SetInfo(RelicData relic)
    {
        if (relic == null) return;
        EnsureStyled();

        SetBorderColor(new Color(1f, 0.78f, 0.25f, 0.95f));
        if (nameText != null) nameText.text = $"{relic.relicName} <size=12><color=#FFD700>[{relic.rarity}]</color></size>";
        
        if (fireRateText != null) fireRateText.gameObject.SetActive(false);
        if (damageText != null) damageText.gameObject.SetActive(false);
        if (sidesText != null) sidesText.gameObject.SetActive(false);

        if (passiveNameText != null)
        {
            passiveNameText.text = "Relic Effect";
            passiveNameText.color = new Color(1f, 0.85f, 0.35f);
            passiveNameText.gameObject.SetActive(true);
        }
        if (passiveDescText != null)
        {
            passiveDescText.text = relic.GetDescription();
            passiveDescText.gameObject.SetActive(true);
        }
    }

    // =========================================================
    // STAT PROJECTION HELPERS
    // =========================================================
    private float GetFlatDamageBonus(DiceData data, int level, RuntimeDiceData runtime)
    {
        if (runtime != null) return runtime.flatDamageBonus;
        float starting = data.flatDamageBonus > 0f ? data.flatDamageBonus : (data.baseDamage <= 6f ? data.baseDamage : 0f);
        return starting + Mathf.Max(0, level) * 1f;
    }

    private float GetProjectedDamageForPip(int pip, DiceData data, int level, RuntimeDiceData runtime, Dice ownerDice)
    {
        float flat = GetFlatDamageBonus(data, level, runtime);
        float baseDmg = pip + flat;
        float percent = (GameManager.Instance != null ? GameManager.Instance.globalDamageMultiplier : 0f);
        if (RelicManager.Instance != null)
            percent += (RelicManager.Instance.GetDamageMultiplier() - 1f);
        if (data.passive != null && ownerDice != null)
            percent += (data.passive.GetProjectedDamageMultiplier(ownerDice) - 1f);

        return Mathf.Max(1f, Mathf.Round(baseDmg * (1f + percent) * 10f) / 10f);
    }

    private float GetEffectiveDamage(DiceData data, int level, RuntimeDiceData runtime, Dice ownerDice)
    {
        // Returns average damage across all pips
        int sides = runtime != null ? runtime.diceSides : (data != null ? data.sides : 6);
        float min = GetProjectedDamageForPip(1, data, level, runtime, ownerDice);
        float max = GetProjectedDamageForPip(Mathf.Max(1, sides), data, level, runtime, ownerDice);
        return Mathf.Round(((min + max) * 0.5f) * 10f) / 10f;
    }

    private float GetEffectiveFireInterval(DiceData data, int level, RuntimeDiceData runtime)
    {
        float interval = (runtime != null && runtime.fireInterval > 0f)
            ? runtime.fireInterval
            : Mathf.Max(0.15f, data.baseFireInterval * Mathf.Pow(0.92f, Mathf.Max(0, level)));

        float rateBonus = (GameManager.Instance != null ? GameManager.Instance.globalFireRateMultiplier : 0f)
            + (RelicManager.Instance != null ? RelicManager.Instance.GetFireRateBonus() : 0f);
        interval /= Mathf.Max(0.2f, 1f + rateBonus);

        return Mathf.Max(0.05f, Mathf.Round(interval * 100f) / 100f);
    }

    private float GetEffectiveCritChance(DiceData data, int level, RuntimeDiceData runtime)
    {
        float crit = runtime != null ? runtime.critChance : Mathf.Clamp01(data.diceCritChance + 0.02f * Mathf.Max(0, level));
        if (GameManager.Instance != null) crit += GameManager.Instance.globalCritChance;
        if (RelicManager.Instance != null) crit += RelicManager.Instance.GetBonusCritChance();
        return Mathf.Clamp01(crit);
    }

    private float GetAverageDPS(DiceData data, int level, RuntimeDiceData runtime, Dice ownerDice)
    {
        int sides = runtime != null ? runtime.diceSides : data.sides;
        float minHit = GetProjectedDamageForPip(1, data, level, runtime, ownerDice);
        float maxHit = GetProjectedDamageForPip(Mathf.Max(1, sides), data, level, runtime, ownerDice);
        float avgHit = (minHit + maxHit) * 0.5f;
        float critChance = GetEffectiveCritChance(data, level, runtime);
        float expectedHit = avgHit * (1f + critChance);
        float interval = GetEffectiveFireInterval(data, level, runtime);
        return Mathf.Round((expectedHit / Mathf.Max(0.05f, interval)) * 10f) / 10f;
    }

    private string BuildCompactUpgradeHint(DiceData data, int level)
    {
        if (data == null || level >= data.maxUpgradeLevel)
            return "<size=11.5><color=#FFD700>[Maximum Upgrade Tier Reached]</color></size>";

        int nextLvl = level + 1;
        RuntimeDiceData simCur = new RuntimeDiceData(data) { upgradeLevel = level };
        RuntimeDiceData simNext = new RuntimeDiceData(data) { upgradeLevel = nextLvl };

        float curRate = GetEffectiveFireInterval(data, level, simCur);
        float nextRate = GetEffectiveFireInterval(data, nextLvl, simNext);

        if (data.passive is HealPassive healP)
        {
            return $"<size=11.5><color=#88DDFF>Next Tier ({nextLvl + 1} Pips): Heal {NumberFormatter.FormatNumber(healP.GetScaledHeal(level))} -> <color=#4DFF88>{NumberFormatter.FormatNumber(healP.GetScaledHeal(nextLvl))}</color> | Rate {curRate:F2}s -> <color=#4DFF88>{nextRate:F2}s</color></color></size>";
        }
        if (data.passive is IcePassive iceP)
        {
            return $"<size=11.5><color=#88DDFF>Next Tier ({nextLvl + 1} Pips): Shield {NumberFormatter.FormatNumber(iceP.GetScaledShield(level))} -> <color=#4DFF88>{NumberFormatter.FormatNumber(iceP.GetScaledShield(nextLvl))}</color> | Rate {curRate:F2}s -> <color=#4DFF88>{nextRate:F2}s</color></color></size>";
        }
        if (data.canAttack)
        {
            float curDmg = GetEffectiveDamage(data, level, simCur, null);
            float nextDmg = GetEffectiveDamage(data, nextLvl, simNext, null);
            return $"<size=11.5><color=#88DDFF>Next Tier ({nextLvl + 1} Pips): DMG {NumberFormatter.FormatNumber(curDmg)} -> <color=#4DFF88>{NumberFormatter.FormatNumber(nextDmg)}</color> | Rate {curRate:F2}s -> <color=#4DFF88>{nextRate:F2}s</color></color></size>";
        }

        return $"<size=11.5><color=#88DDFF>Drag matching dice here to Merge -> {nextLvl + 1} Pips</color></size>";
    }

    private Color GetRarityColor(DiceRarity rarity)
    {
        return rarity switch
        {
            DiceRarity.Common => new Color(0.75f, 0.8f, 0.88f, 1f),
            DiceRarity.Uncommon => new Color(0.3f, 0.92f, 0.48f, 1f),
            DiceRarity.Rare => new Color(0.3f, 0.68f, 1f, 1f),
            DiceRarity.Epic => new Color(0.78f, 0.35f, 1f, 1f),
            DiceRarity.Legendary => new Color(1f, 0.82f, 0.2f, 1f),
            _ => Color.white
        };
    }
}
