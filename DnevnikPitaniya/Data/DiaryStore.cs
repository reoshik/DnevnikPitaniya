using Microsoft.EntityFrameworkCore;

namespace DnevnikPitaniya;

public sealed class DiaryStore
{
    public async Task<(UserProfile Profile, List<ProductInfo> Products, List<DiaryEntry> Entries)>
        LoadAsync(IEnumerable<ProductInfo> initialProducts)
    {
        using var db = new DiaryDbContext();
        // Первая версия схемы; миграции будут добавлены при расширении модели.
        await db.Database.EnsureCreatedAsync();
        await db.Database.ExecuteSqlRawAsync("""
IF COL_LENGTH('dbo.Products', 'Category') IS NULL ALTER TABLE dbo.Products ADD Category nvarchar(100) NOT NULL CONSTRAINT DF_Products_Category DEFAULT N'Другое';
IF COL_LENGTH('dbo.Profiles', 'CustomCalories') IS NULL ALTER TABLE dbo.Profiles ADD CustomCalories decimal(18,4) NULL;
IF COL_LENGTH('dbo.Profiles', 'CustomProtein') IS NULL ALTER TABLE dbo.Profiles ADD CustomProtein decimal(18,4) NULL;
IF COL_LENGTH('dbo.Profiles', 'CustomFat') IS NULL ALTER TABLE dbo.Profiles ADD CustomFat decimal(18,4) NULL;
IF COL_LENGTH('dbo.Profiles', 'CustomCarbs') IS NULL ALTER TABLE dbo.Profiles ADD CustomCarbs decimal(18,4) NULL;
""");
        var profile = await db.Profiles.OrderBy(p => p.Id).FirstOrDefaultAsync();
        if (profile == null)
        {
            profile = new UserProfile();
            db.Profiles.Add(profile);
            db.Products.AddRange(initialProducts);
            await db.SaveChangesAsync();
        }
        DateTime today = DateTime.Today;
        return (profile, await db.Products.AsNoTracking().OrderBy(p => p.Name).ToListAsync(),
            await db.Entries.AsNoTracking()
                .Where(e => e.UserProfileId == profile.Id && e.Date == today).ToListAsync());
    }

    public async Task<List<DiaryEntry>> LoadEntriesAsync(int profileId, DateTime date)
    {
        using var db = new DiaryDbContext();
        DateTime start = date.Date, end = start.AddDays(1);
        return await db.Entries.AsNoTracking()
            .Where(e => e.UserProfileId == profileId && e.Date >= start && e.Date < end)
            .OrderBy(e => e.Id).ToListAsync();
    }

    public async Task UpdateEntryAsync(DiaryEntry entry)
    {
        using var db = new DiaryDbContext();
        db.Entries.Update(entry);
        await db.SaveChangesAsync();
    }

    public async Task DeleteEntryAsync(DiaryEntry entry)
    {
        using var db = new DiaryDbContext();
        db.Entries.Remove(entry);
        await db.SaveChangesAsync();
    }

    public async Task SaveProfileAsync(UserProfile profile)
    {
        using var db = new DiaryDbContext();
        db.Profiles.Update(profile);
        await db.SaveChangesAsync();
    }

    public async Task SaveEntryAsync(DiaryEntry entry)
    {
        using var db = new DiaryDbContext();
        db.Entries.Add(entry);
        await db.SaveChangesAsync();
    }

    public void SaveProduct(ProductInfo product, bool isNew)
    {
        using var db = new DiaryDbContext();
        if (isNew) db.Products.Add(product);
        else db.Products.Update(product);
        db.SaveChanges();
    }

    public void DeleteProduct(ProductInfo product)
    {
        using var db = new DiaryDbContext();
        db.Products.Remove(product);
        db.SaveChanges();
    }
}



