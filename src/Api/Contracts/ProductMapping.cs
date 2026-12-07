using Contracts;
using Core.Domain;

namespace Api.Contracts;

public static class ProductMapping
{
    public static ProductDto ToContractDto(this Product product) => new()
    {
        Id = product.Id,
        Sku = product.Sku,
        Name = product.Name,
        Unit = product.Unit,
        Quantity = product.Quantity
    };
}
