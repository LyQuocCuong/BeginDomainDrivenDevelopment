# Lab 00 — Big Ball of Mud: "Khách đặt được hàng dù đã hết hàng"

> Module 0 · ~2–3 giờ · Yêu cầu: không · Jira: `TECH-176`

## 🎫 Ticket

> **SF-1001** · Người báo: **Support** · Ưu tiên: **Highest**
>
> "Tuần này có 3 khiếu nại:
> 1. Khách An đặt **3 iPhone 16** trong khi kho chỉ còn **1** — hệ thống vẫn nhận đơn, kho báo tồn **-2**.
> 2. Khách Bình dùng mã **SALE10** mua 1 AirPods: hoá đơn ghi **4.527.000đ**, Marketing nói phải là **4.530.000đ**.
>    Khách khác đổi địa chỉ giao hàng xong thì tổng tiền **tăng lên**, mất luôn giảm giá.
> 3. Đơn đã **huỷ** vẫn được kho **đóng gói và giao đi**."
>
> Tech Lead Tuấn: *"Sửa nhanh thì được, nhưng tháng nào cũng có ticket kiểu này. Tôi muốn biết **vì sao** code này cứ
> sinh bug, trước khi quyết định có refactor theo DDD hay không."*

**Nhiệm vụ:** chạy app legacy `ShopFlow.Legacy`, **tái hiện 3 bug bằng test**, và lập **bảng kiểm kê luật nghiệp vụ**
(rule inventory) để trả lời câu hỏi của Tuấn.

## 🔍 Vì sao vấn đề này xảy ra

### Big Ball of Mud

*Big Ball of Mud* (Brian Foote & Joseph Yoder, 1997) là hệ thống "không có cấu trúc dễ nhận ra": code mọc theo từng
ticket, ai cần gì thì thêm vào chỗ gần nhất. Nó không xấu vì dev kém — nó xấu vì **không có chỗ nào được thiết kế để
chứa luật nghiệp vụ**.

Mở `start/src/ShopFlow.Legacy` và để ý:

| Triệu chứng | Ở đâu trong ShopFlow.Legacy |
|---|---|
| Entity chỉ là **túi dữ liệu** (`public get; set;` cho mọi thứ) | `Models/Entities.cs` |
| Luật nằm ở **controller**, **service**, có khi **không ở đâu cả** | `OrderService`, `OrdersController`, `AdminController`, `ImportController` |
| **Cùng một luật, nhiều phiên bản** | 3 công thức tính tổng tiền khác nhau |
| **Không có ngôn ngữ chung** | `"Canceled"` (OrdersController) vs `"Cancelled"` (AdminController) |
| **Một model cho mọi việc** | `Product` vừa là hàng bán, vừa là tồn kho, vừa có cân nặng để ship |
| **Mọi cửa vào tự làm lại logic** | `ImportController` copy-paste `OrderService` |

### Anemic Domain Model vs Rich Domain Model

Martin Fowler gọi **Anemic Domain Model** là **anti-pattern**: object trông giống domain model (có `Order`, `Product`…)
nhưng chỉ là "bags of getters and setters", còn logic nằm hết ở service. Bạn trả **toàn bộ chi phí** của domain model
(ORM mapping…) mà không nhận **lợi ích** nào.

```csharp
// ❌ Anemic — Order không tự bảo vệ được mình. Ai cũng gán được Status, Total.
public class Order
{
    public string Status { get; set; } = "New";
    public decimal Total { get; set; }
    public List<OrderItem> Items { get; set; } = new();
}
// ... ở đâu đó trong AdminController:
if (order.Status == "Cancelled") return BadRequest();   // chỗ khác ghi "Canceled" → luật không bao giờ chạy
order.Status = "Shipped";
```

```csharp
// ✅ Rich — luật nằm TRONG Order. Không có cách nào giao một đơn đã huỷ. (Sẽ làm thật ở Lab 08.)
public class Order
{
    public OrderStatus Status { get; private set; }

    public void Ship()
    {
        if (Status == OrderStatus.Cancelled)
            throw new DomainException("A cancelled order cannot be shipped.");
        if (Status != OrderStatus.Paid)
            throw new DomainException("Only paid orders can be shipped.");
        Status = OrderStatus.Shipped;
    }
}
```

