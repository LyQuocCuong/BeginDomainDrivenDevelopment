# Lab 23 — Specification & Composite: "Điều kiện khuyến mãi: đơn > 500k VÀ (khách VIP HOẶC mua lần đầu)"

> Module 3 · ~3 giờ · Yêu cầu: Lab 22 · Jira: `TECH-199`

## 🎫 Ticket

> **SF-2301** · Người báo: **Mai (Marketing)** · Ưu tiên: **High**
>
> "Chiến dịch **WELCOME-VIP** chạy từ tuần sau: giảm **10%** cho đơn **trên 500.000 đ**, nếu khách là **VIP** (Gold trở lên)
> **hoặc** đây là **lần mua đầu tiên** (chưa có đơn nào đã thanh toán). Trước khi gửi email thông báo, team em cần biết
> **có bao nhiêu khách** thuộc nhóm này. Sau Tết còn vài chương trình nữa, điều kiện cũng kiểu AND/OR như vậy."

> **Bình luận của Tuấn (Tech Lead):** "Đừng viết luật này hai lần: một lần bằng `if` lúc checkout, một lần bằng SQL cho màn đếm
> khách. Hai bản sẽ lệch nhau ngay lần sửa đầu tiên."

**Nhiệm vụ:**
- Viết building block **`Specification<T>`** dựa trên `Expression<Func<T,bool>>`, có **Composite** `And` / `Or` / `Not`.
- Luật của Mai = cây spec nhỏ: `SubtotalOver(500k) AND (IsVipMember OR IsFirstTimeBuyer)`.
- **Validation**: `PricingService` hỏi spec "đơn này có được giảm không?" (trong RAM).
- **Selection**: `GET /api/v1/promotions/WELCOME-VIP/audience` đếm khách bằng **cùng spec**, chạy thành SQL `WHERE` trên PostgreSQL.

`start/` có **34 test đỏ** (trong đó 3 test integration cần Docker).

## 🔍 Vì sao vấn đề này xảy ra

### Luật nghiệp vụ bị rải và bị nhân bản

Nếu không có chỗ để đặt luật, nó sẽ mọc ở nơi đầu tiên cần nó:

```csharp
// PricingService — lúc checkout
if (subtotal > Money.Vnd(500_000m) && (customer.Tier >= MembershipTier.Gold || customer.PaidOrders == 0)) { … }

// Màn hình Marketing — đếm khách
db.Customers.Count(c => c.Tier == "Gold" || c.Tier == "Platinum" || c.PaidOrders == 0);
```

Hai bản đã khác nhau ngay từ đầu: bản SQL hard-code danh sách hạng, bản C# so sánh thứ hạng. Thêm hạng "Diamond" thì chỉ một bản
được sửa. Marketing gửi email cho nhóm A, còn checkout lại giảm giá cho nhóm B. Không test nào bắt được, vì mỗi bản đều "đúng"
theo cách của nó.

### Specification: tách "điều kiện" ra khỏi "đối tượng được kiểm tra"

Evans & Fowler định nghĩa ý tưởng chính của Specification là **tách mô tả "khớp thế nào" khỏi đối tượng được đem ra so**. Một
spec có một câu hỏi duy nhất: `IsSatisfiedBy(candidate)`. Theo bài báo gốc, nó dùng cho 3 việc:

| Việc | Câu hỏi | Trong lab |
|---|---|---|
| **Validation** | Đối tượng này có đạt không? | `PromotionCatalog.WelcomeVip.AppliesTo(candidate)` lúc checkout |
| **Selection** | Trong một tập, những đối tượng nào đạt? | Đếm khách bằng SQL qua `ICustomerReadModel.CountAsync(spec)` |
| **Building to order** | Cần dựng một đối tượng thoả điều kiện | Không làm ở lab này (ví dụ của bài báo: lập lộ trình vận chuyển theo ràng buộc) |

### Composite: luật lớn = cây của luật nhỏ

```mermaid
flowchart TD
    AND["AND"] --> S["SubtotalOver(500.000 VND)"]
    AND --> OR["OR"]
    OR --> V["IsVipMember"]
    OR --> F["IsFirstTimeBuyer"]
    V --> OR2["OR (dựng tự động)"]
    OR2 --> G["HasTier(Gold)"]
    OR2 --> P["HasTier(Platinum)"]
```

