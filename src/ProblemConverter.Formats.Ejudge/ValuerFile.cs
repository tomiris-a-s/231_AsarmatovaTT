//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using System.Text.RegularExpressions;
using ProblemConverter.Common;

namespace ProblemConverter.Formats.Ejudge;

/// Описание одной группы из valuer.cfg.
/// <param name="Id">Идентификатор группы.</param>
/// <param name="Tests">Номера тестов группы.</param>
/// <param name="Score">Балл за всю группу.</param>
/// <param name="TestScore">Балл за один тест группы.</param>
/// <param name="Requires">Группы, от которых зависит эта.</param>
/// <param name="Options">Прочие опции: offline, skip, user_status и другие.</param>
public sealed record ValuerGroup(
    string Id,
    List<int> Tests,
    int? Score,
    int? TestScore,
    List<string> Requires,
    List<string> Options);

/// Разбор valuer.cfg. Формат свободный: элементы разделяются произвольными
/// пробелами, комментарий начинается с # и идёт до конца строки. Поэтому
/// разбор идёт по лексемам, а не построчно.
public static class ValuerFile
{
    private static readonly Regex Comments = new(@"#[^\n]*", RegexOptions.Compiled);

    private static readonly Regex GroupBlock =
        new(@"\bgroup\s+(\w+)\s*\{(.*?)\}", RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex GlobalBlock =
        new(@"\bglobal\s*\{(.*?)\}", RegexOptions.Singleline | RegexOptions.Compiled);

    /// Опции группы, у которых есть значение.
    private static readonly string[] ValueOptions =
        { "pass_if_count", "user_status", "sets_marked_if_passed", "0_if" };

    /// Опции-флаги: присутствуют или нет.
    private static readonly string[] FlagOptions =
        { "offline", "skip", "sets_marked", "test_all", "skip_if_not_rejudge",
          "stat_to_judges", "stat_to_users" };

    /// Настройки блока global.
    public static List<string> Global(string text)
    {
        var body = GlobalBlock.Match(Clean(text));
        if (!body.Success) return new List<string>();

        return FlagOptions
            .Where(option => Regex.IsMatch(body.Groups[1].Value, $@"(?<!\w){option}\b"))
            .ToList();
    }

    public static List<ValuerGroup> Groups(string text)
    {
        var groups = new List<ValuerGroup>();

        foreach (Match match in GroupBlock.Matches(Clean(text)))
        {
            var body = match.Groups[2].Value;

            groups.Add(new ValuerGroup(
                Id: match.Groups[1].Value,
                Tests: Ranges.Parse(Option(body, "tests")),
                Score: Numbers.Int(Option(body, "score")),
                TestScore: Numbers.Int(Option(body, "test_score")),
                Requires: (Option(body, "requires") ?? "")
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList(),
                Options: Options(body)));
        }

        return groups;
    }

    private static string Clean(string text) => Comments.Replace(text, "");

    /// Значение опции вида «имя значение;».
    private static string? Option(string body, string name) =>
        Regex.Match(body, $@"(?<!\w){name}\s+([^;]+);").Groups[1].Value.Trim() is { Length: > 0 } value
            ? value
            : null;

    private static List<string> Options(string body)
    {
        var options = FlagOptions
            .Where(option => Regex.IsMatch(body, $@"(?<!\w){option}\s*;"))
            .ToList();

        options.AddRange(ValueOptions
            .Select(option => (option, value: Option(body, option)))
            .Where(pair => pair.value is not null)
            .Select(pair => $"{pair.option}={pair.value}"));

        return options;
    }
}
