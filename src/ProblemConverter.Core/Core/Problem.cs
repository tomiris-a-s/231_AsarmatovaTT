// Конвертер пакетов задач. Задание 2.

namespace ProblemConverter.Core;

/// Единая (формато-независимая) модель задачи.
/// Читатели (<see cref="Abstractions.IProblemReader"/>) наполняют её,
/// писатели (<see cref="Abstractions.IProblemWriter"/>) — сохраняют в целевом формате.
/// Модель ничего не знает ни об одном конкретном формате.
public sealed class Problem
{
    /// Формат пакета-источника (KRSU, PCMS2, CATS).
    public string SourceFormat { get; set; } = "";

    /// Каталог задачи внутри пакета-источника с завершающим «/» («» — корень).
    /// Один архив может содержать несколько задач, и это граница нужной.
    public string SourceDirectory { get; set; } = "";

    /// Человекочитаемое название задачи.
    public string? Title { get; set; }

    /// Короткое (внутреннее) имя задачи — годится для имени каталога/файла.
    public string? ShortName { get; set; }

    /// Ограничение времени в миллисекундах.
    public int? TimeLimitMs { get; set; }

    /// Ограничение памяти в байтах.
    public long? MemoryLimitBytes { get; set; }

    /// Имя входного файла; null или пустая строка — стандартный ввод.
    public string? InputFile { get; set; }

    /// Имя выходного файла; null или пустая строка — стандартный вывод.
    public string? OutputFile { get; set; }

    /// Задача интерактивная.
    public bool IsInteractive { get; set; }

    /// Форма запуска решений: default, interactive, competitive.
    public string? RunMethod { get; set; }

    /// Версия/ревизия пакета.
    public string? Revision { get; set; }

    /// Название на английском, если формат хранит его отдельно.
    public string? TitleEn { get; set; }

    /// Ссылка на источник задачи.
    public string? Url { get; set; }

    /// Идентификатор задачи во внешней системе (ejudge extid: «polygon:72540»).
    public string? ExternalId { get; set; }

    /// Автор задачи.
    public string? Author { get; set; }

    /// Язык условия, как его называет формат-источник (ru, en, russian...).
    public string? Language { get; set; }

    /// Исходник чекера.
    public ResourceFile? Checker { get; set; }

    /// Имя стандартного чекера формата-источника (std::ncmp.cpp, std.testlib.1.1, $fc).
    public string? StandardChecker { get; set; }

    /// Стиль чекера: testlib / legacy / partial.
    public string? CheckerStyle { get; set; }

    public ResourceFile? Interactor { get; set; }
    public ResourceFile? Validator { get; set; }

    /// Решения задачи (с вердиктами в <see cref="ResourceFile.Tag"/>).
    public List<ResourceFile> Solutions { get; } = new();

    /// Файлы условия (tex, pdf, txt, html).
    public List<ResourceFile> Statements { get; } = new();

    /// Разбор задачи.
    public List<ResourceFile> Tutorials { get; } = new();

    /// Прочие ресурсы (testlib.h, olymp.sty, генераторы, картинки...).
    public List<ResourceFile> Resources { get; } = new();

    /// Разделы условия, если формат хранит текст внутри описания (CATS/STML).
    /// Форматы с условием-файлом пользуются списком Statements.
    public List<StatementPart> StatementParts { get; } = new();

    /// Ключевые слова / тематика задачи.
    public List<string> Keywords { get; } = new();

    /// Авторская оценка сложности задачи.
    public string? Difficulty { get; set; }

    /// Максимальный балл за задачу, если он задан явно.
    public string? MaxPoints { get; set; }

    /// Ограничение на объём записи в байтах.
    public long? WriteLimitBytes { get; set; }

    /// Число стресс-тестов и шаблон их имён, если формат их описывает.
    public int? StressCount { get; set; }
    public string? StressPathPattern { get; set; }

    public List<ProblemTest> Tests { get; } = new();
    public List<ProblemGroup> Groups { get; } = new();
    public List<SampleIo> Samples { get; } = new();

    /// Именованные свойства задачи, которые формат хранит парами ключ-значение
    /// (PCMS2 properties). Переносятся в тот же формат без изменений.
    public Dictionary<string, string> Properties { get; } = new();

    /// Сведения об оборудовании, на котором измерялись лимиты.
    public Dictionary<string, string> Environment { get; } = new();

    /// Поля формата-источника, которым нет места в модели.
    /// Попадают в отчёт о конвертации, чтобы информация не исчезала бесследно.
    public Dictionary<string, string> Notes { get; } = new();

    /// Группа по идентификатору.
    public ProblemGroup? FindGroup(string? id) =>
        id is null ? null : Groups.FirstOrDefault(g => g.Id == id);
}
