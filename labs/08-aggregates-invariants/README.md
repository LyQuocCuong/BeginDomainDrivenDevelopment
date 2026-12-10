# Lab 08 — Aggregates & Invariants: "Đơn đã giao vẫn sửa được dòng hàng"

> Module 1 · ~3 giờ · Yêu cầu: Lab 07 · Jira: `TECH-184`

## 🎫 Ticket

> **SF-1104** · Người báo: **Mai (Kế toán)** + **anh Nam (Kho)** · Ưu tiên: **Critical**
>
> "Đơn `#1042` đã **giao** cho khách, hôm sau trên hệ thống lại có thêm 1 dòng ốp lưng và tổng tiền đổi — hoá đơn VAT xuất
> ra không khớp phiếu xuất kho. Dev tìm ra: một job đồng bộ gọi `order.Lines.Add(...)` thẳng vào danh sách. Có đơn 57 dòng
> làm kho không đóng nổi một thùng, và có đơn 0 đồng được đặt thành công."

**Nhiệm vụ:** biến `Order` thành **Aggregate Root** bảo vệ mọi **invariant**: chỉ sửa dòng khi Draft, ≤ 20 dòng, 1 SKU = 1
dòng, cùng tiền tệ, tổng > 0 khi đặt, trạng thái đi đúng chiều. Thêm `ChangeQuantity`, `RemoveLine`, `Ship`. 12 test đỏ
phải xanh.

## 🔍 Vì sao vấn đề này xảy ra

### Invariant là gì

Điều kiện **luôn luôn đúng** — trước và sau mọi thao tác — nếu không thì dữ liệu "sai nghĩa nghiệp vụ". Khác với validate
input một lần:

| Invariant của Order | Nếu bị phá |
|---|---|
| Chỉ sửa dòng hàng khi Draft | Hoá đơn ≠ phiếu xuất kho (ticket) |
| ≤ 20 dòng | Kho không đóng được một kiện |
| 1 SKU = 1 dòng; cùng tiền tệ | Tổng tiền sai, đối soát lệch |
| Tổng > 0 khi đặt | Đơn 0 đồng đi vào quy trình giao |
| Draft → AwaitingPayment → Paid → Shipped | Giao hàng chưa thu tiền |

### Aggregate & Aggregate Root

**Aggregate** = cụm đối tượng (Order + các OrderLine) được coi là **một đơn vị nhất quán**. **Aggregate Root** (`Order`) là
cửa ngõ duy nhất: bên ngoài chỉ giữ tham chiếu đến root và chỉ thay đổi qua method của root → root kiểm tra được mọi
invariant.

```text
            ┌──────────── Aggregate "Order" (consistency boundary) ───────────┐
 caller ──► │ Order (root)  AddLine · ChangeQuantity · RemoveLine · Place ... │
            │   ├── OrderLine (IP16-128 × 1)                                  │
            │   └── OrderLine (APP-PRO2 × 2)                                  │
            └─────────────────────────────────────────────────────────────────┘
   ✗ caller ──► OrderLine trực tiếp          ✗ order.Lines.Add(...)
```

Hệ quả thực tế: **load cả aggregate, sửa, lưu cả aggregate trong một transaction** (repository làm việc theo aggregate, không
theo bảng). Lab 09 bàn chuyện giữ aggregate **nhỏ**.

### Rò rỉ đóng gói — bug thật của ticket

```csharp
public IReadOnlyList<OrderLine> Lines => _lines;   // trông có vẻ an toàn...
((List<OrderLine>)order.Lines).Add(line);          // ...nhưng cast ngược lại là sửa được!
((ICollection<OrderLine>)order.Lines).Add(line);   // tương tự
```

`IReadOnlyList` chỉ là **interface** — object bên dưới vẫn là `List`. Trả về **wrapper** `_lines.AsReadOnly()`
(`ReadOnlyCollection<T>`): cast về `ICollection` thì `IsReadOnly == true`, `Add` ném `NotSupportedException`.

### Tell, Don't Ask & Always-valid

```csharp
// ❌ Ask: caller hỏi trạng thái rồi tự quyết — luật nằm ngoài aggregate, mỗi caller một kiểu
if (order.Status == OrderStatus.Draft && order.Lines.Count < 20) order.Lines.Add(line);

// ✅ Tell: bảo aggregate làm, nó tự kiểm tra
order.AddLine(sku, quantity, price);
```

