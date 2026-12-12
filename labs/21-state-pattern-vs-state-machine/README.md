# Lab 21 — State Pattern vs State Machine: "Order có 10 trạng thái, switch lồng nhau, thêm Return là vỡ"

> Module 3 · ~3 giờ · Yêu cầu: Lab 20 · Jira: `TECH-197`

## 🎫 Ticket

> **SF-1701** · Người báo: **Trang (Operations)** · Ưu tiên: **High**
>
> "Kho cần thêm bước **Đóng gói** trước khi giao. Hãng vận chuyển giờ báo **Đã giao**. Khách được **trả hàng**: yêu cầu, kho nhận
> lại hàng (hoặc CSKH từ chối), rồi mới hoàn tiền. Lần trước thêm `Refunded`, dev phải sửa 3 chỗ `if (Status is Paid or Shipped)`
> và quên mất một chỗ. Lần này có thêm 4 trạng thái. Tôi cần một **sơ đồ trạng thái** để duyệt, và sơ đồ đó phải **đúng với
> code**."

**Nhiệm vụ:**
- Thêm 4 trạng thái `Packed`, `Delivered`, `ReturnRequested`, `Returned` (tổng cộng 10) và 5 hành động mới: `Pack`, `Deliver`,
  `RequestReturn`, `ReceiveReturn`, `RejectReturn`.
- So sánh 4 cách cài đặt vòng đời đơn: switch, State Pattern, Stateless, bảng transition. Chọn một cách cho production.
- Sinh sơ đồ Mermaid từ code.

`start/` có 22 test đỏ.

## 🔍 Vì sao vấn đề này xảy ra

### Luật chuyển trạng thái bị rải khắp nơi

Đến hết Lab 20, mỗi method của `Order` tự mang một **guard** riêng:

```csharp
public Result Refund(...)   { if (Status is not (OrderStatus.Paid or OrderStatus.Shipped)) return ...; }
public Money RefundableAmount => Status is OrderStatus.Paid or OrderStatus.Shipped ? ... : Money.Zero(Currency);
public Result Cancel()      { if (Status is OrderStatus.Paid or OrderStatus.Shipped or OrderStatus.Refunded) return ...; }
```

Cùng một câu hỏi ("trạng thái nào được hoàn tiền?") được trả lời ở **ba** chỗ. Khi thêm `Packed` và `Returned`, ta phải tìm
và sửa đúng cả ba. Không có chỗ nào cho thấy **toàn bộ** vòng đời, nên BA không có gì để duyệt.

### Vòng đời đã được duyệt

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> AwaitingPayment : Place
    Draft --> Cancelled : Cancel
    AwaitingPayment --> Paid : ConfirmPayment
    AwaitingPayment --> Cancelled : Cancel
    Paid --> Packed : Pack
    Packed --> Shipped : Ship
    Shipped --> Delivered : Deliver
    Delivered --> ReturnRequested : RequestReturn
    ReturnRequested --> Returned : ReceiveReturn
    ReturnRequested --> Delivered : RejectReturn
    Paid --> Refunded : RefundInFull
    Packed --> Refunded : RefundInFull
    Shipped --> Refunded : RefundInFull
    Returned --> Refunded : RefundInFull
    Refunded --> [*]
    Cancelled --> [*]
