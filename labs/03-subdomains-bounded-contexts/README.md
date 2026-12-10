# Lab 03 — Subdomains & Bounded Contexts: "Một model `Product` phải gánh mọi thứ"

> Module 0 · ~3 giờ · Yêu cầu: Lab 01, 02 · Jira: `TECH-179`

## 🎫 Ticket

> **SF-1004** · Người báo: **Mai (Marketing)** · Ưu tiên: **High**
>
> "Sáng nay giá TV OLED 55" trên web **tự tăng 50.000đ**. Không ai trong team em sửa giá cả! Khách hỏi liên tục."
>
> Điều tra của Tuấn: hôm qua đội Shipping làm ticket **SF-0987** — đổi `Product.WeightKg` từ "cân nặng sản phẩm" thành
> "cân nặng **đã đóng thùng**" để hãng vận chuyển tính phí đúng. TV từ 19,5 kg thành 21 kg → vượt ngưỡng 20 kg của
> **phụ phí hàng cồng kềnh** mà bên Pricing tính dựa trên… cũng cái `WeightKg` đó.
>
> Tuấn: *"Class `Product` của mình có ~60 thuộc tính, 4 đội cùng sửa. Tháng nào cũng có vụ kiểu này. Tách đi."*

**Nhiệm vụ:** phân loại các **subdomain** của ShopFlow, vẽ **ranh giới bounded context**, và tách `Product` thành **một
model cho mỗi context**. Test kiến trúc phải chứng minh không context nào với tay vào model của context khác.

## 🔍 Vì sao vấn đề này xảy ra

### "Sản phẩm" là bốn khái niệm khác nhau mặc chung một cái tên

| Ai nói "sản phẩm" | Họ quan tâm | Ai quyết luật |
|---|---|---|
| Marketing (Catalog) | Tên, mô tả, ảnh, thương hiệu, đã đăng bán chưa | Đội nội dung |
| Mai (Pricing) | Giá niêm yết, giá khuyến mãi, phụ phí cồng kềnh | Marketing |
| Chị Hoa (Inventory) | Tồn thực tế, đã giữ cho đơn, vị trí kệ | Kho |
| Đội Shipping | Cân nặng **đã đóng thùng**, kích thước thùng, dễ vỡ | Shipping |

Gom tất cả vào **một** class `Product` thì:

- Mỗi đội sửa một phần, **vô tình** làm vỡ phần của đội khác (SF-1004).
- Một thuộc tính bị **hai nghĩa** (`WeightKg`: cân nặng sản phẩm hay cân nặng thùng?).
- Class phình mãi, không ai dám xoá gì, mọi đội phải phối hợp cho mọi thay đổi.

Fowler gọi các từ như "Product", "Customer" là **polyseme**: một từ, nhiều nghĩa. DDD không cố ép một nghĩa chung cho cả
công ty — vì **thống nhất một model cho cả domain lớn là không khả thi và không đáng chi phí**.

### Problem space vs Solution space

| Problem space (business) | Solution space (phần mềm) |
|---|---|
| **Domain**: bán lẻ điện tử online | |
| **Subdomain**: các mảng nghiệp vụ — Ordering, Pricing, Inventory, Payment… | **Bounded Context**: ranh giới mà trong đó **một model** và **một ngôn ngữ** nhất quán |
| Câu hỏi: business chia thế nào? đâu là lợi thế cạnh tranh? | Câu hỏi: model/code/team chia thế nào? |

Thường mỗi subdomain ↔ một bounded context, nhưng **không bắt buộc 1–1** (một subdomain lớn có thể tách thành nhiều
context; một context có thể phục vụ nhiều subdomain nhỏ).

### Core / Supporting / Generic

| Loại | Đặc điểm | Đầu tư | ShopFlow |
|---|---|---|---|
| **Core** | Tạo **khác biệt cạnh tranh**, phức tạp | Đội giỏi nhất, DDD đầy đủ, tự xây | Pricing & Promotions, Ordering |
| **Supporting** | Cần thiết, đặc thù công ty, nhưng không phải lợi thế | Tự xây gọn, không cần cầu kỳ | Inventory, Loyalty, Catalog, Shipping |
| **Generic** | Ai cũng cần, giống nhau ở mọi công ty | **Mua / thuê**, bọc bằng ACL | Payment (cổng thanh toán), Identity |

