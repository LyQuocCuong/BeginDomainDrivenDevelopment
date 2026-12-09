using System.Reflection;
using System.Text.RegularExpressions;

namespace ShopFlow.EventCatalog.Tests;

/// <summary>Turns the Event Storming conventions into checks the build can run.</summary>
public partial class EventNamingTests
{
    private static readonly Type[] Events = typeof(IDomainEvent).Assembly.GetTypes()
        .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IDomainEvent).IsAssignableFrom(t))
        .ToArray();

    // CRUD words describe what happened to a database row, not what happened in the business.
    private static readonly string[] CrudWords =
        ["Updated", "Changed", "Modified", "Saved", "Deleted", "Inserted", "Edited", "Processed", "Handled"];

    // Irregular past participles that ShopFlow's experts use.
    private static readonly string[] IrregularPastTense = ["Paid", "Sent", "Held", "Lost", "Given", "Taken"];

    [Fact]
    public void Every_event_is_named_with_a_verb_in_the_past_tense()
    {
        var offenders = Events.Where(e => !SplitWords(e.Name).Any(IsPastTense)).Select(e => e.Name).ToList();

        offenders.ShouldBeEmpty($"Not in the past tense (commands or nouns?): {string.Join(", ", offenders)}");
    }

    [Fact]
    public void No_event_uses_crud_words()
    {
        var offenders = Events.Where(e => SplitWords(e.Name).Any(CrudWords.Contains)).Select(e => e.Name).ToList();

        offenders.ShouldBeEmpty($"CRUD-style events hide the business meaning: {string.Join(", ", offenders)}");
    }

    [Fact]
    public void The_pivotal_events_of_the_order_flow_are_marked()
    {
        var pivotal = Events.Where(e => e.GetCustomAttribute<PivotalAttribute>() is not null).Select(e => e.Name);

        pivotal.ShouldBe(["OrderPlaced", "PaymentConfirmed", "OrderShipped", "OrderDelivered"], ignoreOrder: true);
    }

    [Fact]
    public void Events_are_grouped_by_business_area()
    {
        var areas = Events.Select(e => e.Namespace).Distinct().ToList();

        areas.ShouldNotContain("ShopFlow.EventCatalog", "Put each event in a namespace per area, e.g. ShopFlow.EventCatalog.Ordering");
        areas.Count.ShouldBeGreaterThanOrEqualTo(4);
    }

    private static bool IsPastTense(string word) =>
        IrregularPastTense.Contains(word) || (word.Length > 3 && word.EndsWith("ed", StringComparison.Ordinal));

    private static IEnumerable<string> SplitWords(string pascalCase) =>
        WordRegex().Matches(pascalCase).Select(m => m.Value);

    [GeneratedRegex("[A-Z][a-z0-9]*")]
    private static partial Regex WordRegex();
}
