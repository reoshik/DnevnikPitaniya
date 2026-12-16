using System.Collections.ObjectModel;
using System.Windows;

namespace DnevnikPitaniya;

public partial class ProductsWindow : Window
{
    public ProductsWindow(ObservableCollection<ProductInfo> products, IProductRepository repository)
    {
        InitializeComponent();
        WindowSizing.FitToWorkArea(this);
        DataContext = new ProductsViewModel(products, repository, new ProductDialogs(this));
    }

    private void Internet_Click(object sender, RoutedEventArgs e)
    {
        var window = new OnlineProductsWindow { Owner = this };
        if (window.ShowDialog() == true && window.SelectedProduct is { } product)
            ((ProductsViewModel)DataContext).ImportDraft(product);
    }

    private sealed class ProductDialogs(Window owner) : IProductDialogs
    {
        public bool ConfirmDelete(ProductInfo product) => MessageBox.Show(owner,
            $"Удалить продукт «{product.Name}»? Уже добавленные записи дневника останутся.",
            "Удаление продукта", MessageBoxButton.YesNo, MessageBoxImage.Question,
            MessageBoxResult.No) == MessageBoxResult.Yes;
    }
}