**Core Domain Chart** (DDD Crew) đặt mỗi subdomain lên hai trục: **mức độ khác biệt kinh doanh** và **độ phức tạp của
model** → thấy ngay chỗ đáng đầu tư. Xem chart của ShopFlow ở
[`solution/docs/subdomains.md`](solution/docs/subdomains.md).

### Bounded Context

Một **Bounded Context** là ranh giới rõ ràng (thường là một module/namespace/service + một đội) mà **bên trong** nó:

- mỗi thuật ngữ có **đúng một nghĩa** (Ubiquitous Language của context đó — Lab 01);
- có **model riêng**, **dữ liệu riêng**;
- các context **chỉ chia sẻ khoá định danh** (SKU), không chia sẻ model.

```csharp
// ❌ Một Product cho tất cả — Pricing đọc cân nặng của Shipping
public static decimal CurrentPrice(Product p)
{
    var price = p.SalePrice ?? p.ListPrice;
    if (p.WeightKg > 20) price += BulkySurcharge;   // WeightKg giờ là cân nặng thùng của Shipping!
    return price;
}
```

```csharp
// ✅ Mỗi context một model; chỉ chia sẻ Sku
namespace ShopFlow.Pricing;
public sealed class PriceListEntry(Sku sku, decimal listPrice)
{
    public decimal BulkySurcharge { get; private set; }               // Marketing quyết, rõ ràng
    public decimal CurrentPrice => (SalePrice ?? ListPrice) + BulkySurcharge;
    public void ChargeBulkySurcharge(decimal surcharge) => BulkySurcharge = surcharge;
}

namespace ShopFlow.Shipping;
public sealed class ShippableItem(Sku sku, double packedWeightKg, double lengthCm, double widthCm, double heightCm, ...)
{
    public double ChargeableWeightKg => Math.Max(PackedWeightKg, LengthCm * WidthCm * HeightCm / 6000);
}
```

### Heuristic tìm ranh giới

1. **Ngôn ngữ đổi** → context đổi.
2. **Người sở hữu luật khác nhau** (Mai quyết phụ phí, không phải Shipping).
3. **Pivotal event** trên board Event Storming.
4. **Tốc độ thay đổi khác nhau** (giá đổi hằng ngày, mô tả sản phẩm đổi hằng tháng).
5. Chỉ cần **chung khoá**, không cần chung dữ liệu.
6. Theo **Conway's law**: ranh giới nên khớp với đội sở hữu.

### Bounded Context Canvas

Canvas của DDD Crew giúp **mô tả một context trên một trang**: Name, Purpose, Strategic classification (core/supporting/
generic · revenue/engagement/compliance · genesis/custom built/product/commodity), Domain roles, Inbound/Outbound
communication (command/query/event), Ubiquitous language, Business decisions, Assumptions, Verification metrics, Open
questions. Đáp án: [`canvas-ordering.md`](solution/docs/canvas-ordering.md), [`canvas-inventory.md`](solution/docs/canvas-inventory.md).

## 🛠️ Giải quyết

Code: [`start/`](start) · đáp án: [`solution/`](solution).

```powershell
cd labs/03-subdomains-bounded-contexts/start
dotnet test     # 3 test kiến trúc đỏ; ProductCouplingTests xanh (ghi lại bug SF-1004)
```

### Bước 1 — Phân loại subdomain

Điền `docs/subdomains.md`: mỗi subdomain chấm điểm **khác biệt** và **phức tạp** (1–5), phân loại, quyết định mua hay tự
xây. Dùng board của Lab 02 làm đầu vào.

### Bước 2 — Tách model theo context

1. Tạo `SharedKernel/Sku.cs` — thứ **duy nhất** được chia sẻ (readonly record struct, chuẩn hoá chữ hoa).
2. Tạo 4 model: `Catalog.Product`, `Pricing.PriceListEntry`, `Inventory.StockItem`, `Shipping.ShippableItem` — mỗi cái chỉ
   có thuộc tính và hành vi **của context đó**.
