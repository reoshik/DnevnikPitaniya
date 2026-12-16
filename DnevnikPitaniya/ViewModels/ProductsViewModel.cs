using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Data;

namespace DnevnikPitaniya;

public sealed class ProductsViewModel : ObservableObject
{
    private readonly ObservableCollection<ProductInfo> products;
    private readonly IProductRepository repository;
    private readonly IProductDialogs dialogs;
    private readonly bool useKilojoules = AppSettings.Current.UseKilojoules;
    private ProductInfo? selected;
    private string search = "", filter = "Все категории", category = "Другое";
    private string name = "", brand = "", photo = "", calories = "", protein = "", fat = "", carbs = "";
    private string status = "";
    private bool busy, hasError;

    public string[] Categories { get; } =
        ["Другое", "Крупы и макароны", "Молочные продукты", "Мясо и птица",
         "Рыба и морепродукты", "Овощи", "Фрукты и ягоды", "Яйца",
         "Хлеб и выпечка", "Напитки", "Орехи и семена", "Сладости"];
    public string[] Filters { get; }
    public ListCollectionView ProductsView { get; }
    public AsyncCommand NewCommand { get; }
    public AsyncCommand SaveCommand { get; }
    public AsyncCommand DeleteCommand { get; }
    public bool IsAvailable => !busy;
    public bool HasError { get => hasError; private set => Set(ref hasError, value); }
    public string Status { get => status; private set => Set(ref status, value); }
    public string CountText => ProductsView.IsEmpty ? "Продукты не найдены" :
        $"Показано: {ProductsView.Count} · Всего в каталоге: {products.Count}";
    public string EditorTitle => selected == null ? "Новый продукт" : "Редактирование";
    public string SaveCaption => selected == null ? "Добавить продукт" : "Сохранить изменения";
    public string Search { get => search; set { if (Set(ref search, value)) RefreshFilter(); } }
    public string Filter { get => filter; set { if (Set(ref filter, value)) RefreshFilter(); } }
    public string Category { get => category; set => Set(ref category, value); }
    public string NameText { get => name; set => Set(ref name, value); }
    public string BrandText { get => brand; set => Set(ref brand, value); }
    public string PhotoText { get => photo; set => Set(ref photo, value); }
    public string CaloriesText { get => calories; set => Set(ref calories, value); }
    public string ProteinText { get => protein; set => Set(ref protein, value); }
    public string FatText { get => fat; set => Set(ref fat, value); }
    public string CarbsText { get => carbs; set => Set(ref carbs, value); }
    public ProductInfo? SelectedProduct
    {
        get => selected;
        set
        {
            if (!Set(ref selected, value)) return;
            FillEditor(value);
            Notify(nameof(EditorTitle)); Notify(nameof(SaveCaption)); RefreshCommands();
        }
    }

    public ProductsViewModel(ObservableCollection<ProductInfo> products,
        IProductRepository repository, IProductDialogs dialogs)
    {
        this.products = products; this.repository = repository; this.dialogs = dialogs;
        Filters = new[] { "Все категории" }.Concat(Categories).ToArray();
        ProductsView = new ListCollectionView(products);
        ProductsView.Filter = item => item is ProductInfo p &&
            (Filter == "Все категории" || p.Category == Filter) &&
            (p.Name.Contains(Search.Trim(), StringComparison.CurrentCultureIgnoreCase) ||
             p.Brand.Contains(Search.Trim(), StringComparison.CurrentCultureIgnoreCase));
        NewCommand = new AsyncCommand(() => { ResetEditor(); return Task.CompletedTask; },
            () => !busy, ShowException);
        SaveCommand = new AsyncCommand(SaveAsync, () => !busy, ShowException);
        DeleteCommand = new AsyncCommand(DeleteAsync, () => !busy && selected != null, ShowException);
        // Представление получает уведомления об изменениях общей коллекции автоматически.
    }

