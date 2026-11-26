using System.Windows.Data;

using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace DnevnikPitaniya
{
    public partial class MainWindow : Window
    {
        private ListCollectionView? productView;
        private UserProfile profile = new();
        private readonly DiaryStore store = new();

        // Общий каталог продуктов для главного окна и каталога
        private readonly ObservableCollection<ProductInfo> products =
            new ObservableCollection<ProductInfo>();

        private readonly ObservableCollection<DiaryEntry> diaryEntries =
            new ObservableCollection<DiaryEntry>();

        public MainWindow()
        {
            InitializeComponent();

            DiaryList.ItemsSource = diaryEntries;

            // Начальный список продуктов
            products.Add(new ProductInfo("Овсяная каша", 68m, 2.4m, 1.4m, 12m));
            products.Add(new ProductInfo("Банан", 89m, 1.1m, 0.3m, 22.8m));
            products.Add(new ProductInfo("Яблоко", 52m, 0.3m, 0.2m, 14m));
            products.Add(new ProductInfo("Куриная грудка", 165m, 31m, 3.6m, 0m));
            products.Add(new ProductInfo("Рис варёный", 130m, 2.7m, 0.3m, 28m));
            products.Add(new ProductInfo("Гречка варёная", 110m, 4.2m, 1.1m, 21.3m));
            products.Add(new ProductInfo("Яйцо", 157m, 12.7m, 10.9m, 0.7m));
            products.Add(new ProductInfo("Творог", 121m, 17m, 5m, 1.8m));
            products.Add(new ProductInfo("Огурец", 15m, 0.8m, 0.1m, 3.6m));
            products.Add(new ProductInfo("Помидор", 18m, 0.9m, 0.2m, 3.9m));
            products.Add(new ProductInfo("Картофель", 77m, 2m, 0.1m, 17m));
            products.Add(new ProductInfo("Греческий йогурт", 97m, 9m, 5m, 3.6m));

            productView = new ListCollectionView(products);
            ProductCombo.ItemsSource = productView;
            ProductCombo.SelectedIndex = 0;

            UpdateSummary();
            Loaded += LoadData;
            IsEnabled = false;
        }

        private async void LoadData(object sender, RoutedEventArgs e)
        {
            try
            {
                var data = await store.LoadAsync(products.ToList());
                profile = data.Profile;
                products.Clear();
                foreach (var product in data.Products) products.Add(product);
                diaryEntries.Clear();
                foreach (var entry in data.Entries) diaryEntries.Add(entry);
                ProductCombo.SelectedIndex = products.Count > 0 ? 0 : -1;
                UpdateSummary();
                IsEnabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "Не удалось подключиться к локальной базе данных. Проверьте SQL Server LocalDB " +
                    "и строку подключения в database.json. Данные не изменены.\n\n" + ex.Message,
                    "База данных недоступна", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private async Task<bool> PersistAsync(Func<Task> action)
        {
            IsEnabled = false;
            try { await action(); return true; }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось сохранить данные.\n\n" + ex.Message,
                    "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            finally { IsEnabled = true; }
        }
        // Добавление продукта в дневник
        private async void AddProduct_Click(object sender, RoutedEventArgs e)
        {
            ProductInfo? product = ProductCombo.SelectedItem as ProductInfo;

            if (product == null)
            {
                MessageText.Text = "Выберите продукт.";
                return;
            }

            string normalized = MassTextBox.Text.Trim().Replace(',', '.');

            decimal mass;

            bool isValidMass = decimal.TryParse(
                normalized,
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out mass
            );

            if (!isValidMass || mass <= 0)
            {
                MessageText.Text = "Введите правильную массу продукта.";
                return;
            }

            ComboBoxItem? selectedMeal =
                MealCombo.SelectedItem as ComboBoxItem;

            if (selectedMeal == null)
            {
                MessageText.Text = "Выберите приём пищи.";
                return;
            }

            string meal = selectedMeal.Content?.ToString() ?? "Перекус";

            // Расчёт питательной ценности
            decimal factor = mass / 100m;

            DiaryEntry entry = new DiaryEntry
            {
                Meal = meal,
                Product = product.Name,
                Mass = mass,
                Calories = product.Calories * factor,
                Protein = product.Protein * factor,
                Fat = product.Fat * factor,
                Carbs = product.Carbs * factor
            };

            entry.UserProfileId = profile.Id;
            if (!await PersistAsync(() => store.SaveEntryAsync(entry))) return;
            diaryEntries.Add(entry);

            MassTextBox.Clear();
            MessageText.Text = "Продукт успешно добавлен!";

            UpdateSummary();
        }

        // Пересчёт калорий и КБЖУ
        private void UpdateSummary()
        {
            decimal calories = diaryEntries.Sum(entry => entry.Calories);
            decimal protein = diaryEntries.Sum(entry => entry.Protein);
            decimal fat = diaryEntries.Sum(entry => entry.Fat);
            decimal carbs = diaryEntries.Sum(entry => entry.Carbs);
            decimal remaining = profile.Calories - calories;

            ProfileNameText.Text = profile.Name;
            ProfileInitialText.Text = profile.Name[..1].ToUpper();
            ProfileGoalText.Text = profile.GoalText;
            NormText.Text = $"{profile.Calories:0} ккал";
            ProteinBar.Maximum = (double)profile.Protein;
            FatBar.Maximum = (double)profile.Fat;
            CarbsBar.Maximum = (double)profile.Carbs;
            EatenText.Text = calories.ToString("0") + " ккал";
            RemainingText.Text = remaining.ToString("0") + " ккал";

            ProteinText.Text =
                "Белки: " + protein.ToString("0.0") + $" / {profile.Protein:0.#} г";

            FatText.Text =
                "Жиры: " + fat.ToString("0.0") + $" / {profile.Fat:0.#} г";

            CarbsText.Text =
                "Углеводы: " + carbs.ToString("0.0") + $" / {profile.Carbs:0.#} г";

            ProteinBar.Value = Math.Min((double)protein, (double)profile.Protein);
            FatBar.Value = Math.Min((double)fat, (double)profile.Fat);
            CarbsBar.Value = Math.Min((double)carbs, (double)profile.Carbs);
        }

        private void ProductSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (productView == null) return;
            string query = ProductSearchBox.Text.Trim();
            productView.Filter = item => item is ProductInfo p &&
                (p.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                 p.Brand.Contains(query, StringComparison.CurrentCultureIgnoreCase));
        }
        // Открытие каталога продуктов
        private void Products_Click(object sender, RoutedEventArgs e)
        {
            var window = new ProductsWindow(products, store)
            {
                Owner = this
            };

            window.ShowDialog();

            if (ProductCombo.SelectedItem == null && products.Count > 0)
                ProductCombo.SelectedIndex = 0;
        }
        // Остальные пункты меню

        private void Diary_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Вы находитесь в разделе «Дневник».");
        }

        private void Weight_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Раздел «История веса» будет создан следующим этапом.");
        }

        private void Statistics_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Раздел «Статистика» будет создан следующим этапом.");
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

        private void About_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "Дневник питания\n\n" +
                "Приложение для учёта питания и контроля КБЖУ.\n" +
                "Разработано на C# и WPF.",
                "О программе");
        }
    }
}



