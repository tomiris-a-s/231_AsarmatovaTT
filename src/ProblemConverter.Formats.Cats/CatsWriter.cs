// Конвертер пакетов задач. Задание 2.

using System.Globalization;
using System.Xml.Linq;
using ProblemConverter.Abstractions;
using ProblemConverter.Common;
using ProblemConverter.Conversion;
using ProblemConverter.Core;

namespace ProblemConverter.Formats.Cats;

/// Писатель пакетов CATS: XML-описание в корне пакета и тесты файлами в tests/.
/// Условие, картинки, вложения, генераторы и прочие объекты восстанавливаются
/// элементами описания, а не просто копируются файлами.
public sealed class CatsWriter : IProblemWriter
{
    public string Format => CatsFormat.Name;

    public void Write(Problem problem, IPackageWriter package, ILog log)
    {
        // При конвертации в тот же формат файлы кладутся по своим исходным путям.
        var copier = new ResourceCopier(package, keepLayout: problem.SourceFormat == Format);
        // CATS умеет сослаться на генератор вместо файла теста и на решение
        // вместо файла ответа, поэтому пустые файлы не создаются.
        var tests = TestLayout.Write(problem, package, CatsFormat.InputPattern,
            CatsFormat.AnswerPattern, log,
            TestLayout.GeneratedTest, fillMissingAnswers: false);

        var shortName = problem.ShortName is { Length: > 0 } name ? name : "problem";
        var description = ProblemElement(problem, log);

        AddKeywords(problem, description);
        AddMedia(problem, copier, description);
        AddStatement(problem, copier, description, log);
        AddSamples(problem, tests, description);
        AddTools(problem, copier, description, log);
        AddTestsets(problem, tests, description);
        AddTests(tests, description);

        var root = new XElement(CatsFormat.RootElement,
            new XAttribute("version", CatsFormat.Version),
            description);

        package.WriteText($"{shortName}.xml", XmlHelp.ToText(new XDocument(root)));

        CopyRemaining(problem, copier);
    }

    private static XElement ProblemElement(Problem problem, ILog log)
    {
        var description = new XElement("Problem",
            new XAttribute("title", problem.Title ?? problem.ShortName ?? "problem"),
            new XAttribute("lang", CatsFormat.Language(problem.Language)),
            // В CATS время в секундах, память и запись в мегабайтах.
            new XAttribute("tlimit",
                Numbers.MsToSeconds(problem.TimeLimitMs ?? CatsFormat.DefaultTimeLimitMs)),
            new XAttribute("mlimit",
                Megabytes(problem.MemoryLimitBytes ?? CatsFormat.DefaultMemoryLimitBytes)),
            new XAttribute("inputFile", problem.InputFile is { Length: > 0 } input ? input : "*STDIN"),
            new XAttribute("outputFile", problem.OutputFile is { Length: > 0 } output ? output : "*STDOUT"));

        if (problem.WriteLimitBytes is { } writeLimit)
            description.Add(new XAttribute("wlimit", Megabytes(writeLimit)));
        if (problem.Author is { Length: > 0 } author)
            description.Add(new XAttribute("author", author));
        if (problem.Difficulty is { Length: > 0 } difficulty)
            description.Add(new XAttribute("difficulty", difficulty));
        if (problem.MaxPoints is { Length: > 0 } maxPoints)
            description.Add(new XAttribute("maxPoints", maxPoints));

        if (problem.TimeLimitMs is null)
            log.Warn($"ограничение времени не задано в источнике: подставлено {CatsFormat.DefaultTimeLimitMs} мс");
        if (problem.MemoryLimitBytes is null)
            log.Warn($"ограничение памяти не задано в источнике: подставлено {CatsFormat.DefaultMemoryLimitBytes} байт");

        return description;
    }

    private static string Megabytes(long bytes) =>
        Math.Max(1, (long)Math.Ceiling(bytes / 1048576.0)).ToString(CultureInfo.InvariantCulture);

    private static void AddKeywords(Problem problem, XElement description)
    {
        foreach (var keyword in problem.Keywords)
            description.Add(new XElement("Keyword", new XAttribute("code", keyword)));
    }

    /// Картинки и вложения объявляются до условия: текст на них ссылается по имени.
    private static void AddMedia(Problem problem, ResourceCopier copier, XElement description)
    {
        foreach (var picture in problem.Resources.Where(r => r.Role == ResourceRoles.Picture))
            description.Add(new XElement("Picture",
                new XAttribute("name", picture.Name ?? Path.GetFileNameWithoutExtension(picture.FileName)),
                new XAttribute("src", copier.Copy(picture, "files")!)));

        foreach (var attachment in problem.Resources.Where(r => r.Role == ResourceRoles.Attachment))
            description.Add(new XElement("Attachment",
                new XAttribute("name", attachment.Name ?? Path.GetFileNameWithoutExtension(attachment.FileName)),
                new XAttribute("src", copier.Copy(attachment, "files")!)));
    }

