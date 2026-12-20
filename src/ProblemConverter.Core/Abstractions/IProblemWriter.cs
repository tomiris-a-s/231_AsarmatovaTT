// Конвертер пакетов задач. Задание 2.

using ProblemConverter.Core;

namespace ProblemConverter.Abstractions;

/// Писатель одного формата пакета: сохраняет <see cref="Problem"/> в пакет.
public interface IProblemWriter
{
    /// Имя формата (KRSU, PCMS2, CATS).
    string Format { get; }

    void Write(Problem problem, IPackageWriter package, ILog log);
}
