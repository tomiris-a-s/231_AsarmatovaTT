// Конвертер пакетов задач. Задание 2.

using System.Xml.Linq;
using ProblemConverter.Abstractions;

namespace ProblemConverter.Common;

/// Мелкие удобства для работы с XML описаниями пакетов.
public static class XmlHelp
{
    /// Значение атрибута или null.
    public static string? Attr(this XElement element, string name) => (string?)element.Attribute(name);

    /// Непустое значение атрибута или null.
    public static string? AttrNotEmpty(this XElement element, string name) =>
        element.Attr(name) is { Length: > 0 } value ? value : null;

    /// Текст дочернего элемента или null.
    public static string? ChildText(this XElement element, string name) =>
        element.Element(name)?.Value.Trim() is { Length: > 0 } value ? value : null;

    public static XDocument Load(IPackageReader package, string path) =>
        XDocument.Parse(package.ReadXmlText(path));

    /// Имя корневого элемента XML или null, если файл не читается как XML.
    public static string? RootName(IPackageReader package, string path)
    {
        try { return Load(package, path).Root?.Name.LocalName; }
        catch (System.Xml.XmlException) { return null; }
        catch (InvalidDataException) { return null; }
    }

    /// XML-документ в виде текста с объявлением кодировки UTF-8 и отступами.
    public static string ToText(XDocument document)
    {
        var settings = new System.Xml.XmlWriterSettings
        {
            Indent = true,
            IndentChars = "    ",
            Encoding = new System.Text.UTF8Encoding(false),
            OmitXmlDeclaration = false
        };

        // XmlWriter берёт кодировку для объявления у writer-а, а не из настроек,
        // поэтому StringWriter должен сообщать именно UTF-8.
        using var buffer = new Utf8StringWriter();
        using (var writer = System.Xml.XmlWriter.Create(buffer, settings))
            document.Save(writer);
        return buffer.ToString();
    }

    /// StringWriter, сообщающий о кодировке UTF-8.
    private sealed class Utf8StringWriter : StringWriter
    {
        public override System.Text.Encoding Encoding { get; } = new System.Text.UTF8Encoding(false);
    }
}
