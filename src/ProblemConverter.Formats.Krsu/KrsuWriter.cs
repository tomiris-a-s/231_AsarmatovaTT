// Конвертер пакетов задач. Задание 2.

using System.Xml.Linq;
using ProblemConverter.Abstractions;
using ProblemConverter.Common;
using ProblemConverter.Conversion;
using ProblemConverter.Core;

namespace ProblemConverter.Formats.Krsu;

/// Писатель пакетов КРСУ: testinfo.xml + inputNN.txt / outputNN.txt в корне пакета.
public sealed class KrsuWriter : IProblemWriter
{
    public string Format => KrsuFormat.Name;

    public void Write(Problem problem, IPackageWriter package, ILog log)
    {
        // При конвертации в тот же формат файлы кладутся по своим исходным путям.
        var copier = new ResourceCopier(package, keepLayout: problem.SourceFormat == Format);
        var tests = TestLayout.Write(problem, package, KrsuFormat.InputPattern,
            KrsuFormat.AnswerPattern, log);

        var root = new XElement("testinfo");

        root.Add(new XElement("checker", CheckerName(problem, copier, log)));

        if (problem.Interactor is not null)
            root.Add(new XElement("interactor", copier.Copy(problem.Interactor.Executable)!));
        else if (problem.IsInteractive)
            log.Warn("задача интерактивная, но интерактора в пакете-источнике нет: " +
                     "в testinfo.xml элемент interactor не записан");

        if (Statement(problem, copier, log) is { } statement)
            root.Add(new XElement("problem", statement));

        root.Add(new XElement("memorylimit",
            problem.MemoryLimitBytes ?? KrsuFormat.DefaultMemoryLimitBytes));
        root.Add(new XElement("timelimit",
            problem.TimeLimitMs ?? KrsuFormat.DefaultTimeLimitMs));
        var groups = TestLayout.ByGroup(tests);

        root.Add(new XElement("testversion", Revision(problem)));
        root.Add(new XElement("runtype", RunType(problem, groups, tests)));

        if (problem.MemoryLimitBytes is null)
            log.Warn("ограничение памяти не задано в источнике: подставлено " +
                     $"{KrsuFormat.DefaultMemoryLimitBytes} байт");
        if (problem.TimeLimitMs is null)
            log.Warn("ограничение времени не задано в источнике: подставлено " +
                     $"{KrsuFormat.DefaultTimeLimitMs} мс");

        WriteGroups(problem, root, groups, tests, log);
        WriteTests(root, tests);

        package.WriteText(KrsuFormat.DescriptorFile,
            XmlHelp.ToText(new XDocument(root)));

        CopyExtras(problem, copier, log);
    }

