# Lab 04 — Context Mapping: "Đội Kho đổi API làm sập trang đặt hàng"

> Module 0 · ~3 giờ · Yêu cầu: Lab 03 · Jira: `TECH-180`

## 🎫 Ticket

> **SF-1005** · Người báo: **Support** · Ưu tiên: **Highest**
>
> "Tối qua **không ai đặt hàng được** trong 2 tiếng. Ngoài ra khách gọi phàn nàn: họ **chủ động huỷ** trên trang thanh
> toán, nhưng web báo 'Thanh toán **thất bại**', có người tưởng thẻ bị khoá."
>
> Điều tra của Tuấn:
> 1. Đội **Inventory** refactor: đổi `StockItem.Quantity` thành `QtyOnHand`, thêm `QtyReserved`. Ordering đọc thẳng class
>    `StockItem` của họ → tính tồn sai → mọi đơn bị báo hết hàng. Hai đội không biết họ phụ thuộc nhau tới mức đó.
> 2. Ordering so sánh thẳng `vnp_ResponseCode == "00"` của cổng thanh toán; mọi mã khác (`24` = khách huỷ, `75` = ngân hàng
>    bảo trì…) đều thành "thất bại".
>
> Tuấn: *"Vẽ cho tôi bản đồ: context nào phụ thuộc context nào, ai phải chiều ai. Rồi sửa hai chỗ này cho đúng quan hệ."*

## 🔍 Vì sao vấn đề này xảy ra

### Quan hệ giữa các context tồn tại dù bạn có vẽ hay không

Lab 03 đã chia context. Nhưng context **phải nói chuyện với nhau** (đặt hàng cần biết tồn kho, cần thu tiền). Nếu quan hệ
đó **ngầm định**, nó sẽ thành kiểu tệ nhất: downstream lặng lẽ **phụ thuộc vào model nội bộ** của upstream, và upstream
không hề biết mình đang có "khách hàng". Một lần refactor bình thường của đội Kho → sập trang đặt hàng.

**Context Map** làm quan hệ đó **tường minh**: ai là upstream, ai downstream, dùng pattern tích hợp gì, đội nào phải
thương lượng với đội nào.

### Upstream / Downstream

- **Upstream (U):** thay đổi của nó **ảnh hưởng** tới phía kia (Inventory, cổng thanh toán).
- **Downstream (D):** **bị ảnh hưởng** bởi thay đổi của upstream (Ordering).
- Không liên quan tới chiều dữ liệu chảy, mà liên quan tới **chiều ảnh hưởng / quyền lực**.

### Ba kiểu quan hệ đội (team relationships)

| Quan hệ | Nghĩa | ShopFlow |
|---|---|---|
| **Mutually dependent** | Hai bên phải giao cùng nhau, cần giao tiếp chặt | Ordering ↔ Pricing (ra mắt khuyến mãi) |
| **Upstream / Downstream** | Upstream ảnh hưởng downstream, không ngược lại | Inventory → Ordering |
| **Free** | Thay đổi bên này không ảnh hưởng bên kia | Catalog ↔ Loyalty |

### 9 pattern của Context Map

| Pattern | Ý tưởng | Khi nào dùng | ShopFlow |
|---|---|---|---|
| **Partnership** | Hai đội cùng thành công hoặc cùng thất bại, lên kế hoạch chung | Hai core domain phụ thuộc lẫn nhau | Ordering ↔ Pricing |
| **Shared Kernel** | Chia sẻ một phần model nhỏ, đổi phải đồng ý cả hai | Phần chung thật sự nhỏ và ổn định | `Sku` |
| **Customer–Supplier** | Downstream là "khách hàng", upstream cân nhắc nhu cầu của họ | Upstream sẵn lòng phục vụ | Inventory → Ordering |
| **Conformist** | Downstream chấp nhận nguyên model của upstream | Upstream không có động lực chiều mình, và model của họ đủ tốt | Identity provider (OIDC) |
| **Anticorruption Layer (ACL)** | Lớp **dịch** ở phía downstream, cách ly model của upstream | Model upstream khác nghĩa / kém chất lượng / bên thứ ba | Cổng thanh toán, legacy |
| **Open Host Service (OHS)** | Upstream mở một giao thức/API chung cho mọi downstream | Nhiều downstream cùng cần | `IStockAvailability` của Inventory |
| **Published Language (PL)** | Ngôn ngữ trao đổi được tài liệu hoá, có version (hay đi cùng OHS) | Hợp đồng ổn định giữa context | `StockAvailabilityV1` |
| **Separate Ways** | Không tích hợp, mỗi bên tự làm | Chi phí tích hợp > lợi ích | Catalog ↔ Loyalty |
| **Big Ball of Mud** | Đánh dấu vùng model chất lượng kém — đừng để nó lan | Hệ thống legacy | `ShopFlow.Legacy` (Lab 00) |

