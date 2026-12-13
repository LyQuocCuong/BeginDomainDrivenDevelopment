# Lab 25 — Decorator: "Muốn cache, retry, log mà không đụng vào domain"

> Module 3 · ~3 giờ · Yêu cầu: Lab 24 · Jira: `TECH-201`

## 🎫 Ticket

> **SF-2501** · Người báo: **Hùng (Vận hành)** · Ưu tiên: **High**
>
> "Dịp 12.12 có ba vấn đề:
> 1. Mỗi lần checkout lại hỏi giá Catalog, nên Catalog quá tải. Anh Nam (Pricing) đồng ý giá **trễ tối đa 1 phút** cũng được.
> 2. Cổng thanh toán thỉnh thoảng trả **503** vài giây, làm hoàn tiền thất bại và khách phải gọi tổng đài.
> 3. Cần **log từng lần gọi** cổng thanh toán, kể cả lần lỗi, để biết khi nào nhà cung cấp chập chờn.
>
> Yêu cầu: **không sửa** domain, handler, hay adapter đang chạy ổn."

**Nhiệm vụ:**
- Viết **Decorator** quanh hai port: `ICatalogPrices` (cache) và `IPaymentGateway` (retry, logging).
- Ghép chúng bằng **Scrutor** `Decorate<,>()`.
- So sánh với cách sửa thẳng code, với pipeline behavior (Lab 15) và với middleware.

`start/` có **7 test đỏ** (đều là test nhanh, không cần Docker).

## 🔍 Vì sao vấn đề này xảy ra

### Cache, retry, log là việc **xuyên ngang** (cross-cutting)

Cả ba không phải luật nghiệp vụ. Nếu viết thẳng vào code:

```csharp
public async Task HandleAsync(OrderRefunded e, CancellationToken ct)
{
    for (var i = 0; i < 3; i++)                                    // retry
    {
        var watch = Stopwatch.StartNew();                          // log
        try { await payments.RefundAsync(...); _log.LogInformation(...); return; }
        catch (Exception ex) { _log.LogWarning(...); await Task.Delay(200); }
    }
}
```

thì handler năm dòng phình thành ba mươi dòng, luật nghiệp vụ chìm giữa hạ tầng. Mọi chỗ khác gọi `RefundAsync` cũng phải chép lại
đoạn đó, và chép sai một chỗ là có bug. Chưa kể đoạn trên còn **retry cả timeout** (xem 💥).

### Port (Lab 07) cho ta một chỗ để "bọc"

Handler chỉ biết interface `IPaymentGateway`. Nếu có một class **cũng implement `IPaymentGateway`**, giữ bên trong một
`IPaymentGateway` khác và thêm việc trước hoặc sau khi gọi nó, thì handler không cần biết gì cả. Đó là **Decorator**:

```mermaid
flowchart LR
    H[IssueRefundWhenOrderRefunded] -->|IPaymentGateway| R[RetryingPaymentGateway]
    R -->|IPaymentGateway| L[LoggingPaymentGateway]
    L -->|IPaymentGateway| P[InMemoryPaymentGateway<br/>adapter thật]
    C[CheckoutCartHandler] -->|ICatalogPrices| CC[CachedCatalogPrices] -->|ICatalogPrices| IC[InMemoryCatalogPrices]
```

### Cache được ở đâu? Câu hỏi DDD

| Dữ liệu | Ai ghi | Cache được? |
|---|---|---|
| Giá Catalog (reference data của context khác) | Context Pricing, hiếm khi đổi | ✅ cache có hạn (TTL). Đơn giữ giá **lúc đặt**, nên giá trễ 1 phút là **quyết định nghiệp vụ** |
| Read model (Lab 17), như danh sách đơn hay số khách của khuyến mãi | Chỉ đọc | ✅ nếu chấp nhận trễ |
| **Aggregate qua repository** (Order, Customer, Cart) | **Chính use case này**, nó load ra để **sửa** | ❌ phải là trạng thái hiện tại, do chính unit of work sẽ lưu nó đọc ra |

## 🛠️ Giải quyết

### Bước 1: Decorator cache (`Infrastructure/Catalog/CachedCatalogPrices.cs`)

