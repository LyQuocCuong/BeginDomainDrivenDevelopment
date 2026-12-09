namespace ShopFlow.Ordering.Tests;

// Tests written in "developer language": they pass, but can you explain them to Linh (PO)?
// TODO Lab 01: replace them with OrderTests whose names read like business sentences, then delete this file.
public class LegacyOrderManagerTests
{
    private static OrderData NewData() => new()
    {
        Email = "an@example.com",
        Items = { new ItemData { Code = "APP-PRO2", Qty = 1, Price = 5_000_000m } },
    };

    [Fact]
    public void ProcessData_type1_sets_status_1_and_amt()
    {
        var data = NewData();
        new OrderManager().ProcessData(data, 1);
        data.Status.ShouldBe(1);
        data.Amt.ShouldBe(5_000_000m);
    }

    [Fact]
    public void ProcessData_type2_with_wrong_value_throws_ERR_02()
    {
        var data = NewData();
        var manager = new OrderManager();
        manager.ProcessData(data, 1);
        Should.Throw<InvalidOperationException>(() => manager.ProcessData(data, 2, 1m)).Message.ShouldBe("ERR_02");
    }

    [Fact]
    public void CheckFlag_true_when_status_3()
    {
        var data = NewData();
        var manager = new OrderManager();
        manager.ProcessData(data, 1);
        manager.ProcessData(data, 2, 5_000_000m);
        manager.CheckFlag(data).ShouldBeTrue();
    }
}
