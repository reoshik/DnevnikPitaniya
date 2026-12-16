using System.Collections.ObjectModel;
using System.Windows;

namespace DnevnikPitaniya
{
    public partial class MainWindow : Window
    {
        private readonly DiaryStore store = new();
        private readonly DiaryViewModel viewModel;
        private readonly UserProfile? authenticatedProfile;
        private readonly bool setupProfile;
        private UserProfile profile { get => viewModel.Profile; set => viewModel.Profile = value; }
        private ObservableCollection<ProductInfo> products => viewModel.Products;
        private void UpdateSummary() => viewModel.RefreshSummary();
        private Task<bool> PersistAsync(Func<Task> action) => viewModel.RunAsync(action);

        public MainWindow() : this(null, false) { }

        public MainWindow(UserProfile? authenticatedProfile, bool setupProfile = false)
        {
            this.authenticatedProfile = authenticatedProfile;
            this.setupProfile = setupProfile;
            InitializeComponent();
            WindowSizing.FitToWorkArea(this);
            viewModel = new DiaryViewModel(store, new DiaryDialogs(this));
            DataContext = viewModel;
            Loaded += LoadData;
        }

        private async void LoadData(object sender, RoutedEventArgs e)
        {
            Loaded -= LoadData;
            viewModel.IsBusy = true;
            try
            {
                var data = await store.LoadAsync(InitialProducts.Create());
                UserProfile selected = authenticatedProfile ?? data.Profile;
                while (authenticatedProfile == null && !PasswordDialog.Authorize(this, selected))
                {
                    var chooser = new ProfilesWindow(selected.Id) { Owner = this };
                    if (chooser.ShowDialog() != true || chooser.SelectedProfile == null) { Close(); return; }
                    selected = chooser.SelectedProfile;
                }
                var entries = selected.Id == data.Profile.Id ? data.Entries :
                    await store.LoadEntriesAsync(selected.Id, DateTime.Today);
                viewModel.Initialize(selected, data.Products, entries);
                AppSettings.Current.ActiveProfileId = selected.Id;
                try { AppSettings.Current.Save(); }
                catch (Exception ex) { viewModel.Message = "Не удалось запомнить профиль: " + ex.Message; }
                if (data.IsNew || setupProfile)
                {
                    var editor = new ProfileWindow(selected) { Owner = this, Title = "Первичная настройка профиля" };
                    if (editor.ShowDialog() == true && editor.SavedProfile is { } saved)
                    {
                        await store.SaveProfileAsync(saved);
                        profile = saved;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, StartupErrors.Describe(ex),
                    "Ошибка запуска", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
            finally { viewModel.IsBusy = false; }
        }
        // Открытие каталога продуктов
        private void Products_Click(object sender, RoutedEventArgs e)
        {
            var window = new ProductsWindow(products, store)
            {
                Owner = this
            };

            window.ShowDialog();

            if (viewModel.SelectedProduct == null)
                viewModel.SelectedProduct = viewModel.ProductView.Cast<ProductInfo>().FirstOrDefault();
        }
        // Остальные пункты меню

        private void Diary_Click(object sender, RoutedEventArgs e)
        {
            MainContentScroll.ScrollToTop();
            DiaryDatePicker.Focus();
        }

        private void Weight_Click(object sender, RoutedEventArgs e)
        {
            new WeightWindow(profile.Id) { Owner = this }.ShowDialog();
        }

        private void Statistics_Click(object sender, RoutedEventArgs e)
        {
            new StatisticsWindow(profile.Id) { Owner = this }.ShowDialog();
        }

        private async void SwitchProfile_Click(object sender, RoutedEventArgs e)
        {
            var window = new ProfilesWindow(profile.Id) { Owner = this };
            if (window.ShowDialog() != true || window.SelectedProfile is not { } selected) return;
            if (profile.Id != selected.Id && !PasswordDialog.Authorize(this, selected)) return;
            await viewModel.SwitchProfileAsync(selected);
            if (profile.Id != selected.Id) return;
            AppSettings.Current.ActiveProfileId = selected.Id;
            try { AppSettings.Current.Save(); }
            catch (Exception ex) { MessageBox.Show(this, "Не удалось запомнить выбор: " + ex.Message); }
        }
        private async void Profile_Click(object sender, RoutedEventArgs e)
        {
            var window = new ProfileWindow(profile) { Owner = this };
            if (window.ShowDialog() == true && window.SavedProfile is { } saved)
            {
                saved.Id = profile.Id;
                if (!await PersistAsync(() => store.SaveProfileAsync(saved))) return;
                profile = saved;
                UpdateSummary();
            }
        }

        private void Settings_Click(object sender, RoutedEventArgs e)
        {
            if (new SettingsWindow { Owner = this }.ShowDialog() != true) return;
            viewModel.DiaryView.Refresh();
            viewModel.ProductView.Refresh();
            UpdateSummary();
        }

        private async void Password_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new PasswordDialog(this, profile, true);
            if (dialog.ShowDialog() != true) return;
            if (!await PersistAsync(() => store.SavePasswordAsync(profile.Id, dialog.SavedHash))) return;
            profile.PasswordHash = dialog.SavedHash;
            MessageBox.Show(this, dialog.SavedHash == null ? "Вход по паролю отключён." :
                "Пароль сохранён. Он потребуется при следующем входе в профиль.");
        }

        private async void Restore_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "Резервная копия (*.json)|*.json" };
            if (dialog.ShowDialog(this) != true) return;
            viewModel.IsBusy = true;
            try
            {
                var service = new BackupService();
                var data = await service.ReadAsync(dialog.FileName);
                if (MessageBox.Show(this,
                    $"В копии профилей: {data.Profiles.Count}, записей дневника: {data.Entries.Count}. " +
                    "Текущие данные ВСЕХ профилей будут заменены. Продолжить?",
                    "Восстановление данных", MessageBoxButton.YesNo, MessageBoxImage.Warning,
                    MessageBoxResult.No) != MessageBoxResult.Yes) return;
                string directory = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "DnevnikPitaniya", "Backups");
                System.IO.Directory.CreateDirectory(directory);
                string safety = System.IO.Path.Combine(directory, $"before-restore-{Guid.NewGuid():N}.json");
                await service.ExportAsync(safety);
                await service.RestoreAsync(data);

                // После замены базы старые объекты и идентификаторы больше не используются.
                MessageBox.Show(this, "Данные восстановлены. Приложение закроется — запустите его снова. " +
                    "Копия прежних данных: " + safety);
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Восстановление не выполнено: " + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally { viewModel.IsBusy = false; }
        }

        private async void Backup_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Резервная копия (*.json)|*.json",
                FileName = $"Дневник_резервная_копия_{DateTime.Now:yyyy-MM-dd_HHmm}.json"
            };
            if (dialog.ShowDialog(this) != true) return;
            if (await PersistAsync(() => new BackupService().ExportAsync(dialog.FileName)))
                MessageBox.Show(this, "Резервная копия всех профилей, продуктов, дневников и измерений сохранена.");
        }

        private void About_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "Дневник питания\n\n" +
                "Приложение для учёта питания и контроля КБЖУ.\n" +
                "Локальные профили, дневник, вес, статистика и резервные копии.\n\n" +
                "Интернет-каталог: Open Food Facts (openfoodfacts.org).\n" +
                "Данные: ODbL; фотографии: CC BY-SA.\n\n" +
                "Расчёты справочные и не заменяют персональные рекомендации специалиста.",
                "О программе");
        }
    }
}
