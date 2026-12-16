using DnevnikPitaniya;
using PdfSharp.Pdf.IO;
using System.IO;

internal static class PdfExportChecks
{
    public static void Run(Action<bool, string> check)
    {
        var start = new DateTime(2024, 1, 1);
        foreach (int count in new[] { 1, 366 })
        foreach (bool kj in new[] { false, true })
        {
            var entries = Enumerable.Range(0, count).Select(i => new DiaryEntry {
                Date = start.AddDays(i), Calories = 1800 + i, Protein = 110, Fat = 65, Carbs = 220 }).ToArray();
            byte[] bytes = DiaryPdfExporter.Build(entries, start, entries[^1].Date, kj);
            check(bytes.AsSpan(0, 5).SequenceEqual("%PDF-"u8), "direct PDF has valid signature " + count + " " + kj);
            using var stream = new MemoryStream(bytes);
            using var pdf = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
            check(pdf.PageCount > 0 && (count == 1 ? pdf.PageCount == 1 : pdf.PageCount > 1),
                "direct PDF page count " + count + " " + kj);
            check(pdf.Info.Title.Contains("Дневник питания") &&
                pdf.Pages.Cast<PdfSharp.Pdf.PdfPage>().All(p => p.Width.Point > 590 && p.Height.Point > 840),
                "direct PDF Unicode title and A4 pages " + count + " " + kj);
            string? output = Environment.GetEnvironmentVariable("DNEVNIK_QA_OUTPUT");
            if (!string.IsNullOrWhiteSpace(output))
            {
                Directory.CreateDirectory(output);
                File.WriteAllBytes(Path.Combine(output, $"direct-{count}-{(kj ? "kj" : "kcal")}.pdf"), bytes);
            }
        }
        byte[] empty = DiaryPdfExporter.Build([], start, start, false);
        using var emptyStream = new MemoryStream(empty);
        using var emptyPdf = PdfReader.Open(emptyStream, PdfDocumentOpenMode.Import);
        check(emptyPdf.PageCount == 1, "direct PDF handles empty report without printer");
    }
}
