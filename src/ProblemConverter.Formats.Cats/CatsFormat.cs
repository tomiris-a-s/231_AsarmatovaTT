// Конвертер пакетов задач. Задание 2.

using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace ProblemConverter.Formats.Cats;

/// Константы формата CATS и работа с его разметкой STML.
public static class CatsFormat
{
    public const string Name = "CATS";

    public const string RootElement = "CATS";
    public const string Version = "1.4";

    /// Шаблоны имён тестовых файлов при записи (CATS использует %0n).
    public const string InputPattern = "tests/%02d";
    public const string AnswerPattern = "tests/%02d.a";
    public const string CatsInputPattern = "tests/%0n";
    public const string CatsAnswerPattern = "tests/%0n.a";

    public const int DefaultTimeLimitMs = 1000;
    public const long DefaultMemoryLimitBytes = 268435456;

    /// Стандартный чекер CATS (точное сравнение через testlib).
    public const string StandardCheckerGuid = "std.testlib.1.1";

    private static readonly Regex Spaces = new(@"[ \t]+", RegexOptions.Compiled);
    private static readonly Regex BlankLines = new(@"\n\s*\n+", RegexOptions.Compiled);

    /// Название разметки CATS — им помечаются сохранённые куски условия.
    public const string Markup = "stml";

    /// Исходная разметка раздела условия: содержимое элемента как есть,
    /// чтобы при записи обратно в CATS не потерять картинки, таблицы и формулы.
    public static string InnerMarkup(XElement? element)
    {
        if (element is null) return "";

        var inner = string.Concat(element.Nodes().Select(n => n.ToString()));
        return inner.Trim();
    }

    /// Разобрать сохранённую разметку обратно в узлы XML.
    /// Если разметка почему-то не читается, возвращается null.
    public static IEnumerable<XNode>? ParseMarkup(string markup)
    {
        try
        {
            // Обёртка нужна, потому что разметка — это набор узлов, а не один корень.
            return XElement.Parse("<stml>" + markup + "</stml>").Nodes().ToList();
        }
        catch (System.Xml.XmlException)
        {
            return null;
        }
    }

    /// Текст из STML (упрощённый HTML) без разметки.
    public static string StmlToText(XElement? element)
    {
        if (element is null) return "";

        var text = string.Concat(element.DescendantNodes().OfType<XText>().Select(t => t.Value));
        text = Spaces.Replace(text, " ");
        text = BlankLines.Replace(text, "\n");
        return text.Trim();
    }

    /// Обычный текст → STML: абзацы в элементах p.
    public static IEnumerable<XElement> TextToStml(string text) =>
        text.Replace("\r\n", "\n")
            .Split("\n\n", StringSplitOptions.RemoveEmptyEntries)
            .Select(paragraph => paragraph.Trim())
            .Where(paragraph => paragraph.Length > 0)
            .Select(paragraph => new XElement("p", paragraph));

    /// Язык условия в обозначениях CATS: короткий код, а не полное название.
    public static string Language(string? language) => (language ?? "").ToLowerInvariant() switch
    {
        "" => "ru",
        "russian" or "rus" => "ru",
        "english" or "eng" => "en",
        "kyrgyz" => "ky",
        var other => other
    };

}
