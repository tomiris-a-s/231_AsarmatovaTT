// Конвертер пакетов задач. Задание 2.

using System.Xml.Linq;
using ProblemConverter.Abstractions;
using ProblemConverter.Common;
using ProblemConverter.Core;
using ProblemConverter.Packages;

namespace ProblemConverter.Formats.Krsu;

/// Читатель пакетов КРСУ (описание — testinfo.xml).
public sealed class KrsuReader : IProblemReader
{
    public string Format => KrsuFormat.Name;

    public bool CanRead(IPackageReader package) =>
        package.Find(KrsuFormat.DescriptorFile) is { } path &&
        string.Equals(XmlHelp.RootName(package, path), "testinfo", StringComparison.OrdinalIgnoreCase);

    public Problem Read(IPackageReader package, ILog log)
    {
        var descriptor = package.Find(KrsuFormat.DescriptorFile)
                         ?? throw new InvalidDataException($"{KrsuFormat.DescriptorFile} не найден в пакете");

        var root = XmlHelp.Load(package, descriptor).Root
                   ?? throw new InvalidDataException($"{descriptor}: пустой XML");

        // Тесты лежат рядом с testinfo.xml.
        var paths = new PackagePaths(package, descriptor);

        var problem = new Problem
        {
            SourceFormat = Format,
            SourceDirectory = paths.Directory,
            ShortName = paths.Directory.Length == 0 ? null : paths.Directory.TrimEnd('/').Split('/').Last(),
            TimeLimitMs = Numbers.Int(root.ChildText("timelimit")),
            MemoryLimitBytes = Numbers.Long(root.ChildText("memorylimit")),
            Revision = root.ChildText("testversion")
        };

        ReadChecker(paths, log, root, problem);
        ReadStatement(paths, log, root, problem);
        ReadGroups(root, problem);
        ReadTests(paths, log, root, problem);

        if (root.ChildText("runtype") is { } runType)
            problem.Notes["Тип запуска (runtype)"] = KrsuFormat.RunTypeDescription(runType);

        return problem;
    }

    private static void ReadChecker(PackagePaths paths, ILog log, XElement root, Problem problem)
    {
        if (root.ChildText("checker") is { } checker)
        {
            if (checker == KrsuFormat.FileCompareChecker)
            {
                problem.StandardChecker = KrsuFormat.FileCompareChecker;
                problem.Notes["Чекер"] = "встроенное сравнение файлов ($fc)";
            }
            else
            {
                problem.Checker = Resource(paths, log, checker, "чекер");
            }
        }

        if (root.ChildText("interactor") is not { } interactor) return;

        problem.IsInteractive = true;
        problem.Interactor = Resource(paths, log, interactor, "интерактор");
    }

    private static void ReadStatement(PackagePaths paths, ILog log, XElement root, Problem problem)
    {
        if (root.ChildText("problem") is not { } statement) return;

        problem.Statements.Add(Resource(paths, log, statement, "условие"));
    }

    private static void ReadGroups(XElement root, Problem problem)
    {
        foreach (var group in root.Elements("group"))
            problem.Groups.Add(new ProblemGroup
            {
                Id = group.Attr("id") ?? "",
                Points = Numbers.Int(group.Attr("points")),
                Requires = (group.Attr("prereq") ?? "")
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList()
            });
    }

    private static void ReadTests(PackagePaths paths, ILog log, XElement root, Problem problem)
    {
        var number = 0;
        var missing = new List<int>();

        foreach (var test in root.Elements("test"))
        {
            number++;
            var inputName = test.Attr("input");
            var input = paths.File(inputName);

            problem.Tests.Add(new ProblemTest
            {
                Number = number,
                Input = input,
                Answer = paths.File(test.Attr("output")),
                GroupId = test.AttrNotEmpty("groupid"),
                Points = Numbers.Int(test.Attr("points"))
            });

            if (inputName is { Length: > 0 } && input is null) missing.Add(number);
        }

        if (missing.Count > 0)
            log.Warn($"входные файлы тестов {Ranges.Compress(missing)} объявлены в testinfo.xml, " +
                     "но отсутствуют в пакете");
    }

    /// Объявленный в testinfo.xml файл. Если его нет в пакете, объявление
    /// всё равно сохраняется: это часть описания задачи.
    private static ResourceFile Resource(PackagePaths paths, ILog log, string name, string what)
    {
        if (paths.Resource(name) is { } resource) return resource;

        log.Warn($"{what}: файл {name} объявлен в testinfo.xml, но отсутствует в пакете; " +
                 "в описание перенесена только ссылка");

        return new ResourceFile(name.Split('/').Last(), new MissingFileContent(name))
        {
            SourcePath = name
        };
    }
}
