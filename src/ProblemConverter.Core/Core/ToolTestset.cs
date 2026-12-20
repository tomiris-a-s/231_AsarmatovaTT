// Конвертер пакетов задач. Задание 2.

namespace ProblemConverter.Core;

/// Тест самого инструмента: для валидатора — ожидаемый вердикт на этом входе.
/// <param name="Verdict">Ожидаемый результат: valid, invalid и т.п.</param>
public sealed record ToolTest(string? Verdict = null);

/// Собственный набор тестов инструмента: чекер и валидатор проверяются
/// отдельными тестами, не относящимися к тестам задачи.
public sealed class ToolTestset
{
    public string? InputPattern { get; init; }
    public string? OutputPattern { get; init; }
    public string? AnswerPattern { get; init; }

    public List<ToolTest> Tests { get; init; } = new();

    /// Файлы этих тестов, чтобы их можно было перенести вместе с описанием.
    public List<ResourceFile> Files { get; init; } = new();
}
