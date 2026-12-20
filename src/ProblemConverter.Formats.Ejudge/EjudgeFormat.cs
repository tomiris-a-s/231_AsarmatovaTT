//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

namespace ProblemConverter.Formats.Ejudge;

/// Константы формата ejudge в одном месте — ими пользуются и читатель,
/// и писатель.
public static class EjudgeFormat
{
    public const string Name = "EJUDGE";

    /// Описание задачи.
    public const string ConfigFile = "problem.cfg";

    /// Описание групп тестов.
    public const string ValuerFile = "valuer.cfg";

    /// Каталог тестов и шаблоны имён при записи.
    public const string TestDirectory = "tests";
    public const string InputPattern = "tests/%02d";
    public const string AnswerPattern = "tests/%02d.a";

    /// Шаблоны имён в самом problem.cfg — они задаются
    /// относительно каталога тестов.
    public const string TestPattern = "%02d";
    public const string CorrectPattern = "%02d.a";

    /// Имя программы проверки, которое записывается в check_cmd.
    public const string CheckerName = "checker";

    public const string SolutionsDirectory = "solutions";

    public const int DefaultTimeLimitMs = 1000;
    public const long DefaultMemoryLimitBytes = 268435456;

    /// Встроенный чекер ejudge: построчное сравнение с эталоном.
    public const string StandardChecker = "cmp_file";
}
