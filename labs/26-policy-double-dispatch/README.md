# Lab 26 — Policy & Double Dispatch: "Luật huỷ đơn khác nhau tuỳ người huỷ là khách, admin hay hệ thống"

> Module 3 · ~3 giờ · Yêu cầu: Lab 25 · Jira: `TECH-202`

## 🎫 Ticket

> **SF-2601** · Người báo: **Thảo (Trưởng nhóm CSKH)** · Ưu tiên: **Highest** (có yếu tố bảo mật)
>
> "Hôm qua một khách **huỷ được đơn của người khác**: chỉ cần biết mã đơn rồi gọi `POST /orders/{id}/cancel`. Từ nay:
> 1. **Khách** chỉ huỷ được **đơn của chính mình**.
> 2. **Nhân viên CSKH** huỷ được đơn của bất kỳ ai, nhưng **bắt buộc ghi lý do**, vì khách sẽ đọc lý do đó trong e-mail.
> 3. **Hệ thống** tự huỷ đơn **chưa thanh toán sau 24 giờ** (luật bù trừ đã hứa ở Lab 09), **không sớm hơn một phút**."
>
> Bình luận của anh Nam (Kế toán): "Đơn đã thanh toán thì ai cũng không được huỷ, phải hoàn tiền (Lab 18)."

**Nhiệm vụ:**
- Viết luật "ai được huỷ" thành **Policy** trong Domain (`ICancellationPolicy`), một class cho mỗi kiểu người huỷ.
- Gọi bằng **double dispatch**: `order.Cancel(policy)`, rồi order gọi `policy.Allows(this)`.
- Viết job huỷ đơn quá hạn. Đơn hàng ghi lại **thời điểm đặt** (`PlacedAt`).
- So sánh với `switch` theo người huỷ và với **Visitor** bằng một bảng contract chung.

`start/` có **11 test đỏ** (đều là test nhanh).

## 🔍 Vì sao vấn đề này xảy ra

### Đến Lab 25: `order.Cancel()` không biết **ai** đang huỷ

```csharp
public Result Cancel()   // ai gọi cũng được
```

Lối tắt quen thuộc là kiểm tra ở endpoint:

```csharp
// OrderEndpoints.cs — ❌ luật nghiệp vụ ở tầng HTTP
if (!user.IsAdmin && order.CustomerId != user.Id) return Results.Forbid();
```

Cách này chạy được, cho đến khi có **cửa thứ hai**: app mobile gửi thẳng command, chatbot CSKH, hay job tự huỷ đơn quá hạn. Mỗi cửa
phải tự nhớ chép luật, và mỗi bản chép tự lệch đi một chút: job dùng `> 24h`, màn hình CSKH dùng `>= 1 ngày`, chatbot quên kiểm tra
chủ đơn. Đó chính là lỗi trong ticket.

### Hai câu hỏi khác nhau, hai chủ sở hữu

| Câu hỏi | Ai trả lời | Ở đâu |
|---|---|---|
| Đơn **ở trạng thái này** có huỷ được không? (Draft, AwaitingPayment: được; Paid trở đi: không) | Chính **Order** | Bảng `OrderLifecycle` (Lab 21) |
| **Người này** có được huỷ đơn này không? | Luật theo **người huỷ** | `ICancellationPolicy`: `CustomerCancellation`, `SupportCancellation`, `OverduePaymentCancellation` |

### Double dispatch: kết quả phụ thuộc **hai** object lúc chạy

```mermaid
sequenceDiagram
    participant H as Handler / Job
    participant O as Order
    participant P as ICancellationPolicy
    H->>O: Cancel(policy)            
    Note over O: dispatch 1: Order kiểm tra lifecycle của mình
    O->>P: Allows(this)
    Note over P: dispatch 2: policy (Customer / Support / System) xem chính order đó
    P-->>O: Success / Error
    O->>O: Move(Cancel) + Raise(OrderCancelled(by, reason))
```

- Order quyết định **khi nào** hỏi: sau khi chính nó đã kiểm tra lifecycle.
- Policy quyết định **trả lời gì**, dựa trên order được trao vào.
- Không còn `Cancel()` không tham số, nên **không ai quên được** luật: muốn huỷ thì phải nói mình là ai.

Ta đã gặp cách này ở Lab 10: `order.Place(pricingService, …)` truyền domain service vào method của aggregate, và order hỏi nó báo giá
cho **chính mình**.

## 🛠️ Giải quyết

### Bước 1: Policy trong Domain (`Domain/Ordering/Cancellation/CancellationPolicies.cs`)

