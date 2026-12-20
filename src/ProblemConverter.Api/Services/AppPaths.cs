//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

namespace ProblemConverter.Api.Services;

/// Папки, которыми пользуется приложение. Все пути считаются от корня
/// приложения, а папку модулей можно переназначить в настройках.
public sealed class AppPaths
{
    public AppPaths(IWebHostEnvironment environment, IConfiguration configuration)
    {
        Root = environment.ContentRootPath;

        DataDirectory = Resolve(configuration["Storage:DataDirectory"] ?? "data");
        UploadsDirectory = Path.Combine(DataDirectory, "uploads");
        ConversionsDirectory = Path.Combine(DataDirectory, "conversions");

        // Папка модулей по умолчанию лежит рядом с решением, чтобы в неё
        // можно было просто положить файл и перечитать список.
        PluginsDirectory = Resolve(configuration["Plugins:Directory"] ?? "../../plugins");

        foreach (var directory in new[]
                 { DataDirectory, UploadsDirectory, ConversionsDirectory, PluginsDirectory })
            Directory.CreateDirectory(directory);
    }

    public string Root { get; }
    public string DataDirectory { get; }
    public string UploadsDirectory { get; }
    public string ConversionsDirectory { get; }
    public string PluginsDirectory { get; }

    private string Resolve(string path) =>
        Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(Root, path));
}
