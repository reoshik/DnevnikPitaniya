namespace DnevnikPitaniya;
public interface IWeightRepository
{
    Task<List<WeightMeasurement>> LoadAsync(int profileId);
    Task SaveAsync(int profileId, DateTime date, decimal weight);
    Task DeleteAsync(WeightMeasurement item);
}
public interface IWeightDialogs
{
    bool ConfirmDelete(WeightMeasurement item);
}
public interface IStatisticsRepository
{
    Task<List<DiaryEntry>> LoadAsync(int profileId, DateTime start, DateTime end);
}
