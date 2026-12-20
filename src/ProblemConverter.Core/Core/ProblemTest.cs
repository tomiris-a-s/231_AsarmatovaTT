// Конвертер пакетов задач. Задание 2.

namespace ProblemConverter.Core;

/// Один тест задачи в формато-независимом виде.
public sealed class ProblemTest
{
    /// Номер теста в исходном пакете (1-based).
    public int Number { get; init; }

    /// Входной файл. null — файл объявлен в описании, но отсутствует в пакете.
    public IFileContent? Input { get; init; }

    /// Файл правильного ответа. null — ответ в пакете не хранится (генерируется решением).
    public IFileContent? Answer { get; init; }

    /// Имя решения, которым получается ответ, если файла ответа нет.
    /// Форматы, умеющие это описать (CATS), сохраняют ссылку вместо пустого файла.
    public string? AnswerFrom { get; init; }

    /// Идентификатор группы тестов или null, если группировки нет.
    public string? GroupId { get; init; }

    /// Баллы за отдельный тест.
    public int? Points { get; init; }

    /// Тест является примером из условия.
    public bool IsSample { get; init; }

    /// Как тест получен. Позволяет сохранить описание теста, файла которого
    /// в пакете нет, — его создаёт генератор при сборке задачи.
    public TestGeneration? Generation { get; init; }
}