```csharp
public sealed class CachedCatalogPrices(ICatalogPrices inner, CatalogCacheOptions options, TimeProvider time) : ICatalogPrices
{
    public async Task<PriceList> GetCurrentPricesAsync(IEnumerable<Sku> skus, CancellationToken ct = default)
    {
        // 1. Lấy từ cache các SKU còn hạn (đọc giờ từ TimeProvider, nên test tua được đồng hồ)
        // 2. Hỏi inner MỘT lần cho các SKU còn thiếu
        // 3. Chỉ cache giá tìm thấy: sản phẩm mới đăng bán thì bán được ngay
    }
}
```

Đây là **cache-aside**: đọc cache, nếu trượt thì đọc nguồn rồi ghi vào cache. TTL = 60 giây (`CatalogCacheOptions.Default`), con
số đã chốt với Pricing.

### Bước 2: Decorator retry và logging (`Infrastructure/Payments/`)

```csharp
public sealed class RetryingPaymentGateway(IPaymentGateway inner, PaymentRetryOptions options, TimeProvider time) : IPaymentGateway
{
    public async Task RefundAsync(OrderId orderId, Money amount, string reason, CancellationToken ct = default)
    {
        for (var retry = 0; ; retry++)
        {
            try { await inner.RefundAsync(orderId, amount, reason, ct); return; }
            catch (PaymentGatewayUnavailableException) when (retry < options.Backoff.Count)   // CHỈ lỗi "chưa làm gì"
            {
                await Task.Delay(options.Backoff[retry], time, ct);
            }
        }
    }
}
```

- `PaymentGatewayUnavailableException` (khai báo cạnh port, ở Application) nghĩa là nhà cung cấp **từ chối trước khi làm gì**, ví dụ
  503. Retry lỗi này an toàn.
- `TimeoutException` thì **không** được retry: có thể tiền đã chuyển, chỉ có câu trả lời bị mất trên đường về.
- `LoggingPaymentGateway` ghi một dòng cho mỗi lần gọi (kèm thời gian), rồi **ném lại** lỗi. Decorator thêm hành vi, không bao giờ
  đổi kết quả của lời gọi nó bọc.
- Fake `InMemoryPaymentGateway` có thêm `BeUnavailableFor(n)` và `TimeOutAfterPayingNext()` để giả lập hai loại sự cố.

### Bước 3: Ghép bằng Scrutor (`Infrastructure/DependencyInjection.cs`)

```csharp
services.Decorate<ICatalogPrices, CachedCatalogPrices>();          // Cached(catalog)
services.Decorate<IPaymentGateway, LoggingPaymentGateway>();       // bọc trước → nằm TRONG
services.Decorate<IPaymentGateway, RetryingPaymentGateway>();      // bọc sau  → nằm NGOÀI: Retrying(Logging(provider))
```

- `Decorate` bọc **cái đã đăng ký đến lúc đó** và giữ nguyên lifetime của nó. Vì vậy lệnh gọi **cuối cùng là lớp ngoài cùng**.
- Thứ tự là hành vi. Ở `Retrying(Logging(provider))`, mỗi **lần thử** được log, đúng yêu cầu 3 của ticket. Đổi ngược lại thì chỉ còn
  một dòng log cho cả ba lần thử, và vận hành không thấy nhà cung cấp chập chờn
  (`Every_attempt_is_logged_because_logging_sits_inside_retry`).
- Scrutor 7.0.0 (MIT) chỉ được tham chiếu ở **Infrastructure**, nơi ghép adapter. Domain và Application không biết đến nó.

### Bước 4: Rào chắn cho aggregate

`Repositories_of_aggregates_are_never_behind_a_cache` resolve `IOrderRepository`, `ICustomerRepository`, `ICartRepository` ở cả hai chế
độ (in-memory, EF) và đòi đúng adapter gốc. Test cố ý chặt: muốn bọc repository (ví dụ log) thì phải sửa test, và nhờ vậy phải nghĩ lại.

### Bước 5: Cùng ý tưởng cho use case (chỉ trong test)

```csharp
services.Decorate(typeof(ICommandHandler<,>), typeof(AuditingCommandHandler<,>));   // một dòng, mọi command handler
```

`HandlerDecorationTests` cho thấy decorator open generic bọc **handler**, còn pipeline behavior (Lab 15) bọc **bên ngoài**. Một
command sai bị `ValidationBehavior` chặn và **không bao giờ** tới decorator. Production không dùng cách này vì `LoggingBehavior` đã
làm đúng việc đó.

```powershell
dotnet test   # solution: 472 xanh (33 test integration cần Docker)
```

## ⚖️ So sánh phương án

