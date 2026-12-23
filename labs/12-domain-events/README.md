# Lab 12 — Domain Events: "Đặt hàng xong phải gửi mail và cộng điểm"

> Module 1 · ~3 giờ · Yêu cầu: Lab 11 · Jira: `TECH-188`

## 🎫 Ticket

> **SF-1108** · Người báo: **Linh (Marketing)** + **Support** · Ưu tiên: **High**
>
> "**Khi** đơn được đặt: gửi mail xác nhận cho khách và **xoá giỏ hàng**. **Khi** đơn được **thanh toán** (không phải lúc
> đặt!): cộng 1 điểm cho mỗi 10.000 đ. Bản thử của dev gọi SMTP ngay trong `Order.Place()` — hôm database lỗi, khách vẫn nhận
> mail 'đã nhận đơn' cho một đơn **không hề tồn tại**."

**Nhiệm vụ:** aggregate **ghi lại** domain event (`OrderPlaced`, `OrderPaid`, `OrderShipped`, `OrderCancelled`,
`CustomerRegistered`); application **phát** chúng **sau khi lưu thành công** tới các handler. 22 test đỏ phải xanh.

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

### Đặt tên: việc đã xảy ra, không phải việc sắp làm

| | Command | Domain event |
|---|---|---|
| Tên | `PlaceOrder`, `CancelOrder` (mệnh lệnh) | `OrderPlaced`, `OrderCancelled` (quá khứ) |
| Nghĩa | Yêu cầu, **có thể bị từ chối** | Sự thật, không từ chối được |
| Số bên xử lý | Đúng **một** | 0, 1 hoặc **nhiều** |
| Ai đặt tên theo ai | Theo việc bên **nhận** phải làm | Theo việc bên **phát** vừa trải qua |

Ba cái tên hay gây tranh luận:

- `SendEmailRequested`: thì quá khứ nhưng vẫn là **command trá hình**, vì bên phát đang ra lệnh cho đúng một bên nhận. Phát
  `OrderPlaced`, để handler tự quyết là gửi mail. Câu hỏi thử: *không ai nghe event này thì bên phát có coi là hỏng không?* Có →
  đó là command.
- `OrderPlacing` ("sắp đặt", kiểu `Closing`/`Closed` của .NET, handler có quyền chặn): việc **chưa** xảy ra nên chưa phải domain
  event. Muốn chặn thì đặt luật ở chỗ có quyền từ chối: guard trong aggregate, hoặc policy như `UnpaidOrdersPolicy` (Lab 10).
- `OrderUpdated`: đúng thì nhưng không nói **chuyện gì** xảy ra (Lab 02).

Tên **handler** thì ghép phản ứng với lý do: `ClearCart` + `When` + `OrderPlaced`. Tránh `OrderPlacedHandler`: event thứ hai cần phản
ứng là tên đó hết nghĩa, và mọi việc dồn vào một class.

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

### Một event, nhiều handler

`OrderPlaced` có hai handler: gửi mail và dọn giỏ. Bốn nguyên tắc:

1. **Mỗi handler một phản ứng.** Gửi mail và dọn giỏ thay đổi vì lý do khác nhau, lỗi theo cách khác nhau.
2. **Không dựa vào thứ tự.** Dispatcher gọi theo thứ tự đăng ký trong DI, một chi tiết mà không ai đọc handler nhìn thấy. Nếu B phải
   chạy sau A thì B phản ứng với **kết quả của A**: A xong thì có event mới, B nghe event đó. Quy trình dài hơn → saga (Lab 31).
3. **Một handler lỗi không nên kéo handler khác hỏng theo.** Dispatcher của lab này **chưa** làm được điều đó, xem dưới.
4. **Chạy lại không gây hại** (idempotent), nếu hệ thống có retry. Dọn giỏ đã trống thì không sao; cộng điểm hai lần thì có
   (Lab 28: inbox, Lab 36: sổ điểm).