```

Sơ đồ trên đã lược bớt các vòng `RefundPartially` (hoàn một phần, trạng thái giữ nguyên). Bản đầy đủ được **sinh từ code** nằm ở
[`solution/docs/order-lifecycle.md`](solution/docs/order-lifecycle.md).

### Ba khái niệm hay bị trộn lẫn

| | Nghĩa | Trong ShopFlow |
|---|---|---|
| **Luật chuyển** (transition rule) | Trigger nào được phép ở trạng thái nào, và dẫn tới đâu | "Delivered + RequestReturn → ReturnRequested" |
| **Hành vi theo trạng thái** | Cùng một lời gọi nhưng làm **việc khác nhau** tuỳ trạng thái | (hầu như không có: `Refund` làm cùng một việc ở Paid, Packed, Shipped, Returned) |
| **Hành vi của transition** | Việc phải làm khi chuyển: kiểm tra số tiền, chốt giá, phát event | `ConfirmPayment` kiểm tra số tiền nhận, `Place` chốt giá |

State Pattern mạnh ở cột thứ hai. Còn bài toán của ShopFlow chủ yếu nằm ở cột thứ nhất.

## 🛠️ Giải quyết

```powershell
cd labs/21-state-pattern-vs-state-machine/start
dotnet test   # 22 đỏ — TODO ở OrderLifecycle.cs và tests/.../Lifecycle/LifecycleModels.cs (Stateless)
```

### Bước 1 — Đọc bảng do BA duyệt (`tests/ShopFlow.Domain.Tests/Ordering/Lifecycle/ApprovedLifecycle.cs`)

Bảng này được viết **độc lập** với code production, ở dạng chữ mà BA đọc được:

```text
Delivered       --RequestReturn-->    ReturnRequested
ReturnRequested --ReceiveReturn-->    Returned
ReturnRequested --RejectReturn-->     Delivered
```

`LifecycleContractTests` đặt **110 câu hỏi** (10 trạng thái × 11 trigger) cho mỗi cách cài đặt. Mọi câu trả lời sai đều được
liệt kê theo tên, ví dụ `ReturnRequested --RejectReturn--> expected Delivered, got refused`. Test kiểm cả hai chiều: transition
được phép phải dẫn đúng nơi, và **mọi** cặp còn lại phải bị từ chối.

### Bước 2 — Hoàn thiện bảng transition production (`src/ShopFlow.Domain/Ordering/OrderLifecycle.cs`)

```csharp
public static IReadOnlyList<Transition> Transitions { get; } =
[
    new(OrderStatus.Draft, OrderTrigger.Place, OrderStatus.AwaitingPayment),
    // …
    new(OrderStatus.Shipped, OrderTrigger.Deliver, OrderStatus.Delivered),
    new(OrderStatus.Delivered, OrderTrigger.RequestReturn, OrderStatus.ReturnRequested),
    new(OrderStatus.ReturnRequested, OrderTrigger.ReceiveReturn, OrderStatus.Returned),
    new(OrderStatus.ReturnRequested, OrderTrigger.RejectReturn, OrderStatus.Delivered),
    new(OrderStatus.Returned, OrderTrigger.RefundPartially, OrderStatus.Returned),
    new(OrderStatus.Returned, OrderTrigger.RefundInFull, OrderStatus.Refunded),
];
```

`Order` đã được viết lại để **chỉ hỏi bảng**:

```csharp
public Result Ship() => Fire(OrderTrigger.Ship, OrderErrors.NotPacked, new OrderShipped(Id, CustomerId));

public Money RefundableAmount =>
    OrderLifecycle.CanFire(Status, OrderTrigger.RefundPartially) ? AmountDue - RefundedAmount : Money.Zero(Currency);

private void Move(OrderTrigger trigger) =>
    Status = OrderLifecycle.Next(Status, trigger)
             ?? throw new InvalidOperationException($"No transition {Status} --{trigger}--> in OrderLifecycle.");
