//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using System.Text;
using ProblemConverter.Abstractions;
using ProblemConverter.Common;
using ProblemConverter.Conversion;
using ProblemConverter.Core;

namespace ProblemConverter.Formats.Ejudge;

/// Писатель пакетов ejudge: problem.cfg, valuer.cfg (если есть группы)
/// и тесты файлами в tests/.
public sealed class EjudgeWriter : IProblemWriter
{
    public string Format => EjudgeFormat.Name;

    public void Write(Problem problem, IPackageWriter package, ILog log)
    {
        // При конвертации в тот же формат файлы кладутся по своим путям.
        var copier = new ResourceCopier(package, keepLayout: problem.SourceFormat == Format);

        var tests = TestLayout.Write(problem, package, EjudgeFormat.InputPattern,
            EjudgeFormat.AnswerPattern, log);

        // ejudge собирает программу проверки из исходника при сборке задачи,
        // поэтому переносится именно он; собранный файл источника может быть
        // под другую операционную систему и кладётся рядом справочно.
        var checker = problem.Checker;
        var checkerPath = copier.Copy(checker, "",
            checker is null ? null : EjudgeFormat.CheckerName + Extension(checker));

        if (checker?.Binary is not null) copier.Copy(checker.Binary, "extra");

        package.WriteText(EjudgeFormat.ConfigFile, Config(problem, checkerPath, log));

        // valuer.cfg описывает группы тестов. Он нужен, если группы есть
        // в модели, даже когда файлов тестов не было: состав групп — часть
        // описания задачи. Без групп файл не создаётся: в ejudge он не
        // обязателен, а пустой объявил бы оценку по группам, которых нет.
        if (tests.Any(t => t.Source.GroupId is not null) || problem.Groups.Count > 0)
            package.WriteText(EjudgeFormat.ValuerFile, Valuer(problem, tests, log));
        else
            log.Info($"групп тестов в источнике нет, поэтому {EjudgeFormat.ValuerFile} не создан: " +
                     "задача оценивается без разбиения на группы");

        CopyExtras(problem, copier, log);
    }

    private static string Extension(ResourceFile checker)
    {
        var extension = Path.GetExtension(checker.FileName);
        return extension.Length > 0 ? extension : ".cpp";
    }

    private static string Config(Problem problem, string? checkerPath, ILog log)
    {
        var text = new StringBuilder();

        text.AppendLine("# -*- coding: utf-8 -*-");
        text.AppendLine($"# Сформировано конвертером пакетов задач из формата {problem.SourceFormat}");
        text.AppendLine();
        text.AppendLine("[problem]");

        if (problem.ShortName is { Length: > 0 } shortName)
            text.AppendLine($"internal_name = \"{Escape(shortName)}\"");

        if (problem.Title is { Length: > 0 } title)
            text.AppendLine($"long_name = \"{Escape(title)}\"");

        if (problem.TitleEn is { Length: > 0 } titleEn)
            text.AppendLine($"long_name_en = \"{Escape(titleEn)}\"");

        // Ввод и вывод: либо стандартные потоки, либо имена файлов.
        if (problem.InputFile is { Length: > 0 } input)
            text.AppendLine($"input_file = \"{Escape(input)}\"");
        else
            text.AppendLine("use_stdin = 1");

        if (problem.OutputFile is { Length: > 0 } output)
            text.AppendLine($"output_file = \"{Escape(output)}\"");
        else
            text.AppendLine("use_stdout = 1");

        // Ответы эталона всегда раскладываются по corr_pat.
        text.AppendLine("use_corr = 1");

        var timeLimitMs = problem.TimeLimitMs ?? EjudgeFormat.DefaultTimeLimitMs;

        if (timeLimitMs % 1000 == 0)
            text.AppendLine($"time_limit = {timeLimitMs / 1000}");
        else
            text.AppendLine($"time_limit_millis = {timeLimitMs}");

        var memory = problem.MemoryLimitBytes ?? EjudgeFormat.DefaultMemoryLimitBytes;
        text.AppendLine($"max_vm_size = {Numbers.BytesToSuffixed(memory)}");

        if (problem.TimeLimitMs is null)
            log.Warn($"ограничение времени не задано в источнике: подставлено {EjudgeFormat.DefaultTimeLimitMs} мс");
        if (problem.MemoryLimitBytes is null)
            log.Warn($"ограничение памяти не задано в источнике: подставлено {EjudgeFormat.DefaultMemoryLimitBytes} байт");

        text.AppendLine($"test_dir = \"{EjudgeFormat.TestDirectory}\"");
        text.AppendLine($"test_pat = \"{EjudgeFormat.TestPattern}\"");
        text.AppendLine($"corr_pat = \"{EjudgeFormat.CorrectPattern}\"");

        if (checkerPath is not null)
        {
            text.AppendLine($"check_cmd = \"{EjudgeFormat.CheckerName}\"");

            if (problem.CheckerStyle is "testlib" or null)
                text.AppendLine("enable_testlib_mode = 1");

            log.Warn($"программа проверки перенесена исходником {checkerPath}: её нужно собрать " +
                     $"в программу с именем {EjudgeFormat.CheckerName}" +
                     (problem.Checker?.Binary is null
                         ? ""
                         : "; собранный файл источника положен в extra/ — он может быть " +
                           "собран под другую систему"));
        }
        else
        {
            text.AppendLine($"standard_checker = \"{EjudgeFormat.StandardChecker}\"");
            log.Warn("исходника программы проверки в источнике нет: указан встроенный чекер " +
                     EjudgeFormat.StandardChecker);
        }

        if (problem.Solutions.FirstOrDefault(s => s.Tag is "main" or "accepted") is { } solution)
            text.AppendLine($"solution_cmd = \"{Escape(Path.GetFileNameWithoutExtension(solution.FileName))}\"");

        if (problem.ExternalId is { Length: > 0 } externalId)
            text.AppendLine($"extid = \"{Escape(externalId)}\"");

        if (problem.Revision is { Length: > 0 } revision)
            text.AppendLine($"revision = \"{Escape(revision)}\"");

        if (problem.IsInteractive)
            log.Warn("задача интерактивная: в problem.cfg нужно вручную указать interactor_cmd");

        return text.ToString();
    }

