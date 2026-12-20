//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using ProblemConverter.Abstractions;

namespace ProblemConverter.Formats;

/// Набор форматов, которыми приложение умеет пользоваться прямо сейчас.
/// Состав берётся из подключённых модулей, поэтому здесь нет ни одного
/// упоминания конкретного формата.
public sealed class FormatRegistry
{
    private readonly List<IProblemReader> _readers;
    private readonly List<IProblemWriter> _writers;

    public FormatRegistry(IEnumerable<IProblemReader> readers, IEnumerable<IProblemWriter> writers)
    {
        _readers = readers.ToList();
        _writers = writers.ToList();
    }

    /// Пустой набор: модулей нет.
    public static FormatRegistry Empty { get; } =
        new(Array.Empty<IProblemReader>(), Array.Empty<IProblemWriter>());

    public IReadOnlyList<IProblemReader> Readers => _readers;
    public IReadOnlyList<IProblemWriter> Writers => _writers;

    /// Имена форматов, доступных для чтения.
    public IEnumerable<string> ReadableFormats => _readers.Select(r => r.Format);

    /// Имена форматов, доступных для записи.
    public IEnumerable<string> WritableFormats => _writers.Select(w => w.Format);

    public IProblemReader? Reader(string format) =>
        _readers.FirstOrDefault(r => r.Format.Equals(format, StringComparison.OrdinalIgnoreCase));

    public IProblemWriter? Writer(string format) =>
        _writers.FirstOrDefault(w => w.Format.Equals(format, StringComparison.OrdinalIgnoreCase));

    /// Определение формата пакета по его содержимому.
    public IProblemReader? Detect(IPackageReader package) =>
        _readers.FirstOrDefault(r => r.CanRead(package));
}