```

- Từ giờ `Move` là **nơi duy nhất** gán `Status`. Gọi `Move` với một transition không có trong bảng là **bug lập trình**, nên nó
  ném exception thay vì trả về `Result`.
- Hành vi riêng vẫn nằm trong method: `ConfirmPayment` kiểm tra số tiền, `Refund` chọn `RefundInFull` hay `RefundPartially` dựa
  trên số tiền, `RequestReturn` bắt buộc phải có lý do.
- Mã lỗi cũ được giữ nguyên (`order.not_awaiting_payment`, `order.not_refundable`…) vì client đang `switch` trên chúng (Lab 13).
  Mã mới: `order.not_packed`, `order.not_shipped`, `order.not_delivered`, `order.no_return_requested`, `order.reason_required`.
- `order.PermittedTriggers` cho biết "lúc này được làm gì". Màn back-office dùng nó để quyết định hiện nút nào.

### Bước 3 — `OrderLifecycle.ToMermaid()`: tài liệu sống

Sinh sơ đồ Mermaid từ `Transitions` (định dạng có ghi trong TODO). Test `The_documented_diagram_is_the_one_the_code_runs` so sánh
kết quả với `docs/order-lifecycle.md`. Khi bảng thay đổi mà tài liệu chưa cập nhật, test đỏ và **in ra** sơ đồ mới để dán vào.

### Bước 4 — Hoàn thiện cách làm bằng Stateless (`LifecycleModels.cs`)

```csharp
machine.Configure(OrderStatus.Delivered)
    .PermitIf(OrderTrigger.RequestReturn, OrderStatus.ReturnRequested, _returnWindowOpen, "within 7 days");
machine.Configure(OrderStatus.ReturnRequested)
    .Permit(OrderTrigger.ReceiveReturn, OrderStatus.Returned)
    .Permit(OrderTrigger.RejectReturn, OrderStatus.Delivered);
```

Trạng thái được lưu **bên ngoài** state machine (`new StateMachine<OrderStatus, OrderTrigger>(() => status, s => status = s)`),
nên aggregate vẫn là chủ của `Status`. `UmlDotGraph.Format(machine.GetInfo())` tự vẽ sơ đồ, và mô tả của guard hiện trên mũi tên.

```powershell
dotnet test   # solution: 338 test xanh (cần Docker cho 27 test integration)
```

## ⚖️ So sánh phương án

Cả bốn cách đều có trong `tests/ShopFlow.Domain.Tests/Ordering/Lifecycle/LifecycleModels.cs` và cùng qua một bộ contract test.

| | (1) enum + switch / guard | (2) State Pattern | (3) Stateless | (4) Bảng transition ✅ |
|---|---|---|---|---|
| Ý tưởng | `if`/`switch` trong từng method | Mỗi trạng thái một class (`PaidState`…), override trigger nó chấp nhận | Khai báo `Configure(s).Permit(t, to)` | Danh sách `(from, trigger) → to` |
| Kích thước cho 10 trạng thái (đo trong lab) | ~20 dòng, nhưng ngoài đời thì **rải** khắp các method | ~125 dòng, 12 class | ~50 dòng (kèm guard và xuất sơ đồ) | 18 dòng dữ liệu + ~30 dòng tra cứu và vẽ sơ đồ |
| Nhìn thấy toàn bộ vòng đời | ❌ | ❌ (phải mở 10 file) | ✅ | ✅ |
| Hành vi **khác nhau** theo trạng thái | Dễ thành switch lồng nhau | ✅ Mạnh nhất | Entry/exit action | ❌ (đặt trong method aggregate) |
| Guard, hierarchical state, entry/exit | Tự viết | Tự viết | ✅ Có sẵn (`PermitIf`, `SubstateOf`, `OnEntry`) | Tự viết (khi cần) |
| Sơ đồ cho BA | Vẽ tay (sẽ lệch) | Vẽ tay | ✅ DOT / Mermaid / PlantUML | ✅ `ToMermaid()` vài dòng |
| Persistence | Enum → cột text | Lưu enum, dựng lại bằng `OrderState.For(status)` | Enum, external state storage | Enum → cột text |
| Dependency trong Domain | Không | Không | Thư viện (Apache-2.0) | Không |
| Lỗi hay gặp | Quên một nhánh | Bùng nổ class; trạng thái giữ tham chiếu context | Fire trigger không được phép thì **throw**; không thread-safe | Thiếu hoặc thừa dòng (contract test bắt) |

**Khi nào chọn cách nào:**
- **Bảng transition** khi các trạng thái chủ yếu khác nhau ở **luật chuyển**, và hành vi khi chuyển nằm trong aggregate. Đây là
  trường hợp của ShopFlow: rõ ràng, test được từng dòng, sinh được sơ đồ, Domain không phải phụ thuộc thêm gì.
- **Stateless** khi cần guard phức tạp, trạng thái lồng nhau (super-state), entry/exit action, trigger có tham số, hoặc workflow
  dài với nhiều sơ đồ cần xuất. Đổi lại phải chấp nhận một dependency và học cách thư viện xử lý lỗi.
- **State Pattern** khi **hành vi** của cùng một method thật sự khác nhau theo trạng thái (tính phí khác nhau, validate khác
  nhau, gọi service khác nhau) và số trạng thái thay đổi thường xuyên. Với vài trạng thái chỉ khác nhau ở luật chuyển thì đây là
  overkill.
- **enum + switch** khi chỉ có 3–4 trạng thái, hiếm khi đổi, và mỗi luật chỉ xuất hiện một lần. Khi cùng một danh sách trạng thái
  bắt đầu lặp lại ở nhiều chỗ, hãy chuyển sang một trong ba cách trên.

## 💥 Break & Fix

**Kịch bản 1 (cách 1, switch):** thêm luồng trả hàng vào `SwitchLifecycle` nhưng quên nhánh `RejectReturn`. Chạy `dotnet test`
thì **1 test đỏ** với thông báo:

```text
switch:
  ReturnRequested --RejectReturn--> expected Delivered, got refused
