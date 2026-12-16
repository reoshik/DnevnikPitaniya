using Microsoft.EntityFrameworkCore;
namespace DnevnikPitaniya;

public sealed class StatisticsStore : IStatisticsRepository
{
    public async Task<List<DiaryEntry>> LoadAsync(int profileId, DateTime start, DateTime end)
    {
        using var db = new DiaryDbContext();
        DateTime until = end.Date.AddDays(1);
        return await db.Entries.AsNoTracking().Where(x =>
            x.UserProfileId == profileId && x.Date >= start.Date && x.Date < until)
            .OrderBy(x => x.Date).ThenBy(x => x.Id).ToListAsync();
    }
}