| | Anemic + Transaction Script | Rich Domain Model (DDD) |
|---|---|---|
| Luật nghiệp vụ ở đâu | Rải rác trong service/controller | Trong entity/aggregate + domain service |
| Thêm "cửa vào" mới (import, job, admin) | Phải nhớ copy luật → hay quên | Gọi method của domain → luật tự chạy |
| Đọc code có hiểu nghiệp vụ không | Phải đọc mọi service | Đọc `Order` là biết đơn hàng sống chết thế nào |
| Chi phí ban đầu | Thấp | Cao hơn (thiết kế, học) |
| Hợp với | CRUD đơn giản, ít luật | Nghiệp vụ phức tạp, thay đổi thường xuyên |

> **Transaction Script** (Fowler, *PoEAA*) không phải "sai": mỗi use case là một thủ tục. Nó ổn khi luật ít. Nó hỏng
> khi luật nhiều và được chia sẻ giữa nhiều use case — đúng tình trạng của ShopFlow.

### DDD là gì — và không là gì

**Domain-Driven Design** (Eric Evans, sách 2003/2004) là cách tiếp cận phần mềm **đặt domain (nghiệp vụ) vào trung
tâm**: dev và domain expert cùng xây một **mô hình** chung, nói chung một **ngôn ngữ** (Ubiquitous Language), và mô hình
đó **sống trong code**, tiến hoá theo hiểu biết.

DDD có 2 nửa — giáo trình này đi lần lượt:

| Strategic Design (Module 0) | Tactical Design (Module 1–3) |
|---|---|
| Ubiquitous Language, Subdomain, **Bounded Context**, Context Map | Entity, Value Object, **Aggregate**, Domain Service, Domain Event, Repository, Factory |
| Trả lời: *chia hệ thống thế nào? ai sở hữu gì?* | Trả lời: *viết model bên trong một context thế nào?* |

**DDD không phải**: một framework, một kiến trúc thư mục, "dùng Repository + MediatR là DDD", hay microservices.
Tactical pattern mà thiếu strategic (ngôn ngữ chung, ranh giới) thì chỉ là **"DDD-lite"** — code nhiều hơn mà không
giải quyết được vấn đề gốc.

### Khi nào **KHÔNG** nên dùng DDD

Microsoft (eBook .NET Microservices) nói thẳng: chỉ áp DDD cho service **phức tạp, nhiều luật nghiệp vụ**; service
**CRUD** đơn giản (như Catalog của eShop) dùng anemic model là **đủ tốt**.

| Dùng DDD (đầy đủ) | Không cần DDD (hoặc chỉ dùng ít) |
|---|---|
| Luật nhiều, đan xen, hay thay đổi (giá, khuyến mãi, trạng thái đơn) | Form nhập liệu, báo cáo, admin CRUD |
| Là **lợi thế cạnh tranh** của công ty (core domain — Lab 03) | Thứ mua/thuê được (generic: gửi mail, đăng nhập) |
| Có domain expert để nói chuyện | Không ai hiểu nghiệp vụ hơn dev, hoặc dự án ngắn hạn |

ShopFlow: **Ordering, Pricing/Promotion** đáng DDD; trang "Giới thiệu công ty" thì không.

## 🛠️ Giải quyết

Code: [`start/`](start) (app + test project gần trống) · đáp án: [`solution/`](solution).

### Bước 0 — Chuẩn bị môi trường

```powershell
./labs/00-big-ball-of-mud/scripts/check-env.ps1
```

Cần **.NET SDK 10** (repo đã pin bằng `global.json`, test chạy bằng *Microsoft.Testing.Platform*). Docker chỉ cần từ
Lab 16 — nếu dùng Rancher Desktop, chọn runtime **dockerd (moby)**.

### Bước 1 — Chạy app và tái hiện bằng tay

```powershell
cd labs/00-big-ball-of-mud/start/src/ShopFlow.Legacy
dotnet run
```

Mở `ShopFlow.Legacy.http` (VS / Rider / VS Code REST Client) và chạy lần lượt các request. Mỗi lần chạy lại app với DB
mới: xoá `shopflow-legacy.db`.

### Bước 2 — Viết characterization tests

*Characterization test* (Michael Feathers, *Working Effectively with Legacy Code*) **ghi lại hành vi hiện tại**, kể cả
bug, để mọi thay đổi sau này (refactor ở Lab 34) đều bị phát hiện. Test **xanh** nghĩa là "hệ thống vẫn cư xử như cũ".

`LegacyApp` đã có sẵn: khởi động app thật trong bộ nhớ (`WebApplicationFactory<Program>`) với **một file SQLite riêng
cho mỗi test**, nên test không ảnh hưởng nhau.