Xem bản đồ đầy đủ: [`solution/docs/context-map.md`](solution/docs/context-map.md).

### Sửa SF-1005 theo đúng quan hệ

**(1) Inventory → Ordering: Customer–Supplier + Open Host Service + Published Language**

```csharp
// ShopFlow.Inventory.Contracts — project nhỏ, có version, do đội Inventory sở hữu
public sealed record StockAvailabilityV1(string Sku, int AvailableQuantity);

public interface IStockAvailability
{
    StockAvailabilityV1? GetAvailability(string sku);
}
```

```csharp
// Bên trong Inventory: model nội bộ đổi tự do, chỉ mapping này phải sửa
public StockAvailabilityV1? GetAvailability(string sku) =>
    _items.TryGetValue(sku, out var item)
        ? new StockAvailabilityV1(item.Sku, Math.Max(0, item.QtyOnHand - item.QtyReserved))
        : null;
```

Ordering **chỉ tham chiếu** `ShopFlow.Inventory.Contracts`, không tham chiếu project `ShopFlow.Inventory`.

**(2) PayGate → Ordering: Anticorruption Layer**

```csharp
// Ngôn ngữ của Ordering — không có kiểu nào của vendor
public interface IPaymentGateway { PaymentResult Charge(Guid orderId, decimal amount); }

// ACL: namespace ShopFlow.Ordering.AntiCorruption.PayGate — nơi DUY NHẤT biết vendor
public static PaymentResult Translate(PayGateResponse response)
{
    var outcome = response.vnp_ResponseCode switch
    {
        "00" => PaymentOutcome.Approved,
        "24" => PaymentOutcome.CancelledByCustomer,
        "51" => PaymentOutcome.InsufficientFunds,
        "75" => PaymentOutcome.ProviderUnavailable,
        // ...
        _ => PaymentOutcome.Failed,
    };
    return new PaymentResult(outcome, FromVendorAmount(response.vnp_Amount), ...);
}
```

ACL = **Adapter** (gọi SDK, implement port của Ordering) + **Translator** (mã, đơn vị tiền, tên). Lưu ý: ACL **dịch**, không
chứa luật nghiệp vụ hay điều phối.

## 🛠️ Giải quyết

Code: [`start/`](start) · đáp án: [`solution/`](solution).

```powershell
cd labs/04-context-mapping/start
dotnet test    # 3 test ContextMapTests đỏ
```

Cấu trúc start: `PayGate.Sdk` (giả lập SDK của vendor — **không được sửa**), `ShopFlow.Inventory`, `ShopFlow.Ordering`
(tham chiếu thẳng cả hai).

### Bước 1 — Vẽ context map

Điền `docs/context-map-template.md`: mỗi cặp context có giao tiếp → U/D, pattern, message, lý do. Vẽ Mermaid.

### Bước 2 — Published Language cho Inventory

1. `dotnet new classlib -n ShopFlow.Inventory.Contracts -o src/ShopFlow.Inventory.Contracts` (xoá `Class1.cs`, xoá
   `TargetFramework` trong csproj vì đã có ở `Directory.Build.props`), thêm vào solution.
2. Tạo `StockAvailabilityV1` + `IStockAvailability`.
3. Inventory tham chiếu Contracts, thay `InventoryApi` bằng `InventoryOpenHostService : IStockAvailability`.
4. Ordering: bỏ reference tới `ShopFlow.Inventory`, thêm reference tới Contracts.

### Bước 3 — ACL cho cổng thanh toán

Tạo `Payments/IPaymentGateway.cs` (port + `PaymentResult` + `PaymentOutcome`), rồi `AntiCorruption/PayGate/PayGateAdapter.cs`
và `PayGateTranslator.cs`. `CheckoutService` nhận `IStockAvailability` + `IPaymentGateway`, trả `CheckoutOutcome`.

