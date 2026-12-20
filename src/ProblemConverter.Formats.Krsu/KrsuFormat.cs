// Конвертер пакетов задач. Задание 2.

namespace ProblemConverter.Formats.Krsu;

/// Константы формата КРСУ в одном месте — ими пользуются и читатель, и писатель.
public static class KrsuFormat
{
    public const string Name = "KRSU";

    /// Файл описания пакета.
    public const string DescriptorFile = "testinfo.xml";

    /// Шаблоны имён тестовых файлов, используемые при записи.
    public const string InputPattern = "input%02d.txt";
    public const string AnswerPattern = "output%02d.txt";

    /// Встроенный чекер «посимвольное сравнение файлов».
    public const string FileCompareChecker = "$fc";

    /// Лимиты по умолчанию, если источник их не задал.
    public const int DefaultTimeLimitMs = 1000;
    public const long DefaultMemoryLimitBytes = 268435456;

    /// Тип запуска: 0 — до первого падения, 1 — все тесты, 2 — группы тестов.
    public static string RunTypeDescription(string? runType) => runType switch
    {
        "0" => "до первого упавшего теста",
        "1" => "все тесты",
        "2" => "группы тестов",
        _ => runType ?? ""
    };
}
