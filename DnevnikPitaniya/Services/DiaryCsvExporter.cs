using System.Globalization;
namespace DnevnikPitaniya;

public static class DiaryCsvExporter
{
    public static IReadOnlyList<string> BuildLines(IEnumerable<DiaryEntry> entries, bool useKilojoules)
    {
        string unit = EnergyUnits.SymbolFor(useKilojoules);
        var lines = new List<string> { $"Дата;Приём пищи;Продукт;Масса, г;{unit};Белки, г;Жиры, г;Углеводы, г" };
        foreach (var item in entries)
            lines.Add(string.Join(";", item.Date.ToString("dd.MM.yyyy"), Text(item.Meal),
                Text(item.Product), Number(item.Mass), Number(EnergyUnits.Convert(item.Calories, useKilojoules)),
                Number(item.Protein), Number(item.Fat), Number(item.Carbs)));
        return lines;
    }
    private static string Number(decimal value) => value.ToString("0.####", CultureInfo.GetCultureInfo("ru-RU"));
    private static string Text(string value)
    {
        string trimmed = value.TrimStart();
        if (trimmed.StartsWith('=') || trimmed.StartsWith('+') || trimmed.StartsWith('-') || trimmed.StartsWith('@'))
            value = "'" + value;
        string quote = ((char)34).ToString();
        return quote + value.Replace(quote, quote + quote) + quote;
    }
}
