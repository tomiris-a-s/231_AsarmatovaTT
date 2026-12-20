// Конвертер пакетов задач. Задание 2.

using System.Text;
using ProblemConverter.Abstractions;
using ProblemConverter.Core;

namespace ProblemConverter.Conversion;

/// Текст условия для форматов, которые хранят его отдельным файлом.
/// Разделы условия и примеры есть только в CATS, остальные форматы их
/// не описывают, поэтому здесь они сводятся в один текст.
public static class StatementText
{
    /// Текст условия со всеми разделами и примерами или null, если текста в модели нет.
    public static string? Compose(Problem problem)
    {
        if (problem.StatementParts.Count == 0 && problem.Samples.Count == 0) return null;

        var result = new StringBuilder();

        if (problem.Title is { Length: > 0 } title)
            result.AppendLine(title).AppendLine();

        foreach (var part in problem.StatementParts)
        {
            if (part.Text.Length == 0) continue;

            if (part.Heading.Length > 0)
                result.AppendLine(part.Heading).AppendLine();

            result.AppendLine(part.Text).AppendLine();
        }

        AppendSamples(problem, result);

        var text = result.ToString().TrimEnd();
        return text.Length > 0 ? text : null;
    }

    private static void AppendSamples(Problem problem, StringBuilder result)
    {
        if (problem.Samples.Count == 0) return;

        result.AppendLine("Примеры").AppendLine();

        var number = 0;
        foreach (var sample in problem.Samples)
        {
            number++;
            result.AppendLine($"Пример {number}. Ввод:");
            result.AppendLine(sample.Input);
            result.AppendLine($"Пример {number}. Вывод:");
            result.AppendLine(sample.Output);
            result.AppendLine();
        }
    }

    /// Сообщает в журнал, если примеры из условия некуда записать:
    /// текста условия в модели нет, а целевой формат примеры не описывает.
    public static void WarnIfSamplesLost(Problem problem, ILog log)
    {
        if (problem.Samples.Count == 0) return;

        log.Warn($"примеры из условия ({problem.Samples.Count}) не перенесены: " +
                 "целевой формат их не описывает, а условие перенесено готовым файлом");
    }
}
