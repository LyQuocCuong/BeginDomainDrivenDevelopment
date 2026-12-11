# Lab 20 — Chiến lược test: "Không dám refactor vì không có test"

> Module 2 · ~3 giờ · Yêu cầu: Lab 19, Docker đang chạy · Jira: `TECH-196`

## 🎫 Ticket

> **SF-1601** · Người báo: **Tech Lead** · Ưu tiên: **High**
>
> "Tuần trước một bạn sửa query danh sách đơn. Toàn bộ test xanh, deploy xong thì trang back-office trả 500. Nguyên nhân: EF không
> dịch được câu `Where` sang SQL, mà test của màn này chạy trên adapter in-memory. Ngoài ra mỗi project tự chép một bộ helper,
> và test nào cũng `Customer.Register(...)` ba dòng. Cần một **chiến lược test** rõ ràng: test nào chạy ở tầng nào, test nhanh tách
> khỏi test chậm, có một bộ công cụ test dùng chung, và có test chạy **API thật trên PostgreSQL thật**."

**Nhiệm vụ:**
- Project dùng chung `ShopFlow.TestKit` gồm `OrderBuilder` (Test Data Builder), `CustomerMother` (Object Mother) và `ResultAssertions`.
- `PostgresApi` là `WebApplicationFactory<Program>` cộng Testcontainers PostgreSQL, chạy migration thật.
- Phân loại test bằng trait `Category=Integration` để có vòng lặp nhanh.

`start/` có 3 test đỏ.

## 🔍 Vì sao vấn đề này xảy ra

### Test pyramid của ShopFlow (số đo thật trong `solution/`)

```
                 ▲  ít, chậm, tin cậy về "khớp nhau"
                ╱ ╲     API + PostgreSQL thật (PostgresApiTests)        4 test   ┐
               ╱   ╲    Adapter + PostgreSQL thật (Infrastructure)     23 test   ├ Integration: ~10 s (có Docker)
              ╱─────╲   API in-memory (contract, Problem Details)      10 test   ┘
             ╱       ╲  Architecture tests (luật phụ thuộc, convention) 11 test   ┐
            ╱         ╲ Application: handler + fake repository           69 test   ├ Nhanh: 271 test ~2 s
           ╱───────────╲Domain: aggregate, VO, domain service           181 test   ┘
          nhiều, nhanh, chính xác về "luật nghiệp vụ"
```

| Tầng | Kiểm cái gì | KHÔNG kiểm |
|---|---|---|
| **Domain** (unit) | Invariant, state transition, VO, domain service. Không I/O, chạy mili-giây | DB, HTTP |
| **Application** | Handler điều phối đúng (load, gọi domain, lưu, phát event), pipeline behavior. Repository là **fake viết tay** (port in-memory) | Luật nghiệp vụ chi tiết (đã có ở domain) |
| **Architecture** | Luật phụ thuộc giữa layer, convention (Lab 12, 17, 19, 20) | Hành vi |
| **Integration (adapter)** | Mapping EF, migration, SQL, concurrency `xmin`, unique index | Luật nghiệp vụ |
| **Integration (API + DB)** | Vài **hành trình** đầu-cuối: các mảnh ghép khớp nhau trên hạ tầng thật | Mọi tổ hợp dữ liệu |

Hai quy tắc của pyramid: viết test ở **nhiều độ mịn** khác nhau, và càng lên cao thì càng **ít** test. Mỗi luật nên được test ở tầng
**thấp nhất** có thể. Ví dụ luật "hoàn tiền không vượt số đã trả" chỉ cần test ở Domain. Test API chỉ cần kiểm tra lỗi đó đi ra
đúng thành 409.

### Vì sao "test xanh mà production đỏ"

Fake chỉ đáng tin khi nó **giả ở đúng chỗ**:

| Cách thay database | Vấn đề |
|---|---|
| **EF Core in-memory provider** | Microsoft "highly discouraged": không transaction, không SQL, không constraint, LINQ chạy kiểu LINQ-to-Objects, nên câu query không dịch được vẫn **chạy được** |
| SQLite in-memory | Gần SQL hơn nhưng vẫn là DB khác (case sensitivity, kiểu dữ liệu, không có `xmin` hay jsonb) |
| Mock `DbSet` | Không nên dùng để test query |
| **Fake ở port** (repository/read model in-memory viết tay) ✅ | Dùng cho test handler. Đổi lại phải có **test adapter trên DB thật** |
| **PostgreSQL thật qua Testcontainers** ✅ | Chậm hơn, nên chỉ dùng cho tầng integration |

ShopFlow chọn cặp ✅: Application test dùng fake ở port, adapter và API được test trên PostgreSQL thật. Architecture test
`No_project_uses_the_EF_Core_in_memory_provider` chặn không cho ai "tiện tay" thêm EF InMemory provider vào.

### Test Data Builder vs Object Mother

