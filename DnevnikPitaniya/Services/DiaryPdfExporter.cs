using System.IO;
using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;

namespace DnevnikPitaniya;

// Прямой PDF с встраиваемым шрифтом: принтеры и их лицензии не используются.
public static class DiaryPdfExporter
{
    public static byte[] Build(IEnumerable<DiaryEntry> entries, DateTime start, DateTime end, bool useKilojoules)
    {
        var summary = new StatisticsSummary(entries);
        var document = new Document();
        document.Info.Title = "Дневник питания - отчёт";
        var normal = document.Styles[StyleNames.Normal]!;
        normal.Font.Name = "Segoe UI";
        normal.Font.Size = 10;
        normal.ParagraphFormat.SpaceAfter = Unit.FromPoint(8);
        var section = document.AddSection();
        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.TopMargin = Unit.FromCentimeter(1.6);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(1.6);
        section.PageSetup.LeftMargin = Unit.FromCentimeter(1.6);
        section.PageSetup.RightMargin = Unit.FromCentimeter(1.6);
        section.PageSetup.FooterDistance = Unit.FromCentimeter(0.8);
        var title = section.AddParagraph(document.Info.Title);
        title.Format.Font.Size = 19; title.Format.Font.Bold = true;
        title.Format.SpaceAfter = Unit.FromPoint(12);
        section.AddParagraph($"Период: {start:dd.MM.yyyy} - {end:dd.MM.yyyy}");
        string unit = EnergyUnits.SymbolFor(useKilojoules);
        string Energy(decimal kcal) => $"{EnergyUnits.Convert(kcal, useKilojoules):0} {unit}";
        if (summary.Days.Count == 0) section.AddParagraph("За выбранный период записей нет.");
        else
        {
            section.AddParagraph($"Дней с записями: {summary.Days.Count}. Всего: {Energy(summary.Calories)}. " +
                $"Среднее за заполненный день: {Energy(summary.AverageCalories)}.");
            section.AddParagraph($"Белки: {summary.Protein:0.#} г; жиры: {summary.Fat:0.#} г; углеводы: {summary.Carbs:0.#} г.");
            var table = section.AddTable();
            table.Borders.Width = 0.4;
            table.Borders.Color = Color.FromRgb(220, 216, 228);
            table.TopPadding = Unit.FromPoint(5); table.BottomPadding = Unit.FromPoint(5);
            foreach (double width in new[] { 3.4, 3.6, 3.6, 3.6, 3.6 }) table.AddColumn(Unit.FromCentimeter(width));
            var heading = table.AddRow();
            heading.HeadingFormat = true;
            heading.Shading.Color = Color.FromRgb(232, 224, 244);
            heading.Format.Font.Bold = true;
            string[] headers = ["Дата", unit, "Белки, г", "Жиры, г", "Углеводы, г"];
            for (int i = 0; i < headers.Length; i++) heading.Cells[i].AddParagraph(headers[i]).Format.SpaceAfter = 0;
            foreach (var day in summary.Days)
            {
                var row = table.AddRow();
                string[] values = [day.Date.ToString("dd.MM.yyyy"), $"{EnergyUnits.Convert(day.Calories, useKilojoules):0}",
                    $"{day.Protein:0.#}", $"{day.Fat:0.#}", $"{day.Carbs:0.#}"];
                for (int i = 0; i < values.Length; i++) row.Cells[i].AddParagraph(values[i]).Format.SpaceAfter = 0;
            }
            var note = section.AddParagraph("Дни без записей не считаются днями с нулевым питанием.");
            note.Format.SpaceBefore = Unit.FromPoint(12);
        }
        var footer = section.Footers.Primary.AddParagraph();
        footer.Format.Alignment = ParagraphAlignment.Right;
        footer.Format.Font.Size = 9;
        footer.AddText("Страница "); footer.AddPageField(); footer.AddText(" из "); footer.AddNumPagesField();
        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.RenderDocument();
        using var stream = new MemoryStream();
        using var pdf = renderer.PdfDocument;
        pdf.Save(stream, false);
        return stream.ToArray();
    }
}
