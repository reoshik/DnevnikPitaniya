using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Data;
using System.ComponentModel;

namespace DnevnikPitaniya;

public sealed class DiaryViewModel : ObservableObject
{
    private readonly IDiaryRepository repository;
    private readonly IDiaryDialogs dialogs;
    private UserProfile profile = new();
    private bool busy;
    private bool ready;
    private DateTime selectedDate = DateTime.Today;
    private ProductInfo? selectedProduct;
    private DiaryEntry? selectedEntry;
    private string search = "", massText = "", message = "", meal = "Завтрак";

    public ObservableCollection<ProductInfo> Products { get; } = [];
    public ObservableCollection<DiaryEntry> Entries { get; } = [];
    public ListCollectionView ProductView { get; }
    public ListCollectionView DiaryView { get; }
    public string[] Meals { get; } = ["Завтрак", "Обед", "Ужин", "Перекус"];
    public AsyncCommand AddCommand { get; }
    public AsyncCommand EditCommand { get; }
    public AsyncCommand DeleteCommand { get; }
    public bool IsAvailable => !busy;
    public bool IsBusy { get => busy; set { if (Set(ref busy, value)) { Notify(nameof(IsAvailable)); RefreshCommands(); } } }
    public UserProfile Profile { get => profile; set { profile = value; RefreshSummary(); } }
    public ProductInfo? SelectedProduct { get => selectedProduct; set { if (Set(ref selectedProduct, value)) Notify(nameof(PortionPreview)); RefreshCommands(); } }
    public DiaryEntry? SelectedEntry { get => selectedEntry; set { Set(ref selectedEntry, value); RefreshCommands(); } }
    public string MassText { get => massText; set { if (Set(ref massText, value)) Notify(nameof(PortionPreview)); } }
    public string PortionPreview => selectedProduct == null ? "Выберите продукт для расчёта порции." :
        PortionCalculator.TryMass(MassText, out decimal mass)
            ? PortionCalculator.Calculate(selectedProduct, mass).Describe()
            : "Введите массу — здесь появится КБЖУ порции.";
    public string Message { get => message; set => Set(ref message, value); }
    public string SelectedMeal { get => meal; set => Set(ref meal, value); }
    public string Search
    {
        get => search;
        set { if (Set(ref search, value)) ProductView.Refresh(); }
    }

    // Дата меняется в модели только после успешной загрузки.
    public DateTime? Date
    {
        get => selectedDate;
        set
        {
            if (!ready || value == null || value.Value.Date == selectedDate) { Notify(); return; }
            _ = ChangeDateAsync(value.Value.Date);
        }
    }
    public DateTime SelectedDate => selectedDate;
    public string ProfileName => profile.Name;
    public string ProfileInitial => string.IsNullOrWhiteSpace(profile.Name) ? "?" : profile.Name[..1].ToUpper();
    public string ProfileGoal => profile.GoalText;
    public string Norm => EnergyUnits.Format(profile.Calories);
    public string Eaten => EnergyUnits.Format(Entries.Sum(x => x.Calories));
    public string Remaining => EnergyUnits.Format(profile.Calories - Entries.Sum(x => x.Calories));
    public double ProteinMax => (double)profile.Protein;
    public double FatMax => (double)profile.Fat;
    public double CarbsMax => (double)profile.Carbs;
    public double ProteinValue => Math.Min((double)Entries.Sum(x => x.Protein), ProteinMax);
    public double FatValue => Math.Min((double)Entries.Sum(x => x.Fat), FatMax);
    public double CarbsValue => Math.Min((double)Entries.Sum(x => x.Carbs), CarbsMax);
    public string ProteinText => $"Белки: {Entries.Sum(x => x.Protein):0.0} / {profile.Protein:0.#} г";
    public string FatText => $"Жиры: {Entries.Sum(x => x.Fat):0.0} / {profile.Fat:0.#} г";
    public string CarbsText => $"Углеводы: {Entries.Sum(x => x.Carbs):0.0} / {profile.Carbs:0.#} г";