| | **Object Mother** (`CustomerMother`) | **Test Data Builder** (`OrderBuilder`) |
|---|---|---|
| Ý tưởng | Vài đối tượng mẫu có **tên** ("Linh, khách Gold") | API fluent: chỉ nói điều **test quan tâm**, phần còn lại có mặc định hợp lệ |
| Mạnh | Ngắn, dễ đọc, dùng chung | Linh hoạt, mỗi test chỉnh đúng chỗ cần |
| Yếu | Nhiều test **phụ thuộc chính xác dữ liệu** của mother: sửa mother là vỡ test khác | Viết lâu hơn |
| ShopFlow dùng cho | "Ai" (khách hàng). `Unique()` cho DB thật vì Email có unique index | "Cái gì thay đổi" (đơn ở trạng thái nào, dòng hàng nào) |

`OrderBuilder` đi qua **method thật** của domain (`AddLine`, `Place`, `ConfirmPayment`, `Refund`) chứ không set field bằng
reflection, nên nó **không thể** dựng ra một đơn mà domain từ chối. Builder cũng là code, nên có test riêng (`TestKitTests`).

## 🛠️ Giải quyết

```powershell
cd labs/20-testing-strategy/start
dotnet test   # 3 đỏ (Docker phải đang chạy)
```

### Bước 1 — `OrderBuilder.Refunded()` (`tests/ShopFlow.TestKit/OrderBuilder.cs`)

```csharp
if (_status == OrderStatus.Refunded)
{
    Must(order.Refund(order.RefundableAmount, "Test refund"));
    return order;
}
```

### Bước 2 — `PostgresApi` (`tests/ShopFlow.Api.Tests/PostgresApi.cs`)

```csharp
protected override void ConfigureWebHost(IWebHostBuilder builder)
{
    builder.UseEnvironment("Testing");
    builder.UseSetting("ConnectionStrings:ShopFlow", _postgres.GetConnectionString());
}

public async ValueTask InitializeAsync()
{
    await _postgres.StartAsync();
    await using var scope = Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ShopFlowDbContext>().Database.MigrateAsync();
}
```

> 🔎 **Chi tiết quan trọng:** trong `start/`, có 3 test của `PostgresApiTests` (vòng đời đơn, lọc danh sách, hoàn tiền song song)
> **đã xanh** dù chưa có dòng nào chạm PostgreSQL, vì API âm thầm chạy trên adapter in-memory. Test
> `The_api_under_test_really_talks_to_PostgreSQL` tồn tại để bắt đúng tình huống này: một test integration
> **phải tự chứng minh** mình đang chạy trên hạ tầng thật.

### Bước 3 — Đọc phần đã làm sẵn

- `ShopFlow.TestKit` là class library (`IsTestProject=false`). Bốn project test tham chiếu nó và có `global using ShopFlow.TestKit`.
  Hai bản `ResultAssertions` chép giống nhau đã gộp làm một.
- Test Application dùng `CustomerMother.Linh(tier)` thay cho `Customer.Register("Tran Linh", new Email(...), tier)`. Test Infrastructure
  dùng `CustomerMother.Unique(...)`.
- `[assembly: Trait("Category", "Integration")]` trong `ShopFlow.Infrastructure.Tests/AssemblyInfo.cs`. `PostgresApiTests` gắn trait
  ở cấp class. Test `Every_test_project_that_needs_Docker_is_marked_as_integration` bảo đảm không ai quên gắn.
- `PostgresApiTests` chỉ có 4 **hành trình**: kiểm tra đang dùng Postgres, vòng đời đơn qua HTTP (jsonb round-trip), lọc danh sách
  bằng SQL, hai yêu cầu hoàn tiền song song chỉ chi tiền một lần.

### Bước 4 — Hai vòng lặp

```powershell
dotnet test -- --filter-not-trait "Category=Integration" --ignore-exit-code 8   # 271 test, ~2 s, không cần Docker
```

```powershell
dotnet test -- --filter-trait "Category=Integration" --ignore-exit-code 8       # 27 test, ~10 s, cần Docker
```

`--ignore-exit-code 8`: exit code 8 của Microsoft.Testing.Platform nghĩa là "không có test nào chạy". Khi lọc, project chỉ chứa test
loại kia sẽ trả mã này, và không nên tính là lỗi. Khi làm việc, chạy vòng nhanh liên tục. Trước khi push và trên CI, chạy đủ.

## 💥 Break & Fix

1. "Đơn giản hoá" filter trong `EfOrderReadModel.ListAsync`:
   ```csharp
   if (customerId is { } customer)
       orders = orders.Where(o => o.CustomerId.Value == customer);   // compare the Guid directly
   ```
2. Vòng nhanh `--filter-not-trait "Category=Integration"` cho ra **271/271 xanh**. Nếu chỉ có tầng này, bạn sẽ deploy.
3. Vòng integration cho ra **7 test đỏ** (1 `PostgresApiTests` + 6 `OrderReadModelTests`):
   *"The LINQ expression … `.Where(o => o.CustomerId.Value == @customer)` could not be translated."* EF không đi được vào bên
   trong value object đã map bằng converter (Lab 17 đã ghi chú điều này).
4. **Fix:** so sánh cả value object, `o.CustomerId == new CustomerId(customer)`. Bài học: fake in-memory không bắt được lỗi dịch
   SQL. Chỉ test trên DB thật mới bắt được.

