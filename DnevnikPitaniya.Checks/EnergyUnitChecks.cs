using DnevnikPitaniya;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Threading;

internal sealed class TestEnergyScope : IDisposable
{
    private readonly bool previous = AppSettings.Current.UseKilojoules;
    public TestEnergyScope() => AppSettings.Current.UseKilojoules = false;
    public void Dispose() => AppSettings.Current.UseKilojoules = previous;
}
internal static class EnergyUnitChecks
{
    public static void Run(Action<bool, string> check)
    {
        bool previous = AppSettings.Current.UseKilojoules;
        try
        {
            AppSettings.Current.UseKilojoules = true;
            check(EnergyUnits.Convert(100) == 418.4m && EnergyUnits.ToKilocalories(418.4m) == 100,
                "energy units forward and reverse conversion");
            foreach (decimal kcal in new[] { 0m, 0.0001m, 120.5m, 1999.9999m, -100m })
                check(EnergyUnits.ToKilocalories(EnergyUnits.Convert(kcal)) == kcal,
                    "energy roundtrip " + kcal.ToString(CultureInfo.InvariantCulture));

            var product = new ProductInfo("Тест", 120.5m, 10, 3, 5) { Id = 1 };
            var products = new ObservableCollection<ProductInfo> { product };
            var repository = new FakeProducts();
            var catalog = new ProductsViewModel(products, repository, new ProductDialogs());
            catalog.SelectedProduct = product;
            check(decimal.Parse(catalog.CaloriesText, CultureInfo.CurrentCulture) == 504.172m,
                "catalog editor shows kJ");
            catalog.SaveCommand.ExecuteAsync().GetAwaiter().GetResult();
            check(products[0].Calories == 120.5m && repository.Saved!.Calories == 120.5m,
                "catalog unchanged kJ editor preserves stored kcal");
            catalog.SelectedProduct = products[0];
            catalog.CaloriesText = "418.4";
            catalog.SaveCommand.ExecuteAsync().GetAwaiter().GetResult();
            check(products[0].Calories == 100, "catalog kJ input stored as kcal");

            var source = new UserProfile { Id = 5, CustomCalories = 2000,
                CustomProtein = 125, CustomFat = 70, CustomCarbs = 220 };
            var profile = new ProfileViewModel(source, new ProfileDialogs());
            check(decimal.Parse(profile.CustomCaloriesText, CultureInfo.CurrentCulture) == 8368,
                "profile editor shows kJ");
            profile.SaveCommand.Execute(null);
            check(profile.SavedProfile?.CustomCalories == 2000 && source.CustomCalories == 2000,
                "profile roundtrip preserves manual kcal");
            profile.CustomCaloriesText = "8786,4";
            profile.SaveCommand.Execute(null);
            check(profile.SavedProfile?.CustomCalories == 2100, "profile kJ input stored as kcal");
            profile.CalculateCommand.Execute(null);
            check(profile.Result.Contains("8786") && profile.Result.Contains("кДж"),
                "profile calculation labels selected energy unit");

            var entries = new[] { new DiaryEntry { Date = DateTime.Today, Product = "=1+1",
                Meal = "Завтрак", Mass = 100, Calories = 100, Protein = 10, Fat = 3, Carbs = 5 } };
            var summary = new StatisticsSummary(entries);
            check(summary.Calories == 100 && summary.Describe(DateTime.Today, DateTime.Today).Contains("418 кДж"),
                "statistics displays kJ without changing raw totals");
            var csv = DiaryCsvExporter.BuildLines(entries, true);
            check(csv[0].Contains(";кДж;") && csv[1].Contains(";418,4;") &&
                csv[1].Contains(";10;3;5"), "CSV energy and nutrient units");
            check(csv[1].Contains("'=1+1"), "CSV formula escaping retained");
            var kcalCsv = DiaryCsvExporter.BuildLines(entries, false);
            check(kcalCsv[0].Contains(";ккал;") && kcalCsv[1].Contains(";100;100;10;3;5"),
                "CSV explicit kcal export independent of global selection");

            var productWindow = new ProductsWindow(products, repository);
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.DataBind);
            var grid = (DataGrid)productWindow.FindName("ProductsGrid");
            check(grid.Columns.Any(x => x.Header?.ToString() == "кДж"),
                "catalog window energy header matches setting");
            productWindow.Close();
            var profileWindow = new ProfileWindow(source);
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.DataBind);
            check(((TextBox)profileWindow.FindName("CustomCaloriesBox")).Text ==
                EnergyUnits.Convert(source.Calories).ToString(), "profile window displayed energy conversion");
            profileWindow.Close();
            AppSettings.Current.UseKilojoules = false;
            check(EnergyUnits.Convert(100) == 100 && EnergyUnits.Symbol == "ккал" && entries[0].Calories == 100,
                "switching units leaves database values unchanged");
        }
        finally { AppSettings.Current.UseKilojoules = previous; }
    }
    private sealed class FakeProducts : IProductRepository
    {
        public ProductInfo? Saved { get; private set; }
        public Task SaveProductAsync(ProductInfo product, bool isNew) { Saved = product; return Task.CompletedTask; }
        public Task DeleteProductAsync(ProductInfo product) => Task.CompletedTask;
    }
    private sealed class ProductDialogs : IProductDialogs { public bool ConfirmDelete(ProductInfo product) => true; }
    private sealed class ProfileDialogs : IProfileDialogs { public bool ConfirmLowWeight(string reason) => true; }
}
