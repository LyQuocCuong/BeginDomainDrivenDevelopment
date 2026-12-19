using System.Net;
using System.Net.Http.Json;

namespace ShopFlow.Ordering.Infrastructure.Payments.SaoPay;

/// <summary>
/// Lab 30 — the ADAPTER of SaoPay's ACL: HTTP, JSON and signatures, nothing else. It speaks SaoPay's model on both sides;
/// failures of the TRANSPORT become ShopFlow's exceptions here (refused before doing anything → unavailable; no answer →
/// timeout), failures SaoPay reports in its response code are for the translator.
/// </summary>
public sealed class SaoPayClient(HttpClient http, SaoPayOptions options)
{
    internal async Task<SaoPayRefundResponse> RefundAsync(SaoPayRefundRequest unsigned, CancellationToken ct)
    {
        var request = unsigned with { SecureHash = SaoPaySignature.Sign(unsigned.SignedFields(), options.SecretKey) };
        HttpResponseMessage response;
        try
        {
            response = await http.PostAsJsonAsync("merchant/refund", request, ct);
        }
        catch (HttpRequestException e)
        {
            throw new Application.Payments.PaymentGatewayUnavailableException($"SaoPay is unreachable: {e.Message}");
        }
        catch (TaskCanceledException e) when (!ct.IsCancellationRequested)
        {
            // HttpClient.Timeout: the refund MAY have been paid — never retried (Lab 25).
            throw new TimeoutException("No answer from SaoPay in time.", e);
        }

        if (response.StatusCode is HttpStatusCode.ServiceUnavailable or HttpStatusCode.BadGateway)
            throw new Application.Payments.PaymentGatewayUnavailableException($"SaoPay answered {(int)response.StatusCode}.");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SaoPayRefundResponse>(ct))
               ?? throw new InvalidOperationException("SaoPay sent an empty refund response.");
    }
}
