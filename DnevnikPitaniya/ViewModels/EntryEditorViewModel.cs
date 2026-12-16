using System.Collections.ObjectModel;
using System.Windows.Data;

namespace DnevnikPitaniya;

public sealed class EntryEditorViewModel : ObservableObject
{
    private readonly DiaryEntry original;
    private DateTime? date;
    private string meal, mass, search = "", error = "";
    private EntryProductOption? selected;
    public ListCollectionView ProductsView { get; }
    public string[] Meals { get; } = ["Завтрак", "Обед", "Ужин", "Перекус"];
    public DateTime? Date { get => date; set => Set(ref date, value); }
    public string Meal { get => meal; set => Set(ref meal, value); }
    public string Mass { get => mass; set { if (Set(ref mass, value)) Notify(nameof(Preview)); } }
    public string Search { get => search; set { if (Set(ref search, value)) ProductsView.Refresh(); } }
    public EntryProductOption? SelectedProduct { get => selected; set { if (Set(ref selected, value)) Notify(nameof(Preview)); } }
    public string Error { get => error; private set => Set(ref error, value); }
    public string Preview => selected != null && PortionCalculator.TryMass(Mass, out decimal grams)
        ? PortionCalculator.Calculate(selected.Product, grams).Describe() : "Выберите продукт и введите массу.";
    public DiaryEntry? SavedEntry { get; private set; }
    public RelayCommand SaveCommand { get; }
    public event Action? Accepted;
    public EntryEditorViewModel(DiaryEntry entry, IEnumerable<ProductInfo> products)
    {
        original = entry; date = entry.Date.Date; meal = entry.Meal; mass = entry.Mass.ToString();
        // Сохраняем пищевую ценность старой записи даже после удаления/изменения продукта в каталоге.
        decimal portion = entry.Mass > 0 ? entry.Mass : 100;
        var snapshot = new ProductInfo(entry.Product, entry.Calories * 100 / portion,
            entry.Protein * 100 / portion, entry.Fat * 100 / portion, entry.Carbs * 100 / portion);
        selected = new EntryProductOption(entry.Product + " (данные из записи)", snapshot);
        var options = new ObservableCollection<EntryProductOption> { selected };
        foreach (var p in products) options.Add(new(p.DisplayName, p));
        ProductsView = new ListCollectionView(options) {
            Filter = item => item is EntryProductOption p && p.Caption.Contains(Search.Trim(), StringComparison.CurrentCultureIgnoreCase) };
        SaveCommand = new RelayCommand(Save);
    }
    private void Save()
    {
        SavedEntry = null; Error = "";
        if (Date is not DateTime day || day.Date == DateTime.MaxValue.Date || !Meals.Contains(Meal) || SelectedProduct == null)
        { Error = "Выберите дату, приём пищи и продукт."; return; }
        if (!PortionCalculator.TryMass(Mass, out decimal grams)) { Error = PortionCalculator.MassError; return; }
        PortionNutrition value;
        if (ProductsView.SourceCollection.Cast<EntryProductOption>().First() == selected)
        {
            if (original.Mass <= 0) { Error = "В старой записи не указана масса. Выберите продукт из каталога для пересчёта."; return; }
            decimal ratio = grams / original.Mass;
            value = new(original.Calories * ratio, original.Protein * ratio, original.Fat * ratio, original.Carbs * ratio);
        }
        else value = PortionCalculator.Calculate(SelectedProduct.Product, grams);
        SavedEntry = new DiaryEntry { Id = original.Id, UserProfileId = original.UserProfileId,
            Date = day.Date, Meal = Meal, Product = SelectedProduct.Product.DisplayName, Mass = grams,
            Calories = value.Calories, Protein = value.Protein, Fat = value.Fat, Carbs = value.Carbs };
        Accepted?.Invoke();
    }
}

public sealed record EntryProductOption(string Caption, ProductInfo Product);
