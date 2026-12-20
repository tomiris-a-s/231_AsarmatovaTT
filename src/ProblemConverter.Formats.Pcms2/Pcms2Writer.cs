// Конвертер пакетов задач. Задание 2.

using System.Xml.Linq;
using ProblemConverter.Abstractions;
using ProblemConverter.Common;
using ProblemConverter.Conversion;
using ProblemConverter.Core;

namespace ProblemConverter.Formats.Pcms2;

/// Писатель пакетов PCMS2 в «полигоновском» виде:
/// problem.xml + tests/NN(.a) + files/ + solutions/ + statements/.
/// При конвертации PCMS2 в PCMS2 раскладка файлов и состав описания
/// сохраняются такими же, как в источнике.
public sealed class Pcms2Writer : IProblemWriter
{
    public string Format => Pcms2Format.Name;

    public void Write(Problem problem, IPackageWriter package, ILog log)
    {
        var sameFormat = problem.SourceFormat == Format;
        var copier = new ResourceCopier(package, keepLayout: sameFormat);

        // PCMS2 описывает тесты, создаваемые генератором, поэтому такие тесты
        // переносятся описанием, даже если их файлов в пакете нет.
        var tests = TestLayout.Write(problem, package, Pcms2Format.InputPattern,
            Pcms2Format.AnswerPattern, log, TestLayout.AnyTest);

        var root = new XElement("problem",
            new XAttribute("revision", Numbers.Int(problem.Revision) ?? 1),
            new XAttribute("short-name", ShortName(problem)));

        if (problem.Url is { Length: > 0 } url) root.Add(new XAttribute("url", url));

        root.Add(new XElement("names", new XElement("name",
            new XAttribute("language", SourceTypes.Language(problem.Language)),
            new XAttribute("value", problem.Title ?? ShortName(problem)))));

        AddDocuments(problem, copier, root, log);
        root.Add(Judging(problem, tests, log));
        AddFiles(problem, copier, root);
        AddAssets(problem, copier, root, log);
        AddProperties(problem, root);
        AddStresses(problem, root);
        AddDocumentList(problem, copier, root);
        AddTags(problem, root);

        package.WriteText(Pcms2Format.DescriptorFile, XmlHelp.ToText(new XDocument(root)));
    }

    private static string ShortName(Problem problem) =>
        problem.ShortName is { Length: > 0 } name ? name : "problem";

    private static void AddDocuments(Problem problem, ResourceCopier copier, XElement root, ILog log)
    {
        var statements = new XElement("statements");

        foreach (var statement in problem.Statements)
            statements.Add(Document("statement", statement, copier, problem));

        // Формат PCMS2 не описывает примеры отдельно, поэтому они дописываются
        // в текст условия; если текста нет — об этом сообщается в журнал.
        if (problem.Statements.Count == 0 && StatementText.Compose(problem) is { } text)
        {
            var language = SourceTypes.Language(problem.Language);
            var path = copier.WriteText($"{Pcms2Format.StatementsDirectory(language)}/problem.txt", text);
            statements.Add(new XElement("statement",
                new XAttribute("charset", "UTF-8"),
                new XAttribute("language", language),
                new XAttribute("path", path),
                new XAttribute("type", "text/plain")));
        }
        else if (problem.Statements.Count > 0)
        {
            StatementText.WarnIfSamplesLost(problem, log);
        }

        if (statements.HasElements) root.Add(statements);

        if (problem.Tutorials.Count == 0) return;

        var tutorials = new XElement("tutorials");
        foreach (var tutorial in problem.Tutorials)
            tutorials.Add(Document("tutorial", tutorial, copier, problem));
        root.Add(tutorials);
    }

    /// Элемент statement/tutorial с типом и кодировкой по расширению файла.
    private static XElement Document(string name, ResourceFile file, ResourceCopier copier, Problem problem)
    {
        var language = SourceTypes.Language(file.Tag ?? problem.Language);
        var path = copier.Copy(file, Pcms2Format.StatementsDirectory(language))!;
        var element = new XElement(name);

        // Кодировка указывается только для текстовых файлов.
        if (IsText(path)) element.Add(new XAttribute("charset", "UTF-8"));

        element.Add(
            new XAttribute("language", language),
            new XAttribute("path", path),
            new XAttribute("type", MediaType(path)));

        return element;
    }

