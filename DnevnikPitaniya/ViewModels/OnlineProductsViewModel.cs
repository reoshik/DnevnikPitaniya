using System.Collections.ObjectModel;

namespace DnevnikPitaniya;

public sealed class OnlineProductsViewModel : AsyncViewModel, IDisposable
{
    private readonly IOnlineProductSearch search;
    private readonly CancellationTokenSource cancellation = new();
    private string query = "";
    private ProductInfo? selected;
    public string Query { get => query; set => Set(ref query, value); }
    public ObservableCollection<ProductInfo> Results { get; } = [];
    public ProductInfo? SelectedProduct { get => selected; set { if (Set(ref selected, value)) RefreshCommands(); } }
    public AsyncCommand SearchCommand { get; }
    public RelayCommand UseCommand { get; }
    public event Action? Accepted;
    public OnlineProductsViewModel(IOnlineProductSearch search)
    {
        this.search = search;
        SearchCommand = Command(SearchAsync);
        UseCommand = new RelayCommand(() => Accepted?.Invoke(), () => IsAvailable && SelectedProduct != null);
        Status = "Введите название продукта или бренд и нажмите «Найти».";
    }
    protected override void RefreshCommands() { SearchCommand?.Refresh(); UseCommand?.Refresh(); }
    private async Task SearchAsync()
    {
        if (Query.Trim().Length is < 2 or > 80) { Status = "Введите от 2 до 80 символов."; return; }
        await RunAsync(async () =>
        {
            Status = "Ищем продукты в интернете…";
            var products = await search.SearchAsync(Query.Trim(), cancellation.Token);
            if (cancellation.IsCancellationRequested) return;
            SelectedProduct = null; Results.Clear();
            foreach (var product in products) Results.Add(product);
            Status = Results.Count == 0 ? "Продукты с полными данными КБЖУ не найдены. Попробуйте другое название или добавьте продукт вручную." :
                $"Найдено: {Results.Count}. Выберите продукт; перед сохранением данные можно исправить.";
        });
    }
    public void Dispose() { cancellation.Cancel(); cancellation.Dispose(); }
}
