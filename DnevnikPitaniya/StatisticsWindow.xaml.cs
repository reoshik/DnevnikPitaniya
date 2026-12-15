using Microsoft.EntityFrameworkCore;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace DnevnikPitaniya;

public partial class StatisticsWindow : Window
{
    private readonly int profileId;
    private List<DaySummary> days = [];
    private DateTime start, end;

    public StatisticsWindow(int profileId)
    {
        InitializeComponent();
        this.profileId = profileId;
        EndBox.SelectedDate = DateTime.Today;
        StartBox.SelectedDate = DateTime.Today.AddDays(-6);
        Loaded += async (_, _) => await LoadAsync();
    }

    private async void Period_Click(object sender, RoutedEventArgs e)
    {
        int count = int.Parse((string)((Button)sender).Tag);
        EndBox.SelectedDate = DateTime.Today;
        StartBox.SelectedDate = DateTime.Today.AddDays(1 - count);
        await LoadAsync();
    }

    private async void Apply_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private async Task LoadAsync()
    {
        if (StartBox.SelectedDate is not DateTime from || EndBox.SelectedDate is not DateTime to ||
            to < from || (to - from).TotalDays > 365)
        {
            StatusText.Text = "Выберите корректный период: не более 366 дней.";
            return;
        }
        IsEnabled = false;
        try
        {
            using var db = new DiaryDbContext();
            DateTime exclusiveEnd = to.Date.AddDays(1);
            var entries = await db.Entries.AsNoTracking().Where(x =>
                x.UserProfileId == profileId && x.Date >= from.Date && x.Date < exclusiveEnd).ToListAsync();
            days = entries.GroupBy(x => x.Date.Date).OrderBy(g => g.Key)
                .Select(g => new DaySummary(g.Key, g.Sum(x => x.Calories),
                    g.Sum(x => x.Protein), g.Sum(x => x.Fat), g.Sum(x => x.Carbs))).ToList();
            start = from.Date; end = to.Date;
            decimal calories = days.Sum(x => x.Calories);
            SummaryText.Text = days.Count == 0 ? "За выбранный период записей нет." :
                $"{start:dd.MM.yyyy} — {end:dd.MM.yyyy}\n" +
                $"Заполнено дней: {days.Count} из {(end - start).Days + 1} · Всего: {calories:0} ккал\n" +
                $"Среднее за заполненный день: {calories / days.Count:0} ккал";
            decimal p = days.Sum(x => x.Protein), f = days.Sum(x => x.Fat), c = days.Sum(x => x.Carbs);
            decimal energy = p * 4 + f * 9 + c * 4;
            ProteinColumn.Width = new GridLength((double)(p * 4), GridUnitType.Star);
            FatColumn.Width = new GridLength((double)(f * 9), GridUnitType.Star);
            CarbsColumn.Width = new GridLength((double)(c * 4), GridUnitType.Star);
            MacrosText.Text = energy == 0 ? "Нет данных о БЖУ." :
                $"Белки: {p:0.#} г ({p * 4 / energy:P0}) · Жиры: {f:0.#} г ({f * 9 / energy:P0}) · " +
                $"Углеводы: {c:0.#} г ({c * 4 / energy:P0})";
            DaysGrid.ItemsSource = days;
            StatusText.Text = "";
            DrawChart();
        }
        catch (Exception ex) { StatusText.Text = "Не удалось загрузить статистику: " + ex.Message; }
        finally { IsEnabled = true; }
    }

    private void Chart_SizeChanged(object sender, SizeChangedEventArgs e) => DrawChart();

    private void DrawChart()
    {
        Chart.Children.Clear();
        if (days.Count == 0) return;
        double width = Math.Max(Chart.ActualWidth - 100, 1);
        double max = Math.Max((double)days.Max(x => x.Calories), 1);
        int count = (end - start).Days + 1;
        double slot = width / count;
        foreach (var day in days)
        {
            double height = (double)day.Calories / max * 175;
            var bar = new Rectangle { Width = Math.Max(slot * 0.7, 1), Height = height,
                Fill = Brushes.MediumPurple, ToolTip = $"{day.Date:dd.MM.yyyy}: {day.Calories:0.#} ккал" };
            Canvas.SetLeft(bar, 55 + (day.Date - start).Days * slot);
            Canvas.SetTop(bar, 185 - height);
            Chart.Children.Add(bar);
        }
        foreach (var value in new[] { 0d, max / 2, max })
        {
            var label = new TextBlock { Text = $"{value:0}" };
            Canvas.SetTop(label, 175 - value / max * 175);
            Chart.Children.Add(label);
        }
        var dates = new TextBlock { Text = $"{start:dd.MM.yyyy} — {end:dd.MM.yyyy} · Пропуски: дни без записей" };
        Canvas.SetTop(dates, 205); Canvas.SetLeft(dates, 55); Chart.Children.Add(dates);
    }

    private async Task<List<DiaryEntry>?> ReadExportEntriesAsync()
    {
        if (StartBox.SelectedDate is not DateTime from || EndBox.SelectedDate is not DateTime to ||
            to < from || (to - from).TotalDays > 365)
        {
            StatusText.Text = "Выберите корректный период: не более 366 дней.";
            return null;
        }
        using var db = new DiaryDbContext();
        DateTime until = to.Date.AddDays(1);
        return await db.Entries.AsNoTracking()
            .Where(x => x.UserProfileId == profileId && x.Date >= from.Date && x.Date < until)
            .OrderBy(x => x.Date).ThenBy(x => x.Id).ToListAsync();
    }

