# Lab 05 — Clean Architecture skeleton: "Controller gọi thẳng DbContext, sửa 1 chỗ vỡ 3 chỗ"

> Module 1 · ~3 giờ · Yêu cầu: Lab 01 · Jira: `TECH-181`

## 🎫 Ticket

> **SF-1101** · Người báo: **Tuấn (Tech Lead)** · Ưu tiên: **High**
>
> "Từ lab này ShopFlow bắt đầu viết **codebase mới** theo DDD. Bản prototype của team (`start/`) dồn hết vào một project:
> endpoint vừa đọc request, vừa tính tổng tiền, vừa kiểm tra luật, vừa gọi EF Core. Muốn test luật 'số tiền phải khớp tổng
> đơn' thì phải dựng web server + database. Công thức tổng tiền đã bị copy sang 2 chỗ. Dựng cho tôi **bộ khung Clean
> Architecture** — 4 layer, có **test kiến trúc** để không ai phá được quy tắc phụ thuộc."

**Nhiệm vụ:** tách prototype thành `Domain` / `Application` / `Infrastructure` / `Api` + 3 project test. `ArchitectureTests`
(6 test) phải xanh.

## 🔍 Vì sao vấn đề này xảy ra

### Mọi thứ trong một chỗ = mọi thứ phụ thuộc mọi thứ

```csharp
// start/ — luật nghiệp vụ, HTTP và EF Core trộn trong một lambda
app.MapPost("/orders/{id:guid}/payments", async (Guid id, PaymentRequest body, ShopDbContext db) =>
{
    var order = await db.Orders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == id);
    if (order.Status != "AwaitingPayment") return Results.BadRequest(...);       // luật
    var total = order.Lines.Sum(l => l.Quantity * l.UnitPrice);                // luật (bản copy thứ 2)
    if (body.AmountReceived != total) return Results.BadRequest(...);            // luật
    order.Status = "Paid";
    await db.SaveChangesAsync();                                                 // hạ tầng
});
```

- **Không test được luật riêng**: luật nằm trong HTTP handler, gắn với `DbContext`.
- **Luật bị copy**: mỗi endpoint tự tính tổng → sửa một chỗ quên chỗ kia.
- **Model bị database "nặn"**: `[Table]`, `[MaxLength]`, `public set` — Order phục vụ EF Core chứ không phục vụ nghiệp vụ.
- **Đổi hạ tầng = sửa nghiệp vụ**: từ SQLite sang PostgreSQL (Lab 16) phải đụng vào từng endpoint.

### Clean Architecture (Robert C. Martin, 2012)

Gom ý tưởng của **Hexagonal / Ports & Adapters** (Alistair Cockburn), **Onion** (Jeffrey Palermo)… thành một quy tắc:

> **Dependency Rule:** phụ thuộc trong source code **chỉ được hướng vào trong**. Vòng trong không được biết tên bất cứ thứ
> gì ở vòng ngoài.

| Vòng (Uncle Bob) | Layer ở ShopFlow | Chứa | Được tham chiếu |
|---|---|---|---|
| Entities (luật toàn doanh nghiệp) | **ShopFlow.Domain** | Entity, Value Object, Aggregate, Domain Service, Domain Event, **interface repository** (port) | *không gì cả* |
| Use Cases (luật của ứng dụng) | **ShopFlow.Application** | Use case handler, DTO, port ra ngoài (gửi mail, giờ hệ thống…) | Domain |
| Interface Adapters + Frameworks & Drivers | **ShopFlow.Infrastructure** | EF Core, repository implementation, client gọi dịch vụ ngoài | Application, Domain |
| | **ShopFlow.Api** | Minimal API, DI — **composition root** | tất cả |

"The Web is a detail. The database is a detail." — web và database là **chi tiết** cắm vào lõi, không phải ngược lại.

### Port & Adapter — đảo ngược phụ thuộc

Application cần lưu đơn hàng nhưng **không được** biết EF Core. Giải pháp: **Dependency Inversion**.

