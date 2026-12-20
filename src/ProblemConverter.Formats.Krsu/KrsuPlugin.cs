//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using ProblemConverter.Abstractions;
using ProblemConverter.Plugins;

namespace ProblemConverter.Formats.Krsu;

/// Модуль преобразования пакетов КРСУ: читает и записывает testinfo.xml.
public sealed class KrsuPlugin : IConversionPlugin
{
    public string Name => "Формат КРСУ";

    public string Version => "1.0";

    public string Description =>
        "Пакеты КРСУ: описание testinfo.xml, тесты файлами inputNN.txt и outputNN.txt, " +
        "группы с баллами и зависимостями.";

    public IEnumerable<IProblemReader> Readers => new IProblemReader[] { new KrsuReader() };

    public IEnumerable<IProblemWriter> Writers => new IProblemWriter[] { new KrsuWriter() };
}
