using Microsoft.EntityFrameworkCore;
namespace DnevnikPitaniya;

public sealed class WeightStore
{
    public async Task<List<WeightMeasurement>> LoadAsync(int profileId)
    {
        using var db = new DiaryDbContext();
        // Совместимое расширение существующей базы EnsureCreated, без удаления данных.
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.Measurements', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.Measurements (
                    Id int IDENTITY PRIMARY KEY,
                    UserProfileId int NOT NULL,
                    Date datetime2 NOT NULL,
                    Weight decimal(18,4) NOT NULL,
                    CONSTRAINT FK_Measurements_Profiles FOREIGN KEY (UserProfileId)
                        REFERENCES dbo.Profiles(Id) ON DELETE CASCADE);
                CREATE UNIQUE INDEX IX_Measurements_UserProfileId_Date
                    ON dbo.Measurements(UserProfileId, Date);
            END
            """);
        return await db.Measurements.AsNoTracking().Where(x => x.UserProfileId == profileId)
            .OrderBy(x => x.Date).ToListAsync();
    }

    public async Task SaveAsync(int profileId, DateTime date, decimal weight)
    {
        using var db = new DiaryDbContext();
        var item = await db.Measurements.SingleOrDefaultAsync(x =>
            x.UserProfileId == profileId && x.Date == date.Date);
        if (item == null)
            db.Measurements.Add(new WeightMeasurement {
                UserProfileId = profileId, Date = date.Date, Weight = weight });
        else item.Weight = weight;
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(WeightMeasurement item)
    {
        using var db = new DiaryDbContext();
        db.Measurements.Remove(item);
        await db.SaveChangesAsync();
    }
}