```csharp
public interface ICancellationPolicy
{
    CancelledBy CancelledBy { get; }     // Customer | Support | System → đi vào event
    string Reason { get; }               // khách đọc trong e-mail
    Result Allows(Order order);          // chỉ Order.Cancel gọi
}

public sealed class CustomerCancellation(CustomerId requester, string? reason = null) : ICancellationPolicy
{
    // Đơn của người khác trả lời Y HỆT đơn không tồn tại: không để lộ là mã đơn có thật
    public Result Allows(Order order) => order.CustomerId == requester ? Result.Success() : OrderErrors.NotFound;
}

public sealed class SupportCancellation(string agentId, string? reason) : ICancellationPolicy
{
    public Result Allows(Order order) => string.IsNullOrWhiteSpace(Reason) ? OrderErrors.ReasonRequired : Result.Success();
}

public sealed class OverduePaymentCancellation(DateTimeOffset now) : ICancellationPolicy   // giờ được TRUYỀN VÀO
{
    public static readonly TimeSpan PaymentWindow = TimeSpan.FromHours(24);
    public Result Allows(Order order) =>
        order.PlacedAt is { } placed && now - placed >= PaymentWindow ? Result.Success()
                                                                      : OrderErrors.NotOverdue(order.PlacedAt + PaymentWindow);
}
```

- Cả ba policy đều **thuần** (pure): không gọi DB, không đọc đồng hồ. Mọi dữ liệu cần thiết đã nằm trên order, hoặc được truyền vào
  (`now`). Ta giữ được cả *purity* lẫn *completeness* của "DDD trilemma" (Khorikov), vì luật không cần dữ liệu ngoài aggregate.
- Đơn của người khác trả `order.not_found` (HTTP 404), không trả 403. 403 sẽ báo cho kẻ dò mã đơn biết là đơn đó có thật.

### Bước 2: `Order.Cancel(policy)` và `PlacedAt`

```csharp
public Result Cancel(ICancellationPolicy policy)
{
    if (Status == OrderStatus.Cancelled) return OrderErrors.AlreadyCancelled;
    if (!OrderLifecycle.CanFire(Status, OrderTrigger.Cancel)) return OrderErrors.AlreadyPaid;   // lifecycle trước

    var allowed = policy.Allows(this);                                                          // rồi mới hỏi policy
    if (allowed.IsFailure) return allowed;

    Move(OrderTrigger.Cancel);
    Raise(new OrderCancelled(Id, CustomerId, policy.CancelledBy, policy.Reason));
    return Result.Success();
}
```

- **`PlacedAt`**: `Place(pricing, customer, coupons, DateTimeOffset now, …)` thay cho `DateOnly today`. Ngày của giờ địa phương
  quyết định coupon nào còn hạn, còn thời điểm (lưu **UTC**) mở đầu khung thanh toán 24 giờ.
- Migration `AddOrderPlacedAt` thêm cột nullable và index `(Status, PlacedAt)`. **Nullable có chủ đích**: các đơn đặt trước Lab 26
  không có giờ đặt, và migration không được bịa ra một giờ. Những đơn đó **không bao giờ** bị tự huỷ (an toàn hơn là huỷ nhầm).
- `OrderCancelled` mang thêm `CancelledBy` và `Reason`, để e-mail, báo cáo và CSKH đọc từ một nguồn.

### Bước 3: Application: handler chỉ chọn policy, job dùng chung luật

```csharp
public sealed record CancelOrderCommand(Guid OrderId, Guid? CustomerId = null, string? AgentId = null, string? Reason = null);

private static ICancellationPolicy PolicyFor(CancelOrderCommand command) =>
    command.CustomerId is { } customer
        ? new CustomerCancellation(new CustomerId(customer), command.Reason)
        : new SupportCancellation(command.AgentId!, command.Reason);   // validator: đúng MỘT trong hai
```

Job `CancelOverdueOrdersHandler`:
- **Query** (read side, Lab 17) chỉ **tìm ứng viên** nhanh bằng SQL:
  `AwaitingPaymentPlacedBeforeAsync(now - 24h)`.
- **Policy** mới **quyết định** từng đơn. Nếu query trả thừa (có bug, hoặc khách vừa thanh toán) thì policy từ chối, và đơn đó vào
  `Skipped`.
- Mỗi đơn một transaction (Lab 09): lỗi ở đơn này không làm hỏng đơn khác.

### Bước 4: API: hai cửa, cùng một luật