3. Trang sản phẩm cần dữ liệu của 3 context → **không** để Catalog gọi Pricing/Inventory; tạo `Storefront.ProductPage`
   ghép dữ liệu (*composition*) bên ngoài các context.
4. Xoá namespace `ShopFlow.Common` và `ProductCouplingTests.cs`.

### Bước 3 — Test kiến trúc canh ranh giới

```csharp
[Theory]
[MemberData(nameof(AllContexts))]
public void A_context_does_not_depend_on_another_context(string context)
{
    var others = Contexts.Where(c => c != context).ToArray();

    var result = Types.InAssembly(Monolith)
        .That().ResideInNamespace(context)
        .ShouldNot().HaveDependencyOnAny(others)
        .GetResult();

    result.IsSuccessful.ShouldBeTrue(Offenders(result));
}
```

(NetArchTest đọc IL của assembly để biết type nào dùng type nào.) Ở Lab 03 các context còn là **namespace trong một
project**; từ Lab 27 (Modular Monolith) mỗi context là **một nhóm project riêng**, và ranh giới được trình biên dịch canh.

### Bước 4 — Bounded Context Canvas

Điền canvas cho **Ordering** và **Inventory** từ `docs/bounded-context-canvas-template.md`.

```powershell
cd labs/03-subdomains-bounded-contexts/solution
dotnet test     # 12 test xanh
```

## 💥 Break & Fix

1. Đội Shipping muốn trang sản phẩm hiện "Hàng dễ vỡ". Một dev thêm thẳng vào `Catalog.Product`:
   ```csharp
   public ShopFlow.Shipping.ShippableItem? Shipping { get; set; }   // "để lấy IsFragile cho tiện"
   ```
2. `dotnet test` → `A_context_does_not_depend_on_another_context(context: "ShopFlow.Catalog")` **đỏ**, chỉ ra
   `ShopFlow.Catalog.Product`.
3. **Fix:** xoá thuộc tính đó; nếu trang sản phẩm cần "dễ vỡ" thì `Storefront.ProductPage.Compose` nhận thêm
   `ShippableItem` và ghép. Mỗi context vẫn độc lập.

**Bài học:** ranh giới context bị xói mòn từng chút một "cho tiện". Test kiến trúc là hàng rào tự động.

## 🔭 Quan sát

- Trong `start/`, mở `Common/Product.cs`: tô màu mỗi thuộc tính theo context sở hữu → 4 màu trong một class.
- Trong `solution/`, đổi `ShippableItem.Reweigh(...)`: test giá không bị ảnh hưởng (`Shipping_reweighing_a_parcel_does_not_change_the_selling_price`).
- Xem test `Shipping_charges_by_volumetric_weight_for_light_but_big_parcels`: gối 0,8 kg nhưng tính phí 12 kg — luật mà
  Catalog hay Pricing không cần biết.

## ✅ Kiểm chứng

- [ ] `docs/subdomains.md` phân loại đủ 8 subdomain, có lý do cho core.
- [ ] `dotnet test` ở `start/` xanh sau khi tách model (≥ 7 test).
- [ ] Không còn namespace `ShopFlow.Common`; context chỉ chia sẻ `Sku`.
- [ ] 2 canvas (Ordering, Inventory) đủ các mục.
- [ ] Giải thích được khác biệt subdomain vs bounded context.

## 🎤 Góc phỏng vấn

<details><summary>1. Subdomain khác Bounded Context thế nào?</summary>

Subdomain thuộc problem space — một mảng nghiệp vụ (Ordering, Payment). Bounded Context thuộc solution space — ranh giới
trong đó một model và một ngôn ngữ nhất quán. Thường khớp 1–1 nhưng không bắt buộc.
</details>

<details><summary>2. Core, Supporting, Generic subdomain — chiến lược đầu tư khác nhau ra sao?</summary>

