using Core.Domain;

namespace Core.Abstractions;

public interface ICatalogImporter
{
    Task<IReadOnlyList<Product>> LoadAsync(string path, CancellationToken ct = default);

    // Потоковий контракт імпорту
    IAsyncEnumerable<Product> StreamAsync(string path, CancellationToken ct = default);
}