| Route | Ai | Body |
|---|---|---|
| `POST /api/v1/customers/{customerId}/orders/{orderId}/cancel` | Khách | `{ reason? }` |
| `POST /api/v1/orders/{id}/cancel` | CSKH (back office) | `{ agentId, reason }` |
| `POST /api/v1/orders/cancel-overdue` | Scheduler (mỗi giờ; Lab 28 chuyển thành job chạy nền) | — |

> **Thay đổi phá v1 có chủ đích:** route back office trước đây không cần body. Giờ gọi không body sẽ nhận 400. Đây là vá **lỗ hổng
> bảo mật**, và client duy nhất là app back office deploy cùng API. Lab 19 dạy "thêm thì đừng phá"; ở đây phá là đúng, và phải ghi
> rõ trong release note.

> Lab chưa có xác thực, nên `customerId` và `agentId` nằm trên route và body. Trong hệ thống thật, chúng lấy từ **token** của người
> gọi. Policy không đổi, chỉ chỗ lấy danh tính đổi.

```powershell
dotnet test   # solution: 530 xanh (34 test integration cần Docker)
```

## ⚖️ So sánh phương án

Ba thiết kế nằm trong `tests/…/Cancellation/CancellationModels.cs`. `CancellationContractTests` chạy **cùng 12 dòng** cho cả ba
(36 case).

| | `if (user.IsAdmin)` ở endpoint | `switch` theo người huỷ | **Policy + double dispatch** ✅ | Visitor |
|---|---|---|---|---|
| Luật nằm ở | Mỗi cửa vào (endpoint, job, chatbot) | Một method ngoài Order (handler / service) | Domain, mỗi người huỷ một class | Domain, một class visitor chứa mọi luật |
| Cửa mới quên luật được không? | ✅ dễ quên | Được, nếu cửa mới không gọi method đó | ❌ `Cancel` **bắt buộc** có policy | Được, như `switch` |
| Thêm một **kiểu người huỷ** (ví dụ shipper báo "khách bom hàng") | Sửa mọi cửa | Thêm một nhánh | Thêm **một class**, không sửa Order | Thêm `Visit` vào interface **và mọi visitor** |
| Thêm một **thao tác mới** theo người huỷ (ví dụ phí huỷ) | Sửa mọi cửa | Thêm một switch nữa | Thêm thành viên vào interface, mọi policy phải cài | Thêm **một visitor**, không sửa requester |
| Test | Qua HTTP | Một khối | Từng policy + bảng | Từng visitor + bảng |

**Khi nào chọn cách nào:**
- **Policy + double dispatch** khi luật thay đổi theo **ai / bối cảnh**, và aggregate phải đảm bảo luật luôn được hỏi. Đây là
  lựa chọn của lab: kiểu người huỷ tăng dần (khách, CSKH, hệ thống, rồi shipper…), còn thao tác ít đổi.
- **Visitor** khi tập kiểu **đóng và ổn định**, còn **thao tác** mới sinh ra liên tục (xuất PDF, tính phí, ghi audit theo từng kiểu
  requester). Cái giá là mỗi kiểu mới bắt sửa mọi visitor. C# hiện đại có `switch` pattern matching trên record, nên Visitor ít khi
  cần.
- **`switch`** khi chỉ có 2–3 trường hợp, ít đổi, và **chỉ một** chỗ gọi.
- **Không bao giờ** đặt luật nghiệp vụ ở endpoint (💥 1).

**Policy khác Strategy (Lab 22) ở đâu?** Về cấu trúc thì **là một**: interface cộng nhiều class thay được cho nhau. Trong sách
DDD, Evans viết hẳn là *Strategy (a.k.a. Policy)*: khi pattern này chứa luật nghiệp vụ, ta gọi nó bằng tên trong Ubiquitous
Language ("chính sách huỷ của khách"). Trong lab, quy ước như sau:
- **Strategy** cho "**tính** thế nào" (phí ship), luôn ra một kết quả.
- **Policy** cho "**được phép** không" (hoặc "**nên** làm gì"), có thể **từ chối** bằng lý do nghiệp vụ.

Đây là quy ước đặt tên của lab, không phải hai pattern khác nhau.

## 💥 Break & Fix

**Kịch bản 1: đưa luật ra ngoài domain (đúng như SPEC).** "Cho nhanh":
1. Endpoint của khách tự kiểm tra chủ đơn, rồi `CustomerCancellation.Allows` trả `Success` luôn.
2. Job quá hạn tin vào câu query SQL của mình và dùng `new SupportCancellation("system", "Payment overdue")`.

Kết quả là 5 test đỏ. Điều đáng chú ý: **mọi test API vẫn xanh**, vì endpoint vẫn chặn cửa của nó.