    /// Разделы условия восстанавливаются своими элементами. Если источником был
    /// CATS, исходная разметка STML возвращается как есть — с картинками и таблицами.
    private static void AddStatement(Problem problem, ResourceCopier copier,
        XElement description, ILog log)
    {
        if (problem.StatementParts.Count > 0)
        {
            foreach (var part in problem.StatementParts)
                description.Add(StatementElement(part));
            return;
        }

        var statement = problem.Statements.FirstOrDefault();
        if (statement is null)
        {
            description.Add(new XElement("ProblemStatement",
                new XElement("p", "Текст условия в пакете-источнике отсутствует.")));
            log.Warn("условия в источнике нет: в описание вставлена заглушка");
            return;
        }

        // Файл условия (tex, pdf) остаётся вложением: разметка в STML не переводится.
        var path = copier.Copy(statement, "statement")!;
        var name = Path.GetFileNameWithoutExtension(path);

        description.Add(new XElement("Attachment",
            new XAttribute("name", name),
            new XAttribute("src", path)));
        description.Add(new XElement("ProblemStatement",
            new XAttribute("attachment", name),
            new XElement("p", $"Текст условия приложен файлом: {path}")));

        log.Warn($"условие перенесено файлом {path} и объявлено вложением: " +
                 "преобразование в разметку STML не выполняется");
    }

    private static XElement StatementElement(StatementPart part)
    {
        var tag = part.Section switch
        {
            StatementSection.Constraints => "ProblemConstraints",
            StatementSection.InputFormat => "InputFormat",
            StatementSection.OutputFormat => "OutputFormat",
            StatementSection.Explanation => "Explanation",
            _ => "ProblemStatement"
        };

        var element = new XElement(tag);

        // Разметка возвращается только если она действительно STML.
        if (part.MarkupFormat == CatsFormat.Markup && part.Markup is { Length: > 0 } markup &&
            CatsFormat.ParseMarkup(markup) is { } nodes)
            element.Add(nodes);
        else
            element.Add(CatsFormat.TextToStml(part.Text));

        return element;
    }

    private static void AddSamples(Problem problem, List<WrittenTest> tests, XElement description)
    {
        var rank = 0;

        foreach (var sample in problem.Samples)
        {
            rank++;
            description.Add(new XElement("Sample",
                new XAttribute("rank", rank),
                new XElement("SampleIn", sample.Input),
                new XElement("SampleOut", sample.Output)));
        }

        if (rank > 0) return;

        // Примеров в модели нет — ссылаемся на тесты, помеченные как примеры.
        foreach (var test in tests.Where(t => t.Source.IsSample && t.InputPath is not null))
        {
            var sample = new XElement("Sample",
                new XAttribute("rank", test.Number),
                new XElement("SampleIn", new XAttribute("src", test.InputPath!)));

            if (test.AnswerPath is { } answer)
                sample.Add(new XElement("SampleOut", new XAttribute("src", answer)));

            description.Add(sample);
        }
    }

    private static void AddTools(Problem problem, ResourceCopier copier, XElement description, ILog log)
    {
        foreach (var solution in problem.Solutions)
            description.Add(Tool("Solution", solution, copier, "solutions", problem));

        if (problem.StandardChecker is { Length: > 0 } standard && standard.StartsWith("std."))
            description.Add(new XElement("Import",
                new XAttribute("guid", standard),
                new XAttribute("type", "checker")));

        if (problem.Checker is { } checker)
        {
            var element = Tool("Checker", checker, copier, "checker", problem);
            element.SetAttributeValue("style", problem.CheckerStyle is "legacy" ? "legacy" : "testlib");
            description.Add(element);
        }
        else if (problem.StandardChecker is not { Length: > 0 })
        {
            description.Add(new XElement("Import",
                new XAttribute("guid", CatsFormat.StandardCheckerGuid),
                new XAttribute("type", "checker")));
            log.Warn("исходника чекера в источнике нет: подключён стандартный чекер " +
                     CatsFormat.StandardCheckerGuid);
        }

        if (problem.Interactor is { } interactor)
            description.Add(Tool("Interactor", interactor, copier, "checker", problem));

        if (problem.Validator is { } validator)
            description.Add(Tool("Validator", validator, copier, "checker", problem));

        // Генераторы, визуализатор, линтеры и модули — каждый своим элементом.
        foreach (var resource in problem.Resources)
        {
            var tag = resource.Role switch
            {
                ResourceRoles.Generator => "Generator",
                ResourceRoles.Visualizer => "Visualizer",
                ResourceRoles.Linter => "Linter",
                ResourceRoles.Module => "Module",
                _ => null
            };

            if (tag is null) continue;
            description.Add(Tool(tag, resource, copier, "files", problem));
        }

        if (problem.RunMethod is { Length: > 0 } method)
            description.Add(new XElement("Run", new XAttribute("method", method)));
        else if (problem.IsInteractive)
            description.Add(new XElement("Run", new XAttribute("method", "interactive")));
    }

