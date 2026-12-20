//Асарматова Томирис, ЕПИ-2-23.  Конвертер пакетов задач. Задание 3.

using System.Text.Json;
using ProblemConverter.Api.Services;

namespace ProblemConverter.Api.Auth;

/// Хранилище учётных записей в JSON-файле рядом с приложением.
/// Для учебного приложения этого достаточно, а переход на базу данных
/// потребует заменить только этот класс.
public sealed class UserStore
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly string _file;
    private readonly object _lock = new();
    private readonly Dictionary<string, User> _users = new(StringComparer.OrdinalIgnoreCase);

    public UserStore(AppPaths paths)
    {
        _file = Path.Combine(paths.DataDirectory, "users.json");
        Load();
        SeedIfEmpty();
    }

    public IReadOnlyList<User> All()
    {
        lock (_lock) return _users.Values.OrderBy(u => u.UserName).ToList();
    }

    public User? Find(string userName)
    {
        lock (_lock) return _users.GetValueOrDefault(userName);
    }

    /// Заводит пользователя. Возвращает null, если имя уже занято.
    public User? Add(string userName, string password, string role, IEnumerable<ConversionRight> rights)
    {
        lock (_lock)
        {
            if (_users.ContainsKey(userName)) return null;

            var user = new User
            {
                UserName = userName,
                PasswordHash = PasswordHasher.Hash(password),
                Role = role,
                Rights = rights.ToList()
            };

            _users[userName] = user;
            Save();
            return user;
        }
    }

    /// Заменяет набор прав пользователя.
    public User? SetRights(string userName, IEnumerable<ConversionRight> rights)
    {
        lock (_lock)
        {
            if (!_users.TryGetValue(userName, out var user)) return null;

            user.Rights = rights.ToList();
            Save();
            return user;
        }
    }

    public User? SetRole(string userName, string role)
    {
        lock (_lock)
        {
            if (!_users.TryGetValue(userName, out var user)) return null;

            user.Role = role;
            Save();
            return user;
        }
    }

    public bool SetPassword(string userName, string password)
    {
        lock (_lock)
        {
            if (!_users.TryGetValue(userName, out var user)) return false;

            user.PasswordHash = PasswordHasher.Hash(password);
            Save();
            return true;
        }
    }

    /// Удаляет пользователя. Последнего администратора удалить нельзя.
    public bool Remove(string userName)
    {
        lock (_lock)
        {
            if (!_users.TryGetValue(userName, out var user)) return false;
            if (user.IsAdmin && _users.Values.Count(u => u.IsAdmin) == 1) return false;

            _users.Remove(userName);
            Save();
            return true;
        }
    }

    public User? Authenticate(string userName, string password)
    {
        var user = Find(userName);
        return user is not null && PasswordHasher.Verify(password, user.PasswordHash) ? user : null;
    }

    private void Load()
    {
        if (!File.Exists(_file)) return;

        try
        {
            var users = JsonSerializer.Deserialize<List<User>>(File.ReadAllText(_file), Json);
            foreach (var user in users ?? new List<User>())
                _users[user.UserName] = user;
        }
        catch (JsonException)
        {
            // Испорченный файл не должен мешать запуску: начинаем с заготовки.
        }
    }

    private void Save() =>
        File.WriteAllText(_file, JsonSerializer.Serialize(_users.Values.ToList(), Json));

    /// Пароль учётных записей, заводимых при первом запуске.
    /// Короткий и одинаковый, чтобы было удобно смотреть работу;
    /// для настоящей работы его нужно сменить.
    public const string SeedPassword = "123";

    /// При первом запуске заводятся администратор и демонстрационный
    /// пользователь, иначе в приложение нельзя было бы войти.
    private void SeedIfEmpty()
    {
        lock (_lock)
        {
            if (_users.Count > 0) return;

            _users["admin"] = new User
            {
                UserName = "admin",
                PasswordHash = PasswordHasher.Hash(SeedPassword),
                Role = Roles.Admin
            };

            _users["user"] = new User
            {
                UserName = "user",
                PasswordHash = PasswordHasher.Hash(SeedPassword),
                Role = Roles.User,
                Rights = { new ConversionRight("PCMS2", "KRSU") }
            };

            Save();
        }
    }
}
