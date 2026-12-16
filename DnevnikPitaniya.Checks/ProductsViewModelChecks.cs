using DnevnikPitaniya;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Controls;
using System.Windows.Threading;

internal static class ProductsViewModelChecks
{
    public static void Run(Action<bool, string> check)
    {
        var original = new ProductInfo("Йогурт", 100, 10, 3, 5)
            { Id = 5, Brand = "Марка", Category = "Молочные продукты" };
        var products = new ObservableCollection<ProductInfo> { original };
        var repository = new FakeRepository();
        var dialogs = new FakeDialogs();
        var vm = new ProductsViewModel(products, repository, dialogs);
        vm.Search = "марк";
        vm.Filter = "Овощи";
        check(vm.ProductsView.IsEmpty, "catalog search combines with category");
        vm.Filter = "Молочные продукты";
        check(vm.ProductsView.Count == 1, "catalog brand and category match");
        vm.Search = ""; vm.Filter = "Все категории";
        vm.SelectedProduct = original;
        check(vm.NameText == original.Name && vm.Category == original.Category &&
              vm.DeleteCommand.CanExecute(null), "catalog selection fills editor");
        vm.NameText = "Изменённый йогурт";
        vm.CaloriesText = "120,5";
        repository.Fail = true;
        vm.SaveCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(vm.NameText == "Изменённый йогурт" && vm.CaloriesText == "120,5" &&
              ReferenceEquals(products[0], original) && vm.HasError && vm.IsAvailable,
            "catalog failed update preserves draft and collection");
        repository.Fail = false;
        vm.SaveCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(products[0].Id == 5 && products[0].Name == "Изменённый йогурт" &&
              products[0].Calories == 120.5m && vm.SelectedProduct == null && !vm.HasError,
            "catalog successful update preserves identifier");
        Fill(vm, "Изменённый йогурт", "марка");
        int writes = repository.Writes;
        vm.SaveCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(repository.Writes == writes && vm.HasError && products.Count == 1,
            "catalog duplicate name and brand rejected");
        vm.BrandText = "Другая марка";
        vm.PhotoText = "http://example.com/photo.png";
        vm.SaveCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(repository.Writes == writes && vm.HasError, "catalog insecure image URL rejected");
        vm.PhotoText = "";
        vm.ProteinText = "90"; vm.FatText = "20";
        vm.SaveCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(repository.Writes == writes && vm.HasError, "catalog impossible nutrient sum rejected");
        vm.ProteinText = "10"; vm.FatText = "3"; vm.CaloriesText = "-1";
        vm.SaveCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(repository.Writes == writes && vm.HasError, "catalog negative energy rejected");
        vm.CaloriesText = "120.5";
        repository.Fail = true;
        vm.SaveCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(products.Count == 1 && vm.BrandText == "Другая марка" &&
              vm.HasError && vm.IsAvailable, "catalog failed create keeps draft");
        repository.Fail = false;
        vm.SaveCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(products.Count == 2 && products[1].Id == 100 &&
              products[1].Brand == "Другая марка", "catalog different brand can be added");

        vm.SelectedProduct = products[1];
        dialogs.Confirm = false;
        int deletes = repository.Deletes;
        vm.DeleteCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(repository.Deletes == deletes && products.Count == 2, "catalog cancel deletion");
        dialogs.Confirm = true; repository.Fail = true;
        vm.DeleteCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(products.Count == 2 && vm.SelectedProduct == products[1] && vm.HasError,
            "catalog failed deletion keeps product");
        repository.Fail = false;
        vm.DeleteCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(products.Count == 1 && !vm.DeleteCommand.CanExecute(null),
            "catalog delete updates collection and commands");
        vm.NameText = "Несохранённое";
        vm.NewCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(vm.NameText == "" && vm.Category == "Другое", "catalog new command clears editor");

        var window = new ProductsWindow(products, repository);
        var actual = (ProductsViewModel)window.DataContext;
        actual.SelectedProduct = products[0];
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.DataBind);
        check(((TextBox)window.FindName("NameBox")).Text == products[0].Name,
            "catalog window editor binding");
        ((TextBox)window.FindName("BrandBox")).Text = "Новая марка";
        check(actual.BrandText == "Новая марка", "catalog window two-way brand binding");
        check(((Button)window.FindName("SaveButton")).Command == actual.SaveCommand &&
              ((Button)window.FindName("DeleteButton")).Command == actual.DeleteCommand,
            "catalog window command bindings");
        window.Close();
    }

    private static void Fill(ProductsViewModel vm, string name, string brand)
    {
        vm.NameText = name; vm.BrandText = brand; vm.CaloriesText = "100";
        vm.ProteinText = "10"; vm.FatText = "3"; vm.CarbsText = "5";
    }
    private sealed class FakeDialogs : IProductDialogs
    {
        public bool Confirm { get; set; } = true;
        public bool ConfirmDelete(ProductInfo product) => Confirm;
    }
    private sealed class FakeRepository : IProductRepository
    {
        public bool Fail { get; set; }
        public int Writes { get; private set; }
        public int Deletes { get; private set; }
        public Task SaveProductAsync(ProductInfo product, bool isNew)
        {
            if (Fail) throw new IOException("Simulated product database failure");
            Writes++;
            if (isNew) product.Id = 100;
            return Task.CompletedTask;
        }
        public Task DeleteProductAsync(ProductInfo product)
        {
            if (Fail) throw new IOException("Simulated product database failure");
            Deletes++;
            return Task.CompletedTask;
        }
    }
}
