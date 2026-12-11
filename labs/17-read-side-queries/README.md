# Lab 17 — Read side: "Màn hình danh sách đơn chậm vì load cả aggregate"

> Module 2 · ~3 giờ · Yêu cầu: Lab 16, Docker đang chạy · Jira: `TECH-193`

## 🎫 Ticket

> **SF-1302** · Người báo: **Team CSKH (back-office)** · Ưu tiên: **High**
>
> "Màn hình 'Đơn của khách' mở 8 giây với khách sỉ có 3.000 đơn. Nghe nói mỗi dòng lại gọi DB một lần. Cần: lọc theo khách
> và trạng thái, **phân trang**, mới nhất lên đầu. Và đừng để ai gọi `pageSize=100000` làm sập DB."

**Nhiệm vụ:** `GET /orders?customerId=&status=&page=&pageSize=` qua `ListOrdersQuery` và **read model** `IOrderReadModel`.
Mỗi trang đúng **2 câu SQL**, không đọc cột `Lines`, không track entity. 10 test đỏ phải xanh.

## 🔍 Vì sao vấn đề này xảy ra

### Ghi và đọc có nhu cầu khác nhau (CQRS read side)

| | Write side (Lab 08–16) | Read side (Lab 17) |
|---|---|---|
| Mục đích | **Đổi** state, bảo vệ invariant | **Hiển thị** dữ liệu |
| Cần gì | **Cả** aggregate (để kiểm luật) | Đúng các cột màn hình cần |
| Đi qua | Repository → aggregate → Unit of Work | Read model → projection → DTO |
| Tracking | Có (để `SaveChanges` biết đổi gì) | **Không** (`AsNoTracking`) |
| Ranh giới aggregate | Tuân thủ chặt | Được phép bỏ qua (join nhiều bảng/aggregate) |

Lab 14 đã tách command và query **ở tầng code** nhưng `GetOrderByIdHandler` vẫn đọc qua `IOrderRepository`. Với **một** đơn thì
chấp nhận được. Với **danh sách** thì làm vậy là thảm hoạ:

```
Cách "tái sử dụng" (N+1):                  Read model (Lab 17):
SELECT COUNT(*) …                          SELECT COUNT(*) …
SELECT "Id" … LIMIT 20                     SELECT "Id","Status",…,"SubtotalAmount",… LIMIT 20
SELECT * FROM "Orders" WHERE "Id"=… ×20    (hết)
→ 22 round trip, đọc cả jsonb Lines,        → 2 round trip, chỉ cột cần, không tracking
  20 aggregate bị track
```

### Read model là một **port** của Application

`IOrderReadModel` ở Application (không ở Domain): nó nói bằng DTO, không bằng khái niệm domain. Infrastructure cài bằng EF
(`EfOrderReadModel`) hoặc in-memory. Sau này (Module 5) có thể đổi sang bảng/projection riêng mà handler không đổi.
Test `Query_handlers_never_use_repositories` giữ luật: **query handler không inject repository**.

### Phân trang an toàn

- **Sắp xếp phải duy nhất & ổn định**: DB không đảm bảo thứ tự nếu không `ORDER BY`. Ta sắp theo `Id` (Guid v7, tăng theo thời
  gian). Hai đơn trong **cùng mili-giây** có thể đứng theo thứ tự bất kỳ — nhưng **luôn cùng thứ tự đó**, nên đi qua các trang
  không trùng, không sót (test `Walking_the_pages_returns_every_order_exactly_once`).
- **Giới hạn `pageSize`** (≤ 100) trong validator — lỗi đầu vào → 400 trước khi chạm DB.
- `Skip/Take` (offset) đơn giản, cho nhảy trang; nhưng trang càng sâu DB càng phải bỏ qua nhiều dòng. **Keyset** (`WHERE Id < lastId`)
  nhanh hơn với "xem thêm", nhưng không nhảy trang được. ShopFlow back-office cần số trang → offset.

### Value object và LINQ

EF **không dịch** được `o.Id.Value` (thành viên của property có value converter) sang SQL. Cách làm: chọn `o.Id` (EF đọc cột và
chạy converter), rồi **unwrap trong bộ nhớ** sau `ToListAsync`. Thành viên của **complex type** (`o.Price!.Subtotal.Amount`)
thì dịch được, vì mỗi cái là một cột thật.

