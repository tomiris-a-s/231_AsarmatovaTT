// Конвертер пакетов задач. Задание 2.

using System.Xml.Linq;
using ProblemConverter.Abstractions;
using ProblemConverter.Common;
using ProblemConverter.Core;
using ProblemConverter.Packages;

namespace ProblemConverter.Formats.Cats;

/// Читатель пакетов CATS: XML с корневым элементом CATS.
/// Условие задачи хранится внутри описания (разметка STML), поэтому раздел
/// сохраняется и текстом, и исходной разметкой — чтобы при записи в CATS
/// вернуть его без потерь.
public sealed class CatsReader : IProblemReader
{
    public string Format => CatsFormat.Name;

    public bool CanRead(IPackageReader package) => FindDescriptor(package) is not null;

    /// XML-описание CATS в корне пакета или на один уровень глубже.
    private static string? FindDescriptor(IPackageReader package) =>
        package.Files
            .Where(f => f.Count(c => c == '/') <= 1 &&
                        f.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
            .FirstOrDefault(f => string.Equals(XmlHelp.RootName(package, f),
                CatsFormat.RootElement, StringComparison.OrdinalIgnoreCase));

    public Problem Read(IPackageReader package, ILog log)
    {
        var descriptor = FindDescriptor(package)
                         ?? throw new InvalidDataException("XML-описание CATS не найдено в пакете");

        var root = XmlHelp.Load(package, descriptor).Root
                   ?? throw new InvalidDataException($"{descriptor}: пустой XML");

        var description = root.Element("Problem")
                          ?? throw new InvalidDataException($"{descriptor}: нет элемента Problem");

        var paths = new PackagePaths(package, descriptor);
        var problem = ReadAttributes(root, description, descriptor, paths);

        ReadKeywords(root, problem);
        ReadStatement(description, problem);
        ReadTools(root, paths, log, problem);
        ReadMedia(root, paths, problem);
        ReadSolutions(root, paths, problem);
        ReadTestsets(root, problem);
        ReadTests(root, paths, log, problem);
        ReadSamples(root, paths, problem);

        return problem;
    }

    private static Problem ReadAttributes(XElement root, XElement description, string descriptor,
        PackagePaths paths)
    {
        var problem = new Problem
        {
            SourceFormat = CatsFormat.Name,
            SourceDirectory = paths.Directory,
            Title = description.AttrNotEmpty("title"),
            ShortName = Path.GetFileNameWithoutExtension(descriptor),
            Language = description.AttrNotEmpty("lang"),
            Author = description.AttrNotEmpty("author"),
            Revision = root.AttrNotEmpty("version"),
            Difficulty = description.AttrNotEmpty("difficulty"),
            MaxPoints = description.AttrNotEmpty("maxPoints"),
            StandardChecker = description.AttrNotEmpty("stdChecker"),

            // В CATS время задаётся в секундах, память и запись — в мегабайтах.
            TimeLimitMs = Numbers.TimeToMs(description.Attr("tlimit"), defaultUnitIsSecond: true),
            MemoryLimitBytes = Numbers.MemoryToBytes(description.Attr("mlimit"), 1024 * 1024),
            WriteLimitBytes = Numbers.MemoryToBytes(description.Attr("wlimit"), 1024 * 1024),

            InputFile = FileName(description.Attr("inputFile")),
            OutputFile = FileName(description.Attr("outputFile"))
        };

        foreach (var key in new[] { "saveInputPrefix", "saveOutputPrefix", "saveAnswerPrefix" })
            if (description.AttrNotEmpty(key) is { } value)
                problem.Notes[key] = value;

        return problem;
    }

    /// *STDIN, *STDOUT и *NONE означают, что файла нет.
    private static string? FileName(string? value) =>
        value is { Length: > 0 } && !value.StartsWith('*') ? value : null;

    private static void ReadKeywords(XElement root, Problem problem)
    {
        foreach (var keyword in root.Descendants("Keyword"))
            if (keyword.AttrNotEmpty("code") is { } code)
                problem.Keywords.Add(code);
    }

    /// Разделы условия читаются по отдельности: и текстом, и исходной разметкой.
    private static void ReadStatement(XElement description, Problem problem)
    {
        var sections = new (string Tag, StatementSection Section)[]
        {
            ("ProblemStatement", StatementSection.Statement),
            ("ProblemConstraints", StatementSection.Constraints),
            ("InputFormat", StatementSection.InputFormat),
            ("OutputFormat", StatementSection.OutputFormat),
            ("Explanation", StatementSection.Explanation)
        };

        foreach (var (tag, section) in sections)
        {
            if (description.Element(tag) is not { } element) continue;

            // Условие может быть заменено ссылкой на вложение или URL.
            if (element.AttrNotEmpty("attachment") is { } attachment)
                problem.Notes[$"{tag}: вложение"] = attachment;
            if (element.AttrNotEmpty("url") is { } url)
                problem.Notes[$"{tag}: ссылка"] = url;

            var text = CatsFormat.StmlToText(element);
            var markup = CatsFormat.InnerMarkup(element);
            if (text.Length == 0 && markup.Length == 0) continue;

            problem.StatementParts.Add(new StatementPart(section, text, markup, CatsFormat.Markup));
        }

        if (description.Element("JsonData") is { } json)
            problem.Notes["JsonData"] = json.Value.Trim();
    }

    private static void ReadTools(XElement root, PackagePaths paths, ILog log, Problem problem)
    {
        if (root.Descendants("Checker").FirstOrDefault() is { } checker)
        {
            problem.CheckerStyle = checker.Attr("style");
            problem.Checker = Tool(paths, checker);
            if (problem.Checker is null && checker.AttrNotEmpty("src") is { } source)
                log.Warn($"исходник чекера {source} отсутствует в пакете");
        }

        if (root.Descendants("Import")
                .FirstOrDefault(i => (i.Attr("guid") ?? "")
                    .StartsWith("std.", StringComparison.OrdinalIgnoreCase)) is { } standard)
            problem.StandardChecker ??= standard.Attr("guid");

        foreach (var import in root.Descendants("Import"))
            if (import.AttrNotEmpty("guid") is { } guid &&
                !guid.StartsWith("std.", StringComparison.OrdinalIgnoreCase))
                problem.Notes[$"Импорт {import.Attr("type") ?? "объекта"}"] = guid;

        if (root.Descendants("Interactor").FirstOrDefault() is { } interactor)
        {
            problem.IsInteractive = true;
            problem.Interactor = Tool(paths, interactor);
        }

        if (root.Descendants("Validator").FirstOrDefault() is { } validator)
            problem.Validator = Tool(paths, validator);

        if (root.Descendants("Run").FirstOrDefault()?.AttrNotEmpty("method") is { } method)
        {
            problem.RunMethod = method;
            if (method is "interactive" or "competitive") problem.IsInteractive = true;
        }

        // Генераторы, визуализатор, линтеры и модули переносятся файлами с ролью,
        // чтобы писатель CATS смог восстановить их элементы.
        foreach (var generator in root.Descendants("Generator"))
            Add(generator, ResourceRoles.Generator);

        foreach (var range in root.Descendants("GeneratorRange"))
        {
            var from = Numbers.Int(range.Attr("from")) ?? 1;
            var to = Numbers.Int(range.Attr("to")) ?? from;

            for (var n = from; n <= to; n++)
            {
                var source = Patterns.FormatCats(range.Attr("src") ?? "", n);
                var name = Patterns.FormatCats(range.Attr("name") ?? "", n);
                if (paths.Resource(source) is not { } resource) continue;

                problem.Resources.Add(resource with
                {
                    Name = name,
                    Role = ResourceRoles.Generator,
                    Attributes = Attributes(range, "de_code", "outputFile", "export",
                        "timeLimit", "memoryLimit", "writeLimit")
                });
            }
        }

        foreach (var visualizer in root.Descendants("Visualizer"))
            Add(visualizer, ResourceRoles.Visualizer);

        foreach (var linter in root.Descendants("Linter"))
            Add(linter, ResourceRoles.Linter, "stage");

        foreach (var module in root.Descendants("Module"))
            Add(module, ResourceRoles.Module, "type", "main");

        void Add(XElement element, string role, params string[] extra)
        {
            if (paths.Resource(element.Attr("src")) is not { } resource) return;

            problem.Resources.Add(resource with
            {
                Name = element.Attr("name"),
                Role = role,
                Attributes = Attributes(element,
                    extra.Concat(new[] { "de_code", "outputFile", "export",
                        "timeLimit", "memoryLimit", "writeLimit" }).ToArray())
            });
        }
    }

    /// Чекер, интерактор, валидатор: файл плюс его атрибуты.
    private static ResourceFile? Tool(PackagePaths paths, XElement element) =>
        paths.Resource(element.Attr("src")) is { } resource
            ? resource with
            {
                Name = element.Attr("name"),
                Attributes = Attributes(element, "de_code", "export", "style",
                    "timeLimit", "memoryLimit", "writeLimit")
            }
            : null;

    private static IReadOnlyDictionary<string, string> Attributes(XElement element, params string[] names)
    {
        var result = new Dictionary<string, string>();
        foreach (var name in names)
            if (element.AttrNotEmpty(name) is { } value)
                result[name] = value;
        return result;
    }

    /// Картинки и вложения: на них ссылается текст условия, поэтому важны имена.
    private static void ReadMedia(XElement root, PackagePaths paths, Problem problem)
    {
        foreach (var picture in root.Descendants("Picture"))
            AddMedia(picture, ResourceRoles.Picture);

        foreach (var attachment in root.Descendants("Attachment"))
            AddMedia(attachment, ResourceRoles.Attachment);

        void AddMedia(XElement element, string role)
        {
            if (paths.Resource(element.Attr("src")) is not { } resource) return;
            problem.Resources.Add(resource with { Name = element.Attr("name"), Role = role });
        }
    }

    private static void ReadSolutions(XElement root, PackagePaths paths, Problem problem)
    {
        foreach (var solution in root.Descendants("Solution"))
            if (paths.Resource(solution.Attr("src"), solution.Attr("name")) is { } resource)
                problem.Solutions.Add(resource with
                {
                    Name = solution.Attr("name"),
                    Attributes = Attributes(solution, "de_code", "export",
                        "timeLimit", "memoryLimit", "writeLimit")
                });
    }

    private static void ReadTestsets(XElement root, Problem problem)
    {
        foreach (var testset in root.Descendants("Testset"))
            problem.Groups.Add(new ProblemGroup
            {
                Id = testset.Attr("name") ?? "",
                Points = Numbers.Int(testset.Attr("points")),
                Requires = (testset.Attr("depends_on") ?? "")
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList(),
                Comment = testset.Attr("comment"),
                HideDetails = testset.Attr("hideDetails") is "1" or "true"
            });
    }

    /// Тесты описываются элементами Test (rank="1,3,5-10") и TestRange (from/to).
    /// Элемент Test с rank="*" задаёт значения по умолчанию для остальных тестов.
    private static void ReadTests(XElement root, PackagePaths paths, ILog log, Problem problem)
    {
        var tests = new SortedDictionary<int, TestSpec>();

        XElement? defaultInput = null;
        XElement? defaultOutput = null;
        int? defaultPoints = null;

        foreach (var element in root.Descendants("Test").Where(e => e.Attr("rank")?.Trim() == "*"))
        {
            defaultInput = element.Element("In") ?? defaultInput;
            defaultOutput = element.Element("Out") ?? defaultOutput;
            defaultPoints = Numbers.Int(element.Attr("points")) ?? defaultPoints;
        }

        // Группы в CATS задают свой состав списком номеров тестов.
        var groupOfTest = new Dictionary<int, string>();
        foreach (var testset in root.Descendants("Testset"))
        {
            if (testset.AttrNotEmpty("name") is not { } name) continue;
            foreach (var number in Ranges.Parse(testset.Attr("tests")))
                groupOfTest[number] = name;
        }

        foreach (var element in root.Descendants().Where(e => e.Name.LocalName is "Test" or "TestRange"))
        {
            List<int> numbers;

            if (element.Name.LocalName == "TestRange")
            {
                var from = Numbers.Int(element.Attr("from")) ?? 1;
                var to = Numbers.Int(element.Attr("to")) ?? from;
                numbers = to >= from ? Enumerable.Range(from, to - from + 1).ToList() : new List<int>();
            }
            else
            {
                if (element.Attr("rank")?.Trim() == "*") continue;
                numbers = Ranges.Parse(element.Attr("rank"));
            }

            var points = Numbers.Int(element.Attr("points"));

            foreach (var number in numbers)
            {
                tests.TryGetValue(number, out var current);
                tests[number] = new TestSpec(
                    element.Element("In") ?? current.Input ?? defaultInput,
                    element.Element("Out") ?? current.Output ?? defaultOutput,
                    points ?? current.Points ?? defaultPoints);
            }
        }

        var missingInputs = new List<int>();
        var generatedAnswers = new List<int>();

        foreach (var (number, spec) in tests)
        {
            var input = Locate(paths, spec.Input, number);
            var answer = Locate(paths, spec.Output, number);

            if (input is null) missingInputs.Add(number);
            if (answer is null) generatedAnswers.Add(number);

            problem.Tests.Add(new ProblemTest
            {
                Number = number,
                Input = input,
                Answer = answer,
                AnswerFrom = answer is null ? spec.Output?.Attr("use") : null,
                GroupId = groupOfTest.TryGetValue(number, out var group) ? group : null,
                Points = spec.Points,
                Generation = Generation(spec.Input)
            });
        }

        if (missingInputs.Count > 0)
            log.Warn($"входные файлы тестов {Ranges.Compress(missingInputs)} в пакете отсутствуют: " +
                     "в CATS их создаёт генератор");

        if (generatedAnswers.Count > 0)
            log.Info($"ответы для тестов {Ranges.Compress(generatedAnswers)} в пакете CATS не хранятся: " +
                     "они получаются запуском авторского решения");
    }

    /// В CATS генератор теста задаётся атрибутами use и param элемента In.
    private static TestGeneration? Generation(XElement? input)
    {
        if (input?.AttrNotEmpty("use") is not { } generator) return null;

        return new TestGeneration("generated", generator, input.AttrNotEmpty("param"));
    }

    private static void ReadSamples(XElement root, PackagePaths paths, Problem problem)
    {
        foreach (var sample in root.Descendants("Sample"))
        {
            var numbers = Ranges.Parse(sample.Attr("rank"));
            if (numbers.Count == 0) numbers.Add(1);

            foreach (var number in numbers)
                problem.Samples.Add(new SampleIo(
                    Text(paths, sample.Element("SampleIn"), number),
                    Text(paths, sample.Element("SampleOut"), number)));
        }
    }

    /// Текст примера: из файла по шаблону src или прямо из элемента.
    private static string Text(PackagePaths paths, XElement? element, int number)
    {
        if (element is null) return "";

        return Locate(paths, element, number) is { } content
            ? TextDecoder.Decode(content.Read()).Trim()
            : element.Value.Trim();
    }

    /// Файл теста по шаблону In/Out (src="tests/%0n").
    private static IFileContent? Locate(PackagePaths paths, XElement? element, int number) =>
        element?.Attr("src") is { } pattern
            ? paths.File(Patterns.FormatCats(pattern, number), searchByName: false)
            : null;

    /// Накопленное описание одного теста из элементов Test / TestRange.
    private readonly record struct TestSpec(XElement? Input, XElement? Output, int? Points);
}
