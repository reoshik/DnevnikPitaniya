using Microsoft.EntityFrameworkCore;
namespace DnevnikPitaniya;

public sealed class WeightStore : IWeightRepository
{
    public async Task<List<WeightMeasurement>> LoadAsync(int profileId)
    {
        using var db = new DiaryDbContext();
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