## 🛠️ Giải quyết

```powershell
cd labs/17-read-side-queries/start
dotnet test   # 10 đỏ — TODO ở Persistence/EfCore/EfOrderReadModel.cs và Ordering/ListOrders.cs
```

### Bước 1 — Validator `ListOrdersQueryValidator`

```csharp
RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
RuleFor(q => q.PageSize).InclusiveBetween(1, ListOrdersQuery.MaxPageSize);
RuleFor(q => q.Status)
    .Must(s => s is null || Enum.TryParse<OrderStatus>(s, ignoreCase: true, out _))
    .WithMessage($"Status must be one of: {string.Join(", ", Enum.GetNames<OrderStatus>())}.");
```

`ListOrdersQuery` trả `Result<PagedResult<…>>` (không phải DTO trần) để `ValidationBehavior` trả được lỗi thay vì ném exception.

### Bước 2 — `EfOrderReadModel.ListAsync`

```csharp
var orders = db.Orders.AsNoTracking();
if (customerId is { } customer) { var id = new CustomerId(customer); orders = orders.Where(o => o.CustomerId == id); }
if (status is { } wanted) orders = orders.Where(o => o.Status == wanted);

var total = await orders.CountAsync(ct);                                  // SQL 1

var rows = await orders.OrderByDescending(o => o.Id)
    .Skip((page - 1) * pageSize).Take(pageSize)
    .Select(o => new { o.Id, o.CustomerId, o.CustomerEmail, o.Status, o.Currency,
        Subtotal = (decimal?)o.Price!.Subtotal.Amount,
        Discount = (decimal?)o.Price!.Discount.Amount,
        ShippingFee = (decimal?)o.Price!.ShippingFee.Amount })
    .ToListAsync(ct);                                                      // SQL 2

var items = rows.Select(r => new OrderSummaryDto(r.Id.Value, r.CustomerId.Value, r.CustomerEmail.Value,
    r.Status.ToString(), (r.Subtotal ?? 0m) - (r.Discount ?? 0m) + (r.ShippingFee ?? 0m), r.Currency.Code)).ToList();
```

`(decimal?)` vì đơn nháp không có báo giá → cột NULL.

### Bước 3 — Đọc phần còn lại

- `GetOrderByIdHandler` giờ dùng `IOrderReadModel.GetByIdAsync`: màn chi tiết cần **cả** đơn, nên đọc cả dòng là đúng hình dạng —
  nhưng vẫn `AsNoTracking`.
- `InMemoryOrderReadModel` cho unit test; `AddInfrastructure` đăng ký read model theo adapter.
- `SqlRecorder` (test): một `DbCommandInterceptor` ghi lại mọi câu SQL — cách đo "màn này tốn bao nhiêu round trip".

```powershell
dotnet test   # solution: 252 test xanh
```

## 💥 Break & Fix

1. "Đừng viết code mới, tái sử dụng repository": `ListAsync` lấy trang id, rồi `foreach` gọi `EfOrderRepository.GetAsync` và map.
2. `dotnet test` → **3 test đỏ**:
   - `A_page_costs_two_SQL_commands_whatever_its_size`: 22 câu SQL thay vì 2 (**N+1**);
   - `The_list_reads_only_the_columns_it_shows`: SQL đọc cột jsonb `"Lines"`;
   - `Reading_tracks_nothing`: 20 aggregate bị change tracker giữ.
3. Với khách 3.000 đơn và trang 100 dòng: 102 round trip/trang — đúng triệu chứng 8 giây của ticket.
4. **Fix:** projection trong một câu SQL. Bài học: **tái sử dụng write model cho đọc là "DRY" sai chỗ.**

## 🔭 Quan sát

```powershell
docker compose up -d postgres
dotnet run --project src/ShopFlow.Api     # chạy 2 request Lab 17 cuối file ShopFlow.Api.http
```

