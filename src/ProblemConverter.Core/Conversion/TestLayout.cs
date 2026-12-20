// Конвертер пакетов задач. Задание 2.

using ProblemConverter.Abstractions;
using ProblemConverter.Common;
using ProblemConverter.Core;

namespace ProblemConverter.Conversion;

/// Тест, попавший в целевой пакет.
/// <param name="Number">Новый номер теста (1..N, без «дыр»).</param>
/// <param name="Source">Тест исходной модели.</param>
/// <param name="InputPath">
/// Путь входного файла в целевом пакете или null, если файла нет и тест
/// описан как создаваемый генератором.
/// </param>
/// <param name="AnswerPath">Путь файла ответа или null, если ответы не записывались.</param>
/// <param name="AnswerIsEmpty">Ответ создан пустым, так как в источнике его не было.</param>
public sealed record WrittenTest(
    int Number,
    ProblemTest Source,
    string? InputPath,
    string? AnswerPath,
    bool AnswerIsEmpty)
{
    /// Файл теста лежит в пакете.
    public bool HasFile => InputPath is not null;
}

/// Раскладка тестов в целевом пакете: общая для всех форматов часть записи.
/// Форматы отличаются шаблонами имён файлов и тем, умеют ли они описать тест,
/// файла которого в пакете нет.
public static class TestLayout
{
    /// Переписывает тесты задачи в целевой пакет под именами по шаблонам printf.
    /// <param name="canDescribeWithoutInput">
    /// Какие тесты без входного файла писатель всё же может описать.
    /// PCMS2 описывает любой тест, CATS — только создаваемый генератором,
    /// КРСУ требует файл для каждого теста, поэтому передаёт null.
    /// </param>
    /// <param name="fillMissingAnswers">
    /// false — не создавать пустые файлы ответов для тестов, где ответ получает
    /// решение. Так делают форматы, умеющие сослаться на решение (CATS).
    /// </param>
    public static List<WrittenTest> Write(
        Problem problem,
        IPackageWriter package,
        string inputPattern,
        string? answerPattern,
        ILog log,
        Func<ProblemTest, bool>? canDescribeWithoutInput = null,
        bool fillMissingAnswers = true)
    {
        var result = new List<WrittenTest>();
        var skipped = new List<int>();
        var described = new List<int>();
        var emptyAnswers = new List<int>();

        foreach (var test in problem.Tests)
        {
            if (test.Input is null && canDescribeWithoutInput?.Invoke(test) != true)
            {
                skipped.Add(test.Number);
                continue;
            }

            var number = result.Count + 1;

            if (test.Input is null)
            {
                // Файла нет, но описание теста переносится.
                described.Add(test.Number);
                result.Add(new WrittenTest(number, test, null, null, false));
                continue;
            }

            var inputPath = Patterns.FormatPrintf(inputPattern, number);
            package.WriteBytes(inputPath, test.Input.Read());

            string? answerPath = null;
            var answerIsEmpty = false;

            if (answerPattern is not null && (test.Answer is not null || fillMissingAnswers))
            {
                answerPath = Patterns.FormatPrintf(answerPattern, number);
                if (test.Answer is not null)
                {
                    package.WriteBytes(answerPath, test.Answer.Read());
                }
                else
                {
                    package.WriteBytes(answerPath, Array.Empty<byte>());
                    answerIsEmpty = true;
                    emptyAnswers.Add(test.Number);
                }
            }

            result.Add(new WrittenTest(number, test, inputPath, answerPath, answerIsEmpty));
        }

        Report(problem, log, result, skipped, described, emptyAnswers);
        return result;
    }

    /// Любой тест: формат описывает тесты независимо от наличия файлов (PCMS2).
    public static bool AnyTest(ProblemTest test) => true;

    /// Только тест, про который известно, какой генератор его создаёт (CATS).
    public static bool GeneratedTest(ProblemTest test) =>
        test.Generation is { Generator.Length: > 0 };

    private static void Report(Problem problem, ILog log, List<WrittenTest> written,
        List<int> skipped, List<int> described, List<int> emptyAnswers)
    {
        if (skipped.Count > 0)
            log.Warn($"пропущено тестов: {skipped.Count} из {problem.Tests.Count} " +
                     $"(номера {Ranges.Compress(skipped)}) — в пакете-источнике нет их файлов, " +
                     "а целевой формат требует файл для каждого теста");

        if (described.Count > 0)
            log.Info($"тесты {Ranges.Compress(described)} перенесены описанием без файлов: " +
                     "их создаёт генератор при сборке задачи");

        if (emptyAnswers.Count > 0)
            log.Warn($"ответы для тестов {Ranges.Compress(emptyAnswers)} созданы пустыми: " +
                     "пакет-источник хранит только входные данные, ответы надо получить " +
                     "запуском авторского решения");

        var withFiles = written.Count(t => t.HasFile);
        log.Info(withFiles == written.Count
            ? $"тестов записано: {written.Count}"
            : $"тестов записано: {written.Count}, из них файлами: {withFiles}");
    }

    /// Номера записанных тестов по группам, в порядке появления групп.
    public static List<(string GroupId, List<int> Numbers)> ByGroup(IEnumerable<WrittenTest> tests)
    {
        var order = new List<string>();
        var map = new Dictionary<string, List<int>>();

        foreach (var test in tests)
        {
            if (test.Source.GroupId is not { } id) continue;
            if (!map.TryGetValue(id, out var numbers))
            {
                map[id] = numbers = new List<int>();
                order.Add(id);
            }
            numbers.Add(test.Number);
        }

        return order.Select(id => (id, map[id])).ToList();
    }
}
