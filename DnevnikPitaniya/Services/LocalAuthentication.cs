using Microsoft.EntityFrameworkCore;

namespace DnevnikPitaniya;

/// <summary>Вход и регистрация локальных профилей без хранения открытых паролей.</summary>
public sealed class LocalAuthentication(IProfilesRepository repository)
{
    public Task<List<UserProfile>> LoadProfilesAsync() => repository.LoadAsync();

    public static async Task PrepareDatabaseAsync()
    {
        using var db = new DiaryDbContext();
        await db.Database.MigrateAsync();
        if (!await db.Profiles.AnyAsync() && !await db.Products.AnyAsync())
        {
            db.Products.AddRange(InitialProducts.Create());
            await db.SaveChangesAsync();
        }
    }

    public async Task<UserProfile?> SignInAsync(int profileId, string password)
    {
        // Читаем актуальный хеш: пароль мог измениться после открытия окна.
        var profile = (await repository.LoadAsync()).FirstOrDefault(x => x.Id == profileId);
        if (profile == null || password.Length > 128) return null;
        bool accepted = profile.PasswordHash == null ||
            await Task.Run(() => PasswordHasher.Verify(password, profile.PasswordHash));
        return accepted ? profile : null;
    }

    public async Task<UserProfile?> SignInAsync(string name, string password)
    {
        var matches = (await repository.LoadAsync()).Where(x => string.Equals(x.Name.Trim(), name.Trim(),
            StringComparison.OrdinalIgnoreCase)).ToList();
        // Старые профили могут иметь одинаковые имена: проверяем пароль каждого,
        // но не выбираем случайный аккаунт при неоднозначном результате.
        UserProfile? result = null;
        foreach (var candidate in matches)
        {
            var accepted = await SignInAsync(candidate.Id, password);
            if (accepted == null) continue;
            if (result != null) return null;
            result = accepted;
        }
        return result;
    }

    public async Task<UserProfile> RegisterAsync(string name, string password, string confirmation)
    {
        name = name.Trim();
        if (name.Length is < 1 or > 80)
            throw new ArgumentException("Введите имя от 1 до 80 символов.");
        if (password.Length is < 8 or > 128)
            throw new ArgumentException("Пароль должен содержать от 8 до 128 символов.");
        if (password != confirmation) throw new ArgumentException("Пароли не совпадают.");
        if ((await repository.LoadAsync()).Any(x => string.Equals(x.Name.Trim(), name,
            StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Профиль с таким именем уже существует. Выберите другое имя.");
        var profile = new UserProfile { Name = name,
            PasswordHash = await Task.Run(() => PasswordHasher.Hash(password)) };
        await repository.CreateAsync(profile);
        return profile;
    }
}