```csharp
// Domain định nghĩa PORT (cái nó cần)
public interface IOrderRepository
{
    Task<Order?> GetAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(Order order, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

// Infrastructure viết ADAPTER (cách làm) — hôm nay in-memory, Lab 16 là EF Core + PostgreSQL
public sealed class InMemoryOrderRepository : IOrderRepository { ... }
```

Mũi tên phụ thuộc trong code: `Infrastructure → Domain` (implement interface), dù lúc chạy thì Domain "gọi" xuống database.

### Composition root

Chỉ **một chỗ** biết mọi layer và nối port với adapter: `Program.cs` của Api.

```csharp
builder.Services.AddApplication();      // use case handlers
builder.Services.AddInfrastructure();   // IOrderRepository → InMemoryOrderRepository
```

Api có tham chiếu Infrastructure **chỉ để đăng ký DI**; endpoint không được `new` hay gọi thẳng kiểu của Infrastructure.

### Clean Architecture vs N-Layer truyền thống

| | N-Layer (UI → BLL → DAL) | Clean / Onion / Hexagonal |
|---|---|---|
| Hướng phụ thuộc | Từ trên xuống, **BLL phụ thuộc DAL** | Mọi thứ hướng vào **Domain** |
| Đổi database | Đụng vào BLL | Chỉ viết adapter mới |
| Test nghiệp vụ | Cần DAL (hoặc mock khắp nơi) | Test Domain thuần, không cần gì |
| Phù hợp | App nhỏ, CRUD | Nghiệp vụ phức tạp, sống lâu |

## 🛠️ Giải quyết

Code: [`start/`](start) (1 project + `ArchitectureTests` đang đỏ) · đáp án: [`solution/`](solution).

```powershell
cd labs/05-clean-architecture-skeleton/start
dotnet test   # 6 test kiến trúc đỏ: chưa có các layer
```

### Bước 1 — Tạo các project

```powershell
dotnet new classlib -n ShopFlow.Domain -o src/ShopFlow.Domain
dotnet new classlib -n ShopFlow.Application -o src/ShopFlow.Application
dotnet new classlib -n ShopFlow.Infrastructure -o src/ShopFlow.Infrastructure
dotnet new xunit3 -n ShopFlow.Domain.Tests -o tests/ShopFlow.Domain.Tests
dotnet new xunit3 -n ShopFlow.Application.Tests -o tests/ShopFlow.Application.Tests
dotnet sln add (Get-ChildItem -Recurse -Filter *.csproj)
dotnet add src/ShopFlow.Application reference src/ShopFlow.Domain
dotnet add src/ShopFlow.Infrastructure reference src/ShopFlow.Application
dotnet add src/ShopFlow.Api reference src/ShopFlow.Application src/ShopFlow.Infrastructure
```

Sau đó: xoá `Class1.cs`; xoá `<TargetFramework>`, `Version="..."` trong các csproj mới (đã quản lý ở `Directory.Build.props`
và `Directory.Packages.props` gốc repo); thêm 4 project reference vào `ShopFlow.ArchitectureTests.csproj`.

> Nếu không có template `xunit3`: `dotnet new install xunit.v3.templates`, hoặc copy csproj test từ `solution/`.

### Bước 2 — Domain thuần

Đưa `Order` (từ Lab 01) vào `ShopFlow.Domain/Ordering`: `private set`, method nghiệp vụ, **không** attribute EF, **không**
package nào. Thêm `IOrderRepository` (port) và `DomainException`.

### Bước 3 — Application: use case mỏng

```csharp
public sealed class PlaceOrderHandler(IOrderRepository orders)
{
    public async Task<Guid> HandleAsync(PlaceOrderCommand command, CancellationToken ct = default)
    {
        var order = Order.StartCheckout(command.CustomerEmail);
        foreach (var line in command.Lines)
            order.AddLine(line.Sku, line.Quantity, line.UnitPrice);
        order.Place();                         // luật nằm trong Order, handler chỉ điều phối

        await orders.AddAsync(order, ct);
        await orders.SaveChangesAsync(ct);
        return order.Id;
    }
}
```