```

Contract test chỉ ra **chính xác** transition bị thiếu. Đó là sức mạnh của việc test **cả bảng** chứ không test vài đường hạnh
phúc.

**Kịch bản 2 (cách 4, production):** xoá dòng `Returned --RefundInFull--> Refunded` khỏi `OrderLifecycle`. Kết quả là **3 test
đỏ**:
- contract test (`table`): `Returned --RefundInFull--> expected Refunded, got refused`;
- `The_documented_diagram_is_the_one_the_code_runs`: tài liệu của BA không còn khớp với code;
- `A_returned_order_is_refunded_in_full`: hoàn phần còn lại thì `Move` ném `InvalidOperationException`. Bảng nói "được hoàn tiền"
  (`RefundPartially`) nhưng lại không có đường tới `Refunded`. Bug lập trình nên nổ to, không âm thầm.

**Fix:** trả lại dòng đã xoá. Bài học: dữ liệu (bảng) cùng contract test cùng tài liệu sinh từ code tạo thành **ba lưới an toàn
độc lập** cho vòng đời.

## 🔭 Quan sát

- Mở [`solution/docs/order-lifecycle.md`](solution/docs/order-lifecycle.md) trên GitHub hoặc VS Code (có Mermaid preview): đó là
  sơ đồ BA duyệt, được sinh từ code.
- Chạy test `Stateless_draws_its_own_diagram`, in `ToDotGraph()` ra rồi dán vào một trình xem Graphviz: guard `within 7 days` hiện
  trên mũi tên.
- `OrderBuilder.AnOrder().Returned().Build()` đi qua 7 bước **thật** (Place → … → ReceiveReturn). Builder không bao giờ tới được
  một trạng thái mà domain cấm.
- Trạng thái được lưu dạng **text** (`HasConversion<string>()`, tối đa 20 ký tự). Thêm hoặc đổi thứ tự member của enum không cần
  migration. Test `A_status_of_the_return_flow_survives_the_round_trip` kiểm tra trên PostgreSQL thật.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ.
- [ ] Vẽ lại vòng đời 10 trạng thái mà không nhìn tài liệu.
- [ ] Giải thích sự khác nhau giữa "luật chuyển" và "hành vi theo trạng thái", và vì sao ShopFlow chọn bảng transition.
- [ ] Nói được khi nào bạn sẽ chọn State Pattern và khi nào chọn Stateless.

## 🎤 Góc phỏng vấn

<details><summary>1. State Pattern là gì? Khi nào dùng?</summary>

Pattern GoF: object đổi hành vi khi trạng thái nội bộ đổi, bằng cách giao việc cho một object "state" (mỗi trạng thái một class,
cùng một interface). Dùng khi hành vi khác nhau nhiều theo trạng thái và có nhiều trạng thái. Không nên dùng khi chỉ có vài trạng
thái ít thay đổi.
</details>

<details><summary>2. State Pattern khác State Machine thế nào?</summary>

State machine là **mô hình** (trạng thái, trigger, transition, guard). State Pattern là **một cách cài đặt** mô hình đó theo
hướng OOP. Thư viện như Stateless hay một bảng transition là những cách cài đặt khác, theo hướng khai báo.
</details>

<details><summary>3. Order có 10 trạng thái. Bạn thiết kế thế nào?</summary>

Tách luật chuyển (bảng hoặc state machine, có contract test cho mọi cặp trạng thái × trigger) khỏi hành vi của transition (method
của aggregate trả về `Result`). Aggregate vẫn là chủ của `Status`. Sinh sơ đồ từ code cho BA. Lưu enum dạng text.
</details>

<details><summary>4. Có nên dùng thư viện state machine trong Domain?</summary>

Được, nếu thư viện thuần (không I/O, không framework) và bạn cần tính năng của nó (guard, hierarchy, entry/exit). Hãy giữ state ở
aggregate (external storage) và đừng để exception của thư viện lọt ra thành lỗi nghiệp vụ: kiểm tra `CanFire` rồi trả `Result`.
</details>

<details><summary>5. Test một state machine thế nào?</summary>

Test **toàn bộ** ma trận trạng thái × trigger với một bảng mong đợi độc lập (cả chiều được phép lẫn bị từ chối). Thêm các test về
tính chất: mọi trạng thái đều tới được, trạng thái kết thúc đúng, không có transition trùng. Kiểm tra sơ đồ tài liệu khớp với code.
</details>

**Mẫu STAR:**
> **S:** Order từ 6 lên 10 trạng thái, guard trạng thái lặp ở nhiều method, lần trước đã quên một chỗ. **T:** Thêm luồng đóng gói,
> giao và trả hàng mà không vỡ, và có sơ đồ cho Operations duyệt. **A:** So sánh 4 cách. Chọn bảng transition thuần domain vì
> trạng thái chỉ khác nhau ở luật chuyển. Aggregate hỏi bảng, `Move` là nơi duy nhất ghi `Status`. Contract test 110 cặp cho mọi
> cách cài đặt. Sơ đồ Mermaid sinh từ code, có test chống lệch. **R:** Thêm 4 trạng thái và 5 hành động, mã lỗi cũ giữ nguyên, BA
> duyệt đúng sơ đồ mà code đang chạy.

## 📚 Đọc thêm

- ⭐ [State — Refactoring.Guru](https://refactoring.guru/design-patterns/state)
- ⭐ [Stateless (GitHub)](https://github.com/dotnet-state-machine/stateless) — README: guard, external state storage, export đồ thị.
- [Mermaid — State diagrams](https://mermaid.js.org/syntax/stateDiagram.html)

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| `InvalidOperationException: No transition X --T-->` | Method gọi `Move` cho một transition không có trong bảng | Thêm dòng vào bảng, hoặc kiểm tra `CanFire` trước |
| Stateless ném lỗi khi fire | Trigger không được phép ở trạng thái hiện tại (mặc định là throw) | `CanFire` trước, trả `Result`; hoặc `OnUnhandledTrigger` |
| Test sơ đồ đỏ sau khi sửa bảng | `docs/order-lifecycle.md` chưa cập nhật | Dán sơ đồ mà test in ra |
| Cột `Status` quá ngắn | Tên trạng thái dài hơn `HasMaxLength(20)` | Tăng max length kèm migration |
| State object giữ dữ liệu | State Pattern lưu dữ liệu nghiệp vụ trong class state | State chỉ là hành vi; dữ liệu nằm ở aggregate |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md): 30 câu, đạt **≥ 25/30**.
