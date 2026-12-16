using DnevnikPitaniya;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows.Controls;
using System.Windows.Threading;

internal static class FinalFeatureChecks
{
    public static void Run(Action<bool, string> check)
    {
        string password = "Проверка_пароля_123";
        string hash = PasswordHasher.Hash(password), other = PasswordHasher.Hash(password);
        check(hash != other && !hash.Contains(password) && PasswordHasher.IsValidFormat(hash),
            "password stored as salted PBKDF2 hash");
        check(PasswordHasher.Verify(password, hash) && !PasswordHasher.Verify("Неверный пароль", hash),
            "password verification accepts correct and rejects wrong password");
        check(!PasswordHasher.Verify(password, "pbkdf2-sha256$999999999$bad$bad") &&
              !PasswordHasher.Verify(password, null), "malformed password hash rejected without expensive derivation");
        bool shortRejected = false;
        try { PasswordHasher.Hash("123"); } catch (ArgumentException) { shortRejected = true; }
        check(shortRejected, "short password rejected");
        var protectedProfile = new ProfileViewModel(new UserProfile { PasswordHash = hash }, new NoProfileDialogs());
        protectedProfile.NameText = "Новое имя";
        protectedProfile.SaveCommand.Execute(null);
        check(protectedProfile.SavedProfile?.PasswordHash == hash, "editing profile preserves password hash");
        var backup = new BackupService.BackupData(1, DateTime.UtcNow,
            [new UserProfile { Id = 1, PasswordHash = hash }], [], [], []);
        BackupService.Validate(backup);
        check(true, "backup accepts supported password hash");
        backup.Profiles[0].PasswordHash = "plaintext";
        bool badHashRejected = false;
        try { BackupService.Validate(backup); } catch (InvalidDataException) { badHashRejected = true; }
        check(badHashRejected, "backup rejects malformed credential data");

        var products = OpenFoodFactsClient.Parse("""
            {"products":[
             {"product_name":"Yoghurt","product_name_ru":"Йогурт","brands":"Бренд",
              "image_front_small_url":"https://images.openfoodfacts.org/photo.jpg",
              "nutriments":{"energy-kcal_100g":97,"proteins_100g":9,"fat_100g":5,"carbohydrates_100g":3.6}},
             {"product_name":"Другой","image_front_small_url":"file:///private.jpg",
              "nutriments":{"energy_100g":418.4,"proteins_100g":"10","fat_100g":"2","carbohydrates_100g":"15"}},
             {"product_name":"Неполные данные","nutriments":{"energy-kcal_100g":52}},
             {"product_name":"Yoghurt","product_name_ru":"Йогурт","brands":"Бренд",
              "nutriments":{"energy-kcal_100g":97,"proteins_100g":9,"fat_100g":5,"carbohydrates_100g":3.6}},
             {"product_name":"Ошибка","nutriments":{"energy-kcal_100g":-1,"proteins_100g":9,"fat_100g":5,"carbohydrates_100g":3.6}},
             null]}
            """);
        check(products.Count == 2 && products[0].Name == "Йогурт" && products[0].Brand == "Бренд" &&
            products[0].PhotoUrl?.StartsWith("https://") == true, "online product parser keeps Russian name brand photo and removes duplicates");
        check(products[1].Calories == 100 && products[1].Protein == 10 && products[1].PhotoUrl == null,
            "online product parser converts kJ strings and rejects non-HTTPS image");
        var hits = OpenFoodFactsClient.Parse("""
            {"hits":[
             {"product_name":"Nutella","brands":["xx:nutella","en:ferrero"],
              "nutriments":{"energy-kcal_100g":539,"proteins_100g":6.3,"fat_100g":30.9,"carbohydrates_100g":57.5}},
             {"product_name":"Nutella","brands":["xx:nutella","en:ferrero"],
              "image_front_small_url":"https://images.openfoodfacts.org/nutella.jpg",
              "nutriments":{"energy-kcal_100g":539,"proteins_100g":6.3,"fat_100g":30.9,"carbohydrates_100g":57.5}}]}
            """);
        check(hits.Count == 1 && hits[0].Brand == "Nutella, Ferrero" && hits[0].PhotoUrl != null,
            "new search API parses hits and brand arrays and prefers duplicate with photo");
        var onlineSearch = new FakeSearch(products);
        using var online = new OnlineProductsViewModel(onlineSearch);
        online.Query = "а";
        online.SearchCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(onlineSearch.Calls == 0 && !online.UseCommand.CanExecute(null), "online short search does not call service");
        online.Query = "йогурт";
        online.SearchCommand.ExecuteAsync().GetAwaiter().GetResult();
        online.SelectedProduct = online.Results[0];
        bool accepted = false; online.Accepted += () => accepted = true;
        online.UseCommand.Execute(null);
        check(online.Results.Count == 2 && accepted && online.IsAvailable, "online search and product selection");
        onlineSearch.Fail = true;
        online.SearchCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(online.Results.Count == 2 && online.Status.Contains("Тест") && online.IsAvailable,
            "online failure preserves results and restores controls");
        var local = new ObservableCollection<ProductInfo>();
        var catalog = new ProductsViewModel(local, new NoProducts(), new NoProductDialogs());
        catalog.ImportDraft(products[0]);
        check(local.Count == 0 && catalog.SelectedProduct == null && catalog.NameText == "Йогурт" &&
            catalog.BrandText == "Бренд", "online import creates reviewable draft without saving");
        catalog.SaveCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(local.Count == 1 && local[0].Calories == 97 && local[0].PhotoUrl == products[0].PhotoUrl,
            "confirmed online draft saves to local catalog");

        var portion = PortionCalculator.Calculate(products[0], 150.5m);
        check(portion.Calories == 145.985m && portion.Protein == 13.545m,
            "portion preview uses exact proportional calculation");
        check(!PortionCalculator.TryMass("0.00001", out _) && PortionCalculator.TryMass("150,5", out _) &&
              !PortionCalculator.TryMass("100001", out _), "portion input respects storage precision and limits");
        var main = new MainWindow();
        var vm = (DiaryViewModel)main.DataContext;
        products[0].PhotoUrl = null; // Автопроверки интерфейса не загружают изображения из сети.
        vm.Initialize(new UserProfile(), products, []); vm.MassText = "150,5";
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.DataBind);
        check(((TextBlock)main.FindName("PortionPreviewText")).Text == portion.Describe(),
            "main window live portion preview binding");
        var entries = new[] { new DiaryEntry { Calories = 100, Protein = 10, Fat = 2, Carbs = 15 },
            new DiaryEntry { Calories = 50, Protein = 5, Fat = 1, Carbs = 7 } };
        string subtotal = (string)new MealSummaryConverter().Convert([entries, 2], typeof(string), "", CultureInfo.InvariantCulture);
        check(subtotal.Contains("150") && subtotal.Contains("15"), "meal totals sum energy and macros");
        main.Close();

