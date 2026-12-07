using System.Net;
using System.Net.Http.Json;
using Contracts;
using Web.Contracts;

namespace Web.Services;

public sealed class ProductsApiClient(HttpClient http)
{
    public async Task<List<ProductDto>> ListAsync(
        string? search = null,
        string? sortBy = null,
        string? sortDir = null,
        CancellationToken ct = default)
    {
        var queryParams = new List<string> { "page=1", "pageSize=100" };

        if (!string.IsNullOrWhiteSpace(search))
            queryParams.Add($"search={Uri.EscapeDataString(search.Trim())}");
        if (!string.IsNullOrWhiteSpace(sortBy))
            queryParams.Add($"sortBy={Uri.EscapeDataString(sortBy)}");
        if (!string.IsNullOrWhiteSpace(sortDir))
            queryParams.Add($"sortDir={Uri.EscapeDataString(sortDir)}");

        var url = $"api/products?{string.Join("&", queryParams)}";
        var page = await http.GetFromJsonAsync<PagedResponse<ProductDto>>(url, ct);
        return page?.Items.ToList() ?? [];
    }

    public async Task<ProductDto?> FindAsync(string id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/products/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProductDto>(ct);
    }

    public Task<ApiResult> CreateAsync(ProductDto model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/products", model, ct);

    public Task<ApiResult> UpdateAsync(ProductDto model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/products/{model.Id}", model, ct);

    public async Task<ApiResult> DeleteAsync(string id, CancellationToken ct = default)
    {
        try
        {
            using var response = await http.DeleteAsync($"api/products/{id}", ct);

            if (response.IsSuccessStatusCode)
                return new ApiResult(true);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return new ApiResult(false, "Запис не знайдено — можливо, його вже видалили.");

            return new ApiResult(false, $"Сервер повернув {(int)response.StatusCode}.");
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }

    private async Task<ApiResult> SendAsync(
        HttpMethod method,
        string url,
        ProductDto model,
        CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url)
            {
                Content = JsonContent.Create(model)
            };
            using var response = await http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
                return new ApiResult(true);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return new ApiResult(false, "Запис не знайдено — можливо, його вже видалили.");

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                var conflict = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>(ct);
                return new ApiResult(false, conflict?.Detail ?? "Конфлікт даних (можливо, такий SKU вже існує).");
            }

            if (response.StatusCode != HttpStatusCode.BadRequest)
                return new ApiResult(false, $"Сервер повернув {(int)response.StatusCode}.");

            var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>(ct);
            return new ApiResult(
                false,
                problem?.Title ?? "Дані не пройшли перевірку.",
                problem?.Errors);
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }
}