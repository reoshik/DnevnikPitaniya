using Microsoft.EntityFrameworkCore;
using System.IO;
using System.Text.Json;

namespace DnevnikPitaniya;

// Логическая резервная копия всех данных приложения, независимо от расположения SQL Server.
public sealed class BackupService
{
    public async Task ExportAsync(string path)
    {
        using var db = new DiaryDbContext();
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var backup = new BackupData(1, DateTime.UtcNow,
            await db.Profiles.AsNoTracking().ToListAsync(),
            await db.Products.AsNoTracking().ToListAsync(),
            await db.Entries.AsNoTracking().ToListAsync(),
            await db.Measurements.AsNoTracking().ToListAsync());
        Validate(backup);
        string json = JsonSerializer.Serialize(backup, new JsonSerializerOptions { WriteIndented = true });
        await transaction.CommitAsync();
        await AtomicFile.WriteTextAsync(path, json);
    }

    public async Task<BackupData> ReadAsync(string path)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length > 50 * 1024 * 1024)
            throw new InvalidDataException("Файл больше 50 МБ.");
        BackupData data;
        try
        {
            data = await JsonSerializer.DeserializeAsync<BackupData>(stream)
                ?? throw new InvalidDataException("Резервная копия пуста.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("Не удалось прочитать резервную копию: файл повреждён или имеет неверный формат.", ex);
        }
        Validate(data);
        return data;
    }

    public static void Validate(BackupData? data)
    {
        if (data == null || data.Version != 1 || data.Profiles == null || data.Products == null ||
            data.Entries == null || data.Measurements == null || data.Profiles.Count == 0)
            throw new InvalidDataException("Неподдерживаемая или неполная резервная копия.");
        if (data.Profiles.Any(x => x == null) || data.Products.Any(x => x == null) ||
            data.Entries.Any(x => x == null) || data.Measurements.Any(x => x == null))
            throw new InvalidDataException("В копии найдены пустые записи.");
        static bool Unique(IEnumerable<int> ids) =>
            ids.All(x => x > 0) && ids.Distinct().Count() == ids.Count();
        if (!Unique(data.Profiles.Select(x => x.Id)) || !Unique(data.Products.Select(x => x.Id)) ||
            !Unique(data.Entries.Select(x => x.Id)) || !Unique(data.Measurements.Select(x => x.Id)))
            throw new InvalidDataException("Некорректные идентификаторы.");
        var profiles = data.Profiles.Select(x => x.Id).ToHashSet();
        // decimal(18,4) в SQL Server: проверяем предел до начала замены базы.
        static bool Number(decimal value) => value >= 0 && value <= 99999999999999.9999m;
        if (data.Profiles.Any(x => string.IsNullOrWhiteSpace(x.Name) || x.Name.Trim().Length > 80 ||
            (x.PasswordHash != null && !PasswordHasher.IsValidFormat(x.PasswordHash)) ||
            x.Age < 18 || x.Age > 100 || x.Height < 100 || x.Height > 250 ||
            x.Weight < 30 || x.Weight > 400 || x.Activity < 0 || x.Activity > 4 ||
            x.Goal < 0 || x.Goal > 2 ||
            x.TargetWeight is < 30 or > 400 ||
            x.CustomCalories is <= 0 or > 20000 || x.CustomProtein is <= 0 or > 2000 ||
            x.CustomFat is <= 0 or > 2000 || x.CustomCarbs is <= 0 or > 5000))
            throw new InvalidDataException("В копии некорректные параметры профиля или нормы питания.");
        if (data.Products.Any(x => string.IsNullOrWhiteSpace(x.Name) ||
            x.Brand == null || string.IsNullOrWhiteSpace(x.Category) ||
            !Number(x.Calories) || !Number(x.Protein) || !Number(x.Fat) || !Number(x.Carbs)))
            throw new InvalidDataException("В копии некорректные названия, бренды, категории или КБЖУ продуктов.");
        string[] meals = ["Завтрак", "Обед", "Ужин", "Перекус"];
        if (data.Entries.Any(x => !profiles.Contains(x.UserProfileId) ||
            x.Mass < 0.0001m || !Number(x.Mass) || string.IsNullOrWhiteSpace(x.Product) ||
            !meals.Contains(x.Meal) || !Number(x.Calories) ||
            !Number(x.Protein) || !Number(x.Fat) || !Number(x.Carbs)))
            throw new InvalidDataException("В копии некорректные записи дневника или ссылки на профиль.");
        if (data.Measurements.Any(x => !profiles.Contains(x.UserProfileId) ||
            x.Weight < 30 || x.Weight > 400))
            throw new InvalidDataException("В копии некорректные измерения веса или ссылки на профиль.");
        if (data.Measurements.GroupBy(x => new { x.UserProfileId, Day = x.Date.Date }).Any(g => g.Count() > 1))
            throw new InvalidDataException("В копии несколько измерений веса одного профиля за один день.");
    }

    public async Task RestoreAsync(BackupData data)
    {
        Validate(data);
        // Новые объекты: исходные идентификаторы нужны только для восстановления связей.
        var copy = JsonSerializer.Deserialize<BackupData>(JsonSerializer.Serialize(data))!;
        using var db = new DiaryDbContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Measurements.ExecuteDeleteAsync();
        await db.Entries.ExecuteDeleteAsync();
        await db.Products.ExecuteDeleteAsync();
        await db.Profiles.ExecuteDeleteAsync();
        var ids = new Dictionary<int, int>();
        foreach (var profile in copy.Profiles)
        {
            int oldId = profile.Id;
            profile.Id = 0;
            db.Profiles.Add(profile);
            await db.SaveChangesAsync();
            ids[oldId] = profile.Id;
        }
        foreach (var product in copy.Products) product.Id = 0;
        foreach (var entry in copy.Entries)
        {
            entry.Id = 0;
            entry.UserProfileId = ids[entry.UserProfileId];
            entry.Date = entry.Date.Date;
        }
        foreach (var measurement in copy.Measurements)
        {
            measurement.Id = 0;
            measurement.UserProfileId = ids[measurement.UserProfileId];
            measurement.Date = measurement.Date.Date;
        }
        db.Products.AddRange(copy.Products);
        db.Entries.AddRange(copy.Entries);
        db.Measurements.AddRange(copy.Measurements);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
    public record BackupData(int Version, DateTime CreatedUtc, List<UserProfile> Profiles,
        List<ProductInfo> Products, List<DiaryEntry> Entries, List<WeightMeasurement> Measurements);
}
