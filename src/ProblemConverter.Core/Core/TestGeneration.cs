// Конвертер пакетов задач. Задание 2.

namespace ProblemConverter.Core;

/// Как получен тест. Форматы описывают тесты, файлов которых в пакете нет:
/// они создаются генератором при сборке задачи. Такое описание — тоже данные,
/// и при записи в формат, который это умеет, оно восстанавливается.
/// <param name="Method">Способ: manual, generated.</param>
/// <param name="Generator">Имя генератора.</param>
/// <param name="Parameters">Аргументы генератора.</param>
/// <param name="FromFile">Номер файла, из которого берётся тест (PCMS2 from-file).</param>
/// <param name="Comment">Произвольное примечание формата-источника.</param>
public sealed record TestGeneration(
    string? Method = null,
    string? Generator = null,
    string? Parameters = null,
    string? FromFile = null,
    string? Comment = null)
{
    /// Команда запуска генератора: «gen 4».
    public string? Command => Generator is { Length: > 0 }
        ? (Parameters is { Length: > 0 } ? $"{Generator} {Parameters}" : Generator)
        : null;

    /// Тест создаётся генератором, то есть его можно описать без файла.
    public bool IsGenerated => Generator is { Length: > 0 } || Method is "generated";

    /// Команда «gen 4» → генератор и аргументы по отдельности.
    public static TestGeneration FromCommand(string? method, string? command, string? fromFile)
    {
        if (command is not { Length: > 0 })
            return new TestGeneration(method, FromFile: fromFile);

        var space = command.IndexOf(' ');
        return space < 0
            ? new TestGeneration(method, command, null, fromFile)
            : new TestGeneration(method, command[..space], command[(space + 1)..].Trim(), fromFile);
    }
}
