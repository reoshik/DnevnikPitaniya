using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
namespace DnevnikPitaniya;

public partial class StatisticsWindow : Window
{
    private readonly StatisticsViewModel viewModel;
    public StatisticsWindow(int profileId, IStatisticsRepository? repository = null)
    {
        InitializeComponent();
        WindowSizing.FitToWorkArea(this);
        viewModel = new StatisticsViewModel(profileId, repository ?? new StatisticsStore());
        DataContext = viewModel;
        viewModel.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(StatisticsViewModel.Summary)) DrawChart(); };
        Loaded += LoadData;
    }
    private async void LoadData(object sender, RoutedEventArgs e)
    {
        Loaded -= LoadData;
        await viewModel.LoadCommand.ExecuteAsync();
    }
    private void Chart_SizeChanged(object sender, SizeChangedEventArgs e) => DrawChart();

    private void DrawChart()
    {
        if (Chart == null || viewModel == null) return;
        var days = viewModel.Summary.Days;
        DateTime start = viewModel.LoadedStart, end = viewModel.LoadedEnd;
        ProteinColumn.Width = new GridLength(viewModel.Summary.ProteinEnergy, GridUnitType.Star);
        FatColumn.Width = new GridLength(viewModel.Summary.FatEnergy, GridUnitType.Star);
        CarbsColumn.Width = new GridLength(viewModel.Summary.CarbsEnergy, GridUnitType.Star);
        Chart.Children.Clear();
        if (days.Count == 0) return;
        double width = Math.Max(Chart.ActualWidth - 100, 1);
        double max = Math.Max((double)EnergyUnits.Convert(days.Max(x => x.Calories)), 1);
        int count = (end - start).Days + 1;
        double slot = width / count;
        foreach (var day in days)
        {
            double height = (double)EnergyUnits.Convert(day.Calories) / max * 175;
            var bar = new Rectangle { Width = Math.Max(slot * 0.7, 1), Height = height,
                Fill = Brushes.MediumPurple, ToolTip = $"{day.Date:dd.MM.yyyy}: {EnergyUnits.Format(day.Calories)}" };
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

    private async void ExportCsv_Click(object sender, RoutedEventArgs e)
    {
        viewModel.IsBusy = true;
        try
        {
            var entries = await viewModel.ReadExportAsync();
            if (entries == null) return;
            if (entries.Count == 0) { viewModel.Status = "За выбранный период записей нет."; return; }
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Дневник CSV (*.csv)|*.csv",
                FileName = $"Дневник_{viewModel.Start:yyyy-MM-dd}_{viewModel.End:yyyy-MM-dd}.csv"
            };
            if (dialog.ShowDialog(this) != true) return;
            var lines = DiaryCsvExporter.BuildLines(entries, AppSettings.Current.UseKilojoules);
            await AtomicFile.WriteTextAsync(dialog.FileName, string.Join(Environment.NewLine, lines) + Environment.NewLine,
                new System.Text.UTF8Encoding(true));
            viewModel.Status = "Дневник сохранён в CSV.";
        }
        catch (Exception ex) { viewModel.Status = "Не удалось экспортировать дневник: " + ex.Message; }
        finally { viewModel.IsBusy = false; }
    }

    private async void ExportPdf_Click(object sender, RoutedEventArgs e)
    {
        viewModel.IsBusy = true;
        try
        {
            var entries = await viewModel.ReadExportAsync();
            if (entries == null) return;
            if (entries.Count == 0) { viewModel.Status = "За выбранный период записей нет."; return; }
            var dialog = new Microsoft.Win32.SaveFileDialog {
                Filter = "Отчёт PDF (*.pdf)|*.pdf", DefaultExt = ".pdf", AddExtension = true,
                FileName = $"Отчёт_{viewModel.Start:yyyy-MM-dd}_{viewModel.End:yyyy-MM-dd}.pdf" };
            if (dialog.ShowDialog(this) != true) return;
            byte[] pdf = DiaryPdfExporter.Build(entries, viewModel.Start!.Value, viewModel.End!.Value,
                AppSettings.Current.UseKilojoules);
            await AtomicFile.WriteBytesAsync(dialog.FileName, pdf);
            viewModel.Status = "Отчёт сохранён в PDF.";
        }
        catch (Exception ex) { viewModel.Status = "Не удалось сохранить PDF: " + ex.Message; }
        finally { viewModel.IsBusy = false; }
    }

    private async void PrintReport_Click(object sender, RoutedEventArgs e)
    {
        viewModel.IsBusy = true;
        try
        {
            var entries = await viewModel.ReadExportAsync();
            if (entries == null) return;
            if (entries.Count == 0) { viewModel.Status = "За выбранный период записей нет."; return; }
            var document = DiaryReportBuilder.Build(entries, viewModel.Start!.Value, viewModel.End!.Value,
                AppSettings.Current.UseKilojoules);
            var print = new PrintDialog();
            if (print.ShowDialog() != true) return;
            document.PageWidth = print.PrintableAreaWidth;
            document.PageHeight = print.PrintableAreaHeight;
            print.PrintDocument(((System.Windows.Documents.IDocumentPaginatorSource)document).DocumentPaginator,
                "Отчёт дневника питания");
            viewModel.Status = "Отчёт передан выбранному принтеру. Для сохранения файла без принтера используйте «Сохранить PDF».";
        }
        catch (Exception ex) { viewModel.Status = "Не удалось сформировать отчёт: " + ex.Message; }
        finally { viewModel.IsBusy = false; }
    }

}
