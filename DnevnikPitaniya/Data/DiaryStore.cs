using Microsoft.EntityFrameworkCore;

namespace DnevnikPitaniya;

public sealed class DiaryStore : IDiaryRepository, IProductRepository
{
    public async Task<(UserProfile Profile, List<ProductInfo> Products, List<DiaryEntry> Entries, bool IsNew)>
        LoadAsync(IEnumerable<ProductInfo> initialProducts)
    {
        using var db = new DiaryDbContext();
        await db.Database.MigrateAsync();
        var profile = await db.Profiles.FirstOrDefaultAsync(p => p.Id == AppSettings.Current.ActiveProfileId)
            ?? await db.Profiles.OrderBy(p => p.Id).FirstOrDefaultAsync();
        bool isNew = profile == null;
        if (profile == null)
        {
            profile = new UserProfile();
            db.Profiles.Add(profile);
            db.Products.AddRange(initialProducts);
            await db.SaveChangesAsync();
        }
        DateTime today = DateTime.Today, tomorrow = DateTime.Today.AddDays(1);
        return (profile, await db.Products.AsNoTracking().OrderBy(p => p.Name).ToListAsync(),
            await db.Entries.AsNoTracking()
                .Where(e => e.UserProfileId == profile.Id && e.Date >= today && e.Date < tomorrow).ToListAsync(), isNew);
    }

    public async Task SavePasswordAsync(int profileId, string? hash)
    {
        using var db = new DiaryDbContext();
        int count = await db.Profiles.Where(p => p.Id == profileId)
            .ExecuteUpdateAsync(p => p.SetProperty(x => x.PasswordHash, hash));
        if (count != 1) throw new InvalidOperationException("Профиль не найден.");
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

    public async Task SaveProductAsync(ProductInfo product, bool isNew)
    {
        using var db = new DiaryDbContext();
        if (isNew) db.Products.Add(product);
        else db.Products.Update(product);
        await db.SaveChangesAsync();
    }

    public async Task DeleteProductAsync(ProductInfo product)
    {
        using var db = new DiaryDbContext();
        db.Products.Remove(product);
        await db.SaveChangesAsync();
    }
}
