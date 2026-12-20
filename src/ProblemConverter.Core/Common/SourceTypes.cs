// Конвертер пакетов задач. Задание 2.

namespace ProblemConverter.Common;

/// Язык исходного файла по его расширению в обозначениях PCMS2 / Polygon.
/// Нужен, чтобы не подписывать паскалевский файл как C++.
public static class SourceTypes
{
    /// Тип исходника или null, если по расширению его определить нельзя.
    public static string? ForFile(string fileName) =>
        Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".cpp" or ".cxx" or ".cc" => "cpp.g++17",
            ".c" => "c.gcc",
            ".pas" or ".inc" => "pas.fpc",
            ".dpr" => "pas.dpr",
            ".java" => "java.8",
            ".cs" => "csharp.mono",
            ".py" => "python.3",
            ".kt" => "kotlin",
            ".go" => "go",
            ".rs" => "rust",
            _ => null
        };

    /// Язык условия: код из источника → название, принятое в PCMS2.
    public static string Language(string? language) => (language ?? "").ToLowerInvariant() switch
    {
        "" => "russian",
        "ru" or "rus" or "russian" => "russian",
        "en" or "eng" or "english" => "english",
        "ky" or "kyrgyz" => "kyrgyz",
        _ => language!
    };
}
