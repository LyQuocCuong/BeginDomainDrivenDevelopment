using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace ShopFlow.Bootstrapper.Strangler;

/// <summary>
/// Lab 34: the facade's client for the legacy API — used where the facade must READ a legacy answer before it replies
/// (everything else is forwarded byte for byte by YARP). Raw JSON on purpose: the facade passes on every field it does
/// not own, including the ones nobody remembers (weightKg, isActive…). A typed DTO would silently drop them.
/// </summary>
public sealed class LegacyApi(HttpClient http)
{
    /// <summary>Name of the HttpClient (and its handler) that reaches the legacy app — tests plug an in-memory server here.</summary>
    public const string ClientName = "legacy";

    public async Task<JsonArray> GetProductsAsync(CancellationToken ct) =>
        await http.GetFromJsonAsync<JsonArray>("/api/products", ct) ?? [];

    /// <summary>legacy product id → SKU (the legacy request bodies only carry ids; Inventory only knows SKUs).</summary>
    public async Task<IReadOnlyDictionary<int, string>> GetSkusByProductIdAsync(CancellationToken ct) =>
        (await GetProductsAsync(ct)).OfType<JsonObject>()
            .ToDictionary(p => (int)p["id"]!, p => (string)p["sku"]!);

    public async Task<LegacyResponse> GetOrderAsync(int id, CancellationToken ct) =>
        await LegacyResponse.ReadAsync(await http.GetAsync($"/api/orders/{id}", ct), ct);

    public async Task<LegacyResponse> PostAsync(string path, JsonNode? body, CancellationToken ct) =>
        await LegacyResponse.ReadAsync(await http.PostAsJsonAsync(path, body, ct), ct);
}

/// <summary>A legacy answer, read whole — to be inspected, then passed on to the old client exactly as it was.</summary>
public sealed record LegacyResponse(int StatusCode, string? ContentType, Uri? Location, byte[] Body)
{
    public bool IsSuccess => StatusCode is >= 200 and < 300;

    public JsonNode? Json() => Body.Length == 0 ? null : JsonNode.Parse(Body);

    public static async Task<LegacyResponse> ReadAsync(HttpResponseMessage response, CancellationToken ct)
    {
        using (response)
            return new LegacyResponse((int)response.StatusCode, response.Content.Headers.ContentType?.ToString(),
                response.Headers.Location, await response.Content.ReadAsByteArrayAsync(ct));
    }

    /// <summary>Same status, same body, same Location: the old client cannot tell the facade was there.</summary>
    public IResult ToResult() => new PassThrough(this);

    private sealed class PassThrough(LegacyResponse legacy) : IResult
    {
        public async Task ExecuteAsync(HttpContext context)
        {
            context.Response.StatusCode = legacy.StatusCode;
            if (legacy.Location is not null) context.Response.Headers.Location = legacy.Location.ToString();
            if (legacy.ContentType is not null) context.Response.ContentType = legacy.ContentType;
            await context.Response.Body.WriteAsync(legacy.Body, context.RequestAborted);
        }
    }
}