        var originalEntry = new DiaryEntry { Id = 4, UserProfileId = 7, Date = new DateTime(2024, 1, 2),
            Meal = "Обед", Product = "Удалённый продукт · Бренд", Mass = 123.4567m,
            Calories = 987.6543m, Protein = 12.3456m, Fat = 2.5m, Carbs = 9.1m };
        var editor = new EntryEditorViewModel(originalEntry, products);
        editor.SaveCommand.Execute(null);
        check(editor.SavedEntry?.Calories == originalEntry.Calories && editor.SavedEntry.Protein == originalEntry.Protein &&
            editor.SavedEntry.Product == originalEntry.Product, "entry editor preserves snapshot and exact values after catalog deletion");
        editor.Date = originalEntry.Date.AddDays(1); editor.Meal = "Ужин"; editor.Mass = "100";
        editor.SelectedProduct = editor.ProductsView.Cast<EntryProductOption>().Last();
        editor.SaveCommand.Execute(null);
        check(editor.SavedEntry?.Date == originalEntry.Date.AddDays(1) && editor.SavedEntry.Meal == "Ужин" &&
            editor.SavedEntry.Calories == products[^1].Calories && originalEntry.Mass == 123.4567m,
            "entry editor changes date meal product and portion without mutating original");
        var entryRepo = new EntryRepository { Fail = true };
        var diary = new DiaryViewModel(entryRepo, new EntryDialogs { Updated = editor.SavedEntry });
        diary.Initialize(new UserProfile { Id = 7 }, products, [originalEntry]);
        diary.SelectedEntry = originalEntry;
        diary.EditCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(diary.Entries.Count == 1 && diary.Entries[0] == originalEntry,
            "failed full entry update preserves original diary");
        entryRepo.Fail = false;
        diary.EditCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(diary.Entries.Count == 0 && diary.SelectedEntry == null && entryRepo.Saved?.Date == editor.SavedEntry?.Date,
            "successful date change moves entry out of current diary");
        editor.Mass = "abc"; editor.SaveCommand.Execute(null);
        check(editor.SavedEntry == null && editor.Error.Length > 0, "entry editor rejects invalid portion");
        var editorWindow = new EntryEditorWindow(originalEntry, products);
        check(editorWindow.DataContext is EntryEditorViewModel, "entry editor window loads compiled XAML");
        editorWindow.Close();
        var window = new OnlineProductsWindow(onlineSearch);
        check(window.DataContext is OnlineProductsViewModel, "online window loads compiled XAML and view model");
        window.Close();

