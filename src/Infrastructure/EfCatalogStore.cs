using Core;
using Core.Abstractions;
using Core.Domain;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class EfCatalogStore(AppDbContext db) : ICatalogStore
{
    private static Product ToDomain(ProductRow row) =>
        Product.Create(row.Id, row.Sku, row.Name, row.Unit, row.Quantity);

    private static ProductRow ToRow(Product p) => new()
    {
        Id = p.Id,
        Sku = p.Sku,
        Name = p.Name,
        Unit = p.Unit,
        Quantity = p.Quantity
    };

    public IReadOnlyList<Product> List() =>
        db.Products
            .AsNoTracking()
            .OrderBy(x => x.Sku)
            .AsEnumerable()
            .Select(ToDomain)
            .ToList();

    public (IReadOnlyList<Product> Items, int Total) ListPaged(
    int page,
    int pageSize,
    string? search = null,
    string? sortBy = null,
    string? sortDir = null)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 100 ? 20 : pageSize;

        var query = db.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p =>
                p.Sku.ToLower().Contains(term) ||
                p.Name.ToLower().Contains(term));
        }

        var total = query.Count();
        var isDesc = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);

        query = sortBy?.Trim().ToLowerInvariant() switch
        {
            "name" => isDesc ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name),
            "quantity" => isDesc ? query.OrderByDescending(p => p.Quantity) : query.OrderBy(p => p.Quantity),
            "unit" => isDesc ? query.OrderByDescending(p => p.Unit) : query.OrderBy(p => p.Unit),
            _ => isDesc ? query.OrderByDescending(p => p.Sku) : query.OrderBy(p => p.Sku)
        };

        var items = query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsEnumerable()
            .Select(r => Product.Create(r.Id, r.Sku, r.Name, r.Unit, r.Quantity))
            .ToList();

        return (items, total);
    }


    public Product? GetById(string id) =>
        db.Products
            .AsNoTracking()
            .SingleOrDefault(x => x.Id == id) is { } row
            ? ToDomain(row)
            : null;

    public void Add(Product item)
    {
        var normalizedSku = item.Sku.Trim().ToUpperInvariant();
        var exists = db.Products
            .AsNoTracking()
            .Any(p => p.Sku.ToUpper() == normalizedSku);

        if (exists)
        {
            throw new DomainException($"Товар з артикулом '{item.Sku}' вже існує в каталозі.");
        }

        db.Products.Add(ToRow(item));
        db.SaveChanges();
    }

    public void Update(Product item)
    {
        var row = db.Products.SingleOrDefault(x => x.Id == item.Id)
            ?? throw new KeyNotFoundException($"Товар з id '{item.Id}' не знайдено.");

        var normalizedSku = item.Sku.Trim().ToUpperInvariant();
        var duplicateExists = db.Products
            .AsNoTracking()
            .Any(p => p.Id != item.Id && p.Sku.ToUpper() == normalizedSku);

        if (duplicateExists)
        {
            throw new DomainException($"Товар з артикулом '{item.Sku}' вже існує в каталозі.");
        }

        row.Sku = item.Sku;
        row.Name = item.Name;
        row.Unit = item.Unit;
        row.Quantity = item.Quantity;

        db.SaveChanges();
    }

    public bool Remove(string id)
    {
        var row = db.Products.SingleOrDefault(x => x.Id == id);
        if (row is null)
        {
            return false;
        }

        db.Products.Remove(row);
        db.SaveChanges();
        return true;
    }
}
