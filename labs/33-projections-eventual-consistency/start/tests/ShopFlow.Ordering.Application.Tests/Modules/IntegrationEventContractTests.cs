using System.Text;
using ShopFlow.Ordering.Contracts;
using Wolverine;
using Wolverine.Util;

namespace ShopFlow.Ordering.Application.Tests.Modules;

/// <summary>
/// Lab 29 — an integration event is now JSON on a queue, read by code deployed at another time. Its contract is the
/// TYPE NAME Wolverine writes in the message header and the JSON SHAPE of the body. These tests pin both down.
/// </summary>
public class IntegrationEventContractTests
{
    private static readonly WolverineOptions Wolverine = new();

    private static object Read(Type type, string json) =>
        Wolverine.DefaultSerializer.ReadFromData(type, new Envelope { Data = Encoding.UTF8.GetBytes(json) });

    [Fact]
    public void Consumers_find_the_handler_by_the_full_type_name_so_renaming_or_moving_the_event_breaks_them()
    {
        // Moving the record to another namespace = a NEW message type for every consumer still running the old code.
        typeof(OrderPlacedIntegrationEvent).ToMessageTypeName().ShouldBe("ShopFlow.Ordering.Contracts.OrderPlacedIntegrationEvent");
        typeof(OrderCancelledIntegrationEvent).ToMessageTypeName().ShouldBe("ShopFlow.Ordering.Contracts.OrderCancelledIntegrationEvent");
    }

    [Fact]
    public void A_field_added_by_a_newer_Ordering_is_ignored_by_an_older_Inventory()
    {
        // v2 of Ordering adds "currency": Inventory, still on v1, reads what it knows (tolerant reader).
        const string fromV2 = """
            {"eventId":"0193f0aa-0000-7000-8000-0000000000aa","orderId":"0193f0aa-0000-7000-8000-0000000000bb",
             "customerId":"0193f0aa-0000-7000-8000-0000000000cc","items":[{"sku":"CASE-01","quantity":2}],
             "occurredAt":"2026-12-16T09:00:00+00:00","currency":"VND"}
            """;

        var placed = Read(typeof(OrderPlacedIntegrationEvent), fromV2).ShouldBeOfType<OrderPlacedIntegrationEvent>();

        placed.Items.ShouldBe([new OrderedItem("CASE-01", 2)]);
    }

    [Fact]
    public void A_field_removed_by_a_newer_Ordering_silently_becomes_null_in_an_older_Inventory()
    {
        // Removing (or renaming) "items" does NOT fail at the consumer — the record just has no lines. That is why a
        // field is never removed or renamed: publish a NEW event type (or version) next to the old one instead.
        const string withoutItems = """
            {"eventId":"0193f0aa-0000-7000-8000-0000000000aa","orderId":"0193f0aa-0000-7000-8000-0000000000bb",
             "customerId":"0193f0aa-0000-7000-8000-0000000000cc","occurredAt":"2026-12-16T09:00:00+00:00"}
            """;

        var placed = Read(typeof(OrderPlacedIntegrationEvent), withoutItems).ShouldBeOfType<OrderPlacedIntegrationEvent>();

        placed.Items.ShouldBeNull();
    }

    [Fact]
    public void What_Ordering_writes_is_what_Inventory_reads()
    {
        var placed = new OrderPlacedIntegrationEvent(
            Guid.CreateVersion7(), Guid.NewGuid(), Guid.NewGuid(), [new OrderedItem("CASE-01", 2)], DateTimeOffset.UnixEpoch);

        var json = Wolverine.DefaultSerializer.WriteMessage(placed);
        var read = (OrderPlacedIntegrationEvent)Read(typeof(OrderPlacedIntegrationEvent), Encoding.UTF8.GetString(json));

        read.EventId.ShouldBe(placed.EventId);
        read.Items.ShouldBe(placed.Items);
    }
}
