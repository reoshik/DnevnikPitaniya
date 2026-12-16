using System.Windows;

namespace DnevnikPitaniya;

public partial class OnlineProductsWindow : Window
{
    private readonly OnlineProductsViewModel viewModel;
    public ProductInfo? SelectedProduct => viewModel.SelectedProduct;
    public OnlineProductsWindow(IOnlineProductSearch? search = null)
    {
        InitializeComponent(); WindowSizing.FitToWorkArea(this);
        viewModel = new OnlineProductsViewModel(search ?? new OpenFoodFactsClient());
        DataContext = viewModel;
        viewModel.Accepted += () => DialogResult = true;
        Closed += (_, _) => viewModel.Dispose();
    }
}