    /// Чекер: файл из источника либо встроенное сравнение $fc.
    private static string CheckerName(Problem problem, ResourceCopier copier, ILog log)
    {
        // КРСУ запускает чекер как программу, поэтому берётся собранный файл,
        // а исходник переносится рядом справочно.
        if (problem.Checker is { } checker)
        {
            var path = copier.Copy(checker.Executable)!;

            if (checker.Binary is not null)
                copier.Copy(checker, "extra");
            else if (!path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                log.Warn($"чекер перенесён исходником {path}: в пакете-источнике нет собранной " +
                         "программы, исходник надо скомпилировать и указать её имя в testinfo.xml");

            return path;
        }

        if (problem.StandardChecker is { } standard && standard != KrsuFormat.FileCompareChecker)
            log.Warn($"стандартный чекер источника ({standard}) не имеет аналога в КРСУ: " +
                     $"записан {KrsuFormat.FileCompareChecker} (сравнение файлов), " +
                     "при необходимости замените его вручную");

        return KrsuFormat.FileCompareChecker;
    }

    private static string? Statement(Problem problem, ResourceCopier copier, ILog log)
    {
        // КРСУ хранит одно условие; предпочитаем tex, затем первое доступное.
        var statement = problem.Statements
                            .FirstOrDefault(s => s.FileName.EndsWith(".tex", StringComparison.OrdinalIgnoreCase))
                        ?? problem.Statements.FirstOrDefault();

        if (statement is not null)
        {
            StatementText.WarnIfSamplesLost(problem, log);
            return copier.Copy(statement);
        }

        // Примеров из условия в КРСУ нет, поэтому они дописываются в текст условия.
        if (StatementText.Compose(problem) is not { } text)
        {
            StatementText.WarnIfSamplesLost(problem, log);
            return null;
        }

        return copier.WriteText("problem.txt", text);
    }

    private static string Revision(Problem problem) =>
        Numbers.Int(problem.Revision) is { } revision ? revision.ToString() : "1";

    /// Тип запуска: 2 — оценка по группам, но только если в источнике у групп
    /// действительно есть баллы. Группы без баллов оценивать по группам нельзя:
    /// задача получила бы 0. В этом случае — 0, до первого упавшего теста.
    private static int RunType(Problem problem, List<(string GroupId, List<int> Numbers)> groups,
        List<WrittenTest> tests)
    {
        if (groups.Count == 0) return 0;

        var scored = groups.Any(g => GroupPoints(problem.FindGroup(g.GroupId), g.GroupId, tests) > 0);
        return scored ? 2 : 0;
    }

    /// Группы берутся по пометкам записанных тестов: так в пакет не попадут
    /// группы, от которых не осталось ни одного теста. Баллы и зависимости
    /// подхватываются из описания группы, если оно было в источнике.
    private static void WriteGroups(Problem problem, XElement root,
        List<(string GroupId, List<int> Numbers)> groups, List<WrittenTest> tests, ILog log)
    {
        var present = groups.Select(g => g.GroupId).ToHashSet();

        foreach (var (id, _) in groups)
        {
            var source = problem.FindGroup(id);
            var requires = source?.Requires ?? new List<string>();

            root.Add(new XElement("group",
                new XAttribute("id", id),
                new XAttribute("points", GroupPoints(source, id, tests)),
                new XAttribute("prereq", string.Join(",", requires.Where(present.Contains)))));

            var lost = requires.Where(r => !present.Contains(r)).ToList();
            if (lost.Count > 0)
                log.Warn($"группа {id}: зависимости от групп {string.Join(", ", lost)} " +
                         "отброшены, этих групп в пакете нет");
        }

        foreach (var group in problem.Groups.Where(g => !present.Contains(g.Id)))
            log.Warn($"группа {group.Id} не записана: в ней не осталось тестов");
    }

    /// Балл за группу: прямой, «балл за тест» × число тестов или сумма баллов тестов.
    private static int GroupPoints(ProblemGroup? group, string id, List<WrittenTest> tests)
    {
        var inGroup = tests.Where(t => t.Source.GroupId == id).ToList();

        if (group?.Points is { } points) return points;
        if (group?.TestScore is { } testScore) return testScore * inGroup.Count;

        return inGroup.Sum(t => t.Source.Points ?? 0);
    }

    private static void WriteTests(XElement root, List<WrittenTest> tests)
    {
        foreach (var test in tests)
        {
            // КРСУ требует файл для каждого теста, поэтому в список попадают
            // только тесты с файлами (раскладка запрошена именно такой).
            if (test.InputPath is not { } input) continue;

            var element = new XElement("test",
                new XAttribute("input", input),
                new XAttribute("output", test.AnswerPath ?? ""));

            if (test.Source.GroupId is { } group)
                element.Add(new XAttribute("groupid", group));

            element.Add(new XAttribute("points", test.Source.Points ?? 0));
            root.Add(element);
        }
    }

    /// Файлы, которых формат КРСУ не описывает, переносятся «как есть»,
    /// чтобы данные задачи не пропали.
    private static void CopyExtras(Problem problem, ResourceCopier copier, ILog log)
    {
        if (problem.Validator is not null)
        {
            copier.Copy(problem.Validator, "extra");
            log.Warn("валидатор тестов перенесён в extra/: формат КРСУ его не описывает");
        }

        if (problem.Solutions.Count > 0)
        {
            copier.CopyAll(problem.Solutions, "solutions");
            log.Warn($"решения ({problem.Solutions.Count}) перенесены в solutions/: " +
                     "формат КРСУ их не описывает");
        }

        if (problem.Tutorials.Count > 0)
        {
            copier.CopyAll(problem.Tutorials, "extra");
            log.Warn("разбор задачи перенесён в extra/: формат КРСУ его не описывает");
        }

        var otherStatements = problem.Statements.Skip(1).ToList();
        if (otherStatements.Count > 0)
        {
            copier.CopyAll(otherStatements, "extra");
            log.Warn($"дополнительные файлы условия ({otherStatements.Count}) перенесены в extra/: " +
                     "testinfo.xml ссылается только на один файл условия");
        }
    }
}
