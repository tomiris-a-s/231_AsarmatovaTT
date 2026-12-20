//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using ProblemConverter.Abstractions;
using ProblemConverter.Plugins;

namespace ProblemConverter.Formats.Pcms2;

/// Модуль преобразования пакетов PCMS2 (формат Polygon).
public sealed class Pcms2Plugin : IConversionPlugin
{
    public string Name => "Формат PCMS2";

    public string Version => "1.0";

    public string Description =>
        "Пакеты PCMS2: описание problem.xml в двух вариантах (polygon и скриптовый), " +
        "наборы тестов, группы, решения с вердиктами, чекер с собранным файлом.";

    public IEnumerable<IProblemReader> Readers => new IProblemReader[] { new Pcms2Reader() };

    public IEnumerable<IProblemWriter> Writers => new IProblemWriter[] { new Pcms2Writer() };
}