        var largeCatalog = new ObservableCollection<ProductInfo>(Enumerable.Range(0, 10000)
            .Select(i => new ProductInfo("Продукт " + i, 100, 10, 2, 15) { Brand = "Марка " + i }));
        var large = new ProductsViewModel(largeCatalog, new NoProducts(), new NoProductDialogs());
        var clock = Stopwatch.StartNew(); large.Search = "9999"; clock.Stop();
        check(large.ProductsView.Count == 1, "catalog searches 10000 products correctly");
        Console.WriteLine($"INFO search of 10000 products: {clock.Elapsed.TotalMilliseconds:0.0} ms");
    }
    private sealed class FakeSearch(IReadOnlyList<ProductInfo> products) : IOnlineProductSearch
    {
        public int Calls { get; private set; }
        public bool Fail { get; set; }
        public Task<IReadOnlyList<ProductInfo>> SearchAsync(string query, CancellationToken cancellationToken)
        { Calls++; if (Fail) throw new IOException("Тест: сервис недоступен"); return Task.FromResult(products); }
    }
    private sealed class NoProducts : IProductRepository
    {
        public Task SaveProductAsync(ProductInfo product, bool isNew) => Task.CompletedTask;
        public Task DeleteProductAsync(ProductInfo product) => Task.CompletedTask;
    }
    private sealed class NoProductDialogs : IProductDialogs { public bool ConfirmDelete(ProductInfo product) => false; }
    private sealed class NoProfileDialogs : IProfileDialogs { public bool ConfirmLowWeight(string reason) => true; }
    private sealed class EntryDialogs : IDiaryDialogs
    {
        public DiaryEntry? Updated { get; set; }
        public bool ConfirmDelete(DiaryEntry entry) => false;
        public decimal? EditMass(DiaryEntry entry) => null;
        public DiaryEntry? EditEntry(DiaryEntry entry, IReadOnlyList<ProductInfo> products) => Updated;
    }
    private sealed class EntryRepository : IDiaryRepository
    {
        public bool Fail { get; set; }
        public DiaryEntry? Saved { get; private set; }
        public Task<List<DiaryEntry>> LoadEntriesAsync(int profileId, DateTime date) => Task.FromResult(new List<DiaryEntry>());
        public Task SaveEntryAsync(DiaryEntry entry) => Task.CompletedTask;
        public Task DeleteEntryAsync(DiaryEntry entry) => Task.CompletedTask;
        public Task UpdateEntryAsync(DiaryEntry entry)
        { if (Fail) throw new IOException("Update failed"); Saved = entry; return Task.CompletedTask; }
    }
}
