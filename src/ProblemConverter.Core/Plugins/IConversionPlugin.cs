//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using ProblemConverter.Abstractions;

namespace ProblemConverter.Plugins;

/// Подключаемый модуль преобразования. Приложение не знает о форматах ничего:
/// оно находит модули в папке плагинов и спрашивает у каждого, что он умеет.
/// Чтобы добавить формат, достаточно положить рядом новую сборку.
public interface IConversionPlugin
{
    /// Имя модуля, видимое пользователю.
    string Name { get; }

    /// Версия модуля.
    string Version { get; }

    /// Короткое описание: что за формат и что модуль с ним делает.
    string Description { get; }

    /// Форматы, которые модуль умеет читать.
    IEnumerable<IProblemReader> Readers { get; }

    /// Форматы, которые модуль умеет записывать.
    IEnumerable<IProblemWriter> Writers { get; }
}
