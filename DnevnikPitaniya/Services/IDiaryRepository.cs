namespace DnevnikPitaniya;

public interface IDiaryRepository
{
    Task<List<DiaryEntry>> LoadEntriesAsync(int profileId, DateTime date);
    Task SaveEntryAsync(DiaryEntry entry);
    Task UpdateEntryAsync(DiaryEntry entry);
    Task DeleteEntryAsync(DiaryEntry entry);
}

public interface IDiaryDialogs
{
    bool ConfirmDelete(DiaryEntry entry);
    decimal? EditMass(DiaryEntry entry);
    DiaryEntry? EditEntry(DiaryEntry entry, IReadOnlyList<ProductInfo> products)
    {
        if (EditMass(entry) is not decimal mass || entry.Mass <= 0) return null;
        decimal factor = mass / entry.Mass;
        return new DiaryEntry { Id = entry.Id, UserProfileId = entry.UserProfileId, Date = entry.Date,
            Meal = entry.Meal, Product = entry.Product, Mass = mass, Calories = entry.Calories * factor,
            Protein = entry.Protein * factor, Fat = entry.Fat * factor, Carbs = entry.Carbs * factor };
    }
}