Dispatcher ở Bước 3 gọi lần lượt và **dừng ở lỗi đầu tiên**. Vì phát sau commit nên lúc đó đơn đã lưu:

```mermaid
sequenceDiagram
    participant K as Khách
    participant H as CheckoutCartHandler
    participant M as SendOrderConfirmation…
    participant C as ClearCart…
    K->>H: Đặt hàng
    H->>H: Lưu đơn ✅
    H->>M: OrderPlaced
    M--xH: SMTP chết ❌
    Note over C: không bao giờ được gọi
    H-->>K: lỗi 500
    K->>H: "Bị lỗi à, bấm lại"
    H->>H: Lưu đơn thứ HAI
```

`FailingHandlerTests` (3 test) chốt đúng hành vi này, để bạn thấy nó chứ không phải để khen nó. Cách xử lý nằm ở ⚖️ và 💥 kịch bản 2.

### Domain event vs Integration event

Domain event: trong một process/bounded context, dùng type của domain. Integration event: gửi **sang context/service khác**
qua message broker, là hợp đồng công khai (Published Language — Lab 04), chỉ gửi sau khi commit. Khi Loyalty tách thành
service riêng (Module 4), `OrderPaid` sẽ được "dịch" thành integration event `OrderPaidV1` (Lab 28).

## 🛠️ Giải quyết

```powershell
cd labs/12-domain-events/start
dotnet test   # 22 đỏ — TODO ở AggregateRoot.cs, Order.cs, Application/Common/DomainEvents.cs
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
dotnet test   # solution: 177 test xanh
dotnet run --project src/ShopFlow.Api   # đặt đơn → xem log "E-mail to ..."
```

## ⚖️ So sánh phương án: một handler lỗi thì sao?

| | Dừng ở lỗi đầu (**lab này**) | Chạy hết rồi gom lỗi | Handler tự bắt lỗi, ghi log | Outbox + mỗi handler một queue |
|---|---|---|---|---|
| Handler khác | Không chạy | Vẫn chạy | Vẫn chạy | Độc lập hoàn toàn |
| Request | Báo lỗi dù đơn đã lưu | Báo lỗi dù đơn đã lưu | Thành công | Thành công |
| Việc bị lỗi | Mất | Mất | Mất, chỉ còn log | Được **retry** |
| Chi phí | 0 | Vài dòng | Vài dòng mỗi handler | Bảng outbox, worker/broker, handler phải idempotent |
| Hợp với | Học, prototype | Handler độc lập, lỗi phải được thấy | Việc **mất được** (mail xác nhận) | Việc **không được mất** (hoàn tiền, cộng điểm, giữ hàng) |

Hỏi về từng phản ứng, không phải về dispatcher: **mất nó thì có sao không?** Mất được → log là đủ. Không được mất → đưa qua outbox
(Lab 28), và nếu nhiều bên cùng nghe thì mỗi bên một queue (Lab 36). ShopFlow giữ dispatcher đơn giản cho các phản ứng trong
process.

> Còn một khoảng hở thật ở các lab sau: `IssueRefundWhenOrderRefunded` (từ Lab 18) gọi cổng thanh toán bằng chính dispatcher này. Lab 25
> thêm decorator thử lại tối đa 3 lần cho lỗi tạm thời (503), nhưng chỉ **trong request đó**. Cổng chết lâu hơn, timeout, hoặc process
> chết giữa chừng thì đơn đã ghi "hoàn tiền" mà tiền có thể chưa đi, và không ai thử lại sau đó. Theo bảng trên, nó nên thuộc cột nào?

## 💥 Break & Fix

**Kịch bản 1: gửi mail trong aggregate**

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

**Kịch bản 2: SMTP chết, khách đặt hai đơn**

1. Chạy `FailingHandlerTests` ở `solution/`: xanh. Đọc `So_a_customer_who_tries_again_orders_twice`: khách thấy lỗi, giỏ còn nguyên,
   bấm lại → **2 đơn**.
