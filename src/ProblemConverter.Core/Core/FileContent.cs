// Конвертер пакетов задач. Задание 2.

namespace ProblemConverter.Core;

/// Содержимое файла пакета, читаемое «по требованию».
/// Позволяет моделировать задачу, не загружая в память все тесты сразу.
public interface IFileContent
{
    /// Исходное имя файла (без каталогов) — используется при записи.
    string FileName { get; }

    byte[] Read();
}

/// Файл, физически лежащий во входном пакете.
public sealed class PackageFileContent : IFileContent
{
    private readonly Abstractions.IPackageReader _package;
    private readonly string _path;

    public PackageFileContent(Abstractions.IPackageReader package, string path)
    {
        _package = package;
        _path = path;
    }

    public string Path => _path;
    public string FileName => _path.Split('/').Last();
    public byte[] Read() => _package.ReadBytes(_path);
}

/// Файл, который объявлен в описании задачи, но физически отсутствует в пакете.
/// Объявление — это тоже данные: формат-получатель сохранит ссылку на файл,
/// даже если самого файла перенести нечего.
public sealed class MissingFileContent : IFileContent
{
    public MissingFileContent(string fileName) => FileName = fileName;

    public string FileName { get; }

    public byte[] Read() =>
        throw new InvalidOperationException(
            $"Файл {FileName} объявлен в описании, но отсутствует в пакете-источнике");
}

/// Файл, сформированный самим конвертером (например, текст условия из STML).
public sealed class InlineFileContent : IFileContent
{
    private readonly byte[] _bytes;

    public InlineFileContent(string fileName, byte[] bytes)
    {
        FileName = fileName;
        _bytes = bytes;
    }

    public InlineFileContent(string fileName, string text)
        : this(fileName, new System.Text.UTF8Encoding(false).GetBytes(text)) { }

    public string FileName { get; }
    public byte[] Read() => _bytes;
}
