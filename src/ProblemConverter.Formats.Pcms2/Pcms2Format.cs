// Конвертер пакетов задач. Задание 2.

namespace ProblemConverter.Formats.Pcms2;

/// Константы формата PCMS2 / Polygon.
public static class Pcms2Format
{
    public const string Name = "PCMS2";

    public const string DescriptorFile = "problem.xml";

    public const string InputPattern = "tests/%02d";
    public const string AnswerPattern = "tests/%02d.a";

    /// Каталоги целевого пакета.
    public const string FilesDirectory = "files";
    public const string SolutionsDirectory = "solutions";

    /// Условия раскладываются по языкам: statements/russian, statements/english...
    public static string StatementsDirectory(string language) => $"statements/{language}";

    public const int DefaultTimeLimitMs = 2000;
    public const long DefaultMemoryLimitBytes = 268435456;

    /// Чекер «посимвольное сравнение» в терминах testlib.
    public const string DefaultStandardChecker = "std::fcmp.cpp";
}