**Always-valid domain model**: aggregate không bao giờ ở trạng thái sai — kiểm tra **trước** khi thay đổi; thao tác bị từ
chối thì **không để lại gì** (test `An_order_has_at_most_20_lines_and_a_rejected_line_changes_nothing`).

### OrderLine: Value Object hay Entity con?

ShopFlow giữ `OrderLine` là **VO** (SKU là khoá tự nhiên trong một đơn, thay đổi = thay dòng mới). Nhiều hệ thống dùng
**entity con** có `OrderLineId` cục bộ (cần khi một SKU có thể xuất hiện nhiều dòng, hoặc cần tham chiếu từng dòng — đổi/trả
từng dòng). Dù là gì, nó **không** được sửa từ ngoài aggregate.

## 🛠️ Giải quyết

```powershell
cd labs/08-aggregates-invariants/start
dotnet test   # 12 đỏ — tìm "TODO Lab 08"
```

### Bước 1 — Đóng lỗ hổng `Lines`

```csharp
public IReadOnlyCollection<OrderLine> Lines => _lines.AsReadOnly();
```

### Bước 2 — Một guard dùng chung cho mọi thao tác trên dòng

```csharp
private void EnsureDraft()
{
    if (Status != OrderStatus.Draft)
        throw new DomainException($"The lines of an order that is {Status} can no longer be changed.");
}

public void ChangeQuantity(Sku sku, Quantity quantity)
{
    EnsureDraft();
    var index = RequireLine(sku);
    _lines[index] = _lines[index] with { Quantity = quantity };  // VO → thay, không sửa
}

public void RemoveLine(Sku sku) { EnsureDraft(); _lines.RemoveAt(RequireLine(sku)); }
```

### Bước 3 — Invariant số dòng (đặt **sau** nhánh cộng dồn) và tổng > 0

```csharp
if (_lines.Count >= MaxLines)   // cộng thêm SKU đã có không tạo dòng mới → không tính
    throw new DomainException($"An order can have at most {MaxLines} lines.");
...
if (TotalAmount == Money.Zero(Currency))
    throw new DomainException("An order with a total of zero cannot be placed.");
```

### Bước 4 — Luồng trạng thái

`Ship()` chỉ từ `Paid`; `Cancel()` từ chối cả `Paid` lẫn `Shipped`. (Enum + guard đủ cho 5 trạng thái; khi trạng thái và
luật chuyển nhiều lên — Lab 21 so sánh **State pattern** và **state machine**.)

```powershell
dotnet test   # solution: 97 test xanh
```

## 💥 Break & Fix

1. Job đồng bộ muốn "thêm dòng nhanh", dev đổi:
   ```csharp
   public List<OrderLine> Lines => _lines;
   // job: order.Lines.Add(new OrderLine(new Sku("CASE-01"), new Quantity(1), Money.Vnd(150_000)));
   ```
2. `dotnet test` → `Lines_cannot_be_added_from_outside_the_aggregate` và `The_lines_cannot_be_cast_back_to_a_list` **đỏ**.
3. Thử bản "khéo hơn": giữ kiểu `IReadOnlyList<OrderLine>` nhưng trả `_lines` → hai test **vẫn đỏ** (cast được).
4. **Fix:** `_lines.AsReadOnly()`. Nếu job thật sự cần thêm dòng → nó phải gọi `order.AddLine(...)` và chịu mọi luật — đơn đã
   giao thì bị từ chối, đúng như kế toán muốn.

## 🔭 Quan sát

- Đặt breakpoint trong `EnsureDraft` rồi chạy `A_shipped_order_cannot_lose_lines`: mọi đường sửa dòng đều đi qua **một** chỗ.
- `order.Lines.GetType()` → `ReadOnlyCollection<OrderLine>`; trước khi sửa là `List<OrderLine>`.
- Đếm: trong `Order.cs` có bao nhiêu `throw new DomainException` → đó là "danh sách luật" của aggregate, đọc được như tài
  liệu nghiệp vụ (Lab 13 biến chúng thành danh mục `OrderErrors`).

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ.
- [ ] Không còn cách nào sửa dòng hàng ngoài method của `Order`.
- [ ] Liệt kê được 5 invariant của Order và test tương ứng.
- [ ] Giải thích được vì sao `IReadOnlyList` trả `_lines` vẫn chưa an toàn.

## 🎤 Góc phỏng vấn

<details><summary>1. Aggregate là gì? Aggregate Root để làm gì?</summary>

