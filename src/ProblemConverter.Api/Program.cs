//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.
// Веб-приложение: загрузка пакета, проверка, преобразование, скачивание.
// Форматы приходят подключаемыми модулями из папки plugins.

using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.Features;
using ProblemConverter.Abstractions;
using ProblemConverter.Api.Auth;
using ProblemConverter.Api.Services;
using ProblemConverter.Inspection;
using ProblemConverter.Packages;
using ProblemConverter.Plugins;

var builder = WebApplication.CreateBuilder(args);

// Пакеты бывают большими, поэтому ограничение на размер запроса поднято.
const long MaxUploadBytes = 200L * 1024 * 1024;

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = MaxUploadBytes;
});

builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = MaxUploadBytes);

// --- службы приложения ---------------------------------------------------

builder.Services.AddSingleton<AppPaths>();
builder.Services.AddSingleton<UserStore>();
builder.Services.AddSingleton<SessionStore>();
builder.Services.AddSingleton<PackageStore>();

// Хранилище пакетов файловой системы: его подменой можно научить приложение
// работать с другим видом хранилища, не трогая остальной код.
builder.Services.AddSingleton<IPackageStorage>(_ => new FileSystemPackageStorage());

builder.Services.AddSingleton(sp =>
    new PluginLoader(sp.GetRequiredService<AppPaths>().PluginsDirectory));
builder.Services.AddSingleton<PluginCatalog>();

builder.Services.AddSingleton<PackageInspector>();
builder.Services.AddSingleton<ConversionService>();
builder.Services.AddSingleton<ModuleInstaller>();

// Положенный в папку модуль подхватывается сам, без перезапуска.
builder.Services.AddHostedService<PluginFolderWatcher>();

// --- вход и роли ---------------------------------------------------------

builder.Services
    .AddAuthentication(TokenAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, TokenAuthenticationHandler>(
        TokenAuthenticationHandler.SchemeName, _ => { });

builder.Services.AddAuthorization();

// --- веб-часть -----------------------------------------------------------

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.Encoder =
            System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
    });

const string DevCors = "dev";
var devOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
                 ?? new[] { "http://localhost:5173", "http://127.0.0.1:5173" };

builder.Services.AddCors(options => options.AddPolicy(DevCors, policy => policy
    .WithOrigins(devOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .WithExposedHeaders("Content-Disposition")));

var app = builder.Build();

// Папки и список модулей готовятся до первого запроса.
var paths = app.Services.GetRequiredService<AppPaths>();
var catalog = app.Services.GetRequiredService<PluginCatalog>();

app.Logger.LogInformation("Папка модулей: {Directory}", paths.PluginsDirectory);
app.Logger.LogInformation("Подключено модулей: {Count} ({Names})",
    catalog.Plugins.Count,
    catalog.Plugins.Count == 0 ? "нет" : string.Join(", ", catalog.Plugins.Select(p => p.Name)));

foreach (var failed in catalog.Failed)
    app.Logger.LogWarning("Модуль {File} не загружен: {Error}", failed.FileName, failed.Error);

if (app.Environment.IsDevelopment())
    app.UseCors(DevCors);

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Собранный интерфейс отдаётся из wwwroot, если он туда положен:
// любой неизвестный путь возвращает index.html.
var indexFile = Path.Combine(app.Environment.WebRootPath ?? "", "index.html");
if (File.Exists(indexFile))
    app.MapFallbackToFile("index.html");

app.Run();
