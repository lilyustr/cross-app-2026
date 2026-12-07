using System.Security.Cryptography;
using Api.Contracts;
using Api.Validation;
using Contracts;
using Core.Abstractions;
using Core.Domain;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

public static class ProductEndpoints
{
    public static void MapProducts(this WebApplication app)
    {
        var group = app.MapGroup("/api/v1/products").WithTags("Products");

        // 1. GET списку товарів з пагінацією, пошуком та сортуванням
        group.MapGet("/", Results<Ok<PagedResponse<ProductDto>>, ValidationProblem> (
            ICatalogStore store,
            int page = 1,
            int pageSize = 20,
            string? search = null,
            string? sortBy = null,
            string? sortDir = null) =>
        {
            var errors = new Dictionary<string, string[]>();
            if (page < 1)
                errors[nameof(page)] = ["Номер сторінки має бути не меншим за 1."];
            if (pageSize is < 1 or > 100)
                errors[nameof(pageSize)] = ["Розмір сторінки має бути в межах від 1 до 100."];

            if (errors.Count > 0)
                return TypedResults.ValidationProblem(errors);

            var (items, total) = store.ListPaged(page, pageSize, search, sortBy, sortDir);
            var dtos = items.Select(p => p.ToContractDto()).ToList();

            return TypedResults.Ok(new PagedResponse<ProductDto>(dtos, total, page, pageSize));
        });

        // Додатковий маршрут за варіантом "Склад": товари з низьким залишком
        group.MapGet("/low-stock", (ICatalogStore store, int threshold = 5) =>
        {
            var items = store.List()
                .Where(p => p.Quantity <= threshold)
                .Select(p => p.ToContractDto())
                .ToList();

            return TypedResults.Ok(items);
        });

        // 2. GET одного товару за id
        group.MapGet("/{id}", Results<Ok<ProductDto>, NotFound> (string id, ICatalogStore store) =>
        {
            return store.GetById(id) is { } found
                ? TypedResults.Ok(found.ToContractDto())
                : TypedResults.NotFound();
        });

        // 3. POST створення нового товару
        group.MapPost("/", Results<Created<ProductDto>, ValidationProblem> (
            SaveProductRequest request,
            ICatalogStore store) =>
        {
            var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
            var created = Product.Create(
                id,
                request.Sku!.Trim(),
                request.Name!.Trim(),
                request.Unit!.Trim(),
                request.Quantity);

            store.Add(created);

            return TypedResults.Created($"/api/v1/products/{created.Id}", created.ToContractDto());
        })
        .AddEndpointFilter<ValidationFilter<SaveProductRequest>>();

        // 4. PUT повне оновлення товару за id
        group.MapPut("/{id}", Results<Ok<ProductDto>, NotFound, ValidationProblem> (
            string id,
            SaveProductRequest request,
            ICatalogStore store) =>
        {
            if (store.GetById(id) is null)
                return TypedResults.NotFound();

            var replacement = Product.Create(
                id,
                request.Sku!.Trim(),
                request.Name!.Trim(),
                request.Unit!.Trim(),
                request.Quantity);

            store.Update(replacement);

            return TypedResults.Ok(replacement.ToContractDto());
        })
        .AddEndpointFilter<ValidationFilter<SaveProductRequest>>();

        // 5. DELETE видалення товару за id
        group.MapDelete("/{id}", Results<NoContent, NotFound> (string id, ICatalogStore store) =>
        {
            return store.Remove(id)
                ? TypedResults.NoContent()
                : TypedResults.NotFound();
        });
    }
}