Cụm object được coi là một đơn vị nhất quán cho thay đổi dữ liệu. Root là entity duy nhất bên ngoài được tham chiếu, mọi
thay đổi đi qua root để nó bảo vệ invariant. Aggregate là đơn vị load/lưu, và một transaction không nên vượt ranh giới
aggregate.
</details>

<details><summary>2. Invariant khác validation thế nào?</summary>

Validation kiểm tra input (thường một lần, có thể ở biên). Invariant là điều kiện luôn đúng của trạng thái domain, được
aggregate bảo vệ sau mọi thao tác. Khorikov coi chúng là một, chỉ khác góc nhìn: input sai → trả lỗi; invariant bị vi phạm
từ bên trong → exception.
</details>

<details><summary>3. Làm sao expose collection con mà không phá đóng gói?</summary>

Field private `List<T>`, property `IReadOnlyCollection<T>` trả `AsReadOnly()` (hoặc bản copy/`ImmutableArray`), thêm/xoá qua
method của root. EF Core map được field private (backing field) — Lab 16.
</details>

<details><summary>4. "Tell, don't ask" áp dụng vào aggregate thế nào?</summary>

Thay vì hỏi trạng thái rồi tự quyết ngoài aggregate (`if (order.Status == Draft) ...`), gọi method nghiệp vụ và để aggregate
tự kiểm tra. Luật ở một chỗ, caller không thể quên.
</details>

<details><summary>5. Khi nào enum + if không còn đủ cho trạng thái đơn hàng?</summary>

Khi số trạng thái/chuyển tiếp tăng, luật phụ thuộc trạng thái rải trong nhiều method, cần side effect khi vào/ra trạng thái,
hoặc cần hiển thị sơ đồ chuyển. Khi đó cân nhắc State pattern hoặc state machine (Lab 21).
</details>

**Mẫu STAR:**
> **S:** Đơn đã giao bị job đồng bộ thêm dòng, hoá đơn lệch phiếu kho; có đơn 57 dòng và đơn 0 đồng. **T:** Bảo đảm dữ liệu
> đơn hàng không thể sai. **A:** Biến Order thành aggregate root: collection private + `AsReadOnly()`, mọi thay đổi qua
> method có guard (`EnsureDraft`, max 20 dòng, tổng > 0, luồng trạng thái), test cho từng invariant. **R:** Lỗi bị chặn ngay
> trong domain; không còn đơn sai nghĩa nào lọt vào kho/kế toán.

## 📚 Đọc thêm

- ⭐ [DDD_Aggregate — Martin Fowler](https://martinfowler.com/bliki/DDD_Aggregate.html) — định nghĩa ngắn gọn, root, ranh giới transaction.
- ⭐ [Effective Aggregate Design — Vaughn Vernon](https://www.dddcommunity.org/library/vernon_2011/) — loạt 3 bài (PDF) về thiết kế aggregate (Lab 09 dùng tiếp).
- ⭐ [Always-Valid Domain Model — Vladimir Khorikov](https://enterprisecraftsmanship.com/posts/always-valid-domain-model/) — invariant vs validation, khi nào throw.
- [Using tactical DDD to design microservices — Azure](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/tactical-ddd) — mục *Aggregates*.
- [Design a microservice domain model — Microsoft](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-domain-model) — aggregate Order của eShop.

## 🧯 Lỗi thường gặp

| Lỗi / hiểu lầm | Nguyên nhân | Cách sửa |
|---|---|---|
| `IReadOnlyList<T> Lines => _lines` | Interface read-only, object vẫn là List | `_lines.AsReadOnly()` |
| Guard đặt sau khi đã sửa state | Lỗi giữa chừng để lại state nửa vời | Kiểm tra hết rồi mới thay đổi |
| Kiểm tra max dòng trước nhánh cộng dồn | Cộng thêm SKU cũ bị từ chối oan | Đặt guard ngay trước `_lines.Add` |
| Application kiểm tra `order.Status` rồi mới gọi method | Ask thay vì Tell; luật trùng lặp | Để aggregate tự từ chối |
| `public set` "cho EF Core" | Lo persistence làm hỏng domain | EF Core map được private setter/backing field (Lab 16) |
| Coi mọi object có quan hệ là một aggregate | Nhầm aggregate với object graph | Ranh giới theo **invariant**, không theo quan hệ (Lab 09) |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) — 30 câu, đạt **≥ 25/30**.