> Đặt `using PayGate.Sdk;` ở **đầu file**. Nếu viết tên đầy đủ `PayGate.Sdk.PayGateClient` **bên trong** namespace
> `ShopFlow.Ordering.AntiCorruption.PayGate`, C# tìm `Sdk` trong namespace hiện tại và báo lỗi CS0234 → dùng `using` hoặc
> `global::PayGate.Sdk.PayGateClient`.

### Bước 4 — Test

Viết lại `CheckoutTests` (ghép các context **ngoài** Ordering — ở test, sau này ở API host), thêm
`PayGateTranslatorTests` (Theory cho từng mã) và `PublishedLanguageTests` (ghim định dạng JSON của V1):

```csharp
[Fact]
public void Stock_availability_v1_keeps_its_wire_format()
{
    var json = JsonSerializer.Serialize(new StockAvailabilityV1("IP16-128", 1), JsonSerializerOptions.Web);
    json.ShouldBe("""{"sku":"IP16-128","availableQuantity":1}""");
}
```

```powershell
cd labs/04-context-mapping/solution
dotnet test    # 18 test xanh
```

## 💥 Break & Fix

**Kịch bản A — tái hiện SF-1005 trong `start/`:** đổi `StockItem.QtyOnHand` thành `OnHandQuantity` (đội Inventory
"refactor") → `ShopFlow.Ordering` **không build được**. Upstream đổi nội bộ, downstream vỡ.

**Kịch bản B — làm lại trong `solution/`:** đổi tên đó → chỉ `InventoryOpenHostService` phải sửa một dòng; Ordering không
hề biết. Giờ thử "phá hợp đồng": đổi `StockAvailabilityV1.AvailableQuantity` thành `Available` →
`Stock_availability_v1_keeps_its_wire_format` **đỏ**. **Fix:** giữ V1 nguyên vẹn, thêm `StockAvailabilityV2` song song
nếu thật sự cần.

**Kịch bản C:** một dev viết trong `CheckoutService`: `if (payment.ProviderReference?.StartsWith("PG") == true)` hoặc
`using PayGate.Sdk;` để "đọc nhanh mã" → `Only_the_anti_corruption_layer_knows_the_payment_vendor` **đỏ**. Fix: đưa logic
dịch vào `PayGateTranslator`.

## 🔭 Quan sát

- `dotnet list src/ShopFlow.Ordering reference` ở start và solution: Ordering đi từ "biết Inventory" sang "biết hợp đồng".
- Mở `PayGateTranslatorTests`: mã `42` (không có trong tài liệu vendor) → `Failed`. ACL là nơi quyết định cách xử lý
  điều bất ngờ từ bên ngoài.
- So sánh thông báo cho khách: `"PaymentFailed"` (start) vs `CancelledByCustomer` / `RetryLater` (solution) — support trả lời
  được khách.

## ✅ Kiểm chứng

- [ ] Context map có ≥ 8 quan hệ, mỗi quan hệ có U/D, pattern, lý do.
- [ ] `dotnet test` ở `start/` xanh sau khi làm (gồm 3 test context map).
- [ ] Ordering không tham chiếu project `ShopFlow.Inventory`; chỉ namespace `AntiCorruption` dùng `PayGate.Sdk`.
- [ ] Có test ghim Published Language và test dịch mọi mã của vendor.

## 🎤 Góc phỏng vấn

<details><summary>1. Context Map là gì? Upstream/downstream nghĩa là gì?</summary>

Sơ đồ các bounded context và quan hệ tích hợp giữa chúng (pattern + quan hệ đội). Upstream là bên mà thay đổi của nó ảnh
hưởng tới bên kia; downstream là bên bị ảnh hưởng. Đó là chiều ảnh hưởng, không nhất thiết là chiều dữ liệu.
</details>

<details><summary>2. Anticorruption Layer là gì? Khi nào dùng, khi nào không?</summary>

Lớp dịch ở phía downstream (adapter + translator) để model của bên ngoài không "làm bẩn" model của mình. Dùng khi upstream
là bên thứ ba/legacy, khác nghĩa đáng kể, hoặc trong migration. Không dùng khi hai model gần như giống nhau (Conformist rẻ
hơn). Chi phí: thêm code, độ trễ, phải bảo trì; không nên đặt luật nghiệp vụ trong ACL.
</details>

