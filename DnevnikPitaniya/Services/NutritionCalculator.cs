namespace DnevnikPitaniya;

// Все расчёты выполняются в ккал и граммах независимо от единиц отображения.
public static class NutritionCalculator
{
    public static decimal Calories(UserProfile profile)
    {
        if (profile.Activity is < 0 or > 4 || profile.Goal is < 0 or > 2)
            throw new ArgumentOutOfRangeException(nameof(profile), "Некорректная цель или активность.");
        if (profile.CustomCalories.HasValue) return profile.CustomCalories.Value;
        decimal basal = 10 * profile.Weight + 6.25m * profile.Height -
                        5 * profile.Age + (profile.IsMale ? 5 : -161);
        decimal[] activity = [1.2m, 1.375m, 1.55m, 1.725m, 1.9m];
        decimal[] goal = [0.85m, 1m, 1.15m];
        return Math.Round(basal * activity[profile.Activity] * goal[profile.Goal]);
    }
    public static decimal Protein(UserProfile profile) =>
        profile.CustomProtein ?? Math.Round(Calories(profile) * 0.25m / 4, 1);
    public static decimal Fat(UserProfile profile) =>
        profile.CustomFat ?? Math.Round(Calories(profile) * 0.30m / 9, 1);
    public static decimal Carbs(UserProfile profile) =>
        profile.CustomCarbs ?? Math.Round(Calories(profile) * 0.45m / 4, 1);
    public static decimal Kilojoules(decimal kcal) => kcal * 4.184m;
}