| | Sửa thẳng code | **Decorator quanh port** ✅ | Pipeline behavior (Lab 15) | Middleware ASP.NET Core | `HttpClient` + resilience handler |
|---|---|---|---|---|---|
| Bọc cái gì | — | Một **interface** bất kỳ | Mọi **use case** đi qua dispatcher | Mọi **HTTP request** | Mọi **lời gọi HTTP** của một client |
| Ở đâu | Trong handler/adapter | Infrastructure (ghép bằng DI) | Application | Api | Infrastructure |
| Biết gì về lời gọi | Mọi thứ | Tham số có kiểu (`OrderId`, `Money`) | `TRequest` chung chung | `HttpContext` | `HttpRequestMessage` |
| Gọi ra ngoài **bên trong** handler | ✅ | ✅ | ❌ không thấy | ❌ không thấy | ✅ (chỉ khi port gọi qua HTTP) |
| Đổi thứ tự / bật tắt | Sửa code | Đổi dòng `Decorate` | Đổi dòng `AddScoped` | Đổi dòng `Use…` | Cấu hình pipeline |
| Bẫy | Lặp code, luật chìm | Thứ tự `Decorate`; lifetime; cache nhầm aggregate | Không chạm được port | Không biết use case | Retry cả POST không idempotent |

**Khi nào chọn cách nào:**
- **Pipeline behavior** cho việc của **use case**: log mỗi command, validate, transaction, xử lý concurrency (Lab 15, 18).
- **Decorator quanh port** cho việc của **một phụ thuộc**: cache giá, retry cổng thanh toán, đo thời gian gọi kho. Pipeline không
  nhìn thấy những lời gọi này vì chúng nằm *bên trong* handler.
- **Middleware** cho việc của **HTTP**: exception → Problem Details (Lab 19), auth, CORS.
- Nếu adapter thật gọi HTTP, ở production hãy dùng `Microsoft.Extensions.Http.Resilience` (Polly) cho retry, timeout và circuit
  breaker. Đó cũng là decorator (`DelegatingHandler`), chỉ là đã được viết sẵn và test kỹ. Lab tự viết để thấy bản chất, và vì
  quyết định "retry lỗi nào" là của ta, không thư viện nào biết thay.

**Decorator khác Chain of Responsibility (Lab 24) và Proxy ở đâu?** Ba pattern cùng cấu trúc "giữ tham chiếu tới object kế
tiếp". Handler CoR **được dừng** luồng. Decorator **luôn** gọi object nó bọc và chỉ thêm việc. Proxy tự quản lý vòng đời object
thật, còn decorator do client (ở đây là DI) ghép.

## 💥 Break & Fix

**Kịch bản 1: cache nhầm aggregate (đúng như SPEC).** "Customer đọc nhiều quá, cache luôn cho nhanh":

```csharp
public sealed class CachedCustomerRepository(ICustomerRepository inner) : ICustomerRepository
{
    private static readonly ConcurrentDictionary<CustomerId, Customer> Cache = new();

    public async Task<Customer?> GetAsync(CustomerId id, CancellationToken ct = default)
    {
        if (Cache.TryGetValue(id, out var cached)) return cached;
        var customer = await inner.GetAsync(id, ct);
        if (customer is not null) Cache[id] = customer;
        return customer;
    }

    public Task AddAsync(Customer customer, CancellationToken ct = default) => inner.AddAsync(customer, ct);
}
// DependencyInjection.cs: services.Decorate<ICustomerRepository, CachedCustomerRepository>();
```

Kết quả là 3 test đỏ:

```
DecoratorRegistrationTests.Repositories_of_aggregates_are_never_behind_a_cache (×2: in-memory, EF)
PostgresApiTests.What_one_request_changes_on_a_customer_is_what_the_database_keeps
  stored.PaidOrders should be 1 but was 0
```

Chuyện gì đã xảy ra:
1. Request đặt đơn load khách bằng DbContext A và bỏ vào cache.
2. Request thanh toán dùng DbContext B nhưng nhận **bản trong cache**, một object B không theo dõi.
3. `RecordPaidOrder` sửa object đó, `SaveChanges` của B không thấy gì để lưu.
4. Trong DB, khách **vẫn là "mua lần đầu", không có điểm**. Lần deploy sau, hoặc trên server thứ hai, khách lại nhận ưu đãi
   WELCOME-VIP.

