// Конвертер пакетов задач. Задание 2.

namespace ProblemConverter.Core;

/// Раздел условия задачи. CATS хранит разделы отдельными элементами,
/// остальные форматы — одним файлом, поэтому модель держит их списком.
public enum StatementSection
{
    /// Основной текст условия.
    Statement,

    /// Ограничения на входные данные.
    Constraints,

    /// Формат входных данных.
    InputFormat,

    /// Формат выходных данных.
    OutputFormat,

    /// Разбор задачи, пояснение к примерам.
    Explanation
}

/// Один раздел условия.
/// <param name="Section">Какой это раздел.</param>
/// <param name="Text">Текст без разметки — годится для любого формата.</param>
/// <param name="Markup">Исходная разметка раздела, если формат-источник её хранит.</param>
/// <param name="MarkupFormat">Вид разметки (stml), чтобы её не вставили не туда.</param>
public sealed record StatementPart(
    StatementSection Section,
    string Text,
    string? Markup = null,
    string? MarkupFormat = null)
{
    /// Заголовок раздела для форматов, которые хранят условие одним текстом.
    public string Heading => Section switch
    {
        StatementSection.Constraints => "Ограничения",
        StatementSection.InputFormat => "Формат входных данных",
        StatementSection.OutputFormat => "Формат выходных данных",
        StatementSection.Explanation => "Пояснение",
        _ => ""
    };
}
