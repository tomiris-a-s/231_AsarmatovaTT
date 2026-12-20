// Конвертер пакетов задач. Задание 2.

using ProblemConverter.Core;

namespace ProblemConverter.Abstractions;

/// Читатель одного формата пакета: превращает пакет в <see cref="Problem"/>.
/// Новый формат добавляется новой реализацией — без изменения существующего кода (OCP).
public interface IProblemReader
{
    /// Имя формата (KRSU, PCMS2, CATS).
    string Format { get; }

    /// Похож ли пакет на этот формат — для автоопределения.
    bool CanRead(IPackageReader package);

    Problem Read(IPackageReader package, ILog log);
}
