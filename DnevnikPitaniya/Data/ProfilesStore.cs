using Microsoft.EntityFrameworkCore;
namespace DnevnikPitaniya;

public sealed class ProfilesStore : IProfilesRepository
{
    public async Task<List<UserProfile>> LoadAsync()
    {
        using var db = new DiaryDbContext();
        return await db.Profiles.AsNoTracking().OrderBy(x => x.Id).ToListAsync();
    }
    public async Task CreateAsync(UserProfile profile)
    {
        using var db = new DiaryDbContext();
        db.Profiles.Add(profile);
        await db.SaveChangesAsync();
    }
    public async Task DeleteAsync(UserProfile profile)
    {
        using var db = new DiaryDbContext();
        db.Profiles.Remove(profile);
        await db.SaveChangesAsync();
    }
}
public sealed class SettingsStore : ISettingsStore
{
    public bool UseKilojoules => AppSettings.Current.UseKilojoules;
    public void SaveEnergyUnit(bool useKilojoules)
    {
        bool previous = UseKilojoules;
        AppSettings.Current.UseKilojoules = useKilojoules;
        try { AppSettings.Current.Save(); }
        catch
        {
            AppSettings.Current.UseKilojoules = previous;
            throw;
        }
    }
}
