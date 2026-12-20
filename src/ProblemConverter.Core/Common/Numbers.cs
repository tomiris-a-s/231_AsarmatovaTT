// Конвертер пакетов задач. Задание 2.

using System.Globalization;
using System.Text.RegularExpressions;

namespace ProblemConverter.Common;

/// Разбор чисел, лимитов времени и памяти в записи разных форматов.
public static class Numbers
{
    public static int? Int(string? text) =>
        int.TryParse(text?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value : null;

    public static long? Long(string? text) =>
        long.TryParse(text?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value : null;

    public static double? Double(string? text) =>
        double.TryParse(text?.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value : null;

    /// «2», «2.5», «2.0s», «1500ms» → миллисекунды.
    public static int? TimeToMs(string? text, bool defaultUnitIsSecond)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var raw = text.Trim();

        var match = Regex.Match(raw, @"^([0-9]*\.?[0-9]+)\s*(ms|s)?$", RegexOptions.IgnoreCase);
        if (!match.Success) return null;

        var value = Double(match.Groups[1].Value);
        if (value is null) return null;

        var unit = match.Groups[2].Value.ToLowerInvariant();
        var seconds = unit switch
        {
            "ms" => false,
            "s" => true,
            _ => defaultUnitIsSecond
        };
        return (int)Math.Round(seconds ? value.Value * 1000 : value.Value);
    }

    /// «512M», «64», «268435456», «512K» → байты.
    public static long? MemoryToBytes(string? text, long defaultMultiplierWithoutSuffix)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var raw = text.Trim();

        var match = Regex.Match(raw, @"^([0-9]+)\s*([bkmg])?$", RegexOptions.IgnoreCase);
        if (!match.Success) return null;

        var value = Long(match.Groups[1].Value);
        if (value is null) return null;

        var multiplier = match.Groups[2].Value.ToLowerInvariant() switch
        {
            "b" => 1L,
            "k" => 1024L,
            "m" => 1024L * 1024,
            "g" => 1024L * 1024 * 1024,
            _ => defaultMultiplierWithoutSuffix
        };
        return value.Value * multiplier;
    }

    /// Байты → «512M» / «268435456» (для форматов с суффиксами).
    public static string BytesToSuffixed(long bytes)
    {
        if (bytes % (1024 * 1024) == 0) return $"{bytes / (1024 * 1024)}M";
        if (bytes % 1024 == 0) return $"{bytes / 1024}K";
        return bytes.ToString(CultureInfo.InvariantCulture);
    }

    /// Миллисекунды → секунды в виде «2» или «2.5».
    public static string MsToSeconds(int ms) =>
        ms % 1000 == 0
            ? (ms / 1000).ToString(CultureInfo.InvariantCulture)
            : (ms / 1000.0).ToString("0.###", CultureInfo.InvariantCulture);
}
