// Конвертер пакетов задач. Задание 2.

namespace ProblemConverter.Common;

/// Списки и диапазоны номеров тестов: «1,3,5-10» ↔ набор чисел.
public static class Ranges
{
    /// «1,3,5-10» или «1-10-2» (с шагом) → номера тестов.
    public static List<int> Parse(string? spec)
    {
        var result = new List<int>();
        if (string.IsNullOrWhiteSpace(spec)) return result;

        foreach (var part in spec.Split(','))
        {
            var segments = part.Trim().Split('-');
            switch (segments.Length)
            {
                case 1 when Numbers.Int(segments[0]) is { } single:
                    result.Add(single);
                    break;
                case 2 when Numbers.Int(segments[0]) is { } from && Numbers.Int(segments[1]) is { } to:
                    for (var i = from; i <= to; i++) result.Add(i);
                    break;
                case 3 when Numbers.Int(segments[0]) is { } f
                         && Numbers.Int(segments[1]) is { } t
                         && Numbers.Int(segments[2]) is { } step && step > 0:
                    for (var i = f; i <= t; i += step) result.Add(i);
                    break;
            }
        }
        return result;
    }

    /// [1,2,3,5] → «1-3,5».
    public static string Compress(IEnumerable<int> numbers)
    {
        var sorted = numbers.Distinct().OrderBy(n => n).ToList();
        var parts = new List<string>();

        for (var i = 0; i < sorted.Count;)
        {
            var j = i;
            while (j + 1 < sorted.Count && sorted[j + 1] == sorted[j] + 1) j++;
            parts.Add(j > i ? $"{sorted[i]}-{sorted[j]}" : sorted[i].ToString());
            i = j + 1;
        }
        return string.Join(",", parts);
    }

    /// Является ли набор номеров непрерывным диапазоном.
    /// Важно для форматов, где группа задаётся одним диапазоном.
    public static bool IsContiguous(IReadOnlyCollection<int> numbers)
    {
        if (numbers.Count == 0) return true;
        return numbers.Max() - numbers.Min() + 1 == numbers.Distinct().Count();
    }
}
