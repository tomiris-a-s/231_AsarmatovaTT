// Конвертер пакетов задач. Задание 2.

namespace ProblemConverter.Core;

/// Роль вспомогательного файла в пакете. Писатель формата, который такую роль
/// описывает, восстанавливает соответствующий элемент; остальные просто
/// переносят файл.
public static class ResourceRoles
{
    public const string Other = "other";
    public const string Picture = "picture";
    public const string Attachment = "attachment";
    public const string Generator = "generator";
    public const string Visualizer = "visualizer";
    public const string Linter = "linter";
    public const string Module = "module";

    /// Вспомогательный файл сборки задачи: testlib.h, olymp.sty, шаблон условия.
    public const string Resource = "resource";

    /// Документ о задаче: описание, разбор в виде текста.
    public const string Document = "document";

    /// Исполняемый объект задачи с исходником и собранным файлом.
    public const string Executable = "executable";
}

/// Вспомогательный файл задачи: исходник чекера, решение, условие, картинка и т.п.
/// <param name="FileName">Имя файла, под которым его стоит сохранить.</param>
/// <param name="Content">Содержимое.</param>
/// <param name="Tag">Пометка формата-источника (для решений — вердикт: accepted / wrong-answer...).</param>
/// <param name="SourceType">Тип/язык исходника в терминах формата-источника (cpp.g++17 и т.п.).</param>
public sealed record ResourceFile(
    string FileName,
    IFileContent Content,
    string? Tag = null,
    string? SourceType = null)
{
    /// Идентификатор объекта в формате-источнике (CATS ссылается на картинки
    /// и генераторы по имени, а не по пути).
    public string? Name { get; init; }

    /// Путь файла в пакете-источнике. При конвертации в тот же формат
    /// раскладка файлов сохраняется, чтобы ссылки в описании остались верными.
    public string? SourcePath { get; init; }

    /// Роль файла из <see cref="ResourceRoles"/>.
    public string Role { get; init; } = ResourceRoles.Other;

    /// Атрибуты, специфичные для роли: stage у линтера, type у модуля,
    /// лимиты у генератора. Переносятся как есть.
    public IReadOnlyDictionary<string, string> Attributes { get; init; }
        = new Dictionary<string, string>();

    /// Скомпилированный файл, если он есть в пакете-источнике.
    /// Форматы, запускающие готовую программу (КРСУ), берут именно его,
    /// а форматы, хранящие исходники (PCMS2, CATS), — само поле FileName.
    public ResourceFile? Binary { get; init; }

    /// Файл для форматов, которым нужна готовая программа: сначала собранная,
    /// иначе исходник.
    public ResourceFile Executable => Binary ?? this;

    /// Файл есть в пакете, а не только объявлен в описании.
    public bool IsAvailable => Content is not MissingFileContent;

    /// Собственные тесты инструмента (чекера, валидатора), если формат их описывает.
    public ToolTestset? SelfTests { get; init; }
}
