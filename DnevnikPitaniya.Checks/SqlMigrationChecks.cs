using DnevnikPitaniya;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

// Запускается только явно: dotnet run --project DnevnikPitaniya.Checks -- --sql
internal static class SqlMigrationChecks
{
    public static async Task RunAsync()
    {
        foreach (bool legacy in new[] { false, true })
        {
            string databaseName = "DnevnikPitaniya_Checks_" + Guid.NewGuid().ToString("N");
            var connection = new SqlConnectionStringBuilder
            {
                DataSource = @"(localdb)\MSSQLLocalDB",
                InitialCatalog = databaseName,
                IntegratedSecurity = true,
                TrustServerCertificate = true,
                ConnectTimeout = 5
            };
            using var db = new DiaryDbContext(new DbContextOptionsBuilder<DiaryDbContext>()
                .UseSqlServer(connection.ConnectionString).Options);
            bool created = false;
            try
            {
                int profileId = 0, productId = 0, entryId = 0;
                if (legacy)
                {
                    // База старого приложения без __EFMigrationsHistory.
                    await db.Database.EnsureCreatedAsync();
                    created = true;
                    var profile = new UserProfile { Name = "Migration test", Weight = 73 };
                    var product = new ProductInfo("Saved product", 100, 5, 2, 15);
                    db.Profiles.Add(profile);
                    db.Products.Add(product);
                    await db.SaveChangesAsync();
                    var entry = new DiaryEntry
                    {
                        UserProfileId = profile.Id, Product = product.Name,
                        Meal = "Обед", Mass = 120, Calories = 120
                    };
                    db.Entries.Add(entry);
                    await db.SaveChangesAsync();
                    profileId = profile.Id; productId = product.Id; entryId = entry.Id;
                    db.ChangeTracker.Clear();
                    // Имитируем версию до ручных норм, категорий и истории веса.
                    await db.Database.ExecuteSqlRawAsync("""
                        DROP TABLE dbo.Measurements;
                        ALTER TABLE dbo.Profiles DROP COLUMN CustomCalories, CustomProtein, CustomFat, CustomCarbs;
                        ALTER TABLE dbo.Products DROP COLUMN Category;
                        """);
                }
                else
                {
                    // Создаём только пустую БД, таблицы создаёт миграция.
                    await db.GetServiceCreator().CreateAsync();
                    created = true;
                }
                await db.Database.MigrateAsync();
                await db.Database.MigrateAsync(); // повторный запуск не меняет данные
                if ((await db.Database.GetAppliedMigrationsAsync()).Count() != 2)
                    throw new Exception("Initial migration not recorded");
                if (legacy)
                {
                    var profile = await db.Profiles.AsNoTracking().SingleAsync();
                    var product = await db.Products.AsNoTracking().SingleAsync();
                    var entry = await db.Entries.AsNoTracking().SingleAsync();
                    if (profile.Id != profileId || profile.Name != "Migration test" || profile.Weight != 73 ||
                        product.Id != productId || product.Category != "Другое" ||
                        entry.Id != entryId || entry.UserProfileId != profileId || entry.Calories != 120)
                        throw new Exception("Legacy data was changed");
                }
                else
                {
                    db.Profiles.Add(new UserProfile { Name = "New database test" });
                    await db.SaveChangesAsync();
                }
                _ = await db.Measurements.CountAsync();
                Console.WriteLine(legacy
                    ? "PASS SQL legacy upgrade preserves rows and identifiers"
                    : "PASS SQL fresh database migration");
            }
            finally
            {
                // Удаляется только временная БД, имя которой сгенерировано этой проверкой.
                if (created && databaseName.StartsWith("DnevnikPitaniya_Checks_", StringComparison.Ordinal) &&
                    Guid.TryParseExact(databaseName["DnevnikPitaniya_Checks_".Length..], "N", out _))
                    await db.Database.EnsureDeletedAsync();
            }
        }
    }

    private static Microsoft.EntityFrameworkCore.Storage.IRelationalDatabaseCreator GetServiceCreator(
        this DiaryDbContext db) =>
        Microsoft.EntityFrameworkCore.Infrastructure.AccessorExtensions
            .GetService<Microsoft.EntityFrameworkCore.Storage.IRelationalDatabaseCreator>(db);
}