2. Sửa `DomainEventDispatcher` thành "chạy hết rồi gom lỗi":
   ```csharp
   List<Exception> failures = [];
   foreach (var domainEvent in domainEvents)
   {
       var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(domainEvent.GetType());
       foreach (var handler in services.GetServices(handlerType))
       {
           try
           {
               await (Task)handlerType.GetMethod(nameof(IDomainEventHandler<IDomainEvent>.HandleAsync))!
                   .Invoke(handler, [domainEvent, ct])!;
           }
           catch (Exception failure) when (failure is not OperationCanceledException)
           {
               failures.Add(failure);   // remember it, let the next handler run
           }
       }
   }
   if (failures.Count > 0) throw new AggregateException("Some domain event handlers failed.", failures);
   ```
3. `dotnet test` → **2 đỏ**, và lần này đỏ là tin tốt, vì hành vi xấu đã biến mất:
   - `A_failing_handler_stops_the_next_ones_…`: `CartIsEmpty` should be `False` but was `True` (giỏ **đã** được dọn).
   - `So_a_customer_who_tries_again_orders_twice`: `DomainException: An empty cart cannot be checked out.` (không còn đơn thứ hai).
   - `Which_handlers_ran_before_…` vẫn xanh: thứ tự đăng ký không còn quan trọng.
4. Vẫn chưa xong: khách vẫn thấy **lỗi** cho một đơn đã lưu. Bỏ sửa ở bước 2, thay bằng `try/catch` + log quanh `email.SendAsync` trong
   `SendOrderConfirmationWhenOrderPlaced` → **3 đỏ**, đều là "should throw … but did not": checkout thành công. Đổi lại, mail đó mất
   hẳn. Với mail xác nhận thì chấp nhận được; với hoàn tiền thì không.
5. Trả code về như cũ, hoặc giữ cách bạn chọn và viết lại 3 test cho đúng hành vi mới.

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
- [ ] Nói được chuyện gì xảy ra khi handler đầu tiên lỗi, và chọn được cách xử lý cho từng loại phản ứng.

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

<details><summary>6. Một domain event có nhiều handler: một handler lỗi thì sao?</summary>

Tuỳ dispatcher. Gọi tuần tự thì các handler sau không chạy, và nếu phát sau commit thì request báo lỗi dù dữ liệu đã lưu, người dùng
thử lại có thể tạo bản ghi thứ hai. Phân loại theo từng phản ứng: mất được thì bắt lỗi và log; không được mất thì đưa qua outbox,
mỗi handler một queue để retry riêng, và handler phải idempotent.
</details>

<details><summary>7. Handler B phải chạy sau handler A thì làm thế nào?</summary>

Không dựa vào thứ tự đăng ký DI. Nếu B cần kết quả của A thì B không phản ứng với event gốc mà với event do A sinh ra. Nếu là quy
trình nhiều bước, có timeout hoặc bù trừ thì dùng saga/process manager. Còn nếu A và B phải cùng thành công thì có thể chúng thuộc
cùng một use case hoặc một transaction, không phải hai handler.
</details>

<details><summary>8. Event tên <code>OrderPlacing</code> hay <code>SendEmailRequested</code> có ổn không?</summary>

`OrderPlacing` là việc chưa xảy ra; nếu handler có quyền chặn thì luật đó nên nằm ở guard của aggregate hoặc domain service.
`SendEmailRequested` là command trá hình: bên phát mong đúng một bên làm đúng một việc. Domain event kể điều đã xảy ra với bên phát và
không quan tâm ai nghe.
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
| Handler thứ hai "thỉnh thoảng" không chạy | Handler trước nó ném lỗi, dispatcher dừng | Xem ⚖️: gom lỗi, log, hoặc outbox |
| Đổi thứ tự đăng ký DI để "sửa" bug | Handler ngầm phụ thuộc nhau | Event mới cho bước sau, hoặc saga |
| Tin rằng "sau commit" là an toàn tuyệt đối | Crash giữa lưu và phát | Outbox (Lab 28) |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) — 30 câu, đạt **≥ 25/30**.