```
CancellationTests.A_customer_cannot_cancel_someone_elses_order_whatever_the_entry_point
  result.IsFailure should be True but was False          ← gửi command thẳng (app mobile, chatbot): lọt
CancellationTests.The_policy_has_the_last_word_even_when_the_query_returns_too_much
  report.Skipped should be [01a26df8-…] but was []       ← query sai → huỷ đơn mới đặt 2 giờ
CancellationTests.An_order_cancelled_by_the_job_tells_the_customer_why
  cancelled.CancelledBy should be CancelledBy.System but was CancelledBy.Support
CancellationContractTests(design: "policy", row: "another customer")
CancellationPolicyTests.Someone_elses_order_looks_exactly_like_an_order_that_does_not_exist
```

**Fix:** trả luật về policy. Endpoint và job chỉ nói "**ai** đang hỏi", còn domain nói "**được hay không**".

**Kịch bản 2: lưu giờ địa phương.** Trong `Order.Place`, đổi `PlacedAt = placedAt?.ToUniversalTime()` thành `PlacedAt = placedAt`
("giữ +07:00 cho dễ đọc"). Kết quả là 15 test đỏ (2 test nhanh, 13 test integration):

```
System.ArgumentException: Cannot write DateTimeOffset with Offset=07:00:00 to PostgreSQL type
'timestamp with time zone', only offset 0 (UTC) is supported.
```

Các test in-memory nghiệp vụ vẫn xanh, chỉ PostgreSQL thật từ chối. Ở production, mọi lần **checkout** sẽ lỗi 500, vì API đặt đơn
bằng `clock.GetLocalNow()`. **Fix:** domain lưu UTC (`ToUniversalTime()`). Giờ địa phương chỉ dùng để tính **ngày** (coupon) và để
hiển thị. Test `The_payment_window_starts_when_the_order_is_placed_and_is_kept_in_utc` chốt điều này ngay ở tầng test nhanh.

## 🔭 Quan sát

- `The_order_checks_its_lifecycle_first_and_only_then_asks_the_policy`: với đơn đã thanh toán, `SpyPolicy` **không được hỏi**. Ai
  huỷ cũng nhận `order.already_paid`.
- `The_order_hands_itself_to_the_policy`: `spy.AskedAbout.ShouldBeSameAs(order)`. Đó là lần dispatch thứ hai.
- `The_overdue_refusal_says_until_when_the_customer_may_still_pay`: lỗi ghi rõ "2026-12-11 02:00 UTC". Đơn đặt 09:00 (+07:00) thì
  hết hạn lúc 09:00 ngày hôm sau theo giờ Việt Nam.
- `The_overdue_job_finds_its_candidates_in_SQL…` (integration): một index `(Status, PlacedAt)`, chỉ đọc cột id.
- Ở thiết kế `switch` và Visitor, Order vẫn cần **một policy cho phép tất cả** (`Unchecked`, chỉ có trong test). Khi luật nằm ngoài
  aggregate, aggregate phải tin người gọi, và đó chính là kẽ hở.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ.
- [ ] Giải thích được "double dispatch" bằng sơ đồ hai mũi tên `Cancel(policy)` → `Allows(this)`.
- [ ] Nói được vì sao lifecycle được kiểm tra **trước** policy.
- [ ] Nói được vì sao `PlacedAt` nullable và vì sao lưu UTC.

## 🎤 Góc phỏng vấn

<details><summary>1. Double dispatch là gì? Ví dụ trong DDD?</summary>

Hành vi được chọn dựa trên kiểu runtime của **hai** object. C#, Java chỉ có *single dispatch* (theo object nhận lời gọi), nên ta cho
object thứ nhất gọi lại object thứ hai và truyền chính nó: `order.Cancel(policy)` → `policy.Allows(this)`. Trong DDD, đó là cách truyền
domain service hoặc policy **vào** method của aggregate (`order.Place(pricingService)`), thay vì inject vào entity hoặc để handler
"nhớ" gọi.
</details>

<details><summary>2. Vì sao không inject service vào entity qua constructor/DI?</summary>

- Entity được EF hoặc repository tạo ra, không qua DI.
- Entity sẽ giữ phụ thuộc ngoài (DB, HTTP), nên mất tính *thuần* và khó test.
- Lifetime rối.

Truyền qua tham số method thì rõ ràng hơn: chỉ method cần mới nhận, và test truyền fake hoặc spy dễ dàng.
</details>

<details><summary>3. Policy khác Strategy và Specification thế nào?</summary>