- **Leaf** (lá): `HasTier`, `IsFirstTimeBuyer`, `SubtotalOver`. Mỗi lá là một câu trong Ubiquitous Language, test riêng được.
- **Composite** (nút ghép): `AndSpecification`, `OrSpecification`, `NotSpecification`. Chúng chỉ biết con của mình là
  `Specification<T>`, không biết lớp cụ thể. Đây đúng là cấu trúc Component / Leaf / Container của Composite pattern.
- `Description` của cây đọc giống hệt ticket: `(subtotal over 500,000 VND AND (VIP member OR first-time buyer))`. API trả chuỗi
  này cho Marketing, test so sánh với nó.

### `Expression` hay `Func`? Đây là điểm mấu chốt

| | `Func<Customer, bool>` | `Expression<Func<Customer, bool>>` |
|---|---|---|
| Là gì | Code đã biên dịch, chỉ **chạy** được | **Dữ liệu** mô tả code: một cây node đọc được |
| Trong RAM | ✅ | ✅ sau khi `Compile()` (lab cache delegate) |
| EF Core dịch sang SQL | ❌ Không đọc được bên trong | ✅ đọc cây → `WHERE "Tier" = @tier OR …` |
| Ghép `And`/`Or` | Dễ: `x => a(x) && b(x)` | Phải ghép **cây**: thay parameter (`ReplaceParameter`) |

Vì muốn **một** luật chạy ở cả hai nơi, `Specification<T>` khai báo `ToExpression()` là trừu tượng, còn `IsSatisfiedBy` chỉ là
"compile cái expression đó rồi gọi".

## 🛠️ Giải quyết

### Bước 1: `Specification<T>` (`src/ShopFlow.Domain/Common/Specification.cs`)

```csharp
public abstract class Specification<T>
{
    public abstract Expression<Func<T, bool>> ToExpression();
    public abstract string Description { get; }
    public bool IsSatisfiedBy(T candidate) => (_compiled ??= ToExpression().Compile())(candidate);

    public Specification<T> And(Specification<T> other) => new AndSpecification<T>(this, other);
    public Specification<T> Or(Specification<T> other) => new OrSpecification<T>(this, other);
    public Specification<T> Not() => new NotSpecification<T>(this);
    // + toán tử &, |, !  · For<TOuter>(part) · Where(description, rule) cho luật tạm (test)
}
```

Phần khó nhất là **ghép hai cây thành một lambda có đúng một parameter**:

```csharp
var l = left.ToExpression();               // c => c.Tier == Gold
var r = right.ToExpression();              // x => x.PaidOrders == 0   (parameter KHÁC)
var x = l.Parameters[0];
var rightBody = new ReplaceParameter(r.Parameters[0], x).Visit(r.Body);   // c.PaidOrders == 0
return Expression.Lambda<Func<T, bool>>(Expression.OrElse(l.Body, rightBody), x);
```

Nếu chỉ viết `Expression.OrElse(l.Body, r.Body)`, cây sẽ chứa **hai** parameter khác nhau. Compile sẽ lỗi
`variable 'x' … referenced from scope '', but it is not defined`, còn EF Core thì không dịch được. Dùng `Expression.Invoke(r, x)`
thì compile được, nhưng cây không còn "sạch" cho SQL translator. `SpecificationTests` kiểm tra cả hai điều: cây chỉ có một
parameter và không có `Invoke`.

`For<TOuter>(part)` dùng cùng kỹ thuật để **tái sử dụng spec của một phần**: `Specification<Customer>` thành
`Specification<PromotionCandidate>` qua `candidate => candidate.Customer`.

### Bước 2: các spec về khách (`Domain/Customers/CustomerSpecifications.cs`)

```csharp
public sealed class HasTier(MembershipTier tier) : Specification<Customer>
{
    public override Expression<Func<Customer, bool>> ToExpression() => customer => customer.Tier == tier;
}

public sealed class IsVipMember : Specification<Customer>   // Gold trở lên
{
    public override Expression<Func<Customer, bool>> ToExpression() =>
        MembershipTier.All
            .Where(tier => tier >= LowestVipTier)                      // >= chạy ở C#, trên danh sách hạng
            .Select(Specification<Customer> (tier) => new HasTier(tier))
            .Aggregate((vip, next) => vip.Or(next))                    // Gold OR Platinum: một composite
            .ToExpression();
}

public sealed class IsFirstTimeBuyer : Specification<Customer>
{
    public override Expression<Func<Customer, bool>> ToExpression() => customer => customer.PaidOrders == 0;
}
```

