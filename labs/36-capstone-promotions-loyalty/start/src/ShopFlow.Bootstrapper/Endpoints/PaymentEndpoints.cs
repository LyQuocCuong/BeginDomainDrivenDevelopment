using System.Text.Json;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Application.Payments;

namespace ShopFlow.Bootstrapper.Endpoints;

/// <summary>
/// Lab 30 — where payment providers call US (IPN / webhooks). The endpoint is a pipe: it hands the raw fields to the
/// provider's Anti-Corruption Layer, sends the translated <see cref="PaymentResult"/> to the use case, and returns the
/// acknowledgement the ACL builds. It never reads a provider field itself.
/// Providers expect HTTP 200 with THEIR code in the body — even for a refusal — so this is not Problem Details.
/// </summary>
public static class PaymentEndpoints
{
    public static RouteGroupBuilder MapPaymentEndpoints(this IEndpointRouteBuilder api)
    {
        var notifications = api.MapGroup("/payments/{provider}/notifications").WithTags("Payments");
        notifications.MapGet("/", FromQueryString);    // SaoPay: GET with sp_… query parameters
        notifications.MapPost("/", FromJsonBody);      // VíXanh: POST with a flat JSON object
        return notifications;
    }

    private static Task<IResult> FromQueryString(string provider, HttpRequest request,
        IEnumerable<IPaymentNotificationChannel> channels, IDispatcher dispatcher, CancellationToken ct) =>
        Handle(provider, request.Query.ToDictionary(q => q.Key, q => q.Value.ToString()), channels, dispatcher, ct);

    private static Task<IResult> FromJsonBody(string provider, Dictionary<string, JsonElement> body,
        IEnumerable<IPaymentNotificationChannel> channels, IDispatcher dispatcher, CancellationToken ct) =>
        Handle(provider,
            body.ToDictionary(f => f.Key, f => f.Value.ValueKind == JsonValueKind.String ? f.Value.GetString()! : f.Value.GetRawText()),
            channels, dispatcher, ct);

    private static async Task<IResult> Handle(string provider, IReadOnlyDictionary<string, string> fields,
        IEnumerable<IPaymentNotificationChannel> channels, IDispatcher dispatcher, CancellationToken ct)
    {
        var channel = channels.FirstOrDefault(c => string.Equals(c.Provider, provider, StringComparison.OrdinalIgnoreCase));
        if (channel is null) return TypedResults.NotFound();

        var read = channel.Read(fields);
        var outcome = read.IsSuccess
            ? await dispatcher.SendAsync(new RecordPaymentCommand(read.Value), ct)
            : Result.Failure(read.Error);
        return TypedResults.Ok(channel.Acknowledge(outcome));
    }
}
