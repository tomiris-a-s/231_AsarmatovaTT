// Конвертер пакетов задач. Задание 2.

using System.Xml.Linq;
using ProblemConverter.Abstractions;
using ProblemConverter.Common;
using ProblemConverter.Core;
using ProblemConverter.Packages;

namespace ProblemConverter.Formats.Pcms2;

/// Читатель пакетов PCMS2 (problem.xml). Поддерживаются оба варианта описания:
/// «полигоновский» (judging/testset) и «скриптовый» (judging/script/testset).
public sealed class Pcms2Reader : IProblemReader
{
    public string Format => Pcms2Format.Name;

    public bool CanRead(IPackageReader package) =>
        package.Find(Pcms2Format.DescriptorFile) is { } path &&
        string.Equals(XmlHelp.RootName(package, path), "problem", StringComparison.OrdinalIgnoreCase);

    public Problem Read(IPackageReader package, ILog log)
    {
        var descriptor = package.Find(Pcms2Format.DescriptorFile)
                         ?? throw new InvalidDataException($"{Pcms2Format.DescriptorFile} не найден в пакете");

        var root = XmlHelp.Load(package, descriptor).Root
                   ?? throw new InvalidDataException($"{descriptor}: пустой XML");

        var paths = new PackagePaths(package, descriptor);

        var problem = new Problem
        {
            SourceFormat = Format,
            SourceDirectory = paths.Directory,
            Title = root.Element("names")?.Elements("name").FirstOrDefault()?.Attr("value"),
            Language = root.Element("names")?.Elements("name").FirstOrDefault()?.Attr("language"),
            ShortName = root.AttrNotEmpty("short-name")
                        ?? LastIdPart(root.Attr("id"))
                        ?? DirectoryName(paths),
            Revision = root.AttrNotEmpty("revision") ?? root.AttrNotEmpty("version"),
            Url = root.AttrNotEmpty("url")
        };

        ReadDocuments(paths, root, problem);

        var judging = root.Element("judging");
        if (judging is null)
            log.Warn("в problem.xml нет элемента judging: тесты и лимиты не прочитаны");
        else
            ReadJudging(paths, log, judging, problem);

        ReadAssets(paths, log, root, problem);
        ReadProperties(root, problem);
        return problem;
    }

    private static string? LastIdPart(string? id) =>
        id is { Length: > 0 } ? id.Split('.').Last() : null;

    private static string? DirectoryName(PackagePaths paths) =>
        paths.Directory.Length == 0 ? null : paths.Directory.TrimEnd('/').Split('/').Last();

    private static void ReadDocuments(PackagePaths paths, XElement root, Problem problem)
    {
        Add(problem.Statements, root.Element("statements")?.Elements("statement"), null);
        Add(problem.Tutorials, root.Element("tutorials")?.Elements("tutorial"), null);
        Add(problem.Resources, root.Element("documents")?.Elements("document"),
            ResourceRoles.Document);

        // files/resources — вспомогательные файлы сборки задачи (testlib.h, olymp.sty).
        Add(problem.Resources, root.Element("files")?.Element("resources")?.Elements("file"),
            ResourceRoles.Resource);

        void Add(List<ResourceFile> target, IEnumerable<XElement>? elements, string? role)
        {
            foreach (var element in elements ?? Enumerable.Empty<XElement>())
                if (paths.Resource(element.Attr("path"), element.Attr("language"),
                        element.Attr("type")) is { } resource)
                    target.Add(role is null
                        ? resource
                        : resource with { Role = role, SourceType = element.Attr("type") });
        }

        // files/executables — генераторы и прочие программы с исходником и сборкой.
        foreach (var executable in root.Element("files")?.Element("executables")
                                       ?.Elements("executable") ?? Enumerable.Empty<XElement>())
            if (Tool(paths, executable) is { } tool)
                problem.Resources.Add(tool with { Role = ResourceRoles.Executable });
    }

    private static void ReadJudging(PackagePaths paths, ILog log, XElement judging, Problem problem)
    {
        problem.InputFile = judging.AttrNotEmpty("input-file");
        problem.OutputFile = judging.AttrNotEmpty("output-file");

        foreach (var key in new[] { "cpu-name", "cpu-speed" })
            if (judging.AttrNotEmpty(key) is { } value)
                problem.Environment[key] = value;

        var script = judging.Element("script");
        if (script is not null) ReadScript(paths, script, problem);
        else ReadTestsets(paths, log, judging, problem);
    }

