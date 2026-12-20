//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

namespace ProblemConverter.Inspection;

/// Группа тестов в сведениях о пакете.
/// <param name="Id">Идентификатор группы.</param>
/// <param name="Points">Баллы за группу.</param>
/// <param name="TestCount">Сколько тестов входит в группу.</param>
/// <param name="Requires">Группы, от которых эта зависит.</param>
public sealed record GroupSummary(string Id, int? Points, int TestCount, IReadOnlyList<string> Requires);

/// Сведения о разобранном пакете: то, что приложение показывает
/// пользователю после загрузки.
public sealed class PackageSummary
{
    public string Format { get; init; } = "";
    public string? Title { get; init; }
    public string? ShortName { get; init; }
    public string? Author { get; init; }
    public string? Language { get; init; }
    public string? Revision { get; init; }
    public string? Url { get; init; }

    public int? TimeLimitMs { get; init; }
    public long? MemoryLimitBytes { get; init; }
    public long? WriteLimitBytes { get; init; }

    /// Имя входного файла или «стандартный поток».
    public string InputFile { get; init; } = "";
    public string OutputFile { get; init; } = "";

    public bool IsInteractive { get; init; }

    /// Сколько тестов объявлено в описании.
    public int TestCount { get; init; }

    /// Для скольких из них файлы действительно лежат в пакете.
    public int TestsWithFiles { get; init; }

    /// Для скольких есть файл ответа.
    public int TestsWithAnswers { get; init; }

    public IReadOnlyList<GroupSummary> Groups { get; init; } = Array.Empty<GroupSummary>();

    public string? Checker { get; init; }
    public int SolutionCount { get; init; }
    public int StatementCount { get; init; }
    public int SampleCount { get; init; }
    public IReadOnlyList<string> Keywords { get; init; } = Array.Empty<string>();

    /// Сведения формата-источника, которым не нашлось места в модели.
    public IReadOnlyDictionary<string, string> Notes { get; init; } =
        new Dictionary<string, string>();

    /// Сколько файлов лежит в пакете.
    public int FileCount { get; init; }
}

/// Итог проверки пакета при загрузке.
/// <param name="IsValid">Пакет пригоден к конвертации.</param>
/// <param name="Format">Определённый или подтверждённый формат, если он известен.</param>
/// <param name="Errors">Из-за чего пакет непригоден.</param>
/// <param name="Warnings">На что стоит обратить внимание.</param>
/// <param name="Summary">Сведения о задаче, если пакет удалось разобрать.</param>
public sealed record PackageExamination(
    bool IsValid,
    string? Format,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> Warnings,
    PackageSummary? Summary)
{
    public static PackageExamination Invalid(string error, string? format = null) =>
        new(false, format, new[] { error }, Array.Empty<string>(), null);
}