Log `Microsoft.EntityFrameworkCore.Database.Command` cho thấy đúng 2 câu: `SELECT count(*)` và
`SELECT o."Id", …, o."SubtotalAmount" … ORDER BY o."Id" DESC LIMIT @p OFFSET @p` — không có `"Lines"`.
`pageSize=100000` → 400 `validation.failed`.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ.
- [ ] Giải thích vì sao query không đi qua repository/aggregate.
- [ ] Đếm được số SQL của một màn hình (interceptor hoặc log) và nhận ra N+1.
- [ ] So sánh offset và keyset pagination; biết vì sao cần thứ tự duy nhất.

## 🎤 Góc phỏng vấn

<details><summary>1. Query trong CQRS có nên dùng repository và aggregate không?</summary>

Không cần, thường là không nên. Aggregate tồn tại để bảo vệ invariant khi **thay đổi**; đọc thì không đổi gì. Read side dùng
projection thẳng ra DTO (EF `Select` + `AsNoTracking`, Dapper, view…), được phép join qua ranh giới aggregate.
</details>

<details><summary>2. N+1 là gì, phát hiện và sửa thế nào?</summary>

1 query lấy danh sách + N query cho từng phần tử (thường do lazy loading hoặc vòng lặp gọi repository). Phát hiện bằng log SQL,
interceptor đếm lệnh, APM. Sửa bằng projection một câu, `Include` có chủ đích, hoặc batch theo danh sách id.
</details>

<details><summary>3. `AsNoTracking` làm gì, khi nào dùng?</summary>

Không tạo snapshot trong change tracker → nhanh hơn, ít bộ nhớ hơn; dùng cho mọi truy vấn chỉ đọc. Projection không chứa entity
type thì vốn không bị track. Cần cùng instance cho cùng entity → `AsNoTrackingWithIdentityResolution`.
</details>

<details><summary>4. Offset hay keyset pagination?</summary>

Offset (`Skip/Take`): đơn giản, nhảy trang được, nhưng chậm dần ở trang sâu và có thể trùng/sót khi dữ liệu thay đổi. Keyset
(`WHERE key > last`): nhanh, ổn định, cần index theo khoá sắp xếp, nhưng chỉ next/previous. Cả hai cần ORDER BY duy nhất.
</details>

<details><summary>5. Read model có phải là bảng riêng không?</summary>

Không bắt buộc. Bước đầu: cùng DB, query riêng (Lab 17). Khi đọc cần hình dạng khác hẳn hoặc scale riêng → bảng/denormalized
projection cập nhật bởi event (Module 5), chấp nhận eventual consistency.
</details>

**Mẫu STAR:**
> **S:** Màn danh sách đơn 8 giây, N+1 qua repository. **T:** Danh sách lọc + phân trang nhanh, an toàn. **A:** Read model riêng
> (port ở Application), EF projection + `AsNoTracking`, ORDER BY Guid v7, giới hạn pageSize trong validator, test đếm SQL bằng
> interceptor, convention test cấm query handler dùng repository. **R:** 2 câu SQL/trang bất kể kích thước, không đọc jsonb.

## 📚 Đọc thêm

- ⭐ [Implement reads/queries in a CQRS microservice — Microsoft](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/cqrs-microservice-reads)
- [EF Core — Tracking vs. No-Tracking Queries](https://learn.microsoft.com/en-us/ef/core/querying/tracking)
- ⭐ [EF Core — Pagination](https://learn.microsoft.com/en-us/ef/core/querying/pagination) — offset vs keyset.
- [EF Core — Efficient querying](https://learn.microsoft.com/en-us/ef/core/performance/efficient-querying) — projection, N+1, giới hạn kết quả.

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| `The LINQ expression … could not be translated` với `o.Id.Value` | Thành viên của property có value converter | Chọn `o.Id`, unwrap sau `ToListAsync` |
| `Nullable object must have a value` khi đọc giá | Đơn nháp: cột Price NULL | Ép `(decimal?)` trong projection |
| Trang 2 lặp đơn của trang 1 | Không ORDER BY / ORDER BY không duy nhất | Sắp theo khoá duy nhất (Id) |
| Query handler inject `IOrderRepository` | Dùng write model để đọc | `IOrderReadModel` |
| Projection vẫn bị track | Projection chứa cả entity (`new { Order = o }`) | Chỉ chọn cột |
| Không có giới hạn `pageSize` | Thiếu validator | `InclusiveBetween(1, 100)` |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) — 30 câu, đạt **≥ 25/30**.
