// Конвертер пакетов задач. Задание 2.

using ProblemConverter.Abstractions;

namespace ProblemConverter.Packages;

/// Общая часть читателей пакета: декодирование текста и поиск файлов.
public abstract class PackageReaderBase : IPackageReader
{
    public abstract string Description { get; }
    public abstract IReadOnlyList<string> Files { get; }
    public abstract byte[] ReadBytes(string path);

    public virtual void Dispose() { }

    public bool Exists(string path) =>
        Files.Any(f => f.Equals(path, StringComparison.OrdinalIgnoreCase));

    public string ReadText(string path) => TextDecoder.Decode(ReadBytes(path));

    public string ReadXmlText(string path) => TextDecoder.DecodeXml(ReadBytes(path));

    public string? Find(string fileName)
    {
        var files = Files;
        return files.FirstOrDefault(f => f.Equals(fileName, StringComparison.OrdinalIgnoreCase))
            ?? files.FirstOrDefault(f => f.Count(c => c == '/') == 1 &&
                   f.EndsWith("/" + fileName, StringComparison.OrdinalIgnoreCase));
    }
}
