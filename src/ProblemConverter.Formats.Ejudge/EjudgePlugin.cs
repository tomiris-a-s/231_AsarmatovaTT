//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using ProblemConverter.Abstractions;
using ProblemConverter.Plugins;

namespace ProblemConverter.Formats.Ejudge;

/// Модуль преобразования пакетов ejudge.
public sealed class EjudgePlugin : IConversionPlugin
{
    public string Name => "Формат EJUDGE";

    public string Version => "1.0";

    public string Description =>
        "Пакеты ejudge: описание problem.cfg, группы тестов в valuer.cfg со своей " +
        "грамматикой, тесты по шаблонам имён, решения с вердиктами в именах файлов.";

    public IEnumerable<IProblemReader> Readers => new IProblemReader[] { new EjudgeReader() };

    public IEnumerable<IProblemWriter> Writers => new IProblemWriter[] { new EjudgeWriter() };
}