    private void RefreshFilter() { ProductsView.Refresh(); Notify(nameof(CountText)); }
    private void RefreshCommands() { NewCommand.Refresh(); SaveCommand.Refresh(); DeleteCommand.Refresh(); }
    private void SetBusy(bool value) { busy = value; Notify(nameof(IsAvailable)); RefreshCommands(); }
    private void ShowException(Exception ex) => SetStatus("Не удалось выполнить действие: " + ex.Message, true);
    private void SetStatus(string text, bool error = false) { HasError = error; Status = text; }
    private static string Number(decimal value) => value.ToString(CultureInfo.CurrentCulture);
    private void FillEditor(ProductInfo? p)
    {
        NameText = p?.Name ?? ""; BrandText = p?.Brand ?? ""; PhotoText = p?.PhotoUrl ?? "";
        Category = p != null && Categories.Contains(p.Category) ? p.Category : "Другое";
        CaloriesText = p == null ? "" : Number(EnergyUnits.Convert(p.Calories, useKilojoules));
        ProteinText = p == null ? "" : Number(p.Protein);
        FatText = p == null ? "" : Number(p.Fat);
        CarbsText = p == null ? "" : Number(p.Carbs);
        SetStatus("");
    }
    private void ResetEditor()
    {
        SelectedProduct = null;
        FillEditor(null);
    }
    public void ImportDraft(ProductInfo product)
    {
        SelectedProduct = null;
        FillEditor(product);
        SetStatus("Данные из Open Food Facts. Проверьте КБЖУ и категорию, затем нажмите «Добавить продукт».");
    }
    private static bool ReadNumber(string text, out decimal value) =>
        decimal.TryParse(text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out value) && value >= 0;

    private ProductInfo? ReadProduct()
    {
        string name = NameText.Trim(), brand = BrandText.Trim(), url = PhotoText.Trim();
        string? error = null;
        if (name.Length == 0) error = "Введите название продукта.";
        else if (products.Any(p => !ReferenceEquals(p, selected) &&
            string.Equals(p.Name.Trim(), name, StringComparison.CurrentCultureIgnoreCase) &&
            string.Equals(p.Brand.Trim(), brand, StringComparison.CurrentCultureIgnoreCase)))
            error = "Продукт с таким названием и брендом уже существует.";
        if (error != null) { SetStatus(error, true); return null; }
        if (!ReadNumber(CaloriesText, out decimal kcal) || !ReadNumber(ProteinText, out decimal p) ||
            !ReadNumber(FatText, out decimal f) || !ReadNumber(CarbsText, out decimal c))
        { SetStatus("Заполните КБЖУ неотрицательными числами. Допустимы запятая или точка.", true); return null; }
        if (kcal > EnergyUnits.Convert(1000, useKilojoules) || p > 100 || f > 100 || c > 100 || p + f + c > 100)
        { SetStatus($"Проверьте данные на 100 г: до {EnergyUnits.Convert(1000, useKilojoules):0} {EnergyUnits.SymbolFor(useKilojoules)} и сумма БЖУ не более 100 г.", true); return null; }
        if (url.Length > 0 && (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps))
        { SetStatus("Укажите корректную HTTPS-ссылку на фото.", true); return null; }
        return new ProductInfo(name, EnergyUnits.ToKilocalories(kcal, useKilojoules), p, f, c)
        {
            Id = selected?.Id ?? 0, Brand = brand,
            Category = Categories.Contains(Category) ? Category : "Другое",
            PhotoUrl = url.Length == 0 ? null : url
        };
    }

    private async Task SaveAsync()
    {
        var updated = ReadProduct();
        if (updated == null) return;
        var original = selected;
        int index = original == null ? -1 : products.IndexOf(original);
        if (original != null && index < 0) { SetStatus("Продукт не найден. Выберите его заново.", true); return; }
        SetBusy(true);
        try
        {
            await repository.SaveProductAsync(updated, original == null);
            if (original == null) products.Add(updated);
            else products[index] = updated;
            ResetEditor();
            RefreshFilter();
            SetStatus(original == null ? "Продукт добавлен в каталог." : "Изменения сохранены.");
        }
        catch (Exception ex) { ShowException(ex); }
        finally { SetBusy(false); }
    }
    private async Task DeleteAsync()
    {
        if (selected is not { } product || !dialogs.ConfirmDelete(product)) return;
        SetBusy(true);
        try
        {
            await repository.DeleteProductAsync(product);
            products.Remove(product);
            ResetEditor();
            RefreshFilter();
            SetStatus("Продукт удалён.");
        }
        catch (Exception ex) { ShowException(ex); }
        finally { SetBusy(false); }
    }
}
