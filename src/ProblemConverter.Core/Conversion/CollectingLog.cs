//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using ProblemConverter.Abstractions;

namespace ProblemConverter.Conversion;

/// Журнал, который копит сообщения вместо вывода в консоль.
/// Веб-приложению нужно показать их пользователю, а не напечатать.
public sealed class CollectingLog : ILog
{
    private readonly List<string> _warnings = new();
    private readonly List<string> _messages = new();

    public IReadOnlyList<string> Warnings => _warnings;

    /// Обычные сообщения о ходе работы.
    public IReadOnlyList<string> Messages => _messages;

    public void Info(string message) => _messages.Add(message);

    public void Warn(string message)
    {
        _warnings.Add(message);
        _messages.Add(message);
    }
}
