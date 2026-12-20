// Конвертер пакетов задач. Задание 2.

namespace ProblemConverter.Core;

/// Группа тестов (подзадача).
public sealed class ProblemGroup
{
    public string Id { get; init; } = "";

    /// Баллы за всю группу.
    public int? Points { get; init; }

    /// Баллы за один тест внутри группы (ejudge test_score, CATS pointsPerTest).
    public int? TestScore { get; init; }

    /// Идентификаторы групп, от которых зависит данная группа.
    public List<string> Requires { get; init; } = new();

    /// Политика обратной связи / комментарий формата-источника.
    public string? Comment { get; init; }

    /// Скрывать результаты отдельных тестов группы.
    public bool HideDetails { get; init; }

    /// Номера тестов, объявленные в описании группы. Нужны, если файлов этих
    /// тестов в пакете нет: иначе состав группы было бы нечем восстановить.
    public List<int> DeclaredTests { get; init; } = new();
}
