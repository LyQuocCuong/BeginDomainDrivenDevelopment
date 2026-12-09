namespace ShopFlow.Ordering;

// TODO Lab 01: this file speaks "developer", not "ShopFlow".
// Domain experts (Linh, Ms Hoa, Mr Nam) cannot read it, and the word "confirmed" means different things to each of them.
// Rewrite it using the glossary you build in docs/glossary-ordering.md:
//   - an Order with Lines, a named OrderStatus (no magic numbers),
//   - methods named after business verbs: Place, ConfirmPayment, Cancel, ...
//   - errors that say which business rule was broken.
// Then delete this file and LegacyOrderManagerTests.cs. UbiquitousLanguageTests must turn green.

public class OrderData
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = "";
    public List<ItemData> Items { get; set; } = new();

    // 0 = new, 1 = submitted, 3 = confirmed, 9 = deleted   (2 was "confirmed by phone", removed in 2024)
    public int Status { get; set; }
    public decimal Amt { get; set; }
}

public class ItemData
{
    public string Code { get; set; } = "";
    public int Qty { get; set; }
    public decimal Price { get; set; }
}

public class OrderManager
{
    // type: 1 = submit, 2 = confirm, 3 = delete
    public void ProcessData(OrderData data, int type, decimal value = 0)
    {
        switch (type)
        {
            case 1:
                if (data.Status != 0) throw new InvalidOperationException("ERR_STATUS");
                if (data.Items.Count == 0) throw new InvalidOperationException("ERR_01");
                data.Amt = data.Items.Sum(i => i.Price * i.Qty);
                data.Status = 1;
                break;
            case 2:
                if (data.Status != 1) throw new InvalidOperationException("ERR_STATUS");
                if (value != data.Amt) throw new InvalidOperationException("ERR_02");
                data.Status = 3;
                break;
            case 3:
                if (data.Status == 3) throw new InvalidOperationException("ERR_03");
                data.Status = 9;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(type));
        }
    }

    // Used by the warehouse screen.
    public bool CheckFlag(OrderData data) => data.Status == 3;
}
