using DnevnikPitaniya;
using Microsoft.VisualBasic.FileIO;
using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Controls;
using System.Windows.Media;

internal static class ExportLayoutChecks
{
    public static void Run(Action<bool, string> check)
    {
        string quote = ((char)34).ToString();
        string longName = "Йогурт; " + quote + "Нежный" + quote + Environment.NewLine +
            "Вторая строка " + new string('я', 400);
        var entry = new DiaryEntry {
            Date = new DateTime(2026, 1, 1), Meal = "Обед", Product = longName,
            Mass = 125.5m, Calories = 100.25m, Protein = 10, Fat = 3, Carbs = 5 };
        string csv = string.Join(Environment.NewLine, DiaryCsvExporter.BuildLines([entry], false));
        using (var parser = new TextFieldParser(new StringReader(csv)))
        {
            parser.SetDelimiters(";"); parser.HasFieldsEnclosedInQuotes = true; parser.TrimWhiteSpace = false;
            var header = parser.ReadFields()!;
            var row = parser.ReadFields()!;
            check(header.Length == 8 && row.Length == 8 && row[2] == longName,
                "CSV independent parser preserves quotes semicolons multiline and long names");
            check(row[3] == "125,5" && row[4] == "100,25" && parser.EndOfData,
                "CSV decimal values and row boundaries");
        }
        check(DiaryCsvExporter.BuildLines([], false).Count == 1, "CSV empty export retains headers");

        var entries = Enumerable.Range(0, 366).Select(i => new DiaryEntry {
            Date = new DateTime(2024, 1, 1).AddDays(i), Calories = 1800 + i,
            Protein = 110, Fat = 65, Carbs = 220 }).ToArray();
        foreach (bool kj in new[] { false, true })
        {
            var doc = DiaryReportBuilder.Build(entries.Reverse(), entries[0].Date, entries[^1].Date, kj);
            doc.PageWidth = 794; doc.PageHeight = 1123;
            var table = doc.Blocks.OfType<Table>().Single();
            check(table.RowGroups[0].Rows.Count == 367, "report includes all days " + kj);
            string text = new TextRange(doc.ContentStart, doc.ContentEnd).Text;
            check(text.Contains("01.01.2024") && text.Contains("31.12.2024") &&
                text.Contains(EnergyUnits.SymbolFor(kj)), "report date range and selected unit " + kj);
            var paginator = ((IDocumentPaginatorSource)doc).DocumentPaginator;
            paginator.ComputePageCount();
            check(paginator.IsPageCountValid && paginator.PageCount > 1,
                "annual report paginates " + kj);
            bool valid = true;
            string? output = Environment.GetEnvironmentVariable("DNEVNIK_QA_OUTPUT");
            for (int i = 0; i < paginator.PageCount; i++)
            {
                var page = paginator.GetPage(i);
                valid &= page != DocumentPage.Missing && page.Visual != null &&
                         page.Size.Width <= 795 && page.Size.Height <= 1124;
                if (!string.IsNullOrWhiteSpace(output))
                {
                    Directory.CreateDirectory(output);
                    var bitmap = new RenderTargetBitmap(794, 1123, 96, 96,
                        System.Windows.Media.PixelFormats.Pbgra32);
                    bitmap.Render(page.Visual!);
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(bitmap));
                    using var stream = File.Create(Path.Combine(output, $"report-{(kj ? "kj" : "kcal")}-{i + 1:00}.png"));
                    encoder.Save(stream);
                }
            }
            check(valid, "all report pages have valid visuals and dimensions " + kj);
        }
        var emptyDoc = DiaryReportBuilder.Build([], DateTime.Today, DateTime.Today, false);
        check(new TextRange(emptyDoc.ContentStart, emptyDoc.ContentEnd).Text.Contains("записей нет"),
            "empty report explains missing records");

        foreach (var window in new Window[] {
            new MainWindow(), new ProfileWindow(new UserProfile()), new ProductsWindow([], new DummyProducts()),
            new WeightWindow(1), new StatisticsWindow(1), new ProfilesWindow(1), new SettingsWindow(),
            new OnlineProductsWindow(), new LoginWindow(), new RegistrationWindow(new LocalAuthentication(new ProfilesStore())),
            new EntryEditorWindow(new DiaryEntry { Mass = 100, Meal = "Обед", Product = "Йогурт" }, InitialProducts.Create()) })
        {
            // Окна не показываются, событие Loaded и запросы в базу не запускаются.
            WindowSizing.Fit(window, 1280, 680);
            if (window is LoginWindow login)
            {
                ((TextBox)login.FindName("NameInput")).Text = "Яна";
                ((StackPanel)login.FindName("Form")).IsEnabled = true;
                ((TextBlock)login.FindName("LoadingText")).Text = "";
            }
            if (window.DataContext is DiaryViewModel diary)
            {
                diary.Initialize(new UserProfile { Name = "Анна" }, InitialProducts.Create(), [
                    new DiaryEntry { Id = 1, Meal = "Завтрак", Product = "Овсяная каша", Mass = 200, Calories = 136, Protein = 4.8m, Fat = 2.8m, Carbs = 24 },
                    new DiaryEntry { Id = 2, Meal = "Завтрак", Product = "Банан", Mass = 100, Calories = 89, Protein = 1.1m, Fat = 0.3m, Carbs = 22.8m },
                    new DiaryEntry { Id = 3, Meal = "Обед", Product = "Куриная грудка", Mass = 150, Calories = 247.5m, Protein = 46.5m, Fat = 5.4m }]);
                diary.SelectedProduct = diary.Products[0]; diary.MassText = "150";
            }
            check(window.Width <= 1280 && window.Height <= 680 &&
                  window.MinWidth <= window.Width && window.MinHeight <= window.Height,
                "window fits 1280x720 work area " + window.GetType().Name);
            if (window.Content is FrameworkElement content)
            {
                // Снимаем всю клиентскую область: фон окна и внешние отступы содержимого.
                window.Content = null;
                var surface = new Border { Background = window.Background, Child = content };
                window.Content = surface;
                surface.Measure(new Size(window.Width - 32, window.Height - 48));
                surface.Arrange(new Rect(0, 0, window.Width - 32, window.Height - 48));
                surface.UpdateLayout();
                Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.DataBind);
                content.UpdateLayout();
                string? output = Environment.GetEnvironmentVariable("DNEVNIK_QA_OUTPUT");
                void Render(string suffix)
                {
                    if (string.IsNullOrWhiteSpace(output)) return;
                    Directory.CreateDirectory(output);
                    var bitmap = new RenderTargetBitmap((int)surface.ActualWidth, (int)surface.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                    bitmap.Render(surface);
                    var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
                    using var file = File.Create(Path.Combine(output, window.GetType().Name + suffix + ".png")); encoder.Save(file);
                }
                Render("");
                if (window is MainWindow main)
                {
                    var scroll = (ScrollViewer)main.FindName("MainContentScroll");
                    scroll.ScrollToBottom(); surface.UpdateLayout(); Render("-bottom");
                    var nav = (ScrollViewer)main.FindName("NavigationScroll");
                    check(nav.ScrollableHeight > 0, "small-screen navigation can scroll to every action");
                }
            }
            window.Close();
        }
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.DataBind);
    }
    private sealed class DummyProducts : IProductRepository
    {
        public Task SaveProductAsync(ProductInfo product, bool isNew) => Task.CompletedTask;
        public Task DeleteProductAsync(ProductInfo product) => Task.CompletedTask;
    }
}