Ở chế độ in-memory, mọi test nghiệp vụ vẫn xanh, vì cache và repository trả về **cùng một object**. Chỉ test trên PostgreSQL thật
bắt được lỗi. **Fix:** bỏ decorator. Nếu đọc khách hàng thật sự chậm, hãy cache **read model** (Lab 17) cho màn hình, còn use case
sửa aggregate thì luôn load mới.

**Kịch bản 2: retry mọi lỗi.** Trong `RetryingPaymentGateway`, đổi `catch (PaymentGatewayUnavailableException)` thành
`catch (Exception)` ("lỗi gì cũng thử lại cho chắc"):

```
PaymentGatewayDecoratorTests.A_timeout_is_not_retried_the_refund_may_already_have_gone_through
  _provider.Refunds.Count should be 1 but was 2      ← khách được hoàn tiền HAI lần
```

**Fix:** chỉ retry lỗi chắc chắn "chưa làm gì". Muốn retry cả timeout thì cần **idempotency key** mà nhà cung cấp hiểu, ví dụ
`refund:{orderId}`, để lần gọi thứ hai không trả tiền nữa. Đó là thay đổi hợp đồng của port, không phải việc một decorator tự thêm
được (Lab 28 trở lại với idempotency).

**Kịch bản 3: đổi thứ tự `Decorate`** (đây cũng là TODO của `start/`). Đặt `RetryingPaymentGateway` trước `LoggingPaymentGateway`
thì chỉ còn một dòng log Information cho cả ba lần thử. Test `Every_attempt_is_logged…` đỏ: mong đợi
`[Warning, Warning, Information]`, nhận `[Information]`.

## 🔭 Quan sát

- `CachedCatalogPricesTests.A_price_change_shows_once_the_cached_price_expires`: ở giây 59 vẫn giá cũ, ở giây 60 có giá mới.
  `FakeTimeProvider` tua đồng hồ nên không test nào phải `Thread.Sleep`.
- `Retries_wait_as_configured_on_the_injected_clock`: lần retry chờ đúng 5 giây "giả". `Task.Delay(delay, timeProvider, ct)` có từ
  .NET 8.
- `Every_attempt_is_logged…` chạy **qua dispatcher** với `RefundOrderCommand`. Handler hoàn tiền (Lab 16) không đổi một dòng nào mà
  vẫn được retry và log.
- Cache này là **cục bộ của từng instance**. Chạy 3 server thì có 3 cache, mỗi cái hết hạn một lúc. Với giá, điều đó chấp nhận được
  (tối đa 1 phút). Dữ liệu cần nhất quán giữa các server thì dùng cache phân tán và xoá cache bằng event (Module 4).
- Log lần thử thất bại ở mức Warning. Hướng dẫn Retry pattern của Microsoft gợi ý: các lần đầu ghi Information, chỉ lần **cuối cùng**
  thất bại mới ghi Error, để tránh báo động giả. Bạn có thể cải tiến theo hướng đó.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ.
- [ ] Giải thích được vì sao **lệnh `Decorate` cuối cùng là lớp ngoài cùng**.
- [ ] Nói được vì sao cache giá thì được, còn cache `ICustomerRepository` thì không.
- [ ] Nói được vì sao retry 503 an toàn, còn retry timeout thì không.

## 🎤 Góc phỏng vấn

<details><summary>1. Decorator pattern là gì? Ví dụ trong .NET?</summary>

Một object **cùng interface** bọc object khác, thêm hành vi trước hoặc sau rồi gọi tiếp. Client không biết mình đang dùng bản bọc.
Ví dụ: `BufferedStream` bọc `Stream`, `DelegatingHandler` của `HttpClient`, `CachedCatalogPrices` và `RetryingPaymentGateway` của lab.
</details>

<details><summary>2. Decorator khác pipeline behavior (MediatR / dispatcher) thế nào?</summary>

Pipeline behavior là decorator **chung cho mọi use case**: chỉ biết `TRequest`, và bọc ngoài handler. Decorator quanh port bọc **một
phụ thuộc cụ thể**, biết tham số có kiểu, và thấy được những lời gọi nằm *bên trong* handler. Việc của use case (validate,
transaction) dùng pipeline. Việc của một phụ thuộc (cache, retry) dùng decorator quanh port.
</details>

<details><summary>3. Đăng ký decorator trong DI của .NET thế nào?</summary>

DI mặc định không có `Decorate`. Có hai cách:
- Đăng ký bằng factory: `services.AddSingleton<IX>(sp => new Decorator(sp.GetRequiredService<Real>()))`.
- Dùng **Scrutor** `Decorate<IX, Decorator>()`: bọc cái đã đăng ký, giữ lifetime, hỗ trợ open generic. Lệnh cuối là lớp ngoài cùng.
</details>