## 🔭 Quan sát

- Chạy `docker ps` khi bộ integration đang chạy: bạn sẽ thấy container `postgres:17-alpine` và container `testcontainers/ryuk`. Ryuk
  dọn container kể cả khi tiến trình test bị kill.
- So sánh thời gian của hai vòng lặp (Bước 4). Đó chính là lý do pyramid có hình tháp.
- Mở `OrderRefundTests` (Domain) và `Two_simultaneous_refunds_pay_the_money_out_once` (API): cùng chủ đề hoàn tiền nhưng kiểm hai
  điều khác nhau (luật nghiệp vụ và sự khớp nhau của stack). Không test nào lặp lại test nào.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ.
- [ ] Vẽ lại pyramid của ShopFlow và nói mỗi tầng kiểm cái gì.
- [ ] Giải thích vì sao EF in-memory provider bị khuyên tránh, và ShopFlow thay database ở đâu.
- [ ] Phân biệt Object Mother và Test Data Builder, kèm điểm yếu của Object Mother.

## 🎤 Góc phỏng vấn

<details><summary>1. Bạn test một ứng dụng DDD thế nào?</summary>

Theo pyramid. Domain được unit test dày (nhanh, không mock vì aggregate không có dependency). Handler được test với fake repository
ở port. Adapter được test trên DB thật (Testcontainers). Thêm vài test API đầu-cuối, cộng architecture test cho luật phụ thuộc.
Mỗi luật được test ở tầng thấp nhất có thể.
</details>

<details><summary>2. Có nên dùng EF Core InMemory provider cho test?</summary>

Không. Microsoft khuyên tránh: không transaction, không raw SQL, không constraint, query chạy kiểu LINQ-to-Objects nên câu không
dịch được vẫn pass. Nên test trên DB thật (Testcontainers). Nếu cần double thì giả ở tầng repository.
</details>

<details><summary>3. Object Mother vs Test Data Builder?</summary>

Mother trả về vài đối tượng mẫu có tên, ngắn gọn nhưng làm test phụ thuộc vào dữ liệu cố định. Builder là API fluent với mặc định
hợp lệ, test chỉ chỉnh điều nó quan tâm. Thường kết hợp cả hai: builder có thể khởi đầu từ mother.
</details>

<details><summary>4. Có nên mock aggregate trong unit test?</summary>

Không. Aggregate là logic thuần, test trực tiếp. Chỉ mock hoặc fake ở ranh giới I/O (port). Mock quá nhiều làm test bám vào chi
tiết cài đặt, refactor là vỡ.
</details>

<details><summary>5. Làm sao để test integration không làm chậm vòng phát triển?</summary>

Phân loại bằng trait/category. Vòng nhanh chạy mỗi lần sửa, vòng đầy đủ chạy trước push và trên CI. Dùng chung container cho cả
collection (fixture) thay vì mỗi test một container. Chỉ viết vài hành trình đầu-cuối.
</details>

**Mẫu STAR:**
> **S:** Sửa query, test xanh, production trả 500 vì EF không dịch được câu query. Test helper thì chép tràn lan. **T:** Đặt chiến
> lược test để refactor không sợ. **A:** Tổ chức pyramid; fake ở port cho test handler; test adapter và API trên PostgreSQL thật
> bằng Testcontainers; TestKit dùng chung (Builder + Mother); trait Integration để tách vòng nhanh (2 s) và vòng đầy đủ (10 s);
> architecture test cấm EF InMemory provider. **R:** Lỗi dịch SQL bị bắt trước khi merge, refactor domain có lưới an toàn.

## 📚 Đọc thêm

- ⭐ [EF Core — Choosing a testing strategy](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy)
- ⭐ [Integration tests in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests)
- ⭐ [The Practical Test Pyramid](https://martinfowler.com/articles/practical-test-pyramid.html) — Ham Vocke, martinfowler.com
- [Object Mother](https://martinfowler.com/bliki/ObjectMother.html) — Martin Fowler
- [Testcontainers for .NET](https://dotnet.testcontainers.org/)
- 📖 Sách: *Unit Testing Principles, Practices, and Patterns*, Vladimir Khorikov (2020)

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| Test "Postgres" xanh nhưng không chạm DB | Factory không truyền connection string, API dùng adapter in-memory | `UseSetting("ConnectionStrings:ShopFlow", …)` cùng một test tự kiểm tra provider |
| `relation "Orders" does not exist` | Container là DB rỗng, `Program` chỉ migrate trong Development | `MigrateAsync()` trong `InitializeAsync` của fixture |
| `Zero tests ran`, exit code 8 khi lọc | Project không có test nào khớp filter | `--ignore-exit-code 8` |
| `Docker is either not running…` | Rancher Desktop hoặc Docker chưa bật | Bật Docker (Lab 00), hoặc chạy vòng nhanh |
| Test Infrastructure lỗi trùng Email | DB dùng chung trong collection, Email có unique index | `CustomerMother.Unique()` |
| xUnit1056 | Fixture có nhiều constructor | Một constructor public |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md): 30 câu, đạt **≥ 25/30**.