Để có "mua lần đầu", `Customer` cần biết lịch sử mua. `EarnPointsFor` đổi thành `RecordPaidOrder(amountPaid)`: tăng `PaidOrders`
và cộng điểm. Migration `AddCustomerPaidOrders` thêm cột `integer NOT NULL DEFAULT 0`.

**Vì sao `IsVipMember` không viết `customer => customer.Tier >= MembershipTier.Gold`?** Xem 💥 kịch bản 2: nó đúng trong RAM
nhưng sai trong SQL, và không ném lỗi nào cả.

### Bước 3: `Promotion` (`Domain/Ordering/Promotions/Promotion.cs`)

```csharp
public sealed record PromotionCandidate(Customer Customer, Money Subtotal);

public sealed class Promotion
{
    public Specification<Customer> Audience { get; }                 // chỉ về khách → chạy được bằng SQL
    public Specification<PromotionCandidate> Eligibility { get; }    // = SubtotalOver(X) AND Audience.For(c => c.Customer)
    public bool AppliesTo(PromotionCandidate candidate) => Eligibility.IsSatisfiedBy(candidate);
}

public static class PromotionCatalog
{
    public static readonly Promotion WelcomeVip =
        new("WELCOME-VIP", 10m, Money.Vnd(500_000m), new IsVipMember().Or(new IsFirstTimeBuyer()));
}
```

`Audience` được tách khỏi `Eligibility` có chủ đích: tổng tiền đơn chỉ tồn tại lúc checkout, nên không thể đếm bằng SQL. Phần về
khách thì đếm được. **Cùng một object** `Audience` nằm trong cả hai luật.

### Bước 4: Validation trong `PricingService`

```csharp
var candidate = new PromotionCandidate(customer, subtotal);
foreach (var promotion in promotions ?? [])
{
    if (!promotion.AppliesTo(candidate)) continue;
    var promotionDiscount = subtotal * (promotion.PercentOff / 100m);
    if (promotionDiscount > discount) (discount, reason) = (promotionDiscount, promotion.Label);
}
```

`PricingService` **không biết luật nói gì**, nó chỉ biết hỏi. Luật vẫn là "giảm giá không cộng dồn": khách nhận mức tốt nhất trong
giảm giá hạng, coupon và khuyến mãi (Lab 24 sẽ cho cộng dồn có trần). Vì luật cần lịch sử mua, `Quote` và `Order.Place` giờ
nhận **`Customer`** thay vì chỉ `MembershipTier`. Order chỉ *đọc* Customer qua domain service, hai aggregate vẫn được lưu riêng.
Handler `CheckoutCart` / `PlaceOrder` truyền `PromotionCatalog.Running`.

> **Hệ quả thấy được:** 5 test cũ đổi số tiền (5.000.000 → 4.500.000, điểm thưởng 500 → 450), vì khách trong test là khách mới,
> nay được WELCOME-VIP. Đây là một tính năng mới làm đổi tổng tiền, và test chỉ ra đúng những chỗ bị ảnh hưởng.

### Bước 5: Selection bằng SQL (read side)

Theo Lab 17, query không đi qua repository, nên lab thêm port read side `ICustomerReadModel` (Application):

```csharp
// Infrastructure — EfCustomerReadModel
public Task<int> CountAsync(Specification<Customer> specification, CancellationToken ct = default) =>
    db.Customers.AsNoTracking().CountAsync(specification.ToExpression(), ct);
```

SQL thật được PostgreSQL nhận (Npgsql, đã rút gọn):

```sql
SELECT count(*)::int FROM "Customers" AS c
WHERE c."Tier" = @tier OR c."Tier" = @tier1 OR c."PaidOrders" = 0    -- @tier='Gold', @tier1='Platinum'
```

Bản in-memory (`InMemoryCustomerReadModel`) dùng `IsSatisfiedBy` trên cùng spec. Use case `GetPromotionAudienceQuery` trả về
`{ code, rule, customers }`:

```http
GET /api/v1/promotions/welcome-vip/audience
→ 200 { "code": "WELCOME-VIP", "rule": "(VIP member OR first-time buyer)", "customers": 2 }
```

```powershell
dotnet test   # solution: 415 xanh (31 test integration cần Docker)
```

## ⚖️ So sánh phương án

| | (1) `if` rải rác | (2) Spec bằng `Func` | (3) Spec bằng `Expression` + Composite ✅ | (4) Rules engine / luật trong DB |
|---|---|---|---|---|
| Luật nằm ở | Mỗi chỗ cần nó, viết lại | Một class | Một class, ghép thành cây | Dữ liệu (JSON, bảng) |
| Dùng cho SQL | Viết lại bằng LINQ | ❌ kéo cả bảng về RAM | ✅ EF dịch thành `WHERE` | Tuỳ engine, thường không |
| Test | Phải test từng chỗ | Từng spec | Từng lá + bảng quyết định cho cây | Test dữ liệu cấu hình, khó |
| Đọc như ticket | ❌ | Một phần | ✅ `Description` của cây | ✅ nếu có UI |
| Marketing tự đổi luật | ❌ | ❌ | ❌ (cần deploy) | ✅ |
| Rủi ro | Lệch giữa các bản | Chậm âm thầm khi dữ liệu lớn | Expression dịch được nhưng **dịch sai** (💥 kịch bản 2) | Độ phức tạp, debug khó |

Bài của Evans & Fowler gọi đúng ba cách cài đặt: **Hard Coded** (một class một luật, như một Strategy), **Parameterized** (một
class nhiều tham số, ví dụ `HasTier(tier)`, `SubtotalOver(x)`) và **Composite** (lá + nút and/or/not, giống một Interpreter). Lab
dùng cả ba: lá parameterized, `IsFirstTimeBuyer` hard coded, ghép bằng composite.

**Khi nào chọn cách nào:**
- **`if` thường** khi luật chỉ dùng **một chỗ**, ít đổi, không cần chạy bằng SQL. Đừng dựng Specification cho
  `order.Lines.Count == 0`.
- **Spec bằng `Func`** khi chỉ có validation trong RAM (ví dụ kiểm tra một đối tượng nhỏ đã load), không bao giờ cần query.
- **Spec bằng `Expression` + Composite** khi **cùng luật** phải chạy ở cả checkout lẫn query, hoặc luật là tổ hợp AND/OR của
  những luật đặt tên được. Đó là trường hợp của SF-2301.
- **Rules engine / luật lưu trong DB** khi người không lập trình phải đổi luật thường xuyên, không cần deploy. Đổi lại là phải
  có UI, versioning và test dữ liệu. Lab 36 (capstone) quay lại câu hỏi này.

**Specification tổng quát có phải anti-pattern?** Khorikov cảnh báo hai điều. Thứ nhất, đừng để một `Expression` "trần" nằm trong
biến. Thứ hai, `GenericSpecification<T>` bọc một expression tuỳ ý là "bad practice", vì nó không chứa tri thức nào. Lab giữ đúng
tinh thần đó: mọi luật nghiệp vụ là một **class có tên** (`IsVipMember`…). `Specification<T>.Where(...)` chỉ để test hoặc lọc
tạm, như comment trong code ghi.

## 💥 Break & Fix

**Kịch bản 1: spec bằng `Func` (đúng số, sai cách).** Trong `EfCustomerReadModel`, đổi dòng đếm thành:

```csharp
Task.FromResult(db.Customers.AsNoTracking().Count(specification.IsSatisfiedBy));
```

Code vẫn compile, vì `IsSatisfiedBy` là method group, chuyển được sang `Func<Customer,bool>`. Trình biên dịch chọn
**`Enumerable.Count`** thay cho `Queryable.Count`, và **kết quả vẫn đúng** (3). Chỉ có test SQL bắt được:

```
sql should contain "count(*)" but was actually
"SELECT c."Id", c."Email", c."LoyaltyPoints", c."Name", c."PaidOrders", c."Tier" FROM "Customers" AS..."
```