    /// Вариант Polygon: judging/testset с шаблонами путей и группами.
    private static void ReadTestsets(PackagePaths paths, ILog log, XElement judging, Problem problem)
    {
        var testsets = judging.Elements("testset").ToList();
        if (testsets.Count == 0)
        {
            log.Warn("в problem.xml нет наборов тестов (testset)");
            return;
        }

        // Основным считается набор с именем tests, иначе первый.
        var main = testsets.FirstOrDefault(t => t.Attr("name") == "tests") ?? testsets[0];

        if (testsets.Count > 1)
            log.Warn($"использован набор тестов {main.Attr("name")}; " +
                     $"остальные наборы ({testsets.Count - 1}) не переносятся, " +
                     "целевые форматы описывают один набор");

        problem.TimeLimitMs = Numbers.TimeToMs(main.ChildText("time-limit"), defaultUnitIsSecond: false);
        problem.MemoryLimitBytes = Numbers.MemoryToBytes(main.ChildText("memory-limit"), 1);

        var inputPattern = main.ChildText("input-path-pattern");
        var answerPattern = main.ChildText("answer-path-pattern");

        ReadGroups(main, problem);

        var number = 0;
        foreach (var test in main.Element("tests")?.Elements("test") ?? Enumerable.Empty<XElement>())
        {
            number++;
            problem.Tests.Add(new ProblemTest
            {
                Number = number,
                Input = Locate(paths, inputPattern, number),
                Answer = Locate(paths, answerPattern, number),
                GroupId = test.AttrNotEmpty("group"),
                Points = Numbers.Int(test.Attr("points")),
                IsSample = test.Attr("sample") == "true",
                Generation = TestGeneration.FromCommand(
                    test.Attr("method"), test.Attr("cmd"), test.Attr("from-file"))
            });
        }

        if (Numbers.Int(main.ChildText("test-count")) is { } declared && declared != number)
            log.Warn($"в описании заявлено тестов: {declared}, перечислено: {number}");
    }

    private static void ReadGroups(XElement testset, Problem problem)
    {
        foreach (var group in testset.Element("groups")?.Elements("group") ?? Enumerable.Empty<XElement>())
            problem.Groups.Add(new ProblemGroup
            {
                Id = group.Attr("name") ?? group.Attr("id") ?? "",
                Points = Numbers.Int(group.Attr("points")),
                Requires = group.Descendants("depends-on")
                    .Select(d => d.Attr("group"))
                    .Where(g => g is { Length: > 0 })
                    .Select(g => g!)
                    .ToList(),
                Comment = group.Attr("feedback-policy")
            });
    }

    /// Вариант ROI: judging/script/testset с шаблонами «##» и группами test-group.
    /// Балл группы — сумма баллов её тестов плюс group-bonus.
    private static void ReadScript(PackagePaths paths, XElement script, Problem problem)
    {
        var number = 0;
        var groupIndex = 0;

        foreach (var testset in script.Elements("testset"))
        {
            var name = testset.Attr("name") ?? "";
            var isPreliminary = name == "preliminary";
            var inputPattern = testset.Attr("input-href");
            var answerPattern = testset.Attr("answer-href");
            var local = 0;

            if (name is "main" or "" || problem.TimeLimitMs is null)
            {
                problem.TimeLimitMs = Numbers.TimeToMs(testset.Attr("time-limit"), defaultUnitIsSecond: true)
                                      ?? problem.TimeLimitMs;
                problem.MemoryLimitBytes = Numbers.MemoryToBytes(testset.Attr("memory-limit"), 1)
                                           ?? problem.MemoryLimitBytes;
                problem.InputFile = testset.AttrNotEmpty("input-name") ?? problem.InputFile;
                problem.OutputFile = testset.AttrNotEmpty("output-name") ?? problem.OutputFile;
            }

            void AddTest(XElement test, string? groupId)
            {
                number++;
                local++;
                problem.Tests.Add(new ProblemTest
                {
                    Number = number,
                    Input = LocateHash(paths, inputPattern, local),
                    Answer = LocateHash(paths, answerPattern, local),
                    GroupId = groupId,
                    Points = Numbers.Int(test.Attr("points")),
                    IsSample = isPreliminary,
                    Generation = new TestGeneration(Comment: test.Attr("comment"))
                });
            }

            foreach (var element in testset.Elements())
                switch (element.Name.LocalName)
                {
                    case "test":
                        AddTest(element, null);
                        break;

                    case "test-group":
                        groupIndex++;
                        var id = groupIndex.ToString();
                        var sum = 0;

                        foreach (var test in element.Elements("test"))
                        {
                            AddTest(test, id);
                            sum += Numbers.Int(test.Attr("points")) ?? 0;
                        }

                        problem.Groups.Add(new ProblemGroup
                        {
                            Id = id,
                            Points = sum + (Numbers.Int(element.Attr("group-bonus")) ?? 0),
                            Requires = Previous(element, groupIndex),
                            Comment = element.Attr("comment")
                        });
                        break;
                }

            if (name.Length > 0) problem.Notes[$"Набор тестов {name}"] = $"{local} тестов";
        }

        if (script.AttrNotEmpty("type") is { } type) problem.Notes["Тип подсчёта баллов"] = type;

        ReadScriptTools(paths, script, problem);
    }

    private static List<string> Previous(XElement group, int index)
    {
        if (group.AttrNotEmpty("require-groups") is { } groups)
            return groups.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();

        return group.Attr("require-previous") == "true" && index > 1
            ? new List<string> { (index - 1).ToString() }
            : new List<string>();
    }