    public DiaryViewModel(IDiaryRepository repository, IDiaryDialogs dialogs)
    {
        this.repository = repository;
        this.dialogs = dialogs;
        ProductView = new ListCollectionView(Products);
        ProductView.Filter = item => item is ProductInfo p &&
            (p.Name.Contains(search.Trim(), StringComparison.CurrentCultureIgnoreCase) ||
             p.Brand.Contains(search.Trim(), StringComparison.CurrentCultureIgnoreCase));
        DiaryView = new ListCollectionView(Entries);
        DiaryView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(DiaryEntry.Meal)));
        DiaryView.CustomSort = new MealComparer();
        AddCommand = new AsyncCommand(AddAsync, () => ready && !busy && selectedProduct != null, ShowError);
        EditCommand = new AsyncCommand(EditAsync, () => ready && !busy && selectedEntry != null, ShowError);
        DeleteCommand = new AsyncCommand(DeleteAsync, () => ready && !busy && selectedEntry != null, ShowError);
        Entries.CollectionChanged += (_, _) => RefreshSummary();
    }

    public void Initialize(UserProfile user, IEnumerable<ProductInfo> products, IEnumerable<DiaryEntry> entries)
    {
        Profile = user;
        Products.Clear();
        foreach (var product in products) Products.Add(product);
        ReplaceEntries(entries);
        SelectedProduct = Products.FirstOrDefault();
        ready = true;
        RefreshCommands();
    }

    public async Task<bool> RunAsync(Func<Task> action)
    {
        if (busy) return false;
        IsBusy = true;
        try { await action(); return true; }
        catch (Exception ex) { ShowError(ex); return false; }
        finally { IsBusy = false; }
    }

    public async Task ChangeDateAsync(DateTime date)
    {
        if (!ready || busy) { Notify(nameof(Date)); return; }
        await RunAsync(async () =>
        {
            var entries = await repository.LoadEntriesAsync(profile.Id, date.Date);
            selectedDate = date.Date;
            ReplaceEntries(entries);
            Message = "";
        });
        Notify(nameof(Date));
    }

    public async Task SwitchProfileAsync(UserProfile user)
    {
        await RunAsync(async () =>
        {
            var entries = await repository.LoadEntriesAsync(user.Id, selectedDate);
            Profile = user;
            ReplaceEntries(entries);
            Message = "";
        });
    }

    private void ReplaceEntries(IEnumerable<DiaryEntry> entries)
    {
        SelectedEntry = null;
        Entries.Clear();
        foreach (var entry in entries) Entries.Add(entry);
    }

    private async Task AddAsync()
    {
        if (selectedProduct is not { } product) return;
        if (!PortionCalculator.TryMass(MassText, out decimal mass))
        { Message = PortionCalculator.MassError; return; }
        if (!Meals.Contains(SelectedMeal)) { Message = "Выберите приём пищи."; return; }
        var nutrition = PortionCalculator.Calculate(product, mass);
        var entry = new DiaryEntry
        {
            UserProfileId = profile.Id, Date = selectedDate, Meal = SelectedMeal,
            Product = product.DisplayName, Mass = mass, Calories = nutrition.Calories,
            Protein = nutrition.Protein, Fat = nutrition.Fat, Carbs = nutrition.Carbs
        };
        await RunAsync(async () =>
        {
            await repository.SaveEntryAsync(entry);
            Entries.Add(entry);
            MassText = "";
            Message = "Продукт успешно добавлен!";
        });
    }

    private async Task DeleteAsync()
    {
        if (selectedEntry is not { } entry || !dialogs.ConfirmDelete(entry)) return;
        await RunAsync(async () =>
        {
            await repository.DeleteEntryAsync(entry);
            Entries.Remove(entry);
            SelectedEntry = null;
            Message = "Запись удалена.";
        });
    }

    private async Task EditAsync()
    {
        if (selectedEntry is not { } entry || dialogs.EditEntry(entry, Products.ToArray()) is not { } updated) return;
        if (!PortionCalculator.IsValidMass(updated.Mass)) { Message = PortionCalculator.MassError; return; }
        if (updated.Id != entry.Id || updated.UserProfileId != profile.Id || !Meals.Contains(updated.Meal) ||
            string.IsNullOrWhiteSpace(updated.Product)) { Message = "Некорректные данные записи."; return; }
        await RunAsync(async () =>
        {
            await repository.UpdateEntryAsync(updated);
            if (updated.Date.Date == selectedDate)
            {
                Entries[Entries.IndexOf(entry)] = updated;
                SelectedEntry = updated;
            }
            else { Entries.Remove(entry); SelectedEntry = null; }
            Message = updated.Date.Date == selectedDate ? "Запись изменена." :
                $"Запись перенесена на {updated.Date:dd.MM.yyyy}.";
        });
    }

    public void RefreshSummary()
    {
        foreach (string name in new[] { nameof(ProfileName), nameof(ProfileInitial), nameof(ProfileGoal),
            nameof(Norm), nameof(Eaten), nameof(Remaining), nameof(ProteinMax), nameof(FatMax),
            nameof(CarbsMax), nameof(ProteinValue), nameof(FatValue), nameof(CarbsValue),
            nameof(ProteinText), nameof(FatText), nameof(CarbsText), nameof(PortionPreview) }) Notify(name);
    }
    private void RefreshCommands()
    {
        AddCommand?.Refresh(); EditCommand?.Refresh(); DeleteCommand?.Refresh();
    }
    private void ShowError(Exception ex) => Message = "Не удалось выполнить действие: " + ex.Message;
    private sealed class MealComparer : System.Collections.IComparer
    {
        public int Compare(object? x, object? y)
        {
            if (x is not DiaryEntry a || y is not DiaryEntry b) return 0;
            string[] meals = ["Завтрак", "Обед", "Ужин", "Перекус"];
            int order = Array.IndexOf(meals, a.Meal).CompareTo(Array.IndexOf(meals, b.Meal));
            return order != 0 ? order : a.Id.CompareTo(b.Id);
        }
    }
}
