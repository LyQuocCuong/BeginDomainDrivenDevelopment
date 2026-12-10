# Lab 12 — Domain Events: "Đặt hàng xong phải gửi mail và cộng điểm"

> Module 1 · ~3 giờ · Yêu cầu: Lab 11 · Jira: `TECH-188`

## 🎫 Ticket

> **SF-1108** · Người báo: **Linh (Marketing)** + **Support** · Ưu tiên: **High**
>
> "**Khi** đơn được đặt: gửi mail xác nhận cho khách và **xoá giỏ hàng**. **Khi** đơn được **thanh toán** (không phải lúc
> đặt!): cộng 1 điểm cho mỗi 10.000 đ. Bản thử của dev gọi SMTP ngay trong `Order.Place()` — hôm database lỗi, khách vẫn nhận
> mail 'đã nhận đơn' cho một đơn **không hề tồn tại**."

**Nhiệm vụ:** aggregate **ghi lại** domain event (`OrderPlaced`, `OrderPaid`, `OrderShipped`, `OrderCancelled`,
`CustomerRegistered`); application **phát** chúng **sau khi lưu thành công** tới các handler. 19 test đỏ phải xanh.

## 🔍 Vì sao vấn đề này xảy ra

### Chữ "khi" trong yêu cầu = domain event

"**Khi** đơn được đặt thì…", "**khi** thanh toán thì…" — nghiệp vụ đang mô tả **phản ứng với điều đã xảy ra**. Domain event
biến điều đó thành một khái niệm trong code:

```csharp
public sealed record OrderPlaced(OrderId OrderId, CustomerId CustomerId, Money AmountDue) : IDomainEvent;
```

- Tên **thì quá khứ** (đã xảy ra, không thể từ chối) — khác command `PlaceOrder` (yêu cầu, có thể bị từ chối).
- **Bất biến**, chỉ chứa **ID và value** (không chứa aggregate).
- Thuộc **Ubiquitous Language** — Event Storming ở Lab 02 chính là tìm các event này.

### Vì sao không gọi thẳng trong `Order.Place()`

| Gọi SMTP / cộng điểm trong aggregate | Domain event |
|---|---|
| Domain phụ thuộc hạ tầng (SMTP) — phá Dependency Rule | Domain chỉ ghi lại sự thật |
| Mail đi **trước** khi lưu → DB lỗi vẫn có mail (bug của ticket) | Phát **sau** khi lưu thành công |
| `Order` phải biết Cart, Customer, Loyalty | Order không biết ai quan tâm; thêm phản ứng = thêm handler |
| Sửa nhiều aggregate trong một transaction | Mỗi handler một transaction (Lab 09) |

### Raise vs Dispatch — hai trường phái

| | Udi Dahan (2009): static `DomainEvents.Raise` | Jimmy Bogard (2014): **collect & dispatch** |
|---|---|---|
| Aggregate làm gì | Gọi static class → handler chạy **ngay** | Thêm event vào danh sách của chính nó |
| Ai phát | Chính lời gọi `Raise` | Application / hạ tầng, quanh lúc lưu |
| Test | Phải đăng ký callback tĩnh | Chỉ cần đọc `order.DomainEvents` |
| Rủi ro | Side effect chạy trước khi biết lưu được không; static + async khó | Phải nhớ phát (ShopFlow: application service) |

ShopFlow dùng **collect & dispatch** qua base class `AggregateRoot<TId>`:

```csharp
public abstract class AggregateRoot<TId>(TId id) : Entity<TId>(id) where TId : struct, IEquatable<TId>
{
    private readonly List<IDomainEvent> _domainEvents = [];
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();
    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);
    public IReadOnlyList<IDomainEvent> PullDomainEvents() { var e = _domainEvents.ToList(); _domainEvents.Clear(); return e; }
}
```

### Phát trước hay sau khi commit?

| Phát **trước** commit (Bogard, eShop + MediatR) | Phát **sau** commit (Khorikov, **ShopFlow**) |
|---|---|
| Handler chạy trong **cùng transaction** → tất cả hoặc không | Mỗi handler một transaction → eventual consistency |
| Handler gửi mail rồi commit lỗi → mail đã đi | Chỉ phát khi đơn **chắc chắn** đã lưu |
| Hợp với handler chỉ sửa DB cùng database | Hợp với side effect ra ngoài (mail, API) |
| | Rủi ro: process chết giữa lưu và phát → mất event → **Outbox** (Lab 28) |

