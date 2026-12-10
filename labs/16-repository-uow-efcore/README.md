# Lab 16 — Repository + Unit of Work với EF Core: "Lưu aggregate xuống DB mà không phá domain"

> Module 2 · ~4 giờ · Yêu cầu: Lab 15, **Docker đang chạy** (Rancher Desktop) · Jira: `TECH-192`

## 🎫 Ticket

> **SF-1301** · Người báo: **SRE** · Ưu tiên: **Highest**
>
> "Deploy lại là mất sạch đơn hàng — repository vẫn là `ConcurrentDictionary` trong RAM. Chuyển sang **PostgreSQL**.
> Điều kiện của Tech Lead: **domain không được sửa vì EF** (không `public set`, không `virtual`, không attribute), và gửi e-mail
> xác nhận chỉ khi đơn **đã thật sự** được lưu."

**Nhiệm vụ:** hoàn thiện adapter EF Core: `EfOrderRepository` và `EfUnitOfWork` (commit rồi dispatch domain event).
8 test đỏ — chạy trên **PostgreSQL thật** trong container (Testcontainers).

## 🔍 Vì sao vấn đề này xảy ra

### Repository ≠ Unit of Work

| | Repository | Unit of Work |
|---|---|---|
| Là gì | "Một collection các aggregate" | "Một giao dịch nghiệp vụ" |
| Làm gì | Tìm (`GetAsync`) và thêm (`AddAsync`) **cả aggregate** | Ghi **mọi** thay đổi của request trong **một** transaction |
| Bao nhiêu | **Một cho mỗi aggregate root** (không có `IOrderLineRepository`) | Một cho mỗi request (scoped) |
| Interface ở | Domain (`IOrderRepository`) | Application (`IUnitOfWork`) |
| EF Core | `DbSet<Order>` + query | `DbContext.SaveChangesAsync` |

Đến Lab 15, mỗi repository có `SaveChangesAsync` riêng. Một use case chạm hai aggregate (tạo customer + cart) thì phải
"save" hai lần → hai transaction, lỗi ở giữa là dữ liệu nửa vời. Lab 16 **bỏ Save khỏi repository**; chỉ `IUnitOfWork` commit.
Test `Repository_ports_have_no_save_method` giữ luật này.

### Persistence ignorance — EF phải thích nghi với domain, không ngược lại

Domain từ Lab 06–13 có: constructor private, `private set`, `List` private sau `IReadOnlyCollection`, value object bất biến,
strongly-typed ID. EF Core map được tất cả **mà không sửa domain**, nhờ:

| Domain | EF Core |
|---|---|
| `OrderId`, `CustomerId` (struct ID) | **Value converter** `id => id.Value` / `value => new OrderId(value)` |
| `Sku`, `Quantity`, `Email`, `Currency` (VO 1 giá trị) | **Value converter** gọi constructor của VO → dữ liệu hỏng thì ném lỗi, không tạo object sai |
| `Money`, `PriceQuote` (VO nhiều giá trị) | **Complex type** (`ComplexProperty`) — cột phẳng trong bảng `Orders` |
| `List<OrderLine> _lines` (VO collection) | **Complex collection** → một cột **jsonb** `Lines` (EF Core 10) |
| `List<CartItem> _items` | **Owned collection** → bảng `CartItems` (để so sánh hai cách) |
| `private set`, field private | EF đọc/ghi **backing field**, không cần setter public |
| `OrderStatus` enum | `HasConversion<string>()` — đọc được trong DB |
| `DomainEvents` | `Ignore` — event không lưu (Outbox: Lab 28) |

**Hai nhượng bộ có chủ đích**, đều `private`: `OrderLine()` và `PriceQuote()` rỗng, vì EF không truyền complex property vào
constructor. Domain code không gọi được → invariant vẫn an toàn. Ghi rõ trong comment: nhượng bộ phải **thấy được**, không lén.

### Complex type hay owned entity?

Bài học thật của lab: thử map `Money` bằng `OwnsOne` (owned entity) trước. Test
`Changes_made_through_the_aggregate_are_saved_by_the_unit_of_work` **nổ**: `OrderLine.Increase` dùng `with` → line mới **dùng
lại cùng instance `Money`**. Owned entity có **khoá ẩn** và ngữ nghĩa tham chiếu → EF tưởng một entity `Money` "chuyển chủ".
**Complex type** không có identity, so sánh theo giá trị → đúng bản chất value object.

### Dispatch event sau khi commit — ở MỘT chỗ

Lab 12 viết ở **mọi** handler: `SaveChanges` rồi `Dispatch(order.PullDomainEvents())`. Lab 16 dời vào `EfUnitOfWork`:

```csharp
await db.SaveChangesAsync(ct);                                    // 1. commit (một transaction)
var raised = db.ChangeTracker.Entries<IHasDomainEvents>()        // 2. gom event của MỌI aggregate đang track
    .SelectMany(e => e.Entity.PullDomainEvents()).ToList();       //    (pull TRƯỚC khi dispatch)
await events.DispatchAsync(raised, ct);                           // 3. chỉ chạy nếu bước 1 không ném lỗi
```

Handler chỉ còn `await unitOfWork.SaveChangesAsync(ct);` — không thể quên dispatch, không thể dispatch trước khi lưu.

## 🛠️ Giải quyết

```powershell
docker compose up -d postgres        # ở thư mục gốc repo (cho API); test tự bật container riêng
cd labs/16-repository-uow-efcore/start
dotnet test                          # 8 đỏ — TODO ở Persistence/EfCore/EfRepositories.cs, EfUnitOfWork.cs
```

### Bước 1 — Đọc mapping (`Persistence/EfCore/Configurations/`)

Đọc `OrderConfiguration` và `ValueObjectMapping` theo bảng ở trên. Cả aggregate `Order` = **một dòng** của bảng `Orders`
(root + price + lines jsonb). Migration `InitialCreate` đã có sẵn; xem SQL bằng:

```powershell
dotnet tool restore
dotnet tool run dotnet-ef migrations script --project src/ShopFlow.Infrastructure --startup-project src/ShopFlow.Api
```

### Bước 2 — `EfOrderRepository`

```csharp
public Task<Order?> GetAsync(OrderId id, CancellationToken ct = default) =>
    db.Orders.FirstOrDefaultAsync(o => o.Id == id, ct);   // price + lines đi cùng root, không cần Include

public Task<int> CountAwaitingPaymentAsync(CustomerId customerId, CancellationToken ct = default) =>
    db.Orders.CountAsync(o => o.CustomerId == customerId && o.Status == OrderStatus.AwaitingPayment, ct);
```

`CountAsync` → `SELECT COUNT(*)` trong SQL. Không load 10.000 đơn để đếm trong RAM.

### Bước 3 — `EfUnitOfWork`

Viết đoạn 3 bước ở mục 🔍. `InMemoryUnitOfWork` (dùng cho unit test nhanh) là ví dụ cùng ý tưởng.

### Bước 4 — Đọc phần nối dây

- `AddInfrastructure(connectionString)`: có connection string → EF + Postgres; `null` → in-memory. Domain và Application **không
  đổi một dòng** khi đổi adapter: đó là ý nghĩa của port.
- `AddDbContext` mặc định **Scoped**: một DbContext mỗi request, dùng chung cho mọi repository **và** unit of work.
- `Program.cs` (Development): `MigrateAsync()` khi khởi động. Production chạy migration trong pipeline deploy.

```powershell
dotnet test   # solution: 236 test xanh (cần Docker)
```

## 💥 Break & Fix

1. Dev mới map EF lần đầu, gặp lỗi ("No suitable constructor", "cannot write property") và "sửa nhanh":
   `public OrderStatus Status { get; set; }` "cho EF dễ map".
2. `dotnet test` → **1 test đỏ**: `Order_state_can_only_change_through_its_methods` (test từ Lab 08). Bất kỳ ai cũng có thể
   `order.Status = OrderStatus.Paid` mà không thanh toán.
3. **Fix:** trả về `private set`. EF Core đọc/ghi backing field, không cần setter public. Khi EF thật sự không làm được (complex
   property trong constructor), nhượng bộ **nhỏ nhất** và **private**: constructor rỗng private, có comment.
4. Biến thể đáng thử: đổi `Lines` thành `public List<OrderLine>` "vì complex collection cần `IList`" →
   `The_lines_cannot_be_cast_back_to_a_list` đỏ. Fix: map qua field `_lines` (`ComplexCollection<List<OrderLine>, OrderLine>("_lines", …)`).

## 🔭 Quan sát

```powershell
docker compose up -d postgres
dotnet run --project src/ShopFlow.Api        # chạy request trong ShopFlow.Api.http, rồi restart API: đơn vẫn còn
docker exec -it shopflow-postgres psql -U shopflow -d shopflow -c 'SELECT "Status","DiscountAmount","Lines" FROM "Orders";'
```

- Cột `Lines`: `[{"Sku": "APP-PRO2", "Quantity": 1, "UnitPrice": {"Amount": 5000000, "Currency": "VND"}}]`.
- `Price_Discriminator` = `PriceQuote` khi đã đặt đơn, `NULL` khi còn draft.
- Log `Microsoft.EntityFrameworkCore.Database.Command`: thấy câu `INSERT`/`UPDATE` mà handler không hề viết.
- Thanh toán đơn → `Customers.LoyaltyPoints` tăng: event `OrderPaid` chỉ chạy sau commit.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ.
- [ ] Giải thích được Repository khác Unit of Work, và vì sao repository không có `Save`.
- [ ] Biết khi nào dùng value converter, complex type, owned type, JSON column.
- [ ] Giải thích vì sao event phải dispatch **sau** commit, và vì sao pull trước khi dispatch.

