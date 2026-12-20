//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using ProblemConverter.Abstractions;
using ProblemConverter.Common;
using ProblemConverter.Core;
using ProblemConverter.Packages;

namespace ProblemConverter.Formats.Ejudge;

/// Читатель пакетов ejudge: problem.cfg описывает задачу,
/// valuer.cfg — группы тестов.
public sealed class EjudgeReader : IProblemReader
{
    public string Format => EjudgeFormat.Name;

    public bool CanRead(IPackageReader package) => package.Find(EjudgeFormat.ConfigFile) is not null;

    public Problem Read(IPackageReader package, ILog log)
    {
        var descriptor = package.Find(EjudgeFormat.ConfigFile)
                         ?? throw new InvalidDataException($"{EjudgeFormat.ConfigFile} не найден в пакете");

        var paths = new PackagePaths(package, descriptor);
        var config = CfgFile.Parse(package.ReadText(descriptor));

        var problem = new Problem
        {
            SourceFormat = Format,
            SourceDirectory = paths.Directory,

            Title = config["long_name"] ?? config["internal_name"],
            TitleEn = config["long_name_en"],
            ShortName = config["internal_name"] ?? config["short_name"],

            TimeLimitMs = TimeLimit(config),
            MemoryLimitBytes = Numbers.MemoryToBytes(config["max_vm_size"], 1024 * 1024),

            // use_stdin и use_stdout означают стандартные потоки,
            // иначе имя файла берётся из input_file и output_file.
            InputFile = config.Flag("use_stdin") ? null : config["input_file"],
            OutputFile = config.Flag("use_stdout") ? null : config["output_file"],

            IsInteractive = config["interactor_cmd"] is not null,
            Revision = config["revision"],
            ExternalId = config["extid"],
            CheckerStyle = config.Flag("enable_testlib_mode") ? "testlib" : null
        };

        if (config["standard_checker"] is { } standard) problem.StandardChecker = standard;

        ReadTools(package, paths, log, config, problem);
        ReadTests(package, paths, log, config, problem);
        ReadValuer(package, log, problem);

        return problem;
    }

    /// Лимит времени задаётся либо в миллисекундах, либо в секундах.
    private static int? TimeLimit(CfgFile config) =>
        Numbers.Int(config["time_limit_millis"])
        ?? Numbers.TimeToMs(config["time_limit"], defaultUnitIsSecond: true);

    private static void ReadTools(IPackageReader package, PackagePaths paths, ILog log,
        CfgFile config, Problem problem)
    {
        if (config["check_cmd"] is { } checker)
        {
            problem.Checker = Source(paths, checker);

            if (problem.Checker is null)
            {
                problem.Notes["Программа проверки"] = checker;
                log.Warn($"исходник программы проверки {checker} в пакете не найден");
            }
        }

        if (config["interactor_cmd"] is { } interactor)
            problem.Interactor = Source(paths, interactor);

        if (config["valuer_cmd"] is { } valuer) problem.Notes["Внешний valuer"] = valuer;

        if (config["solution_cmd"] is { } solution && Source(paths, solution) is { } main)
            problem.Solutions.Add(main with { Tag = "main" });

        // Решения ejudge принято класть в каталоги solutions, solutions1 и т.п.
        foreach (var path in package.Files.Where(f => IsSolutionFile(paths, f)))
        {
            var name = path.Split('/').Last();
            if (problem.Solutions.Any(s => s.FileName == name)) continue;

            problem.Solutions.Add(new ResourceFile(name,
                new PackageFileContent(package, path), TagFromName(name))
            {
                SourcePath = path
            });
        }

        foreach (var name in new[] { "problem.tex", "statement.tex", "statements.ftl" })
            if (paths.Resource(name) is { } statement)
                problem.Statements.Add(statement);

        foreach (var name in new[] { "testlib.h", "olymp.sty", "Makefile" })
            if (paths.Resource(name) is { } resource)
                problem.Resources.Add(resource with { Role = ResourceRoles.Resource });
    }

    private static bool IsSolutionFile(PackagePaths paths, string path)
    {
        if (!path.StartsWith(paths.Directory, StringComparison.OrdinalIgnoreCase)) return false;

        var parts = path.Split('/');
        if (parts.Length < 2) return false;
        if (!parts[^2].StartsWith("solutions", StringComparison.OrdinalIgnoreCase)) return false;

        return Path.GetExtension(path).ToLowerInvariant() is ".cpp" or ".c" or ".py"
            or ".java" or ".cs" or ".pas" or ".dpr";
    }

    /// В ejudge вердикт решения принято кодировать в его имени: sol_ik_wa_no.
    private static string? TagFromName(string fileName)
    {
        var name = Path.GetFileNameWithoutExtension(fileName).ToLowerInvariant();

        if (name.Contains("_wa")) return "wrong-answer";
        if (name.Contains("_tl")) return "time-limit-exceeded";
        if (name.Contains("_ml")) return "memory-limit-exceeded";
        if (name.Contains("_pe")) return "presentation-error";
        if (name.Contains("_ac") || name.Contains("_ok")) return "accepted";
        return null;
    }

