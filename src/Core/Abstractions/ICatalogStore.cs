namespace Core.Abstractions;

using System.Linq;
using Core.Domain;

public interface ICatalogStore
{
    IReadOnlyList<Product> List();

    (IReadOnlyList<Product> Items, int Total) ListPaged(
        int page,
        int pageSize,
        string? search = null,
        string? sortBy = null,
        string? sortDir = null)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 100 ? 20 : pageSize;

        IEnumerable<Product> query = List();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p =>
                p.Sku.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                p.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var isDesc = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
        query = sortBy?.Trim().ToLowerInvariant() switch
        {
            "name" => isDesc ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name),
            "quantity" => isDesc ? query.OrderByDescending(p => p.Quantity) : query.OrderBy(p => p.Quantity),
            "unit" => isDesc ? query.OrderByDescending(p => p.Unit) : query.OrderBy(p => p.Unit),
            _ => isDesc ? query.OrderByDescending(p => p.Sku) : query.OrderBy(p => p.Sku)
        };

        var filtered = query.ToList();
        var items = filtered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return (items, filtered.Count);
    }

    Product? GetById(string id);
    void Add(Product item);
    void Update(Product item);
    bool Remove(string id);
}