## 🎤 Góc phỏng vấn

<details><summary>1. Repository trong DDD khác DAO / generic repository thế nào?</summary>

Repository là collection của **aggregate root**: load/save cả aggregate, interface đặt ở domain theo ngôn ngữ domain
(`CountAwaitingPaymentAsync`). DAO / `IRepository<T>` generic thường là một class mỗi bảng với CRUD, làm lộ chi tiết lưu trữ và
cho phép sửa một phần aggregate.
</details>

<details><summary>2. DbContext đã là Repository + UoW, sao còn bọc?</summary>

Đúng là DbContext đã cài cả hai pattern. Bọc lại để: domain/application không phụ thuộc EF (persistence ignorance, test bằng
in-memory), giới hạn thao tác ở mức aggregate root, đặt tên theo ngôn ngữ domain. Đánh đổi: thêm một lớp. Dự án CRUD nhỏ có
thể dùng DbContext trực tiếp.
</details>

<details><summary>3. Map value object bằng EF Core thế nào?</summary>

Một giá trị → value converter. Nhiều giá trị → complex type (EF 8+), cột phẳng trong bảng chủ; collection VO → complex collection
lưu JSON (EF 10) hoặc owned collection bảng riêng. Ưu tiên complex type cho VO: không identity, so sánh theo giá trị, dùng chung
instance được.
</details>

<details><summary>4. Khi nào dispatch domain event?</summary>

Sau khi commit thành công, trong unit of work, để side-effect (e-mail) không chạy cho dữ liệu chưa lưu. Vẫn còn khe hở: commit
xong mà gửi thất bại → mất event. Giải bằng Outbox (Lab 28).
</details>

<details><summary>5. DbContext nên có lifetime gì?</summary>

Scoped (mặc định của `AddDbContext`): một instance mỗi request, chung cho repository và unit of work. Không Singleton (không
thread-safe, change tracker phình mãi), không Transient (mỗi repository một context → không còn "một transaction").
</details>

**Mẫu STAR:**
> **S:** Đơn hàng mất khi deploy (in-memory). **T:** Lưu PostgreSQL mà không làm hỏng domain model. **A:** Adapter EF Core sau
> port repository; VO map bằng converter/complex type/JSON; Unit of Work commit một transaction rồi dispatch event; test với
> PostgreSQL thật qua Testcontainers. **R:** Domain không đổi (trừ 2 constructor private có ghi chú), 236 test xanh, e-mail chỉ
> gửi sau commit.

## 📚 Đọc thêm

- ⭐ [Implement the infrastructure persistence layer with EF Core — Microsoft](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-implementation-entity-framework-core)
- [Design the infrastructure persistence layer — Microsoft](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-design) — repository mỗi aggregate, unit of work.
- ⭐ [EF Core — Complex types](https://learn.microsoft.com/en-us/ef/core/modeling/complex-types) — bảng so sánh complex type vs owned type.
- [EF Core — Backing fields](https://learn.microsoft.com/en-us/ef/core/modeling/backing-field)
- [EF Core — Value conversions](https://learn.microsoft.com/en-us/ef/core/modeling/value-conversions)
- [EF Core — Owned entity types](https://learn.microsoft.com/en-us/ef/core/modeling/owned-entities) — cách map `Cart.Items`.
- [Testcontainers for .NET](https://dotnet.testcontainers.org/) — sâu hơn ở Lab 20.

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| `Could not load file or assembly 'Microsoft.EntityFrameworkCore.Relational, Version=10.0.16'` | Npgsql chỉ yêu cầu Relational ≥ 10.0.15 → NuGet chọn 10.0.15, lệch với EF Core 10.0.16 | Tham chiếu trực tiếp `Microsoft.EntityFrameworkCore.Relational` (đã làm trong Infrastructure.csproj) |
| `property ... is part of a key and so cannot be modified` | VO map bằng owned entity, instance bị dùng lại sau `with` | Dùng complex type |
| `No suitable constructor was found` | EF không truyền complex property vào constructor | Constructor rỗng **private** |
| `optional complex property ... requires at least one required property` | `PriceQuote?` chỉ có cột nullable | `HasDiscriminator()` |
| `complex collection ... does not implement IList<T>` | Property public là `IReadOnlyCollection` | Map qua field `_lines` |
| Test lỗi kết nối Docker | Docker chưa chạy | Bật Rancher Desktop (Lab 00) |
| `PendingModelChangesWarning` khi migrate | Sửa mapping mà chưa tạo migration | `dotnet ef migrations add <Tên>` |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) — 30 câu, đạt **≥ 25/30**.