    private async void ExportCsv_Click(object sender, RoutedEventArgs e)
    {
        IsEnabled = false;
        try
        {
            var entries = await ReadExportEntriesAsync();
            if (entries == null) return;
            if (entries.Count == 0) { StatusText.Text = "За выбранный период записей нет."; return; }
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Дневник CSV (*.csv)|*.csv",
                FileName = $"Дневник_{StartBox.SelectedDate:yyyy-MM-dd}_{EndBox.SelectedDate:yyyy-MM-dd}.csv"
            };
            if (dialog.ShowDialog(this) != true) return;
            static string Escape(string value) => ((char)34) + value.Replace(((char)34).ToString(), new string((char)34, 2)) + ((char)34);
            static string Number(decimal value) => value.ToString("0.####", System.Globalization.CultureInfo.GetCultureInfo("ru-RU"));
            var lines = new List<string> { "Дата;Приём пищи;Продукт;Масса, г;Ккал;Белки, г;Жиры, г;Углеводы, г" };
            foreach (var item in entries)
            {
                // Текстовые поля защищены от интерпретации как формулы в Excel.
                static string Text(string value) => Escape(
                    value.TrimStart().StartsWith('=') || value.TrimStart().StartsWith('+') ||
                    value.TrimStart().StartsWith('-') || value.TrimStart().StartsWith('@')
                        ? "'" + value : value);
                lines.Add(string.Join(";", item.Date.ToString("dd.MM.yyyy"), Text(item.Meal),
                    Text(item.Product), Number(item.Mass), Number(item.Calories),
                    Number(item.Protein), Number(item.Fat), Number(item.Carbs)));
            }
            await System.IO.File.WriteAllLinesAsync(dialog.FileName, lines, new System.Text.UTF8Encoding(true));
            StatusText.Text = "Дневник сохранён в CSV.";
        }
        catch (Exception ex) { StatusText.Text = "Не удалось экспортировать дневник: " + ex.Message; }
        finally { IsEnabled = true; }
    }

    private async void ExportPdf_Click(object sender, RoutedEventArgs e)
    {
        IsEnabled = false;
        try
        {
            var entries = await ReadExportEntriesAsync();
            if (entries == null) return;
            if (entries.Count == 0) { StatusText.Text = "За выбранный период записей нет."; return; }
            var document = new System.Windows.Documents.FlowDocument
            {
                FontFamily = new FontFamily("Segoe UI"), FontSize = 12,
                PagePadding = new Thickness(40), ColumnWidth = double.PositiveInfinity
            };
            void Paragraph(string text, double size = 12) =>
                document.Blocks.Add(new System.Windows.Documents.Paragraph(
                    new System.Windows.Documents.Run(text)) { FontSize = size });
            Paragraph("Дневник питания — отчёт", 22);
            Paragraph($"Период: {StartBox.SelectedDate:dd.MM.yyyy} — {EndBox.SelectedDate:dd.MM.yyyy}");
            int count = entries.Select(x => x.Date.Date).Distinct().Count();
            decimal total = entries.Sum(x => x.Calories);
            Paragraph($"Дней с записями: {count}. Всего: {total:0} ккал. Среднее за заполненный день: {total / count:0} ккал.");
            Paragraph($"Белки: {entries.Sum(x => x.Protein):0.#} г; жиры: {entries.Sum(x => x.Fat):0.#} г; углеводы: {entries.Sum(x => x.Carbs):0.#} г.");
            var table = new System.Windows.Documents.Table { CellSpacing = 0 };
            foreach (double width in new[] { 95d, 70d, 70d, 70d, 85d })
                table.Columns.Add(new System.Windows.Documents.TableColumn { Width = new GridLength(width) });
            var rows = new System.Windows.Documents.TableRowGroup();
            table.RowGroups.Add(rows);
            void Row(params string[] values)
            {
                var row = new System.Windows.Documents.TableRow();
                foreach (var value in values)
                    row.Cells.Add(new System.Windows.Documents.TableCell(
                        new System.Windows.Documents.Paragraph(new System.Windows.Documents.Run(value)))
                    { Padding = new Thickness(5), BorderThickness = new Thickness(0, 0, 0, 1),
                      BorderBrush = Brushes.LightGray });
                rows.Rows.Add(row);
            }
            Row("Дата", "Ккал", "Белки, г", "Жиры, г", "Углеводы, г");
            foreach (var day in entries.GroupBy(x => x.Date.Date))
                Row(day.Key.ToString("dd.MM.yyyy"), $"{day.Sum(x => x.Calories):0}",
                    $"{day.Sum(x => x.Protein):0.#}", $"{day.Sum(x => x.Fat):0.#}",
                    $"{day.Sum(x => x.Carbs):0.#}");
            document.Blocks.Add(table);
            Paragraph("Дни без записей не считаются днями с нулевым питанием.");
            var print = new PrintDialog();
            MessageBox.Show(this,
                "Для сохранения PDF выберите принтер «Microsoft Print to PDF», затем укажите имя файла.",
                "Сохранение отчёта", MessageBoxButton.OK, MessageBoxImage.Information);
            if (print.ShowDialog() != true) return;
            document.PageWidth = print.PrintableAreaWidth;
            document.PageHeight = print.PrintableAreaHeight;
            print.PrintDocument(((System.Windows.Documents.IDocumentPaginatorSource)document).DocumentPaginator,
                "Отчёт дневника питания");
            StatusText.Text = "Отчёт передан на печать. При выборе Microsoft Print to PDF сохраните файл в диалоге Windows.";
        }
        catch (Exception ex) { StatusText.Text = "Не удалось сформировать отчёт: " + ex.Message; }
        finally { IsEnabled = true; }
    }
    public record DaySummary(DateTime Date, decimal Calories, decimal Protein, decimal Fat, decimal Carbs);
}