```csharp
// Correct rule (Warehouse, Ms Hoa): "You cannot sell what is not in stock."
[Fact]
public async Task SF1001_bug1_placing_an_order_larger_than_stock_is_accepted_and_stock_goes_negative()
{
    await using var app = new LegacyApp();

    var order = await app.PlaceOrderAsync(LegacyApp.IPhoneId, quantity: 3);

    order.Status.ShouldBe("New");
    (await app.StockOfAsync(LegacyApp.IPhoneId)).ShouldBe(-2);
}
```

Viết đủ 5 test trong `CharacterizationTests.cs` (danh sách ở comment `TODO Lab 00`). Gợi ý tính tiền bug 2:
`(5.000.000 + 30.000) × 0,9 = 4.527.000` (sai) vs `5.000.000 × 0,9 + 30.000 = 4.530.000` (đúng).

### Bước 3 — Lập rule inventory

Điền `start/docs/rule-inventory.md`: mỗi luật nghiệp vụ → đang nằm ở đâu → lặp/thiếu ở đâu → ai là người nắm luật.
So với [`solution/docs/rule-inventory.md`](solution/docs/rule-inventory.md) (10 luật). Kết luận bạn phải tự rút ra:
**không có chỗ nào "sở hữu" luật về đơn hàng** → mỗi cửa vào tự viết luật → bug.

```powershell
cd labs/00-big-ball-of-mud/solution
dotnet test
```

## 💥 Break & Fix

**Kịch bản "vá nhanh":** thêm kiểm tra tồn kho vào `OrdersController.Create`:

```csharp
foreach (var line in req.Items)
{
    var p = await db.Products.FindAsync(line.ProductId);
    if (p is null || p.Stock < line.Quantity) return BadRequest("Out of stock");
}
```

1. Chạy test: `SF1001_bug1_...` đỏ (vì bug đã được sửa ở cửa web) → bạn **cập nhật test** thành assert hành vi đúng.
2. Nhưng `SF1001_bug1b_marketplace_import_also_oversells` **vẫn xanh** → marketplace vẫn bán quá kho.
3. Và còn một cửa nữa chưa ai test: hai request đặt hàng **cùng lúc** đều qua được bước kiểm tra (check-then-act).

**Bài học:** vá ở controller chỉ chặn **một cửa**. Luật "không bán quá tồn kho" phải có **một nhà duy nhất** mà mọi cửa
đều phải đi qua — đó là lý do của Aggregate (Lab 08), Domain Service (Lab 10) và concurrency (Lab 18). Hoàn tác bản vá
sau khi thử (solution giữ nguyên hành vi legacy để Lab 34 dùng).

## 🔭 Quan sát

- `appsettings.json` → đổi `Microsoft.EntityFrameworkCore.Database.Command` thành `Information` để xem SQL: bạn sẽ thấy
  `UPDATE Products SET Stock = -2` mà không có ràng buộc nào chặn.
- `GET /api/products` sau mỗi bước để thấy tồn kho thay đổi.
- Đếm số chỗ gán `order.Status = "..."`: `grep -rn "Status =" start/src` → 4 chỗ, 3 file. Mỗi chỗ là một "nguồn sự thật".

## ✅ Kiểm chứng

- [ ] `dotnet test` trong `start/` xanh với **ít nhất 5** characterization test của bạn.
- [ ] Mỗi test có comment phát biểu **luật đúng** bằng ngôn ngữ nghiệp vụ.
- [ ] `rule-inventory.md` có ≥ 8 luật, chỉ ra luật nào **không có nhà**, luật nào **có nhiều phiên bản**.
- [ ] Giải thích được cho Tuấn (bằng 3 câu): vì sao code này cứ sinh bug, và DDD giúp gì.

## 🎤 Góc phỏng vấn

<details><summary>1. Anemic Domain Model là gì? Có phải lúc nào cũng xấu?</summary>

Entity chỉ có dữ liệu (getter/setter), logic nằm ở service. Fowler gọi là anti-pattern vì trả chi phí của domain model
mà không có lợi ích. Nhưng với service CRUD đơn giản (Microsoft dẫn ví dụ Catalog của eShop) thì anemic là đủ — vấn đề
chỉ xuất hiện khi luật nghiệp vụ nhiều và dùng chung giữa nhiều use case.
</details>

<details><summary>2. Khi nào bạn KHÔNG dùng DDD?</summary>

