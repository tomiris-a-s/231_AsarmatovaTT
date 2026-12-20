// Конвертер пакетов задач. Задание 2.

namespace ProblemConverter.Abstractions;

/// Хранилище пакета только для чтения (ZIP-архив или распакованный каталог).
/// Пути внутри пакета всегда относительные и разделены '/'.
public interface IPackageReader : IDisposable
{
    /// Описание источника для сообщений пользователю.
    string Description { get; }

    /// Все файлы пакета.
    IReadOnlyList<string> Files { get; }

    bool Exists(string path);

    byte[] ReadBytes(string path);

    /// Текст с автоопределением кодировки UTF-8 / Windows-1251.
    string ReadText(string path);

    /// Текст XML с учётом кодировки из его заголовка.
    string ReadXmlText(string path);

    /// Поиск файла по имени: в корне пакета, иначе на один уровень глубже.
    /// Возвращает путь или null.
    string? Find(string fileName);
}