    /// Элемент объекта CATS: имя, путь и перенесённые атрибуты источника.
    private static XElement Tool(string tag, ResourceFile file, ResourceCopier copier,
        string directory, Problem problem)
    {
        var path = copier.Copy(file, directory)!;
        var element = new XElement(tag,
            new XAttribute("name", Name(tag, file, path, problem)),
            new XAttribute("src", path));

        foreach (var (key, value) in file.Attributes)
            element.SetAttributeValue(key, value);

        // de_code не дописываем: по спецификации CATS, если он не указан,
        // среда разработки определяется по расширению файла.
        return element;
    }

    /// Имя объекта должно быть уникальным, поэтому при совпадении берётся имя файла.
    private static string Name(string tag, ResourceFile file, string path, Problem problem)
    {
        if (file.Name is { Length: > 0 } name && name != problem.Title) return name;
        return Path.GetFileNameWithoutExtension(path);
    }

    private static void AddTestsets(Problem problem, List<WrittenTest> tests, XElement description)
    {
        var groups = TestLayout.ByGroup(tests);
        var known = groups.Select(g => g.GroupId).ToHashSet();

        foreach (var (id, numbers) in groups)
        {
            var source = problem.FindGroup(id);

            var testset = new XElement("Testset",
                new XAttribute("name", id),
                new XAttribute("tests", Ranges.Compress(numbers)));

            if (source?.Points is { } points) testset.Add(new XAttribute("points", points));
            else if (source?.TestScore is { } testScore)
                testset.Add(new XAttribute("pointsPerTest", testScore));

            if (source?.Requires.Where(known.Contains).ToList() is { Count: > 0 } requires)
                testset.Add(new XAttribute("depends_on", string.Join(",", requires)));

            if (source?.HideDetails == true) testset.Add(new XAttribute("hideDetails", "1"));

            if (source?.Comment is { Length: > 0 } comment)
                testset.Add(new XAttribute("comment", comment));

            description.Add(testset);
        }
    }

    private static void AddTests(List<WrittenTest> tests, XElement description)
    {
        foreach (var test in tests)
        {
            var element = new XElement("Test", new XAttribute("rank", test.Number));

            if (test.Source.Points is { } points and > 0)
                element.Add(new XAttribute("points", points));

            // Либо файл теста, либо ссылка на генератор, который его создаёт.
            if (test.InputPath is { } input)
            {
                element.Add(new XElement("In", new XAttribute("src", input)));
            }
            else
            {
                var generator = test.Source.Generation!;
                var source = new XElement("In", new XAttribute("use", generator.Generator!));
                if (generator.Parameters is { Length: > 0 } parameters)
                    source.Add(new XAttribute("param", parameters));
                element.Add(source);
            }

            // Либо файл ответа, либо ссылка на решение, которое его получает.
            if (test.AnswerPath is { } answer)
                element.Add(new XElement("Out", new XAttribute("src", answer)));
            else if (test.Source.AnswerFrom is { Length: > 0 } solution)
                element.Add(new XElement("Out", new XAttribute("use", solution)));

            description.Add(element);
        }
    }

    /// Файлы, которым не нашлось элемента в описании, переносятся как есть.
    private static void CopyRemaining(Problem problem, ResourceCopier copier)
    {
        var described = new[]
        {
            ResourceRoles.Picture, ResourceRoles.Attachment, ResourceRoles.Generator,
            ResourceRoles.Visualizer, ResourceRoles.Linter, ResourceRoles.Module
        };

        copier.CopyAll(problem.Resources.Where(r => !described.Contains(r.Role)), "files");
        copier.CopyAll(problem.Tutorials, "files");

        // Первый файл условия уже перенесён в AddStatement, если разделов не было.
        var statementCopied = problem.StatementParts.Count == 0 && problem.Statements.Count > 0;
        copier.CopyAll(problem.Statements.Skip(statementCopied ? 1 : 0), "statement");
    }
}
