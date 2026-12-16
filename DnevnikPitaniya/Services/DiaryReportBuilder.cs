using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
namespace DnevnikPitaniya;

// Построение отчёта отделено от диалога печати, чтобы проверять разбиение на страницы.
public static class DiaryReportBuilder
{
    public static FlowDocument Build(IEnumerable<DiaryEntry> entries, DateTime start, DateTime end, bool useKilojoules)
    {
        var summary = new StatisticsSummary(entries);
        var document = new FlowDocument
        {
            FontFamily = new FontFamily("Segoe UI"), FontSize = 12,
            Foreground = Brushes.Black, Background = Brushes.White,
            PagePadding = new Thickness(40), ColumnWidth = double.PositiveInfinity
        };
        string unit = EnergyUnits.SymbolFor(useKilojoules);
        string Energy(decimal kcal) => $"{EnergyUnits.Convert(kcal, useKilojoules):0} {unit}";
        void Paragraph(string text, double size = 12) =>
            document.Blocks.Add(new Paragraph(new Run(text)) { FontSize = size, Margin = new Thickness(0, 0, 0, 12) });
        Paragraph("Дневник питания — отчёт", 22);
        Paragraph($"Период: {start:dd.MM.yyyy} — {end:dd.MM.yyyy}");
        if (summary.Days.Count == 0)
        {
            Paragraph("За выбранный период записей нет.");
            return document;
        }
        Paragraph($"Дней с записями: {summary.Days.Count}. Всего: {Energy(summary.Calories)}. " +
            $"Среднее за заполненный день: {Energy(summary.AverageCalories)}.");
        Paragraph($"Белки: {summary.Protein:0.#} г; жиры: {summary.Fat:0.#} г; углеводы: {summary.Carbs:0.#} г.");
        var table = new Table { CellSpacing = 0 };
        foreach (double width in new[] { 1.3, 1, 1, 1, 1.2 })
            table.Columns.Add(new TableColumn { Width = new GridLength(width, GridUnitType.Star) });
        var rows = new TableRowGroup();
        table.RowGroups.Add(rows);
        void Row(bool header, params string[] values)
        {
            var row = new TableRow();
            foreach (var value in values)
                row.Cells.Add(new TableCell(new Paragraph(new Run(value)) { Margin = new Thickness(0) })
                {
                    Padding = new Thickness(6), BorderThickness = new Thickness(0, 0, 0, 1),
                    BorderBrush = Brushes.LightGray,
                    Background = header ? Brushes.Lavender : Brushes.White,
                    FontWeight = header ? FontWeights.SemiBold : FontWeights.Normal
                });
            rows.Rows.Add(row);
        }
        Row(true, "Дата", unit, "Белки, г", "Жиры, г", "Углеводы, г");
        foreach (var day in summary.Days)
            Row(false, day.Date.ToString("dd.MM.yyyy"), $"{EnergyUnits.Convert(day.Calories, useKilojoules):0}",
                $"{day.Protein:0.#}", $"{day.Fat:0.#}", $"{day.Carbs:0.#}");
        document.Blocks.Add(table);
        Paragraph("Дни без записей не считаются днями с нулевым питанием.");
        return document;
    }
}
