using System.Reflection;

public interface IEntity { int Id { get; } }
public record Product(int Id, string Name, decimal Price, int CategoryId) : IEntity;
public record Category(int Id, string Name) : IEntity;

public interface IRepository<T> where T : IEntity
{
    Task<T?> GetAsync(int id);
    Task<List<T>> AllAsync();
}

public interface IProductDtoFactory { ProductDto Create(Product p, string category); }
public class ProductDtoFactory : IProductDtoFactory
{
    public ProductDto Create(Product p, string category) => new(p.Id, p.Name, p.Price, category);
}
public record ProductDto(int Id, string Name, decimal Price, string Category);

public abstract class ServiceBase
{
    protected static string Clean(string s) => s.Trim().ToLowerInvariant();
}

// Talks to the tax authority over HTTP; faked in ProductServiceTests.
public interface ITaxClient { Task<decimal> RateAsync(string state, CancellationToken ct); }

public class ProductService(IRepository<Product> products, IRepository<Category> categories,
    IProductDtoFactory factory, ITaxClient tax) : ServiceBase
{
    private static readonly Dictionary<string, List<ProductDto>> Cache = new();

    public async Task<List<ProductDto>> SearchAsync(string term)
    {
        var key = Clean(term);
        if (Cache.TryGetValue(key, out var hit)) return hit;
        var result = new List<ProductDto>();
        foreach (var p in await products.AllAsync())
        {
            if (!Clean(p.Name).Contains(key)) continue;
            var c = await categories.GetAsync(p.CategoryId);
            result.Add(factory.Create(p, c?.Name ?? ""));
        }
        Cache[key] = result;
        return result;
    }

    public decimal PriceForVip(Product p) => p.Price > 100 ? p.Price * 0.9m : p.Price;

    public async Task<decimal> CheckoutTotalAsync(Product p, bool vip, string state, CancellationToken ct)
    {
        var price = vip && p.Price > 100 ? p.Price * 0.9m : p.Price;
        return price * (1 + await tax.RateAsync(state, ct));
    }

    public Dictionary<string, object?> Export(Product p) =>
        typeof(Product).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .ToDictionary(x => x.Name, x => x.GetValue(p));
}