    private static string Escape(string value) => value.Replace("\"", "\\\"");

    /// valuer.cfg: одна группа — один непрерывный диапазон номеров тестов.
    /// Если в источнике группа была «рваной», она записывается диапазоном
    /// от минимума до максимума, о чём сообщается в журнал.
    private static string Valuer(Problem problem, List<WrittenTest> tests, ILog log)
    {
        var text = new StringBuilder();

        text.AppendLine($"# Сформировано конвертером пакетов задач из формата {problem.SourceFormat}");
        text.AppendLine();
        text.AppendLine("global {");
        text.AppendLine("    stat_to_judges;");
        text.AppendLine("    stat_to_users;");
        text.AppendLine("}");

        var byGroup = TestLayout.ByGroup(tests).ToDictionary(g => g.GroupId, g => g.Numbers);

        // Порядок групп — как в модели; группы, которых в модели нет,
        // восстанавливаются по пометкам тестов.
        var order = problem.Groups.Select(g => g.Id).Concat(byGroup.Keys).Distinct().ToList();
        var known = order.ToHashSet();

        foreach (var id in order)
        {
            var source = problem.FindGroup(id);

            // Если файлов тестов не было, состав берётся из описания группы.
            var numbers = byGroup.TryGetValue(id, out var written) && written.Count > 0
                ? written
                : source?.DeclaredTests ?? new List<int>();

            if (numbers.Count == 0)
            {
                log.Warn($"группа {id} пропущена: в ней нет ни одного теста");
                continue;
            }

            if (!Ranges.IsContiguous(numbers))
                log.Warn($"группа {id} содержит тесты {Ranges.Compress(numbers)} — не непрерывный " +
                         $"диапазон; в valuer.cfg записан диапазон {numbers.Min()}-{numbers.Max()}");

            text.AppendLine();
            text.AppendLine($"group {Identifier(id)} {{");
            text.AppendLine($"    tests {numbers.Min()}-{numbers.Max()};");

            if (source?.Requires.Where(known.Contains).ToList() is { Count: > 0 } requires)
                text.AppendLine($"    requires {string.Join(",", requires.Select(Identifier))};");

            if (Points(source, id, tests) is { } points)
                text.AppendLine($"    score {points};");

            if (source?.TestScore is { } testScore)
                text.AppendLine($"    test_score {testScore};");

            text.AppendLine("}");
        }

        return text.ToString();
    }

    /// GROUP_ID в valuer.cfg — слово, поэтому прочие символы заменяются.
    private static string Identifier(string id)
    {
        var clean = new string(id.Select(c => char.IsLetterOrDigit(c) || c == '_' ? c : '_').ToArray());
        return clean.Length == 0 ? "g" : clean;
    }

    private static int? Points(ProblemGroup? group, string id, List<WrittenTest> tests)
    {
        if (group?.Points is { } points) return points;
        if (group?.TestScore is not null) return null;

        var sum = tests.Where(t => t.Source.GroupId == id).Sum(t => t.Source.Points ?? 0);
        return sum > 0 ? sum : 0;
    }

    private static void CopyExtras(Problem problem, ResourceCopier copier, ILog log)
    {
        copier.CopyAll(problem.Solutions, EjudgeFormat.SolutionsDirectory);
        copier.CopyAll(problem.Statements);
        copier.CopyAll(problem.Resources);

        // Примеров из условия в ejudge нет, поэтому они дописываются в текст.
        if (problem.Statements.Count == 0 && StatementText.Compose(problem) is { } statementText)
            copier.WriteText("problem.txt", statementText);
        else
            StatementText.WarnIfSamplesLost(problem, log);

        if (problem.Validator is not null)
        {
            copier.Copy(problem.Validator);
            log.Info("валидатор перенесён в корень пакета");
        }

        if (problem.Interactor is not null) copier.Copy(problem.Interactor);

        if (problem.Tutorials.Count > 0) copier.CopyAll(problem.Tutorials);
    }
}