    private static void ReadScriptTools(PackagePaths paths, XElement script, Problem problem)
    {
        if (script.Element("verifier") is { } verifier)
        {
            var file = verifier.Element("binary")?.Attr("file");
            problem.Checker = paths.Resource(file);
            problem.CheckerStyle = verifier.Attr("type");
            if (problem.Checker is null && file is { Length: > 0 }) problem.Notes["Чекер"] = file;
        }

        if (script.Element("interactor") is not { } interactor) return;

        problem.IsInteractive = true;
        if (interactor.Element("binary")?.Attr("file") is not { } interactorFile) return;

        problem.Interactor = paths.Resource(interactorFile);
        if (problem.Interactor is null) problem.Notes["Интерактор"] = interactorFile;
    }

    private static void ReadAssets(PackagePaths paths, ILog log, XElement root, Problem problem)
    {
        if (root.Descendants("checker").FirstOrDefault() is { } checker)
        {
            problem.StandardChecker = checker.AttrNotEmpty("name");
            problem.CheckerStyle = checker.Attr("type");

            problem.Checker = Tool(paths, checker);

            // copy — файл, который кладётся рядом с решением при проверке.
            if (checker.Element("copy")?.Attr("path") is { Length: > 0 } copy && problem.Checker is not null)
                problem.Checker = problem.Checker with
                {
                    Attributes = new Dictionary<string, string> { ["copy"] = copy }
                };
            if (problem.Checker is null && checker.Element("source")?.Attr("path") is { } source)
                log.Warn($"исходник чекера {source} отсутствует в пакете");
        }

        if (root.Descendants("validator").FirstOrDefault() is { } validator)
            problem.Validator = Tool(paths, validator);

        if (root.Descendants("interactor").FirstOrDefault() is { } interactor)
        {
            problem.IsInteractive = true;
            problem.Interactor = Tool(paths, interactor);
        }

        foreach (var solution in root.Descendants("solution"))
            if (Tool(paths, solution, solution.Attr("tag")) is { } resource)
                problem.Solutions.Add(resource);

    }

    private static void ReadProperties(XElement root, Problem problem)
    {
        foreach (var property in root.Element("properties")?.Elements("property")
                                 ?? Enumerable.Empty<XElement>())
            if (property.AttrNotEmpty("name") is { } name)
                problem.Properties[name] = property.Attr("value") ?? "";

        foreach (var tag in root.Element("tags")?.Elements("tag") ?? Enumerable.Empty<XElement>())
            if (tag.AttrNotEmpty("value") is { } value)
                problem.Keywords.Add(value);

        if (root.Element("stresses") is { } stresses)
        {
            problem.StressCount = Numbers.Int(stresses.ChildText("stress-count")) ?? 0;
            problem.StressPathPattern = stresses.ChildText("stress-path-pattern");
        }
    }

    /// Объект PCMS2: исходник плюс скомпилированный файл, если он есть в пакете.
    /// Форматы, которым нужна готовая программа, возьмут именно собранный файл.
    private static ResourceFile? Tool(PackagePaths paths, XElement element, string? tag = null)
    {
        var source = element.Element("source");
        var binary = element.Element("binary");

        var resource = paths.Resource(source?.Attr("path"), tag, source?.Attr("type"));
        var compiled = paths.Resource(binary?.Attr("path"), tag, binary?.Attr("type"));

        // Если исходника нет, объект представляет сам скомпилированный файл.
        resource = resource is null
            ? compiled
            : compiled is null ? resource : resource with { Binary = compiled };

        if (resource is null) return null;

        return SelfTests(paths, element) is { } selfTests
            ? resource with { SelfTests = selfTests }
            : resource;
    }

    /// Собственный набор тестов чекера или валидатора.
    private static ToolTestset? SelfTests(PackagePaths paths, XElement element)
    {
        if (element.Element("testset") is not { } testset) return null;

        var inputPattern = testset.ChildText("input-path-pattern");
        var outputPattern = testset.ChildText("output-path-pattern");
        var answerPattern = testset.ChildText("answer-path-pattern");

        var result = new ToolTestset
        {
            InputPattern = inputPattern,
            OutputPattern = outputPattern,
            AnswerPattern = answerPattern
        };

        var number = 0;
        foreach (var test in testset.Element("tests")?.Elements("test") ?? Enumerable.Empty<XElement>())
        {
            number++;
            result.Tests.Add(new ToolTest(test.Attr("verdict")));

            // Файлы этих тестов переносятся вместе с описанием.
            foreach (var pattern in new[] { inputPattern, outputPattern, answerPattern })
                if (pattern is { Length: > 0 } &&
                    paths.Resource(Patterns.FormatPrintf(pattern, number)) is { } file)
                    result.Files.Add(file);
        }

        return result;
    }

    private static IFileContent? Locate(PackagePaths paths, string? pattern, int number) =>
        pattern is null ? null : paths.File(Patterns.FormatPrintf(pattern, number), searchByName: false);

    private static IFileContent? LocateHash(PackagePaths paths, string? pattern, int number) =>
        pattern is null ? null : paths.File(Patterns.FormatHashes(pattern, number), searchByName: false);
}
