// Конвертер пакетов задач. Задание 2.

namespace ProblemConverter.Abstractions;

/// Хранилище пакета только для записи (ZIP-архив или каталог).
public interface IPackageWriter : IDisposable
{
    /// Описание назначения для сообщений пользователю.
    string Description { get; }

    /// Пути, уже записанные в пакет. По ним видно, что ещё не перенесено.
    IReadOnlyCollection<string> Written { get; }

    void WriteBytes(string path, byte[] content);

    /// Записать текст в UTF-8 без BOM.
    void WriteText(string path, string text);
}
