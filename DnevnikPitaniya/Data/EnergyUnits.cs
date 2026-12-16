namespace DnevnikPitaniya;

public static class EnergyUnits
{
    public static decimal Convert(decimal kcal, bool? useKilojoules = null) =>
        (useKilojoules ?? AppSettings.Current.UseKilojoules) ? NutritionCalculator.Kilojoules(kcal) : kcal;
    public static decimal ToKilocalories(decimal displayed, bool? useKilojoules = null) =>
        (useKilojoules ?? AppSettings.Current.UseKilojoules) ? displayed / 4.184m : displayed;
    public static string Symbol => SymbolFor(AppSettings.Current.UseKilojoules);
    public static string SymbolFor(bool useKilojoules) => useKilojoules ? "кДж" : "ккал";
    public static string Format(decimal kcal) => $"{Convert(kcal):0} {Symbol}";
    public static string ChartTitle => $"Энергия по дням, {Symbol}";
    public static string ProductLabel => $"Энергия, {Symbol} / 100 г";
    public static string ProfileLabel => $"Энергия, {Symbol}";
}
