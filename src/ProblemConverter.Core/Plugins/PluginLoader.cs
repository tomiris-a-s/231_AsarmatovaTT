//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using System.Reflection;
using System.Runtime.Loader;

namespace ProblemConverter.Plugins;

/// Поиск и загрузка модулей преобразования из папки рядом с приложением.
/// Новый модуль появляется в приложении после повторного просмотра папки —
/// перезапуск не нужен.
public sealed class PluginLoader
{
    private readonly string _directory;

    public PluginLoader(string directory) => _directory = directory;

    /// Папка, в которой приложение ищет модули.
    public string Directory => _directory;

    /// Просматривает папку и загружает все найденные модули.
    public PluginScanResult Scan()
    {
        var plugins = new List<LoadedPlugin>();
        var failed = new List<FailedPlugin>();

        if (!System.IO.Directory.Exists(_directory))
            return new PluginScanResult(plugins, failed);

        foreach (var file in System.IO.Directory.EnumerateFiles(_directory, "*.dll")
                                 .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var found = Load(file).ToList();

                if (found.Count == 0)
                    continue; // Обычная библиотека рядом с модулями — не ошибка.

                plugins.AddRange(found);
            }
            catch (Exception e) when (e is BadImageFormatException or FileLoadException
                                        or ReflectionTypeLoadException or TypeLoadException
                                        or MissingMethodException or TargetInvocationException)
            {
                failed.Add(new FailedPlugin(Path.GetFileName(file), Describe(e)));
            }
        }

        return new PluginScanResult(plugins, failed);
    }

    /// Загружает один файл и достаёт из него все модули преобразования.
    private static IEnumerable<LoadedPlugin> Load(string file)
    {
        var context = new PluginLoadContext(file);
        var assembly = context.LoadFromAssemblyPath(Path.GetFullPath(file));
        var name = Path.GetFileName(file);
        var now = DateTimeOffset.Now;

        foreach (var type in assembly.GetExportedTypes())
        {
            if (type.IsAbstract || type.IsInterface) continue;
            if (!typeof(IConversionPlugin).IsAssignableFrom(type)) continue;
            if (type.GetConstructor(Type.EmptyTypes) is null) continue;

            if (Activator.CreateInstance(type) is IConversionPlugin plugin)
                yield return new LoadedPlugin(plugin, name, now);
        }
    }

    private static string Describe(Exception e) =>
        e is ReflectionTypeLoadException load
            ? string.Join("; ", load.LoaderExceptions.Where(x => x is not null).Select(x => x!.Message).Distinct())
            : e.Message;

    /// Контекст загрузки модуля. Контракты (ядро конвертера) берутся из
    /// приложения-хозяина: иначе типы в модуле и в приложении не совпали бы
    /// и модуль нельзя было бы привести к IConversionPlugin.
    private sealed class PluginLoadContext : AssemblyLoadContext
    {
        private readonly AssemblyDependencyResolver _resolver;

        public PluginLoadContext(string pluginPath)
            : base($"plugin:{Path.GetFileNameWithoutExtension(pluginPath)}", isCollectible: false) =>
            _resolver = new AssemblyDependencyResolver(Path.GetFullPath(pluginPath));

        protected override Assembly? Load(AssemblyName assemblyName)
        {
            // Уже загруженное приложением берём у него — общие типы.
            if (Default.Assemblies.Any(a => a.GetName().Name == assemblyName.Name))
                return null;

            var path = _resolver.ResolveAssemblyToPath(assemblyName);
            return path is null ? null : LoadFromAssemblyPath(path);
        }

        protected override IntPtr LoadUnmanagedDll(string unmanagedDllName)
        {
            var path = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
            return path is null ? IntPtr.Zero : LoadUnmanagedDllFromPath(path);
        }
    }
}