Khi domain đơn giản (CRUD, báo cáo), khi phần đó là generic (mua/thuê được), khi không có domain expert, hoặc dự án
ngắn hạn. DDD tốn chi phí học + thiết kế; chỉ đáng khi độ phức tạp nghiệp vụ là rủi ro chính. Có thể dùng DDD cho core
domain và CRUD cho phần còn lại trong cùng hệ thống.
</details>

<details><summary>3. Transaction Script khác Domain Model thế nào?</summary>

Transaction Script: mỗi use case là một thủ tục thao tác trên dữ liệu. Domain Model: object vừa có dữ liệu vừa có hành
vi, luật nằm cùng dữ liệu nó bảo vệ. Script đơn giản lúc đầu nhưng luật bị lặp khi nhiều use case chia sẻ; Domain Model
tốn công lúc đầu nhưng luật có một nơi duy nhất.
</details>

<details><summary>4. Strategic design và tactical design khác nhau thế nào? Cái nào quan trọng hơn?</summary>

Strategic: chia hệ thống (Bounded Context, Context Map, Ubiquitous Language, subdomain). Tactical: building block bên
trong một context (Entity, VO, Aggregate…). Strategic quan trọng hơn: tactical tốt trong ranh giới sai vẫn thất bại;
chỉ dùng tactical là "DDD-lite".
</details>

<details><summary>5. Characterization test là gì, vì sao viết trước khi refactor?</summary>

Test ghi lại hành vi hiện tại (kể cả bug) của code legacy. Nó là lưới an toàn: refactor mà làm đổi hành vi thì test đỏ.
Khi muốn sửa bug có chủ đích, ta cập nhật test đó thành hành vi đúng — thay đổi có kiểm soát.
</details>

**Mẫu kể chuyện STAR:**
> **S:** App bán hàng có bug lặp lại (bán quá tồn kho, sai tổng tiền). **T:** Tìm nguyên nhân gốc trước khi quyết định
> refactor. **A:** Viết characterization tests tái hiện bug qua mọi endpoint, lập bảng kiểm kê luật nghiệp vụ và phát
> hiện luật nằm rải rác ở 4 file, có luật không nằm ở đâu cả. **R:** Thuyết phục team chuyển luật về một domain model
> giàu hành vi cho phần Ordering; bug loại này giảm hẳn và test bảo vệ quá trình refactor.

## 📚 Đọc thêm

- ⭐ [Domain Driven Design — Martin Fowler](https://martinfowler.com/bliki/DomainDrivenDesign.html) — DDD là gì trong 1 trang, nguồn gốc từ sách Evans, khi nào hợp (domain phức tạp).
- ⭐ [Anemic Domain Model — Martin Fowler](https://martinfowler.com/bliki/AnemicDomainModel.html) — vì sao "túi getter/setter" là anti-pattern; quan hệ với Service Layer.
- ⭐ [Designing a DDD-oriented microservice — Microsoft](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/ddd-oriented-microservice) — khi nào áp DDD, 3 layer và hướng phụ thuộc.
- [Design a microservice domain model — Microsoft](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-domain-model) — mục "Rich domain model versus anemic domain model".
- [DDD Reference — Eric Evans](https://www.domainlanguage.com/ddd/reference/) — tóm tắt mọi pattern (PDF miễn phí, giữ để tra cứu suốt giáo trình).

## 🧯 Lỗi thường gặp

| Lỗi / hiểu lầm | Nguyên nhân | Cách sửa |
|---|---|---|
| `Testing with VSTest target is no longer supported…` | .NET 10 SDK + xUnit v3 cần runner mới | `global.json` ở gốc repo đã có `"test": { "runner": "Microsoft.Testing.Platform" }` — chạy lệnh từ trong repo |
| Test lần 2 ra số khác lần 1 | Dùng chung file DB | Mỗi test tạo `new LegacyApp()` (file SQLite riêng) |
| `dotnet run` báo cổng 5080 bận | App cũ còn chạy | Tắt terminal cũ hoặc đổi `launchSettings.json` |
| "Vậy DDD = thêm Repository + Service" | Nhầm tactical pattern với DDD | DDD bắt đầu từ ngôn ngữ và ranh giới (Lab 01–04) |
| Sửa bug luôn trong lab này | Lab 00 chỉ **chẩn đoán** | Giữ hành vi legacy; app này được "strangle" ở Lab 34 |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) sau khi học xong lab và đọc các link 📚 — 30 câu, đạt **≥ 25/30**.
