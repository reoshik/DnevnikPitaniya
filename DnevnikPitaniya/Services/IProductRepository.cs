namespace DnevnikPitaniya;

public interface IProductRepository
{
    Task SaveProductAsync(ProductInfo product, bool isNew);
    Task DeleteProductAsync(ProductInfo product);
}
public interface IProductDialogs
{
    bool ConfirmDelete(ProductInfo product);
}