<details><summary>4. Có nên cache repository không?</summary>

Không nên cache repository của aggregate mà use case load ra để **sửa**:
- Use case cần trạng thái hiện tại.
- Với EF, object lấy từ cache không được DbContext của request này theo dõi, nên thay đổi bị mất mà không báo lỗi.

Nên cache read model hoặc reference data, có TTL, và được nghiệp vụ đồng ý mức trễ.
</details>

<details><summary>5. Retry an toàn khi nào?</summary>

Khi thao tác **idempotent**, hoặc khi chắc chắn lần trước **chưa làm gì** (503, connection refused). Timeout thì không chắc, nên
cần idempotency key. Nên có giới hạn số lần, backoff và circuit breaker. Không retry lồng nhiều tầng: tầng dưới fail nhanh, tầng trên
quyết định.
</details>

**Mẫu STAR:**
> **S:** 12.12, Catalog quá tải vì checkout hỏi giá liên tục, cổng thanh toán thỉnh thoảng 503 làm hoàn tiền thất bại. Yêu cầu là
> không sửa domain hay handler. **T:** Thêm cache, retry, log mà không đụng luật nghiệp vụ. **A:** Viết ba decorator quanh hai port
> và ghép bằng Scrutor. Retry chỉ lỗi 503, không retry timeout. Có test chốt thứ tự `Retrying(Logging(provider))`, và một rào chắn
> cấm cache repository của aggregate. **R:** Handler không đổi dòng nào. Phát hiện trước khi lên production rằng "cache Customer" làm
> mất điểm thưởng, và "retry mọi lỗi" hoàn tiền hai lần.

## 📚 Đọc thêm

- ⭐ [Decorator — Refactoring.Guru](https://refactoring.guru/design-patterns/decorator) — Component / Concrete Component / Base
  Decorator / Concrete Decorators; ưu nhược điểm; so với Adapter, Proxy, Chain of Responsibility, Strategy.
- ⭐ [Scrutor (GitHub)](https://github.com/khellang/Scrutor) — `Scan` và `Decorate`; ví dụ decorate hai lớp và thứ tự kết quả.
- [Retry pattern — Azure Architecture Center](https://learn.microsoft.com/en-us/azure/architecture/patterns/retry) — ba chiến
  lược, idempotency, log thế nào, retry lồng nhiều tầng, khi nào **không** dùng.
- [Cache-Aside pattern — Azure Architecture Center](https://learn.microsoft.com/en-us/azure/architecture/patterns/cache-aside) —
  đọc–trượt–nạp, thời hạn, tính nhất quán, cache cục bộ khi chạy nhiều instance.

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| `DecorationException` lúc khởi động | Gọi `Decorate` khi service gốc **chưa** được đăng ký | `Decorate` sau mọi `Add…` của service đó (hoặc `TryDecorate` nếu service là tuỳ chọn) |
| Decorator âm thầm "không chạy" | Có chỗ đăng ký lại service **sau** `Decorate` (đăng ký cuối thắng) | Đặt các dòng `Decorate` ở cuối phần ghép; test resolve ra đúng kiểu (`ShouldBeOfType<CachedCatalogPrices>`) |
| Thứ tự lớp ngược mong đợi | Quên rằng lệnh `Decorate` cuối là lớp **ngoài cùng** | Viết comment `Outer(Inner(real))` cạnh các dòng; có test thứ tự |
| Decorator singleton giữ `DbContext` cũ (captive dependency) | Decorator nhận dependency scoped nhưng bị đăng ký singleton | `Decorate` giữ lifetime của service gốc; đừng tự đăng ký lại decorator với lifetime khác |
| Khách mất điểm, vẫn "mua lần đầu" | Cache repository của aggregate | Chỉ cache read model / reference data (💥 1) |
| Khách được hoàn tiền hai lần | Retry cả timeout / lỗi không rõ kết quả | Chỉ retry lỗi "chưa làm gì"; idempotency key (💥 2) |
| Decorator nuốt lỗi | `catch` mà không `throw` | Decorator không đổi kết quả: log xong thì `throw;` |
| Test chậm vì chờ backoff thật | `Task.Delay(200)` cứng | Đưa `TimeProvider` + options vào, test dùng `FakeTimeProvider` / `Immediate` |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md): 30 câu, đạt **≥ 25/30**.
