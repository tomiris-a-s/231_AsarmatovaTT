//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using ProblemConverter.Abstractions;
using ProblemConverter.Conversion;
using ProblemConverter.Core;
using ProblemConverter.Formats;

namespace ProblemConverter.Inspection;

/// Проверка пакета при загрузке и сбор сведений о задаче.
/// Пакет считается пригодным, если его удалось открыть, определить формат
/// и разобрать описание.
public sealed class PackageInspector
{
    private readonly IPackageStorage _storage;

    public PackageInspector(IPackageStorage storage) => _storage = storage;

    /// Разбирает пакет и возвращает сведения о нём.
    /// <param name="registry">Форматы, доступные приложению сейчас.</param>
    /// <param name="path">Путь к пакету: ZIP-архив или каталог.</param>
    /// <param name="declaredFormat">
    /// Формат, указанный пользователем, или null для автоопределения.
    /// </param>
    public PackageExamination Examine(FormatRegistry registry, string path, string? declaredFormat)
    {
        IPackageReader package;

        try
        {
            package = _storage.Open(path);
        }
        catch (Exception e) when (e is IOException or InvalidDataException
                                    or UnauthorizedAccessException)
        {
            return PackageExamination.Invalid($"Не удалось открыть пакет: {e.Message}");
        }

        using (package)
        {
            IProblemReader? reader;
            string? selectionError;

            try
            {
                reader = SelectReader(registry, package, declaredFormat, out selectionError);
            }
            catch (Exception e) when (IsPackageProblem(e))
            {
                return PackageExamination.Invalid(
                    $"Пакет не удалось разобрать: {e.Message}", declaredFormat);
            }

            if (reader is null)
                return PackageExamination.Invalid(selectionError!, declaredFormat);

            var log = new CollectingLog();
            Problem problem;

            try
            {
                problem = reader.Read(package, log);
            }
            catch (Exception e) when (IsPackageProblem(e))
            {
                return PackageExamination.Invalid(
                    $"Пакет не читается как {reader.Format}: {e.Message}", reader.Format);
            }

            var warnings = new List<string>(log.Warnings);
            warnings.AddRange(Check(problem));

            return new PackageExamination(
                IsValid: true,
                Format: reader.Format,
                Errors: Array.Empty<string>(),
                Warnings: warnings,
                Summary: Describe(problem, package));
        }
    }

    /// Испорченный пакет не должен ронять приложение: такие ошибки
    /// превращаются в сообщение о непригодности пакета.
    private static bool IsPackageProblem(Exception e) =>
        e is IOException or InvalidDataException or System.Xml.XmlException
            or InvalidOperationException or ArgumentException or FormatException
            or NotSupportedException or KeyNotFoundException
            or IndexOutOfRangeException or NullReferenceException;

    /// Выбирает читателя: указанный пользователем или подходящий по содержимому.
    private static IProblemReader? SelectReader(FormatRegistry registry, IPackageReader package,
        string? declaredFormat, out string? error)
    {
        error = null;

        if (string.IsNullOrWhiteSpace(declaredFormat) ||
            declaredFormat.Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            var detected = registry.Detect(package);
            if (detected is not null) return detected;

            error = registry.Readers.Count == 0
                ? "Нет ни одного модуля чтения: добавьте модуль преобразования."
                : "Не удалось определить формат пакета. Доступны: " +
                  string.Join(", ", registry.ReadableFormats);
            return null;
        }

        var reader = registry.Reader(declaredFormat);
        if (reader is null)
        {
            error = $"Формат {declaredFormat} не поддерживается. Доступны: " +
                    string.Join(", ", registry.ReadableFormats);
            return null;
        }

        if (!reader.CanRead(package))
        {
            error = $"Пакет не похож на формат {reader.Format}: " +
                    "в нём нет файла описания этого формата.";
            return null;
        }

        return reader;
    }

    /// Проверки, которые не делает читатель формата.
    private static IEnumerable<string> Check(Problem problem)
    {
        if (problem.Tests.Count == 0)
            yield return "в пакете не объявлено ни одного теста";

        var withFiles = problem.Tests.Count(t => t.Input is not null);
        if (problem.Tests.Count > 0 && withFiles < problem.Tests.Count)
            yield return $"файлы есть только у {withFiles} тестов из {problem.Tests.Count}: " +
                         "остальные создаёт генератор при сборке задачи";

        var withoutAnswers = problem.Tests.Count(t => t.Input is not null && t.Answer is null);
        if (withoutAnswers > 0)
            yield return $"у {withoutAnswers} тестов нет файла ответа: " +
                         "ответы получаются запуском авторского решения";

        if (problem.TimeLimitMs is null)
            yield return "не задано ограничение времени";

        if (problem.MemoryLimitBytes is null)
            yield return "не задано ограничение памяти";

        if (problem.Checker is null && problem.StandardChecker is null)
            yield return "не указана программа проверки";

        if (problem.Statements.Count == 0 && problem.StatementParts.Count == 0)
            yield return "в пакете нет условия задачи";
    }

    private static PackageSummary Describe(Problem problem, IPackageReader package)
    {
        var groups = problem.Groups
            .Select(g => new GroupSummary(
                g.Id,
                g.Points,
                problem.Tests.Count(t => t.GroupId == g.Id),
                g.Requires))
            .ToList();

        // Группы, которые есть только в пометках тестов.
        foreach (var id in problem.Tests
                     .Select(t => t.GroupId)
                     .Where(id => id is { Length: > 0 })
                     .Distinct()
                     .Where(id => problem.FindGroup(id) is null))
            groups.Add(new GroupSummary(id!, null,
                problem.Tests.Count(t => t.GroupId == id), Array.Empty<string>()));

        return new PackageSummary
        {
            Format = problem.SourceFormat,
            Title = problem.Title,
            ShortName = problem.ShortName,
            Author = problem.Author,
            Language = problem.Language,
            Revision = problem.Revision,
            Url = problem.Url,

            TimeLimitMs = problem.TimeLimitMs,
            MemoryLimitBytes = problem.MemoryLimitBytes,
            WriteLimitBytes = problem.WriteLimitBytes,

            InputFile = problem.InputFile is { Length: > 0 } input ? input : "стандартный поток",
            OutputFile = problem.OutputFile is { Length: > 0 } output ? output : "стандартный поток",
            IsInteractive = problem.IsInteractive,

            TestCount = problem.Tests.Count,
            TestsWithFiles = problem.Tests.Count(t => t.Input is not null),
            TestsWithAnswers = problem.Tests.Count(t => t.Answer is not null),

            Groups = groups,

            Checker = problem.Checker?.FileName ?? problem.StandardChecker,
            SolutionCount = problem.Solutions.Count,
            StatementCount = problem.Statements.Count + problem.StatementParts.Count,
            SampleCount = problem.Samples.Count,
            Keywords = problem.Keywords,
            Notes = problem.Notes,

            // Архив может содержать несколько задач: считаем файлы только своей.
            FileCount = package.Files.Count(f =>
                f.StartsWith(problem.SourceDirectory, StringComparison.OrdinalIgnoreCase))
        };
    }
}
