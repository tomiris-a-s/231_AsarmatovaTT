// Конвертер пакетов задач. Задание 2.

using System.Text.RegularExpressions;

namespace ProblemConverter.Common;

/// Шаблоны имён тестовых файлов, принятые в разных форматах.
public static class Patterns
{
    private static readonly Regex Printf = new(@"%(0?)(\d*)d", RegexOptions.Compiled);
    private static readonly Regex Hashes = new("#+", RegexOptions.Compiled);
    private static readonly Regex CatsNumber = new(@"%(0*)n", RegexOptions.Compiled);

    /// PCMS2: tests/%02d → tests/07.
    public static string FormatPrintf(string pattern, int number) =>
        Printf.Replace(pattern, m =>
        {
            var width = m.Groups[2].Value.Length == 0 ? 0 : int.Parse(m.Groups[2].Value);
            return number.ToString().PadLeft(width, '0');
        });

    /// PCMS2 (вариант ROI): tests/## → tests/07.
    public static string FormatHashes(string pattern, int number) =>
        Hashes.Replace(pattern, m => number.ToString().PadLeft(m.Length, '0'));

    /// CATS: tests/%0n → tests/07, tests/%n → tests/7.
    public static string FormatCats(string pattern, int number) =>
        CatsNumber.Replace(pattern, m =>
        {
            var zeros = m.Groups[1].Value.Length;
            return number.ToString().PadLeft(zeros == 0 ? 0 : zeros + 1, '0');
        });

    /// Шаблон printf → регулярное выражение с группой номера:
    /// «%02d.a» → «^(\d+)\.a$». Нужно для поиска уже существующих файлов тестов.
    public static Regex PrintfToRegex(string pattern)
    {
        // Сначала экранируем шаблон целиком, затем подставляем группу номера.
        var escaped = Regex.Escape(pattern);
        return new Regex("^" + Printf.Replace(escaped, @"(\d+)") + "$", RegexOptions.IgnoreCase);
    }
}