    private static void ReadTests(IPackageReader package, PackagePaths paths, ILog log,
        CfgFile config, Problem problem)
    {
        var testPattern = config["test_pat"];
        var correctPattern = config["corr_pat"];

        // Вместо шаблона может быть задано только расширение.
        if (testPattern is null && config["test_sfx"] is { } suffix) testPattern = "%03d" + suffix;
        if (correctPattern is null && config["corr_sfx"] is { } correctSuffix)
            correctPattern = "%03d" + correctSuffix;

        if (testPattern is null)
        {
            log.Warn("в problem.cfg не задан шаблон имён тестов (test_pat): тесты не прочитаны");
            return;
        }

        var testDirectory = Clean(config["test_dir"]) ?? EjudgeFormat.TestDirectory;
        var regex = Patterns.PrintfToRegex(testPattern);
        var found = new List<(int Number, string Path)>();

        // Тесты ищем в каталоге из настроек, затем рядом с описанием.
        foreach (var where in new[] { paths.Directory + testDirectory, testDirectory, paths.Directory })
        {
            var prefix = where.Length == 0 ? "" : where.TrimEnd('/') + "/";

            found = package.Files
                .Where(f => f.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                .Select(f => (Name: f[prefix.Length..], Path: f))
                .Where(f => !f.Name.Contains('/'))
                .Select(f => (Match: regex.Match(f.Name), f.Path))
                .Where(f => f.Match.Success)
                .Select(f => (Number: int.Parse(f.Match.Groups[1].Value), f.Path))
                .OrderBy(f => f.Number)
                .ToList();

            if (found.Count > 0) break;
        }

        if (found.Count == 0)
        {
            log.Warn($"файлы тестов по шаблону {testPattern} в пакете не найдены");
            return;
        }

        foreach (var (number, path) in found)
            problem.Tests.Add(new ProblemTest
            {
                Number = number,
                Input = new PackageFileContent(package, path),
                Answer = Answer(package, path, correctPattern, Clean(config["corr_dir"]), paths, number)
            });
    }

    private static string? Clean(string? value) =>
        value is { Length: > 0 } ? value.Trim('/').Replace("\\", "/") : null;

    private static IFileContent? Answer(IPackageReader package, string inputPath, string? pattern,
        string? correctDirectory, PackagePaths paths, int number)
    {
        if (pattern is null) return null;

        var name = Patterns.FormatPrintf(pattern, number);
        var inputDirectory = inputPath.Contains('/') ? inputPath[..(inputPath.LastIndexOf('/') + 1)] : "";

        var candidates = new List<string> { inputDirectory + name };

        if (correctDirectory is not null)
        {
            candidates.Add(paths.Directory + correctDirectory + "/" + name);
            candidates.Add(correctDirectory + "/" + name);
        }

        candidates.Add(paths.Directory + name);

        foreach (var candidate in candidates)
            if (package.Exists(candidate))
                return new PackageFileContent(package, candidate);

        return null;
    }

    private static void ReadValuer(IPackageReader package, ILog log, Problem problem)
    {
        if (package.Find(EjudgeFormat.ValuerFile) is not { } path)
        {
            if (problem.Tests.Count > 0)
                log.Info("valuer.cfg отсутствует: задача без групп тестов");
            return;
        }

        var text = package.ReadText(path);

        if (ValuerFile.Global(text) is { Count: > 0 } global)
            problem.Notes["valuer global"] = string.Join(", ", global);

        foreach (var group in ValuerFile.Groups(text))
        {
            problem.Groups.Add(new ProblemGroup
            {
                Id = group.Id,
                Points = group.Score,
                TestScore = group.TestScore,
                Requires = group.Requires,
                DeclaredTests = group.Tests,
                Comment = group.Options.Count > 0 ? string.Join(", ", group.Options) : null
            });

            // Группа задана диапазоном номеров — расставляем пометки на тестах.
            var numbers = group.Tests.ToHashSet();

            for (var i = 0; i < problem.Tests.Count; i++)
            {
                var test = problem.Tests[i];
                if (!numbers.Contains(test.Number)) continue;

                problem.Tests[i] = new ProblemTest
                {
                    Number = test.Number,
                    Input = test.Input,
                    Answer = test.Answer,
                    AnswerFrom = test.AnswerFrom,
                    GroupId = group.Id,
                    Points = test.Points ?? group.TestScore,
                    IsSample = test.IsSample,
                    Generation = test.Generation
                };
            }

            var missing = group.Tests.Where(n => problem.Tests.All(t => t.Number != n)).ToList();

            if (missing.Count > 0)
                log.Warn($"группа {group.Id}: тесты {Ranges.Compress(missing)} объявлены в valuer.cfg, " +
                         "но соответствующих файлов в пакете нет");
        }
    }

    /// В problem.cfg указано имя программы, а исходник лежит рядом
    /// с расширением. Исходник предпочтительнее собранного файла.
    private static ResourceFile? Source(PackagePaths paths, string command)
    {
        var name = command.Split('/').Last();

        foreach (var extension in new[] { ".cpp", ".c", ".pas", ".dpr", ".java", ".cs", ".py", "" })
            if (paths.Resource(name + extension) is { } resource)
                return resource;

        return null;
    }
}
