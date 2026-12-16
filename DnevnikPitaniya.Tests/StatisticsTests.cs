using Xunit;

namespace DnevnikPitaniya.Tests;

public sealed class StatisticsTests
{
    [Fact(DisplayName = "Записи одного дня суммируются по калориям и БЖУ")]
    public void DailyTotals()
    {
        var date = new DateTime(2026, 12, 16);
        var summary = new StatisticsSummary([
            new DiaryEntry { Date = date.AddHours(8), Calories = 100, Protein = 10, Fat = 2, Carbs = 15 },
            new DiaryEntry { Date = date.AddHours(13), Calories = 200, Protein = 20, Fat = 4, Carbs = 30 }]);
        var day = Assert.Single(summary.Days);
        Assert.Equal(new DaySummary(date, 300, 30, 6, 45), day);
    }

    [Fact(DisplayName = "Среднее питание рассчитывается только по заполненным дням")]
    public void MissingDaysExcludedFromAverage()
    {
        var summary = new StatisticsSummary([
            new DiaryEntry { Date = new DateTime(2026, 12, 1), Calories = 1000 },
            new DiaryEntry { Date = new DateTime(2026, 12, 3), Calories = 2000 }]);
        Assert.Equal(2, summary.Days.Count);
        Assert.Equal(1500m, summary.AverageCalories);
    }

    [Fact(DisplayName = "Статистика без записей не вызывает деление на ноль")]
    public void EmptyDiaryHandled()
    {
        var summary = new StatisticsSummary([]);
        Assert.Empty(summary.Days);
        Assert.Equal(0m, summary.Calories);
        Assert.Equal(0m, summary.AverageCalories);
    }
}