Thêm `ConfirmPaymentHandler`, `GetOrderHandler` (trả `OrderDto` — không lộ entity ra ngoài) và `AddApplication()`.

### Bước 4 — Infrastructure + Api

`InMemoryOrderRepository` + `AddInfrastructure()`. `Program.cs` chỉ còn: đăng ký DI, map endpoint → gọi handler → đổi kết
quả thành HTTP. (EF Core quay lại ở Lab 16 — lúc đó **chỉ Infrastructure thay đổi**.)

### Bước 5 — Test

- `Domain.Tests`: test `Order` thuần — không web, không DB, không DI.
- `Application.Tests`: test handler với repository in-memory.
- `ArchitectureTests` (đã có sẵn): 6 luật — Domain không phụ thuộc layer khác / framework, Domain không tham chiếu project
  ShopFlow nào, Application không phụ thuộc Infrastructure/Api/EF/ASP.NET, Infrastructure không phụ thuộc Api, port ở
  Domain có adapter ở Infrastructure.

```csharp
[Fact]
public void Domain_does_not_depend_on_frameworks()
{
    var result = Types.InAssembly(Layer(Domain))
        .ShouldNot().HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore",
            "Microsoft.Extensions", "System.Net.Http")
        .GetResult();

    result.IsSuccessful.ShouldBeTrue(Offenders(result));
}
```

```powershell
cd labs/05-clean-architecture-skeleton/solution
dotnet test                         # 13 test xanh
dotnet run --project src/ShopFlow.Api   # thử bằng src/ShopFlow.Api/ShopFlow.Api.http
```

## 💥 Break & Fix

1. Một dev muốn "đánh index cho email cho nhanh" và thêm thẳng vào Domain:
   ```xml
   <!-- ShopFlow.Domain.csproj -->
   <ItemGroup><PackageReference Include="Microsoft.EntityFrameworkCore" /></ItemGroup>
   ```
   ```csharp
   [Microsoft.EntityFrameworkCore.Index(nameof(CustomerEmail))]
   public sealed class Order
   ```
2. `dotnet test` → `Domain_does_not_depend_on_frameworks` **đỏ**, chỉ ra `ShopFlow.Domain.Ordering.Order`.
3. **Fix:** gỡ package khỏi Domain. Cấu hình index là việc của **Infrastructure** (`IEntityTypeConfiguration<Order>` ở
   Lab 16).

> Lưu ý: chỉ thêm `using Microsoft.EntityFrameworkCore;` mà **không dùng** kiểu nào thì test không bắt được — NetArchTest
> đọc **IL đã biên dịch**, và `using` thừa không để lại dấu vết trong IL.

## 🔭 Quan sát

- `dotnet list src/ShopFlow.Domain reference` → trống. `dotnet list src/ShopFlow.Domain package` → trống.
- Chạy riêng `dotnet test tests/ShopFlow.Domain.Tests` — nhanh cỡ mili giây vì không có I/O.
- Đổi `AddSingleton<IOrderRepository, InMemoryOrderRepository>()` sang một adapter khác: không file nào ở Domain/Application
  phải sửa.

## ✅ Kiểm chứng

- [ ] Solution có 4 project `src/` + 3 project `tests/`, tham chiếu đúng chiều.
- [ ] `dotnet test` ở `start/` xanh (6 test kiến trúc + test Domain/Application của bạn).
- [ ] `Program.cs` không chứa luật nghiệp vụ; không còn EF Core trong Domain.
- [ ] Giải thích được Dependency Rule và vì sao interface repository nằm ở Domain.

## 🎤 Góc phỏng vấn

<details><summary>1. Dependency Rule của Clean Architecture là gì?</summary>