### Domain event vs Integration event

Domain event: trong một process/bounded context, dùng type của domain. Integration event: gửi **sang context/service khác**
qua message broker, là hợp đồng công khai (Published Language — Lab 04), chỉ gửi sau khi commit. Khi Loyalty tách thành
service riêng (Module 4), `OrderPaid` sẽ được "dịch" thành integration event `OrderPaidV1` (Lab 28).

## 🛠️ Giải quyết

```powershell
cd labs/12-domain-events/start
dotnet test   # 19 đỏ — TODO ở AggregateRoot.cs, Order.cs, Application/Common/DomainEvents.cs
```

### Bước 1 — `AggregateRoot<TId>`: ghi lại và trao event

`Raise` thêm vào danh sách; `PullDomainEvents` trả **bản sao** và xoá (mỗi event chỉ phát một lần). `Order`, `Cart`,
`Customer` giờ kế thừa `AggregateRoot<TId>`.

### Bước 2 — `Order` raise ở đúng chỗ

Chỉ raise **sau khi** mọi guard đã qua và state đã đổi — command bị từ chối thì không có event:

```csharp
Price = quote;
Status = OrderStatus.AwaitingPayment;
Raise(new OrderPlaced(Id, CustomerId, AmountDue));
```

Tương tự `OrderPaid` (ConfirmPayment), `OrderShipped`, `OrderCancelled`. `Customer.Register` raise `CustomerRegistered`;
`Reconstitute` **không** (Lab 11).

### Bước 3 — `DomainEventDispatcher`

```csharp
foreach (var domainEvent in domainEvents)
{
    var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(domainEvent.GetType());
    foreach (var handler in services.GetServices(handlerType))
        await (Task)handlerType.GetMethod("HandleAsync")!.Invoke(handler, [domainEvent, ct])!;
}
```

(Lab 14 viết lại dispatcher gọn hơn, không reflection mỗi lần, cùng với command/query dispatcher.)

### Bước 4 — Đọc handler và chỗ phát

- `SendOrderConfirmationWhenOrderPlaced`, `ClearCartWhenOrderPlaced` (`IDomainEventHandler<OrderPlaced>`),
  `AwardLoyaltyPointsWhenOrderPaid` (`IDomainEventHandler<OrderPaid>`) — tất cả ở **Application**.
- Port `IEmailSender` (Application) ← adapter `InMemoryEmailSender` (Infrastructure, log + nhớ mail).
- Application service: `await orders.SaveChangesAsync(ct); await events.DispatchAsync(order.PullDomainEvents(), ct);`

```powershell
dotnet test   # solution: 174 test xanh
dotnet run --project src/ShopFlow.Api   # đặt đơn → xem log "E-mail to ..."
```

## 💥 Break & Fix

1. "Cho nhanh", dev gửi mail ngay trong domain:
   ```csharp
   // Order.Place(...)
   new System.Net.Mail.SmtpClient("localhost").Send("shop@shopflow.vn", CustomerEmail.Value, "Order received", "...");
   ```
2. `dotnet test` → `Domain_does_not_depend_on_frameworks` **đỏ** (`System.Net.Mail`), và hàng loạt test domain đỏ vì không có
   SMTP server — domain không còn test được độc lập.
3. Kể cả khi có SMTP: test `No_email_is_sent_when_saving_the_order_fails` mô tả đúng bug của ticket — với cách gọi thẳng, mail
   đi trước khi biết lưu có thành công.
4. **Fix:** `Raise(new OrderPlaced(...))`; handler ở Application gửi mail qua port `IEmailSender`, được phát **sau** khi lưu.

## 🔭 Quan sát

- Trong `The_life_of_an_order_is_told_by_its_events`: chuỗi `OrderPlaced → OrderPaid → OrderShipped` — đọc như timeline Event
  Storming của Lab 02.
- Đặt breakpoint ở `DomainEventDispatcher`: một `OrderPlaced` → **hai** handler (mail, xoá giỏ). Thêm phản ứng mới không phải
  sửa `Order`.
- `Customer.LoyaltyPoints` vẫn là 0 sau khi đặt, thành 500 sau khi thanh toán 5.000.000 đ.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ.
- [ ] Domain không biết SMTP, Cart repository hay Loyalty.
- [ ] Giải thích được raise vs dispatch, trước vs sau commit, và rủi ro còn lại (→ Outbox).
- [ ] Phân biệt domain event với integration event.