<details><summary>3. Open Host Service khác Published Language thế nào?</summary>

OHS là **giao thức/API** upstream mở ra cho mọi downstream (ở đây `IStockAvailability`, sau này là HTTP/gRPC/message). PL
là **ngôn ngữ/định dạng** dữ liệu được tài liệu hoá, có version (`StockAvailabilityV1`, JSON schema). Hay dùng cùng nhau.
</details>

<details><summary>4. Conformist vs ACL — chọn thế nào?</summary>

Conformist: chấp nhận model upstream vì nó đủ tốt và chi phí dịch không đáng (OIDC token). ACL: khi model upstream khác
nghĩa hoặc kém, hoặc có thể đổi nhà cung cấp (cổng thanh toán, hãng vận chuyển). Core domain hầu như luôn nên có ACL với
bên ngoài.
</details>

<details><summary>5. Làm sao để upstream đổi mà downstream không vỡ?</summary>

Upstream công bố hợp đồng có version (Published Language), không đổi/xoá field của version cũ, thêm version mới song song,
báo trước; downstream ghim hợp đồng bằng consumer contract test; nội bộ upstream tự do đổi phía sau Open Host Service.
</details>

**Mẫu STAR:**
> **S:** Đội Kho refactor model nội bộ làm sập trang đặt hàng 2 tiếng; cổng thanh toán trả mã lạ làm khách hiểu nhầm.
> **T:** Làm rõ quan hệ giữa các context và cách ly thay đổi. **A:** Vẽ context map; Inventory công bố Published Language có
> version qua Open Host Service; Ordering chỉ tham chiếu project contract và ghim JSON bằng test; bọc cổng thanh toán bằng
> ACL dịch mã sang ngôn ngữ Ordering; test kiến trúc canh phụ thuộc. **R:** Đội Kho refactor tự do không ảnh hưởng đặt
> hàng; khách được báo đúng lý do (huỷ / thử lại sau).

## 📚 Đọc thêm

- ⭐ [Context Mapping — DDD Crew](https://github.com/ddd-crew/context-mapping) — 9 pattern, 3 kiểu quan hệ đội, best practices, cheat sheet.
- ⭐ [Anti-corruption Layer pattern — Microsoft](https://learn.microsoft.com/en-us/azure/architecture/patterns/anti-corruption-layer) — khi nào dùng / không dùng, các vấn đề cần cân nhắc.
- [DDD Part 1: Strategic DDD — Vaadin](https://vaadin.com/blog/ddd-part-1-strategic-domain-driven-design) — mục *Context Maps and Integration Patterns*.
- [Use domain analysis to model microservices — Microsoft](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/domain-analysis) — các pattern quan hệ trong ví dụ drone delivery.

## 🧯 Lỗi thường gặp

| Lỗi / hiểu lầm | Nguyên nhân | Cách sửa |
|---|---|---|
| `CS0234: The type or namespace name 'Sdk' does not exist in the namespace '...AntiCorruption.PayGate'` | Viết tên đầy đủ `PayGate.Sdk.X` trong namespace có đoạn `PayGate` | `using PayGate.Sdk;` ở đầu file hoặc `global::PayGate.Sdk.X` |
| `'Conditions' does not contain a definition for 'ShouldNot'` | NetArchTest không cho `.And().ShouldNot()` sau điều kiện | Dùng `HaveDependencyOnAny(...)` một lần |
| Contracts project tham chiếu Inventory | "Map cho tiện" | Contract phải độc lập; mapping đặt trong Inventory |
| Đặt luật nghiệp vụ trong ACL | Nhầm dịch với quyết định | ACL chỉ dịch; quyết định ở `CheckoutService` / domain |
| Upstream = bên gửi dữ liệu | Nhầm chiều dữ liệu với chiều ảnh hưởng | Hỏi "đổi bên nào thì bên kia vỡ?" |
| Shared Kernel để chia sẻ DTO "cho nhanh" | Lạm dụng | Shared Kernel chỉ cho phần model thật sự chung và nhỏ |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) — 30 câu, đạt **≥ 25/30**.