EF tải **toàn bộ bảng khách** về RAM để đếm. Với 2 triệu khách, màn hình Marketing sẽ treo và kéo theo cả DB. Lưu ý thêm: EF Core
chỉ ném lỗi khi gặp *expression* không dịch được. Với `Func` nó không có gì để dịch, nên cũng không có lỗi nào. **Fix:** truyền
`specification.ToExpression()` vào `CountAsync`.

**Kịch bản 2: expression dịch được nhưng dịch sai.** Trong `IsVipMember`, thay phần composite bằng một dòng "gọn hơn":

```csharp
public override Expression<Func<Customer, bool>> ToExpression() => customer => customer.Tier >= LowestVipTier;
```

- Mọi test trong RAM vẫn xanh, vì smart enum so sánh theo `Value` (Regular 0 < … < Platinum 3).
- Nhưng cột `Tier` lưu **tên** (Lab 22). EF Core sinh `WHERE c."Tier" >= 'Gold'`, và PostgreSQL so sánh chuỗi theo **thứ tự chữ
  cái**: `Regular` và `Silver` đều đứng sau `Gold`. Kết quả `A_vip_member_is_gold_or_above_in_SQL_too` là
  `should be 2 but was 5`. **Không có exception nào**, chỉ có danh sách khách sai.
- Test nhanh `A_customer_rule_never_orders_tiers_because_SQL_would_compare_their_names` (Domain.Tests, không cần Docker) bắt
  được lỗi này sớm hơn, bằng cách đọc cây expression.

**Fix:** giữ phép so sánh thứ hạng **ở C#**, trên danh sách `MembershipTier.All`, rồi chỉ đưa các phép `==` vào cây. Bài học: đọc
SQL mà EF sinh ra (`ToQueryString()`, log, `SqlRecorder`) với mọi spec dùng cho query.

## 🔭 Quan sát

- `WelcomeVipPromotionTests.The_decision_table_of_the_ticket`: 8 dòng thoả thuận với Mai, gồm cả biên **đúng 500.000 đ** (không
  được giảm) và khách Silver.
- `SpecificationTests.A_composite_is_one_lambda_with_one_parameter_and_no_invoke` kiểm tra **hình dạng** của cây, không chỉ kết
  quả.
- `CustomerReadModelTests` ghi lại SQL bằng `SqlRecorder`, nay ghi cả lệnh **đồng bộ**. Nhờ vậy Break & Fix 1 hiện ra câu
  `SELECT` không có `WHERE`.
- `Description` của spec xuất hiện trong response API và trong test. Đó là Ubiquitous Language chạy được.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ (bật Rancher Desktop cho 31 test integration).
- [ ] `IsSatisfiedBy` và SQL dùng **cùng một** object spec (`PromotionCatalog.WelcomeVip.Audience`).
- [ ] Giải thích được vì sao ghép expression phải thay parameter.
- [ ] Đọc được SQL của `GET /api/v1/promotions/welcome-vip/audience` khi chạy API với PostgreSQL.

## 🎤 Góc phỏng vấn

<details><summary>1. Specification pattern là gì, giải quyết vấn đề gì?</summary>

Đó là một object đóng gói một luật nghiệp vụ dạng "candidate có thoả không" (`IsSatisfiedBy`). Nó tách luật ra khỏi entity và khỏi
nơi dùng luật. Có ba công dụng theo Evans & Fowler: validation, selection (query) và building to order. Lợi ích: luật có tên trong
UL, test riêng được, ghép được bằng And/Or/Not, và dùng lại giữa validation trong RAM với query DB.
</details>

<details><summary>2. Vì sao dùng Expression thay vì Func?</summary>

ORM như EF Core cần đọc **cây** để dịch sang SQL, còn `Func` là code đã biên dịch, không đọc được. Truyền `Func` cho `IQueryable`
sẽ âm thầm chuyển sang LINQ to Objects và tải hết bảng về. Expression thì compile được thành delegate để dùng trong RAM, và lab
cache delegate đó.
</details>

<details><summary>3. Ghép hai Expression bằng And thế nào? Có bẫy gì?</summary>

Hai lambda có hai parameter khác nhau. Phải dùng một `ExpressionVisitor` thay parameter bên phải bằng parameter bên trái, rồi
`Expression.AndAlso(leftBody, rightBody)` thành một lambda một parameter. Nếu bỏ qua bước này thì compile lỗi "variable not
defined". Dùng `Invoke` thì một số provider không dịch được.
</details>