## 🎤 Góc phỏng vấn

<details><summary>1. Domain event là gì? Đặt tên thế nào?</summary>

Một sự kiện đã xảy ra trong domain mà chuyên gia nghiệp vụ quan tâm. Tên thì quá khứ (`OrderPlaced`), bất biến, chứa dữ liệu
cần thiết (ID, value), thuộc Ubiquitous Language. Thường xuất hiện sau chữ "khi" trong yêu cầu.
</details>

<details><summary>2. Vì sao "collect then dispatch" tốt hơn static DomainEvents.Raise?</summary>

Aggregate không có side effect ẩn, dễ test (đọc danh sách event), quyết định thời điểm phát nằm ở application/hạ tầng (sau khi
lưu thành công hoặc trong transaction), tránh static state và vấn đề với async.
</details>

<details><summary>3. Phát domain event trước hay sau khi commit?</summary>

Trước: handler cùng transaction, nhất quán mạnh, nhưng side effect ra ngoài (mail) có thể xảy ra dù commit lỗi. Sau: chỉ phát
khi chắc chắn đã lưu, các handler eventual consistency; rủi ro mất event nếu crash → Outbox pattern lưu event cùng transaction
rồi phát bằng background worker.
</details>

<details><summary>4. Domain event khác integration event thế nào?</summary>

Domain event: in-process, trong một bounded context, có thể thay đổi tự do. Integration event: vượt ranh giới service qua
broker, là hợp đồng có version, phát sau khi commit, thường bất đồng bộ. Domain event có thể được chuyển thành integration
event.
</details>

<details><summary>5. Handler của domain event đặt ở layer nào?</summary>

Application (điều phối side effect: gọi repository khác, gửi mail qua port). Domain chỉ định nghĩa và raise event.
</details>

**Mẫu STAR:**
> **S:** Mail xác nhận gửi từ trong `Order.Place()`; DB lỗi khách vẫn nhận mail cho đơn không tồn tại. **T:** Tách phản ứng
> khỏi nghiệp vụ lõi và chỉ phản ứng với điều đã thực sự lưu. **A:** Aggregate ghi lại domain event (`AggregateRoot.Raise`),
> application phát sau khi lưu qua dispatcher tới handler (mail, xoá giỏ, cộng điểm), test convention cho event. **R:** Hết
> mail ma; thêm phản ứng mới không phải sửa `Order`; còn lại rủi ro crash giữa chừng → Outbox ở Lab 28.

## 📚 Đọc thêm

- ⭐ [Domain Events – Salvation — Udi Dahan](https://udidahan.com/2009/06/14/domain-events-salvation/) — bài kinh điển, static `DomainEvents`.
- ⭐ [A better domain events pattern — Jimmy Bogard](https://lostechies.com/jimmybogard/2014/05/13/a-better-domain-events-pattern/) — collect & dispatch.
- ⭐ [Domain events: design and implementation — Microsoft](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/domain-events-design-implementation) — domain vs integration event, phát trước/sau `SaveChanges`.
- [Domain events: simple and reliable solution — Vladimir Khorikov](https://enterprisecraftsmanship.com/posts/domain-events-simple-reliable-solution/) — vì sao nên commit rồi mới phát.

## 🧯 Lỗi thường gặp

| Lỗi / hiểu lầm | Nguyên nhân | Cách sửa |
|---|---|---|
| Đặt tên `PlaceOrderEvent`, `OrderUpdate` | Nhầm event với command / CRUD | Thì quá khứ, nghĩa nghiệp vụ: `OrderPlaced` |
| Raise trước khi kiểm tra guard | Event cho việc chưa xảy ra | Raise sau khi state đã đổi |
| Event chứa cả `Order` | Rò aggregate, dữ liệu thay đổi sau đó | Chỉ ID + value cần thiết |
| Quên `PullDomainEvents` → phát hai lần | Danh sách không được xoá | Pull = lấy + xoá |
| Handler đặt trong Domain | Domain dính hạ tầng | Handler ở Application, dùng port |
| Cộng điểm khi `OrderPlaced` | Nghe nhầm yêu cầu | Đọc kỹ "khi nào": khi **thanh toán** → `OrderPaid` |
| Tin rằng "sau commit" là an toàn tuyệt đối | Crash giữa lưu và phát | Outbox (Lab 28) |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) — 30 câu, đạt **≥ 25/30**.
