using ShopFlow.Ordering.Infrastructure.Payments.SaoPay;
using ShopFlow.Ordering.Infrastructure.Payments.ViXanh;

namespace ShopFlow.Ordering.Infrastructure.Payments;

/// <summary>
/// Lab 30: which payment providers ShopFlow talks to. A provider without options is not wired at all (its notification
/// URL answers 404). Secrets come from configuration (user-secrets, environment variables) — never from source code.
/// </summary>
public sealed record PaymentProviderOptions(SaoPayOptions? SaoPay = null, ViXanhOptions? ViXanh = null);
