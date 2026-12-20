// Конвертер пакетов задач. Задание 2.

using System.IO.Compression;
using System.Text;
using ProblemConverter.Abstractions;

namespace ProblemConverter.Packages;

/// Запись пакета в ZIP-архив.
public sealed class ZipPackageWriter : IPackageWriter
{
    private readonly ZipArchive _archive;
    private readonly string _path;
    private readonly HashSet<string> _written = new(StringComparer.OrdinalIgnoreCase);

    public ZipPackageWriter(string path)
    {
        _path = path;
        var directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        _archive = ZipFile.Open(path, ZipArchiveMode.Create);
    }

    public string Description => $"архив {_path}";

    public IReadOnlyCollection<string> Written => _written;

    public void WriteBytes(string path, byte[] content)
    {
        var entry = _archive.CreateEntry(path, CompressionLevel.Optimal);
        using (var stream = entry.Open())
            stream.Write(content, 0, content.Length);

        _written.Add(path.Replace('\\', '/'));
    }

    public void WriteText(string path, string text) =>
        WriteBytes(path, new UTF8Encoding(false).GetBytes(text));

    public void Dispose() => _archive.Dispose();
}
