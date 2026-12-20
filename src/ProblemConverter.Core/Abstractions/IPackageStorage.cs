// Конвертер пакетов задач. Задание 2.

namespace ProblemConverter.Abstractions;

/// Хранилище пакетов: открывает пакет-источник и создаёт пакет-получатель.
/// Благодаря этому интерфейсу сценарий конвертации не знает, лежит пакет
/// в файловой системе, в архиве или где-то ещё (DIP).
public interface IPackageStorage
{
    /// Открывает пакет для чтения.
    IPackageReader Open(string path);

    /// Создаёт пакет для записи.
    IPackageWriter Create(string path);
}