Phụ thuộc trong source code chỉ hướng vào trong: vòng trong (Domain, Use Cases) không biết gì về vòng ngoài (UI, DB,
framework). Vượt ranh giới theo chiều ngược lại bằng Dependency Inversion: vòng trong định nghĩa interface, vòng ngoài
implement.
</details>

<details><summary>2. Vì sao interface repository đặt ở Domain (hoặc Application) mà không ở Infrastructure?</summary>

Vì bên **cần** nó là Domain/Application. Đặt interface ở Infrastructure thì lõi phải tham chiếu Infrastructure — phá
Dependency Rule. Đây là pattern Separated Interface / Dependency Inversion.
</details>

<details><summary>3. Clean Architecture khác N-Layer truyền thống thế nào?</summary>

N-Layer: UI → BLL → DAL, business phụ thuộc data access. Clean: mọi thứ phụ thuộc vào lõi domain, data access là adapter
cắm vào port. Hệ quả: test domain không cần DB, đổi DB không đụng nghiệp vụ.
</details>

<details><summary>4. Composition root là gì? Api tham chiếu Infrastructure có vi phạm không?</summary>

Nơi duy nhất nối port với adapter (thường là `Program.cs`). Api tham chiếu Infrastructure để đăng ký DI là chấp nhận được,
miễn endpoint không dùng trực tiếp kiểu của Infrastructure.
</details>

<details><summary>5. Làm sao đảm bảo team không phá kiến trúc theo thời gian?</summary>

Architecture tests (NetArchTest/ArchUnitNET) chạy trong CI; tách project để compiler chặn tham chiếu sai; code review.
Convention trên giấy sẽ bị xói mòn.
</details>

**Mẫu STAR:**
> **S:** Prototype dồn logic vào endpoint, luật bị copy, không test được nếu không có DB. **T:** Dựng khung cho codebase
> DDD lâu dài. **A:** Tách 4 layer theo Clean Architecture, repository là port ở Domain, adapter ở Infrastructure, composition
> root ở Api; thêm 6 architecture test NetArchTest vào CI. **R:** Test nghiệp vụ chạy trong mili giây; sau này đổi từ
> in-memory sang PostgreSQL chỉ sửa Infrastructure.

## 📚 Đọc thêm

- ⭐ [The Clean Architecture — Robert C. Martin](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html) — bài gốc: các vòng, Dependency Rule, vượt ranh giới.
- ⭐ [Common web application architectures — Microsoft](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) — N-Layer vs Clean trên ASP.NET Core, mỗi project chứa gì.
- [NetArchTest](https://github.com/BenMorris/NetArchTest) — API viết architecture test.
- [ardalis/CleanArchitecture](https://github.com/ardalis/CleanArchitecture) — template phổ biến của Steve Smith (bản đầy đủ và bản minimal).
- [Design a DDD-oriented microservice — Microsoft](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/ddd-oriented-microservice) — các layer trong service Ordering của eShop.

## 🧯 Lỗi thường gặp

| Lỗi / hiểu lầm | Nguyên nhân | Cách sửa |
|---|---|---|
| `FileNotFoundException: Could not load file or assembly 'ShopFlow.Domain'` trong ArchitectureTests | Test project chưa tham chiếu các layer | Thêm 4 `ProjectReference` |
| `NU1008: Projects that use central package version management should not define the version` | csproj mới sinh có `Version="..."` | Xoá thuộc tính `Version` |
| Đặt `DbContext` hay DTO API trong Application | Nhầm vai trò layer | DbContext → Infrastructure; DTO HTTP → Api |
| Handler chứa `if` nghiệp vụ | Application "béo" → anemic domain quay lại | Đẩy luật vào `Order` |
| Trả entity `Order` thẳng ra JSON | Lộ model domain, khoá cấu trúc nội bộ | Map sang `OrderDto` |
| Coi 4 project = DDD | Nhầm kiến trúc với thiết kế domain | Clean Architecture là cái khung; DDD là thứ ở bên trong Domain (Lab 06+) |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) — 30 câu, đạt **≥ 25/30**.
