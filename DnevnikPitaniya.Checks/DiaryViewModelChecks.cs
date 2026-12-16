using System.IO;
using DnevnikPitaniya;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

internal static class DiaryViewModelChecks
{
    public static int Run()
    {
        int count = 0;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                void Check(bool condition, string name)
                {
                    if (!condition) throw new Exception(name);
                    count++;
                    Console.WriteLine("PASS " + name);
                }
                var repository = new FakeRepository();
                var dialogs = new FakeDialogs();
                var vm = new DiaryViewModel(repository, dialogs);
                var product = new ProductInfo("Йогурт", 100, 10, 3, 5) { Brand = "Тест" };
                vm.Initialize(new UserProfile { Id = 7 }, [product], []);
                vm.Search = "тес";
                Check(vm.ProductView.Count == 1, "brand search");
                vm.Search = "несуществующий";
                Check(vm.ProductView.Count == 0, "empty product search");
                vm.Search = "";
                vm.SelectedProduct = product;
                vm.MassText = "150,5";
                vm.AddCommand.ExecuteAsync().GetAwaiter().GetResult();
                Check(vm.Entries.Count == 1 && vm.Entries[0].Calories == 150.5m &&
                      repository.Saved!.UserProfileId == 7, "add portion and profile binding");
                vm.MassText = "-1";
                vm.AddCommand.ExecuteAsync().GetAwaiter().GetResult();
                Check(vm.Entries.Count == 1, "invalid portion rejected");
                repository.Fail = true;
                vm.MassText = "100";
                vm.AddCommand.ExecuteAsync().GetAwaiter().GetResult();
                Check(vm.Entries.Count == 1 && vm.MassText == "100" && vm.IsAvailable,
                    "failed save preserves input and diary");
                var entry = vm.Entries[0];
                vm.SelectedEntry = entry;
                dialogs.Mass = 200;
                vm.EditCommand.ExecuteAsync().GetAwaiter().GetResult();
                Check(ReferenceEquals(vm.Entries[0], entry) && entry.Mass == 150.5m,
                    "failed mass update preserves original");
                vm.DeleteCommand.ExecuteAsync().GetAwaiter().GetResult();
                Check(vm.Entries.Count == 1, "failed delete preserves record");
                DateTime originalDate = vm.SelectedDate;
                vm.ChangeDateAsync(originalDate.AddDays(-1)).GetAwaiter().GetResult();
                Check(vm.SelectedDate == originalDate && vm.Entries.Count == 1,
                    "failed date load preserves date and rows");
                repository.Fail = false;
                vm.EditCommand.ExecuteAsync().GetAwaiter().GetResult();
                Check(vm.Entries[0].Mass == 200 && vm.Entries[0].Calories == 200 &&
                    vm.Entries[0].UserProfileId == 7, "mass update recalculates portion");
                vm.DeleteCommand.ExecuteAsync().GetAwaiter().GetResult();
                Check(vm.Entries.Count == 0 && !vm.DeleteCommand.CanExecute(null),
                    "delete updates selection and command");
                vm.ChangeDateAsync(originalDate.AddDays(-2)).GetAwaiter().GetResult();
                vm.MassText = "50";
                vm.AddCommand.ExecuteAsync().GetAwaiter().GetResult();
                Check(vm.Entries[0].Date == originalDate.AddDays(-2), "new entry uses selected date");
                vm.SwitchProfileAsync(new UserProfile { Id = 9 }).GetAwaiter().GetResult();
                Check(vm.Profile.Id == 9 && repository.LoadedProfile == 9 && vm.Entries.Count == 0,
                    "switch profile replaces diary");
                vm.IsBusy = true;
                Check(!vm.AddCommand.CanExecute(null) && !vm.IsAvailable, "busy state disables actions");
                vm.IsBusy = false;

                // Создаём настоящее окно без Show/Loaded: база не открывается.
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                var source = System.Xml.Linq.XDocument.Load(Path.GetFullPath(
                    Path.Combine(AppContext.BaseDirectory, "../../../../DnevnikPitaniya/App.xaml")));
                System.Xml.Linq.XNamespace ns = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
                var dictionary = new System.Xml.Linq.XElement(ns + "ResourceDictionary",
                    new System.Xml.Linq.XAttribute(System.Xml.Linq.XNamespace.Xmlns + "x",
                        "http://schemas.microsoft.com/winfx/2006/xaml"),
                    source.Root!.Element(ns + "Application.Resources")!.Elements());
                app.Resources = (ResourceDictionary)System.Windows.Markup.XamlReader.Parse(dictionary.ToString().Replace("clr-namespace:DnevnikPitaniya", "clr-namespace:DnevnikPitaniya;assembly=DnevnikPitaniya"));
                var window = new MainWindow();
                var actual = (DiaryViewModel)window.DataContext;
                actual.Initialize(new UserProfile { Id = 12, Name = "Привязка" }, [product], []);
                Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.DataBind);
                Check(((TextBlock)window.FindName("ProfileNameText")).Text == "Привязка",
                    "window profile binding");
                var massBox = (TextBox)window.FindName("MassTextBox");
                massBox.Text = "123";
                Check(actual.MassText == "123", "window input two-way binding");
                Check(((Button)FindAddButton(window)).Command == actual.AddCommand,
                    "window add command binding");
                ProductsViewModelChecks.Run(Check);
                ProfileViewModelChecks.Run(Check);
                ReportViewModelChecks.Run(Check);
                ManagementViewModelChecks.Run(Check);
                EnergyUnitChecks.Run(Check);
                ExportLayoutChecks.Run(Check);
                FinalFeatureChecks.Run(Check);
                PdfExportChecks.Run(Check);
                window.Close();
                app.Shutdown();
            }
            catch (Exception ex) { failure = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure != null) throw new Exception("Diary ViewModel checks failed", failure);
        return count;
    }

    private static object FindAddButton(DependencyObject parent)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(parent))
        {
            if (child is Button button && button.Content?.ToString() == "+  Добавить в дневник") return button;
            if (child is DependencyObject element)
            {
                try { return FindAddButton(element); }
                catch (InvalidOperationException) { }
            }
        }
        throw new InvalidOperationException("Add button not found");
    }

    private sealed class FakeDialogs : IDiaryDialogs
    {
        public decimal? Mass { get; set; }
        public bool ConfirmDelete(DiaryEntry entry) => true;
        public decimal? EditMass(DiaryEntry entry) => Mass;
    }

    private sealed class FakeRepository : IDiaryRepository
    {
        public bool Fail { get; set; }
        public DiaryEntry? Saved { get; private set; }
        public int LoadedProfile { get; private set; }
        private void ThrowIfNeeded() { if (Fail) throw new IOException("Simulated database failure"); }
        public Task<List<DiaryEntry>> LoadEntriesAsync(int profileId, DateTime date)
        {
            ThrowIfNeeded(); LoadedProfile = profileId;
            return Task.FromResult(new List<DiaryEntry>());
        }
        public Task SaveEntryAsync(DiaryEntry entry)
        {
            ThrowIfNeeded(); entry.Id = 1; Saved = entry; return Task.CompletedTask;
        }
        public Task UpdateEntryAsync(DiaryEntry entry) { ThrowIfNeeded(); return Task.CompletedTask; }
        public Task DeleteEntryAsync(DiaryEntry entry) { ThrowIfNeeded(); return Task.CompletedTask; }
    }
}
