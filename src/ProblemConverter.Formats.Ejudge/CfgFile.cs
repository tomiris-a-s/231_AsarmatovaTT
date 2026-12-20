//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using System.Text.RegularExpressions;

namespace ProblemConverter.Formats.Ejudge;

/// Разбор problem.cfg: секции в квадратных скобках, строки «ключ = значение»,
/// комментарии после # и //.
public sealed class CfgFile
{
    private static readonly Regex Assignment = new(@"^([\w.]+)\s*=\s*(.*)$", RegexOptions.Compiled);

    private readonly Dictionary<string, string> _values = new(StringComparer.OrdinalIgnoreCase);

    public static CfgFile Parse(string text)
    {
        var file = new CfgFile();

        foreach (var rawLine in text.Split('\n'))
        {
            var line = StripComment(rawLine).Trim();
            if (line.Length == 0 || line.StartsWith('[')) continue;

            var match = Assignment.Match(line);
            if (match.Success)
                file._values[match.Groups[1].Value] = match.Groups[2].Value.Trim().Trim('"');
        }

        return file;
    }

    /// Значение ключа или null, если ключа нет или значение пустое.
    public string? this[string key] =>
        _values.TryGetValue(key, out var value) && value.Length > 0 ? value : null;

    public bool Flag(string key) => this[key] is "1" or "true";

    /// Комментарий отрезается, но не внутри кавычек: в значении
    /// могут быть и # и //.
    private static string StripComment(string line)
    {
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];

            if (c == '"') inQuotes = !inQuotes;
            else if (!inQuotes && (c == '#' || (c == '/' && i + 1 < line.Length && line[i + 1] == '/')))
                return line[..i];
        }

        return line;
    }
}