Core: tạo khác biệt cạnh tranh → đội giỏi nhất, tự xây, DDD đầy đủ. Supporting: cần nhưng không phải lợi thế → tự xây
gọn. Generic: ai cũng cần → mua/thuê (cổng thanh toán, identity) và cô lập bằng ACL.
</details>

<details><summary>3. Làm sao xác định ranh giới bounded context?</summary>

Theo ngôn ngữ (từ đổi nghĩa), theo người sở hữu luật, pivotal event trong Event Storming, tốc độ thay đổi, Conway's law
(đội sở hữu). Kiểm chứng bằng Bounded Context Canvas và bằng việc các context chỉ cần chia sẻ khoá, không chia sẻ model.
</details>

<details><summary>4. Hai context cùng cần thông tin "sản phẩm" — có nên dùng chung class?</summary>

Không. Mỗi context có model riêng với đúng thuộc tính/hành vi nó cần; chỉ chia sẻ định danh (SKU). Dữ liệu cần ghép (trang
sản phẩm) thì ghép ở tầng composition/read model, hoặc context nhận bản sao qua integration event (Lab 28).
</details>

<details><summary>5. Bounded context có phải là microservice?</summary>

Không nhất thiết. Bounded context là ranh giới model/ngôn ngữ; có thể là namespace, module trong modular monolith, hoặc
một service. Một microservice không nên chứa nhiều context, nhưng một context có thể chạy trong monolith (Lab 27).
</details>

**Mẫu STAR:**
> **S:** Một class `Product` 60 thuộc tính dùng chung cho 4 đội; đội Shipping đổi nghĩa cân nặng làm giá bán tự tăng.
> **T:** Ngăn các đội làm vỡ nhau. **A:** Phân loại subdomain bằng Core Domain Chart, tách 4 model theo context chỉ chia
> sẻ SKU, ghép trang sản phẩm ở tầng composition, thêm test kiến trúc NetArchTest canh phụ thuộc. **R:** Mỗi đội sửa model
> của mình độc lập; vi phạm ranh giới bị chặn ngay trong CI.

## 📚 Đọc thêm

- ⭐ [Core Domain Charts — DDD Crew](https://github.com/ddd-crew/core-domain-charts) — vẽ chart, các cách dùng (portfolio, team topologies, migration).
- ⭐ [Bounded Context Canvas — DDD Crew](https://github.com/ddd-crew/bounded-context-canvas) — định nghĩa từng mục của canvas, design tips.
- [Bounded Context — Martin Fowler](https://martinfowler.com/bliki/BoundedContext.html) — polyseme "Customer", "Product".
- [DDD Part 1: Strategic DDD — Vaadin](https://vaadin.com/blog/ddd-part-1-strategic-domain-driven-design) — subdomain, problem vs solution space, bounded context.
- [Use domain analysis to model microservices — Microsoft](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/domain-analysis) — ví dụ drone delivery: phân loại subdomain, định nghĩa bounded context.

## 🧯 Lỗi thường gặp

| Lỗi / hiểu lầm | Nguyên nhân | Cách sửa |
|---|---|---|
| `'TestResult' is an ambiguous reference` | Cả xUnit và NetArchTest có `TestResult` | Viết đầy đủ `NetArchTest.Rules.TestResult` |
| Tách context theo **tầng kỹ thuật** (UI / DB) | Nhầm layer với context | Tách theo nghiệp vụ/ngôn ngữ; mỗi context có đủ tầng riêng |
| Mỗi bảng database = một context | Nghĩ theo dữ liệu | Context gom theo luật + ngôn ngữ, chứa nhiều entity |
| "Core domain" = phần nhiều code nhất | Nhầm độ lớn với khác biệt | Core = tạo lợi thế cạnh tranh |
| Tạo `SharedKernel` to dần | "Chung thì để chung cho tiện" | Shared kernel càng nhỏ càng tốt (ở đây chỉ `Sku`) |
| Catalog gọi Pricing để hiện giá | Composition đặt sai chỗ | Ghép ở `Storefront` (hoặc read model, Lab 17) |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) — 30 câu, đạt **≥ 25/30**.
