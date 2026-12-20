// Конвертер пакетов задач. Задание 2.

using System.Text;
using ProblemConverter.Abstractions;

namespace ProblemConverter.Packages;

/// Запись пакета в каталог файловой системы.
public sealed class DirectoryPackageWriter : IPackageWriter
{
    private readonly string _root;
    private readonly HashSet<string> _written = new(StringComparer.OrdinalIgnoreCase);

    public DirectoryPackageWriter(string root)
    {
        _root = root;
        Directory.CreateDirectory(root);
    }

    public string Description => $"каталог {_root}";

    public IReadOnlyCollection<string> Written => _written;

    public void WriteBytes(string path, byte[] content)
    {
        var full = Path.Combine(_root, path.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllBytes(full, content);
        _written.Add(path.Replace('\\', '/'));
    }

    public void WriteText(string path, string text) =>
        WriteBytes(path, new UTF8Encoding(false).GetBytes(text));

    public void Dispose() { }
}
