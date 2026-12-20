using ShopFlow.Inventory.Infrastructure;
using ShopFlow.Catalog;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using ShopFlow.BuildingBlocks.Application;
using ShopFlow.BuildingBlocks.Application.Behaviors;
using ShopFlow.Ordering.Application.Orders;
using ShopFlow.Ordering.Application.Tests.TestSupport;
using ShopFlow.BuildingBlocks.Domain;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Infrastructure;

namespace ShopFlow.Ordering.Application.Tests;

public class PipelineTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly LogSink _log = new();
    private readonly ServiceProvider _services;

    public PipelineTests() =>
        _services = new ServiceCollection()
            .AddOrderingApplication()
            .AddOrderingInfrastructure().AddCatalogModule().AddInventoryModule()
            .AddSingleton(_log)
            .AddSingleton(typeof(ILogger<>), typeof(ListLogger<>))
            .AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)))
            .BuildServiceProvider();

    private IDispatcher Dispatcher => _services.CreateScope().ServiceProvider.GetRequiredService<IDispatcher>();

    private async Task<Guid> Registered()
    {
        var customer = CustomerMother.Linh();
        await _services.GetRequiredService<ICustomerRepository>().AddAsync(customer);
        return customer.Id.Value;
    }

    // ---- Validation ----

    [Fact]
    public async Task Malformed_input_is_refused_before_the_domain_with_validation_failed()
    {
        var result = await Dispatcher.SendAsync(new PlaceOrderCommand(await Registered(), [new PlaceOrderLine("APP-PRO2", 0, 5_000_000m)]), Ct);

        result.ShouldFailWith(ValidationBehavior<PlaceOrderCommand, Result<Guid>>.ErrorCode);
        result.Error.Type.ShouldBe(ErrorType.Validation);
        result.Error.Details!.Keys.ShouldBe(["Lines[0].Quantity"]);
    }

    [Fact]
    public async Task Every_field_error_is_reported_at_once()
    {
        var result = await Dispatcher.SendAsync(new PlaceOrderCommand(Guid.Empty, [new PlaceOrderLine("a", 0, -1m)]), Ct);

        result.Error.Details!.Keys.ShouldBe(["CustomerId", "Lines[0].Sku", "Lines[0].Quantity", "Lines[0].UnitPrice"], ignoreOrder: true);
    }

    [Fact]
    public async Task Validation_checks_the_shape_of_the_request_not_business_rules_that_need_state()
    {
        // Well-formed, but the customer does not exist: that is the domain's / handler's call, not the validator's.
        var result = await Dispatcher.SendAsync(new PlaceOrderCommand(Guid.CreateVersion7(), [new PlaceOrderLine("APP-PRO2", 1, 1m)]), Ct);

        result.ShouldFailWith(CustomerErrors.NotFound);
    }

    [Fact]
    public async Task A_valid_request_goes_through_to_the_handler() =>
        (await Dispatcher.SendAsync(new PlaceOrderCommand(await Registered(), [new PlaceOrderLine("APP-PRO2", 1, 5_000_000m)]), Ct))
        .ShouldSucceed();

    [Fact]
    public async Task A_command_returning_a_plain_Result_also_gets_a_validation_failure() =>
        (await Dispatcher.SendAsync(new ConfirmPaymentCommand(Guid.CreateVersion7(), 0m), Ct))
        .ShouldFailWith(ValidationBehavior<ConfirmPaymentCommand, Result>.ErrorCode);

    [Fact]
    public async Task A_query_that_cannot_express_failure_gets_a_ValidationException() =>
        await Should.ThrowAsync<ValidationException>(() => Dispatcher.QueryAsync(new GetOrderByIdQuery(Guid.Empty)));

    // ---- Logging ----

    [Fact]
    public async Task Logging_wraps_validation_so_refused_requests_are_logged_too()
    {
        await Dispatcher.SendAsync(new PlaceOrderCommand(Guid.Empty, []), Ct);

        _log.Entries.ShouldContain(e => e.Level == LogLevel.Information
                                        && e.Message.StartsWith("PlaceOrderCommand refused with validation.failed"));
    }

    [Fact]
    public async Task A_successful_use_case_is_logged_once_with_its_duration()
    {
        await Dispatcher.SendAsync(new PlaceOrderCommand(await Registered(), [new PlaceOrderLine("APP-PRO2", 1, 5_000_000m)]), Ct);

        _log.Entries.Count(e => e.Message.StartsWith("PlaceOrderCommand succeeded in")).ShouldBe(1);
    }

    [Fact]
    public async Task A_crash_is_logged_as_an_error_and_rethrown()
    {
        var behavior = new LoggingBehavior<CancelOrderCommand, Result>(new ListLogger<LoggingBehavior<CancelOrderCommand, Result>>(_log));

        await Should.ThrowAsync<TimeoutException>(() =>
            behavior.HandleAsync(new CancelOrderCommand(Guid.CreateVersion7()), () => throw new TimeoutException("db")));

        _log.Entries.ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Error);
    }

    [Fact]
    public async Task Behaviors_run_in_registration_order_outermost_first()
    {
        var calls = new List<string>();
        var services = new ServiceCollection()
            .AddScoped<ICommandHandler<Ping, Result>>(_ => new PingHandler(calls))
            .AddScoped<IPipelineBehavior<Ping, Result>>(_ => new Recording("outer", calls))
            .AddScoped<IPipelineBehavior<Ping, Result>>(_ => new Recording("inner", calls))
            .BuildServiceProvider();

        await new Dispatcher(services).SendAsync(new Ping(), Ct);

        calls.ShouldBe(["outer:before", "inner:before", "handler", "inner:after", "outer:after"]);
    }

    public sealed record Ping : ICommand<Result>;

    private sealed class PingHandler(List<string> calls) : ICommandHandler<Ping, Result>
    {
        public Task<Result> HandleAsync(Ping command, CancellationToken ct = default)
        {
            calls.Add("handler");
            return Task.FromResult(Result.Success());
        }
    }

    private sealed class Recording(string name, List<string> calls) : IPipelineBehavior<Ping, Result>
    {
        public async Task<Result> HandleAsync(Ping request, Func<Task<Result>> next, CancellationToken ct = default)
        {
            calls.Add($"{name}:before");
            var result = await next();
            calls.Add($"{name}:after");
            return result;
        }
    }
}