    private static bool IsText(string path) =>
        Path.GetExtension(path).ToLowerInvariant() is ".tex" or ".txt" or ".html" or ".htm" or ".md";

    private static string MediaType(string path) =>
        Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".tex" => "application/x-tex",
            ".pdf" => "application/pdf",
            ".html" or ".htm" => "text/html",
            _ => "text/plain"
        };

    private static XElement Judging(Problem problem, List<WrittenTest> tests, ILog log)
    {
        var judging = new XElement("judging");

        foreach (var (key, value) in problem.Environment)
            judging.Add(new XAttribute(key, value));

        judging.Add(
            new XAttribute("input-file", problem.InputFile ?? ""),
            new XAttribute("output-file", problem.OutputFile ?? ""));

        var testset = new XElement("testset",
            new XAttribute("name", "tests"),
            new XElement("time-limit", problem.TimeLimitMs ?? Pcms2Format.DefaultTimeLimitMs),
            new XElement("memory-limit", problem.MemoryLimitBytes ?? Pcms2Format.DefaultMemoryLimitBytes),
            new XElement("test-count", tests.Count),
            new XElement("input-path-pattern", Pcms2Format.InputPattern),
            new XElement("answer-path-pattern", Pcms2Format.AnswerPattern));

        if (problem.TimeLimitMs is null)
            log.Warn($"ограничение времени не задано в источнике: подставлено {Pcms2Format.DefaultTimeLimitMs} мс");
        if (problem.MemoryLimitBytes is null)
            log.Warn($"ограничение памяти не задано в источнике: подставлено {Pcms2Format.DefaultMemoryLimitBytes} байт");

        AddGroups(problem, tests, testset);

        var testsElement = new XElement("tests");
        foreach (var test in tests)
            testsElement.Add(Test(test));
        testset.Add(testsElement);

        judging.Add(testset);
        return judging;
    }

    /// Тест с файлом считается ручным: файл лежит в пакете. У теста без файла
    /// сохраняется исходное описание генератора.
    private static XElement Test(WrittenTest test)
    {
        var element = new XElement("test");
        var generation = test.Source.Generation;

        if (test.HasFile)
        {
            element.Add(new XAttribute("method", "manual"));
        }
        else
        {
            element.Add(new XAttribute("method", generation?.Method ?? "generated"));
            if (generation?.Command is { Length: > 0 } command)
                element.Add(new XAttribute("cmd", command));
            if (generation?.FromFile is { Length: > 0 } fromFile)
                element.Add(new XAttribute("from-file", fromFile));
        }

        if (test.Source.GroupId is { } group) element.Add(new XAttribute("group", group));
        if (test.Source.Points is { } points) element.Add(new XAttribute("points", points));
        if (test.Source.IsSample) element.Add(new XAttribute("sample", "true"));

        return element;
    }

    /// Блок groups пишется, только если группы описаны в источнике.
    /// Выдумывать его по пометкам тестов нельзя: в PCMS2 это меняет способ оценки.
    private static void AddGroups(Problem problem, List<WrittenTest> tests, XElement testset)
    {
        var present = TestLayout.ByGroup(tests).Select(g => g.GroupId).ToHashSet();
        var described = problem.Groups.Where(g => present.Contains(g.Id)).ToList();
        if (described.Count == 0) return;

        var groups = new XElement("groups");

        foreach (var source in described)
        {
            var group = new XElement("group",
                new XAttribute("name", source.Id),
                new XAttribute("points-policy", "complete-group"),
                new XAttribute("feedback-policy", source.Comment ?? "icpc"));

            if (GroupPoints(source, source.Id, tests) is { } points)
                group.Add(new XAttribute("points", points));

            var requires = source.Requires.Where(present.Contains).ToList();
            if (requires.Count > 0)
                group.Add(new XElement("dependencies",
                    requires.Select(r => new XElement("depends-on", new XAttribute("group", r)))));

            groups.Add(group);
        }

        testset.Add(groups);
    }

    private static int? GroupPoints(ProblemGroup? group, string id, List<WrittenTest> tests)
    {
        if (group?.Points is { } points) return points;
        if (group?.TestScore is { } testScore) return testScore * tests.Count(t => t.Source.GroupId == id);

        var sum = tests.Where(t => t.Source.GroupId == id).Sum(t => t.Source.Points ?? 0);
        return sum > 0 ? sum : null;
    }

    /// files: вспомогательные файлы сборки и исполняемые объекты задачи.
    private static void AddFiles(Problem problem, ResourceCopier copier, XElement root)
    {
        var resources = problem.Resources.Where(r => r.Role is ResourceRoles.Resource).ToList();
        var executables = problem.Resources.Where(r => r.Role is ResourceRoles.Executable).ToList();
        var others = problem.Resources
            .Where(r => r.Role is ResourceRoles.Other or ResourceRoles.Generator
                or ResourceRoles.Picture or ResourceRoles.Attachment)
            .ToList();

        if (resources.Count == 0 && executables.Count == 0 && others.Count == 0) return;

        var files = new XElement("files");
        var resourcesElement = new XElement("resources");

        foreach (var file in resources.Concat(others))
        {
            var element = new XElement("file",
                new XAttribute("path", copier.Copy(file, Pcms2Format.FilesDirectory)!));
            if (file.SourceType is { Length: > 0 } type) element.Add(new XAttribute("type", type));
            resourcesElement.Add(element);
        }

        if (resourcesElement.HasElements) files.Add(resourcesElement);

        if (executables.Count > 0)
            files.Add(new XElement("executables",
                executables.Select(e => new XElement("executable",
                    SourceAndBinary(e, copier, Pcms2Format.FilesDirectory)))));

        root.Add(files);
    }

    /// Элемент source: тип берётся из источника, иначе определяется по расширению.
    /// Если язык определить нельзя, атрибут не пишется — лучше не указать,
    /// чем подписать паскалевский файл как C++.
    private static XElement Source(string path, string? sourceType)
    {
        var element = new XElement("source", new XAttribute("path", path));

        if ((sourceType ?? SourceTypes.ForFile(path)) is { } type)
            element.Add(new XAttribute("type", type));

        return element;
    }

    /// Исходник объекта, его собранный файл и собственный набор тестов.
    private static IEnumerable<XElement> SourceAndBinary(ResourceFile file,
        ResourceCopier copier, string directory)
    {
        yield return Source(copier.Copy(file, directory)!, file.SourceType);

        if (file.Binary is { } binary)
        {
            var element = new XElement("binary",
                new XAttribute("path", copier.Copy(binary, directory)!));

            if (binary.SourceType is { Length: > 0 } type) element.Add(new XAttribute("type", type));
            yield return element;
        }

        if (SelfTests(file, copier) is { } testset) yield return testset;
    }

    /// Собственный набор тестов чекера или валидатора вместе с его файлами.
    private static XElement? SelfTests(ResourceFile file, ResourceCopier copier)
    {
        if (file.SelfTests is not { } selfTests) return null;

        var element = new XElement("testset",
            new XElement("test-count", selfTests.Tests.Count));

        void Pattern(string name, string? value)
        {
            if (value is { Length: > 0 }) element.Add(new XElement(name, value));
        }

        Pattern("input-path-pattern", selfTests.InputPattern);
        Pattern("output-path-pattern", selfTests.OutputPattern);
        Pattern("answer-path-pattern", selfTests.AnswerPattern);

        var tests = new XElement("tests");
        foreach (var test in selfTests.Tests)
            tests.Add(test.Verdict is { Length: > 0 } verdict
                ? new XElement("test", new XAttribute("verdict", verdict))
                : new XElement("test"));
        element.Add(tests);

        // Файлы этих тестов переносятся по своим путям, иначе шаблоны повиснут.
        foreach (var testFile in selfTests.Files)
            copier.Copy(testFile, Pcms2Format.FilesDirectory);

        return element;
    }

    private static void AddAssets(Problem problem, ResourceCopier copier, XElement root, ILog log)
    {
        var assets = new XElement("assets");

        var checker = new XElement("checker",
            new XAttribute("name", problem.StandardChecker is { Length: > 0 } name && name.StartsWith("std::")
                ? name
                : Pcms2Format.DefaultStandardChecker),
            new XAttribute("type", problem.CheckerStyle ?? "testlib"));

        if (problem.Checker is { } checkerFile)
        {
            checker.Add(SourceAndBinary(checkerFile, copier, Pcms2Format.FilesDirectory));

            if (checkerFile.Attributes.TryGetValue("copy", out var copy))
                checker.Add(new XElement("copy", new XAttribute("path", copy)));
        }
        else
        {
            log.Warn("исходника чекера в источнике нет: в problem.xml указан стандартный чекер " +
                     $"{Pcms2Format.DefaultStandardChecker}");
        }

        assets.Add(checker);

        if (problem.Validator is { } validator)
            assets.Add(new XElement("validators", new XElement("validator",
                SourceAndBinary(validator, copier, Pcms2Format.FilesDirectory))));

        if (problem.Interactor is { } interactor)
            assets.Add(new XElement("interactor",
                SourceAndBinary(interactor, copier, Pcms2Format.FilesDirectory)));

        if (problem.Solutions.Count > 0)
        {
            var solutions = new XElement("solutions");

            // В PCMS2 ровно одно решение считается эталонным (main).
            var mainIndex = problem.Solutions.FindIndex(s => s.Tag is "main");
            if (mainIndex < 0) mainIndex = problem.Solutions.FindIndex(s => s.Tag is "accepted" or null);
            if (mainIndex < 0) mainIndex = 0;

            for (var i = 0; i < problem.Solutions.Count; i++)
            {
                var solution = problem.Solutions[i];
                solutions.Add(new XElement("solution",
                    new XAttribute("tag", i == mainIndex ? "main" : Tag(solution.Tag)),
                    SourceAndBinary(solution, copier, Pcms2Format.SolutionsDirectory)));
            }

            assets.Add(solutions);
        }

        root.Add(assets);
    }

    private static void AddProperties(Problem problem, XElement root)
    {
        if (problem.Properties.Count == 0) return;

        root.Add(new XElement("properties",
            problem.Properties.Select(p => new XElement("property",
                new XAttribute("name", p.Key),
                new XAttribute("value", p.Value)))));
    }

    /// Стресс-тесты: сами файлы в пакете не хранятся, переносится описание.
    private static void AddStresses(Problem problem, XElement root)
    {
        if (problem.StressCount is not { } count) return;

        var stresses = new XElement("stresses", new XElement("stress-count", count));

        if (problem.StressPathPattern is { Length: > 0 } pattern)
            stresses.Add(new XElement("stress-path-pattern", pattern));

        stresses.Add(new XElement("list"));
        root.Add(stresses);
    }

    private static void AddDocumentList(Problem problem, ResourceCopier copier, XElement root)
    {
        var documents = problem.Resources.Where(r => r.Role == ResourceRoles.Document).ToList();
        if (documents.Count == 0) return;

        root.Add(new XElement("documents",
            documents.Select(d =>
            {
                var path = copier.Copy(d, "documents")!;
                return new XElement("document",
                    new XAttribute("path", path),
                    new XAttribute("type", d.SourceType ?? MediaType(path)));
            })));
    }

    /// Тематика задачи: в PCMS2 это элемент tags.
    private static void AddTags(Problem problem, XElement root)
    {
        if (problem.Keywords.Count == 0) return;

        root.Add(new XElement("tags",
            problem.Keywords.Select(k => new XElement("tag", new XAttribute("value", k)))));
    }

    /// Вердикты решений в PCMS2/Polygon — фиксированный набор.
    private static string Tag(string? tag) => tag switch
    {
        null or "" => "accepted",
        "main" or "accepted" or "wrong-answer" or "time-limit-exceeded"
            or "memory-limit-exceeded" or "presentation-error" or "failed" or "rejected" => tag,
        _ => "accepted"
    };
}
