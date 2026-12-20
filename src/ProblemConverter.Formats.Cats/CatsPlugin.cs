//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using ProblemConverter.Abstractions;
using ProblemConverter.Plugins;

namespace ProblemConverter.Formats.Cats;

/// Модуль преобразования пакетов CATS.
public sealed class CatsPlugin : IConversionPlugin
{
    public string Name => "Формат CATS";

    public string Version => "1.0";

    public string Description =>
        "Пакеты CATS: XML-описание в корне архива, условие в разметке STML, " +
        "примеры, картинки, вложения, генераторы и наборы тестов.";

    public IEnumerable<IProblemReader> Readers => new IProblemReader[] { new CatsReader() };

    public IEnumerable<IProblemWriter> Writers => new IProblemWriter[] { new CatsWriter() };
}
