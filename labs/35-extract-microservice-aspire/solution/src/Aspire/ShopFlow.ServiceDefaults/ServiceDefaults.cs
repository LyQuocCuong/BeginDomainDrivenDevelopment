using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace ShopFlow.ServiceDefaults;

/// <summary>
/// Lab 35 — the "service defaults" every ShopFlow host calls first. Two processes are a DISTRIBUTED system: a request
/// now crosses a network, so each service must say what it is doing (traces, metrics, logs), whether it is alive, and
/// find the others by NAME rather than by a hard-coded localhost port.
/// </summary>
public static class ServiceDefaultsExtensions
{
    public const string HealthPath = "/health";
    public const string AlivePath = "/alive";

    public static TBuilder AddServiceDefaults<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        builder.ConfigureOpenTelemetry();

        builder.Services.AddHealthChecks()
            // "alive" = the process answers. Readiness (the database, the broker) would get its own tagged checks.
            .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"]);

        // "http://inventory" → the address the orchestrator gave the service named "inventory" (configuration
        // services:inventory:http:0, set by Aspire). No resilience handler here ON PURPOSE: each client chooses its own
        // policy (the Inventory client: short timeout + circuit breaker, no retry; the strangler proxy: none at all).
        builder.Services.AddServiceDiscovery();
        builder.Services.ConfigureHttpClientDefaults(http => http.AddServiceDiscovery());
        return builder;
    }

    private static void ConfigureOpenTelemetry(this IHostApplicationBuilder builder)
    {
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        builder.Services.AddOpenTelemetry()
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation())
            .WithTracing(tracing => tracing
                .AddSource(builder.Environment.ApplicationName)
                // Wolverine and Marten publish their own spans: one trace follows an order from the HTTP request,
                // through the outbox and RabbitMQ, into the Inventory service — and back.
                .AddSource("Wolverine", "Marten")
                .AddAspNetCoreInstrumentation(asp => asp.Filter = http =>
                    !http.Request.Path.StartsWithSegments(HealthPath) && !http.Request.Path.StartsWithSegments(AlivePath))
                .AddHttpClientInstrumentation());

        // Exported only when an OTLP endpoint is configured — the Aspire dashboard sets OTEL_EXPORTER_OTLP_ENDPOINT.
        if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
            builder.Services.AddOpenTelemetry().UseOtlpExporter();
    }

    /// <summary>
    /// <c>/health</c> (every check) and <c>/alive</c> (the "live" ones) — in Development only: a health endpoint tells
    /// a stranger a lot about the system. In production expose them on an internal port or behind authentication.
    /// </summary>
    public static WebApplication MapDefaultEndpoints(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.MapHealthChecks(HealthPath);
            app.MapHealthChecks(AlivePath, new HealthCheckOptions { Predicate = check => check.Tags.Contains("live") });
        }
        return app;
    }
}
