//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using System.Text;
using System.Text.RegularExpressions;

namespace ProblemConverter.Packages;

/// Декодирование текстовых файлов пакета (UTF-8 / Windows-1251 / кодировка из XML).
public static class TextDecoder
{
    private static readonly Regex ControlChars =
        new(@"[\x00-\x08\x0B\x0C\x0E-\x1F]", RegexOptions.Compiled);

    private static readonly Regex XmlEncoding =
        new(@"encoding\s*=\s*[""']([^""']+)[""']", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    static TextDecoder()
    {
        // Windows-1251 и другие однобайтовые кодировки в .NET доступны только
        // после подключения этого поставщика. Ядро делает это само, чтобы не
        // зависеть от того, вспомнило ли об этом приложение-хозяин.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    /// UTF-8 (строго), а при ошибке — Windows-1251.
    public static string Decode(byte[] bytes)
    {
        string text;

        try { text = new UTF8Encoding(false, true).GetString(bytes); }
        catch (DecoderFallbackException) { text = Fallback().GetString(bytes); }

        return text.TrimStart('﻿');
    }

    /// Кодировка берётся из объявления XML, иначе как в <see cref="Decode"/>.
    public static string DecodeXml(byte[] bytes)
    {
        var head = Encoding.ASCII.GetString(bytes, 0, Math.Min(bytes.Length, 256));
        var match = XmlEncoding.Match(head);

        var text = match.Success && TryGetEncoding(match.Groups[1].Value, out var encoding)
            ? encoding.GetString(bytes)
            : Decode(bytes);

        return ControlChars.Replace(text.TrimStart('﻿'), "");
    }

    /// Кодировка по имени из объявления XML.
    private static bool TryGetEncoding(string name, out Encoding encoding)
    {
        try
        {
            encoding = Encoding.GetEncoding(name);
            return true;
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException)
        {
            encoding = Encoding.UTF8;
            return false;
        }
    }

    /// Запасная однобайтовая кодировка. Если поставщик почему-то недоступен,
    /// берётся Latin-1: он есть всегда и не теряет байты.
    private static Encoding Fallback()
    {
        try { return Encoding.GetEncoding(1251); }
        catch (Exception e) when (e is ArgumentException or NotSupportedException)
        {
            return Encoding.Latin1;
        }
    }
}