<details><summary>4. Specification có nhược điểm gì?</summary>

- Expression dịch được chưa chắc dịch đúng, ví dụ so sánh thứ tự trên cột đã qua value converter.
- Không phải mọi thứ dịch được: method tự viết, logic phức tạp.
- Dễ bị lạm dụng thành "generic specification" không có tri thức.
- Với luật một chỗ dùng thì là over-engineering.
- Luật cần dữ liệu ngoài candidate (tổng tiền đơn chưa lưu) không chạy được bằng SQL, nên phải tách phần chạy được, như `Audience`
  trong lab.
</details>

<details><summary>5. Specification và Repository liên quan thế nào?</summary>

Repository (hoặc read model) nhận spec: `Count(spec)`, `List(spec)`. Caller nói **cái gì** bằng ngôn ngữ domain, còn adapter quyết
định **làm thế nào** (SQL, in-memory). Cách này tránh mọc thêm `GetGoldOrNewCustomers()`, `GetGoldCustomersWithoutOrders()`…
Khorikov khuyên không trả `IQueryable` từ repository: spec là cách mở rộng query mà không lộ ORM.
</details>

**Mẫu STAR:**
> **S:** Marketing cần điều kiện khuyến mãi AND/OR, vừa áp lúc checkout vừa đếm khách trước chiến dịch. Bản đầu có hai luật viết
> riêng và đã lệch nhau. **T:** Một luật duy nhất, chạy cả RAM lẫn SQL. **A:** `Specification<T>` trên Expression, Composite
> And/Or/Not, lá đặt tên theo UL. Phần "khách" (`Audience`) tách riêng để chạy bằng SQL. Có bảng quyết định 8 dòng và test kiểm
> tra SQL sinh ra. **R:** Thêm chương trình mới chỉ là ghép lá có sẵn. Bắt được một bug "dịch đúng cú pháp, sai nghĩa"
> (`"Tier" >= 'Gold'`) trước khi lên production.

## 📚 Đọc thêm

- ⭐ [Specifications — Eric Evans & Martin Fowler (PDF)](https://martinfowler.com/apsupp/spec.pdf) — bài gốc: 3 công dụng, 3 cách
  cài đặt (hard coded / parameterized / composite), Subsumption, Partially Satisfied Specification.
- ⭐ [Specification pattern: C# implementation — Vladimir Khorikov](https://enterprisecraftsmanship.com/posts/specification-pattern-c-implementation/)
  — `ToExpression()` + `IsSatisfiedBy`, vì sao generic specification là bad practice, không trả `IQueryable` từ repository.
- [Composite — Refactoring.Guru](https://refactoring.guru/design-patterns/composite) — Component / Leaf / Container, khi nào
  một cấu trúc cây là hợp lý.
- [Client vs. Server Evaluation — EF Core (Microsoft Learn)](https://learn.microsoft.com/en-us/ef/core/querying/client-eval) —
  khi nào EF ném lỗi vì không dịch được, khi nào được phép đánh giá ở client (projection cuối).

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| `InvalidOperationException: variable 'x' of type 'Customer' referenced from scope '', but it is not defined` | Ghép hai body mà không thay parameter | `ReplaceParameter` (xem `Combine.Binary`) |
| `The LINQ expression … could not be translated` | Spec gọi method C# tự viết, hoặc toán tử EF không biết | Chỉ dùng cột so với giá trị trong spec dùng cho query; phần còn lại tính trước ở C# |
| Đếm đúng nhưng chậm, RAM tăng | Truyền `IsSatisfiedBy` (Func) vào LINQ trên `DbSet` | Truyền `ToExpression()`; kiểm SQL bằng `ToQueryString()` |
| Kết quả SQL khác kết quả trong RAM | So sánh thứ tự (`>=`) trên cột có value converter (lưu tên) | So sánh bằng `==` với danh sách giá trị tính sẵn |
| `CS0118: 'SubtotalOver' is a property but is used like a type` | Property trùng tên class spec | Đổi tên property (`Threshold`) |
| Promotion áp cho đơn đúng 500.000 đ | Dùng `>=` thay vì `>` ("trên 500k") | Bảng quyết định có dòng biên; hỏi lại PO |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md): 30 câu, đạt **≥ 25/30**.
