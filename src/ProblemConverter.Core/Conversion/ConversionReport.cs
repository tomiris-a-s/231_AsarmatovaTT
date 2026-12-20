// Конвертер пакетов задач. Задание 2.

using System.Text;
using ProblemConverter.Abstractions;
using ProblemConverter.Core;

namespace ProblemConverter.Conversion;

/// Отчёт о конвертации, который кладётся в целевой пакет:
/// что перенесено, что подставлено по умолчанию и что перенести не удалось.
public static class ConversionReport
{
    public const string FileName = "conversion-report.txt";

    public static string Build(Problem problem, string targetFormat, ILog log)
    {
        var text = new StringBuilder();

        text.AppendLine("Отчёт о конвертации пакета задачи");
        text.AppendLine("=================================");
        text.AppendLine();
        text.AppendLine($"Формат источника : {problem.SourceFormat}");
        text.AppendLine($"Формат получателя: {targetFormat}");
        text.AppendLine($"Дата             : {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        text.AppendLine();

        text.AppendLine("Задача");
        text.AppendLine("------");
        Field(text, "Название", problem.Title);
        Field(text, "Короткое имя", problem.ShortName);
        Field(text, "Автор", problem.Author);
        Field(text, "Ограничение времени", problem.TimeLimitMs is { } ms ? $"{ms} мс" : null);
        Field(text, "Ограничение памяти", problem.MemoryLimitBytes is { } bytes ? $"{bytes} байт" : null);
        Field(text, "Ввод", problem.InputFile ?? "стандартный поток");
        Field(text, "Вывод", problem.OutputFile ?? "стандартный поток");
        Field(text, "Интерактивная", problem.IsInteractive ? "да" : null);
        Field(text, "Тестов в описании", problem.Tests.Count.ToString());
        Field(text, "Групп тестов", problem.Groups.Count > 0 ? problem.Groups.Count.ToString() : null);
        Field(text, "Решений", problem.Solutions.Count > 0 ? problem.Solutions.Count.ToString() : null);
        Field(text, "Чекер", problem.Checker?.FileName ?? problem.StandardChecker);
        text.AppendLine();

        if (problem.Notes.Count > 0)
        {
            text.AppendLine("Сведения формата-источника, которых нет в целевом формате");
            text.AppendLine("---------------------------------------------------------");
            foreach (var (key, value) in problem.Notes)
                if (value.Length > 0)
                    text.AppendLine($"  {key}: {value}");
            text.AppendLine();
        }

        text.AppendLine("Замечания конвертации");
        text.AppendLine("---------------------");
        if (log.Warnings.Count == 0)
            text.AppendLine("  Данные перенесены без потерь.");
        else
            foreach (var warning in log.Warnings)
                text.AppendLine($"  - {warning}");

        // Ход работы показывает и то, чего в замечаниях нет: например,
        // почему какой-то файл формата не понадобился.
        var steps = log.Messages.Where(m => !log.Warnings.Contains(m)).ToList();

        if (steps.Count > 0)
        {
            text.AppendLine();
            text.AppendLine("Ход работы");
            text.AppendLine("----------");
            foreach (var step in steps)
                text.AppendLine($"  {step}");
        }

        return text.ToString();
    }

    private static void Field(StringBuilder text, string name, string? value)
    {
        if (value is { Length: > 0 })
            text.AppendLine($"  {name}: {value}");
    }
}