- **Strategy** và **Policy** cùng cấu trúc (Evans: *Strategy a.k.a. Policy*). Lab dùng "Strategy" cho cách **tính**, và "Policy"
  cho luật **được phép / nên làm gì**, thường kèm lý do từ chối.
- **Specification**: trả lời "object có thoả điều kiện không" (bool), ghép được And/Or, dịch được sang SQL. Policy có thể dùng
  specification bên trong.
</details>

<details><summary>4. Khi nào dùng Visitor?</summary>

Khi hierarchy **ổn định** nhưng **thao tác** mới thêm thường xuyên: AST, xuất nhiều định dạng. Nhược điểm: thêm một kiểu là sửa mọi
visitor, và visitor không thấy được thành viên private. Với C# hiện đại, `switch` pattern matching trên record đóng thường đủ.
</details>

<details><summary>5. Luật "chỉ chủ đơn được huỷ" nên đặt ở đâu? Có phải authorization không?</summary>

Có hai lớp:
- **Xác thực** ("bạn là ai") ở hạ tầng: token, middleware.
- Luật "**khách** chỉ huỷ đơn **của mình**, CSKH phải có lý do" là **luật nghiệp vụ**, nên nằm trong domain (policy). Như vậy mọi cửa
  vào (API, app, job, chatbot) đều đi qua nó.

Trả 404 cho đơn của người khác để không lộ thông tin.
</details>

**Mẫu STAR:**
> **S:** Khách huỷ được đơn của người khác bằng mã đơn. Luật huỷ còn rải ở endpoint và sắp có job tự huỷ đơn quá hạn. **T:** Một
> luật cho mọi cửa vào. **A:** Ba policy trong domain; `Order.Cancel(policy)` bắt buộc có policy (double dispatch), kiểm tra lifecycle
> trước rồi hỏi policy; ghi `PlacedAt` (UTC, nullable cho dữ liệu cũ); job dùng query chỉ để tìm ứng viên, còn policy quyết định. So
> sánh với `switch` và Visitor bằng một bảng 12 dòng. **R:** Lỗ hổng được vá cho cả API, app và chatbot. Bắt được lỗi lưu giờ +07:00
> trước khi checkout sập trên PostgreSQL.

## 📚 Đọc thêm

- ⭐ [Visitor and Double Dispatch — Refactoring.Guru](https://refactoring.guru/design-patterns/visitor-double-dispatch) — overload
  chọn lúc compile, override chọn lúc runtime; `accept(v)` → `v.visit(this)`.
- ⭐ [Strengthening your domain: The double dispatch pattern — Jimmy Bogard (2010)](https://lostechies.com/jimmybogard/2010/03/30/strengthening-your-domain-the-double-dispatch-pattern/)
  — truyền domain service vào method của aggregate (`Fee.RecordPayment(amount, IBalanceCalculator)`).
- [Visitor — Refactoring.Guru](https://refactoring.guru/design-patterns/visitor) — ý định, ưu nhược điểm, cái giá khi thêm một
  element mới.
- [Domain model purity vs. completeness — Vladimir Khorikov](https://enterprisecraftsmanship.com/posts/domain-model-purity-completeness/)
  — trilemma: completeness, purity, performance; vì sao không truyền repository vào entity.

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| Khách huỷ được đơn của người khác qua app/chatbot | Luật chủ đơn đặt ở endpoint | Luật trong policy; `Cancel` bắt buộc có policy (💥 1) |
| Job huỷ đơn vừa đặt | Tin vào query SQL, bỏ qua policy | Query chỉ tìm ứng viên; policy quyết định từng đơn |
| `Cannot write DateTimeOffset with Offset=07:00:00…` | Lưu giờ địa phương vào `timestamptz` | Domain lưu UTC (💥 2) |
| Đơn cũ bị huỷ hàng loạt sau migration | Cho cột mới giá trị mặc định (ví dụ `now()` hoặc epoch) | Để `null`, và policy coi `null` là "không biết → không tự huỷ" |
| 403 cho đơn của người khác | Lộ việc mã đơn có tồn tại | Trả 404 giống đơn không tồn tại |
| Policy gọi DB/HTTP | Mất tính thuần, khó test, chậm | Truyền dữ liệu vào (`now`, số liệu), giống `UnpaidOrdersPolicy` (Lab 09) |
| Gọi policy trước lifecycle | Lỗi trả về khó hiểu ("thiếu lý do" cho một đơn đã giao) | Order kiểm tra cái của nó trước, rồi mới hỏi policy |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md): 30 câu, đạt **≥ 25/30**.
