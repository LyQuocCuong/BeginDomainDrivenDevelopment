namespace ShopFlow.Ordering.Infrastructure.Payments.ViXanh;

/// <summary>Lab 30: ShopFlow's partner account at VíXanh (a fictional e-wallet). Its webhooks are signed with this key.</summary>
public sealed record ViXanhOptions(string SecretKey);
