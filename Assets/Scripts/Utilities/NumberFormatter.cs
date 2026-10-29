using UnityEngine;

/// <summary>
/// Utility class for formatting numbers in a human-readable way
/// </summary>
public static class NumberFormatter
{
    /// <summary>
    /// Format a number with K, M, B, T suffixes
    /// Examples: 1000 -> 1K, 1500000 -> 1.5M, 1000000000 -> 1B
    /// </summary>
    public static string FormatNumber(float number)
    {
        if (number < 1000)
            return Mathf.RoundToInt(number).ToString();

        if (number < 1000000) // Thousands (K)
            return (number / 1000f).ToString("0.#") + "K";

        if (number < 1000000000) // Millions (M)
            return (number / 1000000f).ToString("0.#") + "M";

        if (number < 1000000000000) // Billions (B)
            return (number / 1000000000f).ToString("0.#") + "B";

        // Trillions (T)
        return (number / 1000000000000f).ToString("0.#") + "T";
    }

    /// <summary>
    /// Format HP specifically (e.g. 1000 -> 1k, 1500000 -> 1.5m, 1000000 -> 1m)
    /// </summary>
    public static string FormatHP(float hp)
    {
        if (hp < 1000f)
            return Mathf.RoundToInt(hp).ToString();

        if (hp < 1000000f)
        {
            float val = hp / 1000f;
            return (val % 1f == 0f ? $"{val:0}" : $"{val:0.#}") + "k";
        }

        if (hp < 1000000000f)
        {
            float val = hp / 1000000f;
            return (val % 1f == 0f ? $"{val:0}" : $"{val:0.#}") + "m";
        }

        if (hp < 1000000000000f)
        {
            float val = hp / 1000000000f;
            return (val % 1f == 0f ? $"{val:0}" : $"{val:0.#}") + "b";
        }

        float tVal = hp / 1000000000000f;
        return (tVal % 1f == 0f ? $"{tVal:0}" : $"{tVal:0.#}") + "t";
    }

    /// <summary>
    /// Format current and max HP together (e.g. "1.0M / 2.5M")
    /// </summary>
    public static string FormatHP(float currentHP, float maxHP)
    {
        return $"{FormatHP(currentHP)} / {FormatHP(maxHP)}";
    }
}
