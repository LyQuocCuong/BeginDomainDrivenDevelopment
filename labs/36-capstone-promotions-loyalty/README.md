# Lab 36 — Capstone: "Loyalty points + Promotions làm cho đúng, từ Event Storming đến test"

> Module 5 · ~6–8 giờ · Yêu cầu: toàn bộ Lab 00–35 (đặc biệt Lab 02 Event Storming, 03–04 context, 08–09 aggregate,
> 12 domain events, 22–23 smart enum + specification, 27–29 module + outbox + RabbitMQ) · Docker cho test integration ·
> Jira: `TECH-212`

## 🎫 Ticket

> **SF-3601** · Người báo: **Mai (Marketing)** + **anh Nam (Kế toán)** · Ưu tiên: **High**
>
> Mai: "Mỗi lần chạy khuyến mãi tôi phải nhờ dev sửa code (`PromotionCatalog`) rồi chờ deploy. Tôi muốn **tự tạo, bật, tạm dừng,
> kết thúc** chiến dịch; chiến dịch có **khung giờ** (bắt đầu thứ Sáu 0h); và trước khi bật tôi muốn biết **bao nhiêu khách** nhận."
>
> Anh Nam: "Điểm thưởng là **một khoản nợ** với khách. Tháng trước một khách được cộng điểm **hai lần** cho một đơn, khách khác
> hoàn tiền mà **không bị trừ điểm**. Tôi cần **lịch sử từng lần cộng/trừ**, đối soát được, và luật rõ: 1 điểm / 10.000đ,
> Gold ×2, Platinum ×3; hoàn tiền thì trừ đúng số điểm số tiền đó đã sinh ra."
>
> Bình luận của chị Minh (Tech Lead): "`Customer` đang ôm địa chỉ, hạng, điểm, đếm đơn… team nào cũng sửa nó, tuần trước hai PR
> conflict ở đúng class đó. Lần này làm **từ đầu cho đúng**: Event Storming trước, rồi mới code. Và đừng biến nó thành
> microservice, event sourcing, rules engine chỉ vì vừa học xong."

**Bạn sẽ học (tổng hợp cả khoá):**
- Đi trọn quy trình **Event Storming → bounded context → aggregate → pattern → event → test** cho một tính năng thật.
- Tách một **god aggregate** (`Customer`) theo invariant và theo context, dùng **expand/contract** để không phá dữ liệu cũ.
- Thiết kế một **aggregate có ledger** (`LoyaltyAccount`): idempotent trước message giao lại, luật hoàn điểm, lên hạng.
- Một **aggregate có lifecycle** (`Promotion`: Draft → Active ⇄ Paused → Ended) thay cho danh sách hard-code.
- **Context map hai chiều**: Ordering là upstream của điểm (Customer/Supplier), là **Conformist** với hạng của Loyalty.
- Hai handler cho một message trong một process: **sticky handler** của Wolverine.
- **Checklist review DDD** và **6 anti-pattern** kinh điển, mỗi cái có một test bắt được.

## 🔍 Vì sao vấn đề này xảy ra

### `Customer` thành god aggregate

Từ Lab 09 đến Lab 35, `Customer` được thêm dần: tên, email, hạng (Lab 22), `PaidOrders` (Lab 23), `LoyaltyPoints` (Lab 12)…
Mỗi lần thêm đều hợp lý ("khách có điểm mà"), nhưng kết quả là **một aggregate bảo vệ nhiều invariant không liên quan**:
- hạng và điểm đổi **sau mỗi đơn được trả tiền** (Loyalty),
- tên, email đổi khi khách sửa hồ sơ,
- `PaidOrders` dùng cho segment "khách mới" (Ordering).

Hai thao tác không liên quan cùng ghi một row → xung đột optimistic concurrency (Lab 18). Mỗi luật điểm mới là một PR vào class
mà team Ordering cũng đang sửa. Vernon gọi đây là aggregate **quá lớn**: hãy thiết kế aggregate nhỏ, mỗi cái một ranh giới
nhất quán.

### Điểm thưởng có luật tiền bạc, nhưng đang là một con số

`customer.LoyaltyPoints += points` không trả lời được câu hỏi của anh Nam:
- **Đơn này đã cộng chưa?** Broker giao lại message (at-least-once, Lab 28–29) → cộng hai lần.
- **Hoàn tiền trừ bao nhiêu?** Khách lên Gold sau đơn đó; trừ theo ×2 hôm nay hay ×1 lúc cộng?
- **Lịch sử ở đâu?** Không có. Chỉ có số dư.

Một số nguyên không giữ được invariant nào cả. Cần một **ledger** (sổ cái) bên trong aggregate.

### Promotion là dữ liệu của Marketing nhưng nằm trong code

`PromotionCatalog.WelcomeVip` (Lab 23) là một `static`. Mai muốn đổi thì phải deploy. Không có trạng thái (nháp, đang chạy,
tạm dừng), không có khung giờ. Một promotion **có vòng đời và luật chuyển trạng thái** → đó là một aggregate, không phải hằng số.

### Vì sao không "thêm vài cột rồi viết service"?

Đó là cách Lab 00 (big ball of mud) đã ra đời: `LoyaltyService` đọc `Customer`, cộng điểm, ghi lại; `PromotionService` đọc bảng
`Promotions`, `if` trạng thái… Luật nằm rải trong service, aggregate chỉ có setter → **anemic domain model**. Fowler: bạn trả
toàn bộ chi phí của domain model (mapping, lớp lang) mà không được lợi ích nào. Capstone này làm ngược lại: **bắt đầu từ
nghiệp vụ**, để code đi theo.

## 🛠️ Giải quyết

```
  Event Storming ──▶ 2 pivotal events ──▶ 2 quyết định context ──▶ 2 aggregate ──▶ events + policies ──▶ test + fitness functions
   (docs/)          OrderPaid, TierUpgraded   Loyalty: context mới     LoyaltyAccount     PointsEarned → TierUpgraded      unit, handler,
                                              Promotions: ở Ordering   Promotion          → MembershipTierChanged          API, Postgres,
                                                                                                                           architecture
```

### Bước 1: Event Storming (đọc [`solution/docs/event-storming-loyalty-promotions.md`](solution/docs/event-storming-loyalty-promotions.md))

Bảng Design-Level với Mai, anh Nam, Linh. Kết quả quan trọng nhất không phải sticky mà là **hai pivotal event**:
- **Order Paid**: trước đó là chuyện giỏ, giá, đơn (Ordering); sau đó là chuyện điểm (Loyalty).
- **Tier Upgraded**: Loyalty quyết định hạng; Ordering chỉ **dùng** hạng để tính giá.

Bảng còn ghi 6 **hot spot** (đổi điểm, hết hạn điểm, xuống hạng, ngân sách promotion…): Lab 36 **không** làm, nhưng ghi lại
để quyết định có chủ đích, không phải quên.

### Bước 2: Hai quyết định bounded context

| Câu hỏi | Loyalty | Promotions |
|---|---|---|
| Domain expert riêng? | anh Nam (đối soát như một khoản nợ) | Mai, nhưng luật áp dụng là luật **tính giá** |
| Ngôn ngữ riêng? | point, ledger, tier threshold, reversal | percent off, segment, window, checkout |
| Cần đồng bộ với `Order`? | **Không**: điểm cộng sau khi trả tiền, trễ vài giây được | **Có**: giá phải đúng ngay lúc đặt đơn, cùng transaction |
| Quyết định | **Context mới**, module `ShopFlow.Loyalty.*`, schema `loyalty` | **Ở lại Ordering**, một aggregate mới, bảng `ordering."Promotions"` |

Context map: Ordering → Loyalty là **Customer/Supplier** qua published language (`OrderPaidIntegrationEvent`,
`OrderRefundedIntegrationEvent`, có thêm `CustomerId`, `AmountPaid`, `Currency`, mặc định để message cũ vẫn đọc được).
Loyalty → Ordering: Ordering là **Conformist** với `MembershipTierChangedIntegrationEvent` (tên hạng là của Loyalty).

### Bước 3: `LoyaltyAccount`: một aggregate có ledger

```csharp
public sealed class LoyaltyAccount : AggregateRoot<MemberId>
{
    public static readonly Money PointValue = Money.Vnd(10_000m);     // 1 point per 10.000 đ paid
    public LoyaltyTier Tier { get; private set; }
    public int Balance { get; private set; }
    public IReadOnlyList<PointsEntry> History => _entries;            // Earned / Reversed, with the multiplier USED

    public int Earn(Guid orderId, Money amountPaid, DateTimeOffset at)
    {
        if (_entries.Any(e => e.Kind == EntryKind.Earned && e.OrderId == orderId)) return 0;   // redelivered: already counted
        var points = PointsFor(amountPaid, Tier.Multiplier);
        if (points == 0) return 0;
        _entries.Add(new PointsEntry(EntryKind.Earned, orderId, orderId, points, Tier.Multiplier, at));
        Balance += points;
        Raise(new PointsEarned(Id, orderId, points, Balance));
        PromoteIfQualified(at);                                       // Silver 1.000 · Gold 5.000 · Platinum 20.000
        return points;
    }
```

Luật nằm **trong** aggregate, mỗi luật một test (`LoyaltyAccountTests`, 21 test nhanh):

| Luật | Test |
|---|---|
| 1 điểm / 10.000đ, làm tròn xuống; < 10.000đ không tạo entry | `One_point_per_10_000_dong_paid_rounded_down`, `Less_than_10_000_dong_earns_nothing_and_leaves_no_entry` |
| Hệ số theo hạng **lúc cộng** | `The_tier_multiplies_the_points` (4 hạng) |
| Một đơn cộng một lần (message giao lại) | `An_order_earns_once_however_many_times_its_payment_is_delivered` |
| Lên hạng một lần, có thể nhảy hạng | `Reaching_1_000_points_makes_a_regular_member_silver`, `A_big_order_can_skip_a_tier_in_one_upgrade` |
| Hoàn tiền: hệ số **của lần cộng**, không quá số đơn đã cộng, không âm, một refund một lần | `A_refund_uses_the_multiplier_of_the_earning_not_today_s_tier`, `A_refund_takes_back_what_that_money_earned_and_never_more_than_the_order_earned`, `A_balance_is_never_negative`, `A_redelivered_refund_takes_points_back_once` |
| Không xuống hạng khi hoàn tiền (xét hạng lại là hot spot H3) | `The_tier_does_not_go_down_with_a_refund` |
| Chỉ tính điểm trên VND | `Points_are_earned_on_dong_only` |

Idempotency **trong domain**, không cần bảng inbox: một đơn có tối đa một entry `Earned`; một refund (`EventId`) có tối đa một
entry `Reversed`. Ledger lưu thành cột JSON `Entries` (EF Core complex collection), cả aggregate là **một row**.

`LoyaltyTier` (Loyalty) và `MembershipTier` (Ordering) **cùng tên, khác model**: một bên trả lời "cần bao nhiêu điểm, nhân
mấy", một bên trả lời "được giảm bao nhiêu, free ship từ đâu". `MembershipTier.PointsMultiplier` bị xoá.

### Bước 4: Policies và integration events

```
 Ordering                                    RabbitMQ / local queue                           Loyalty
 Order.Pay ──▶ OrderPaid ──(outbox)──▶ ordering.events.topic ──order.paid──▶ loyalty.order-events ──▶ EarnPointsWhenOrderPaid
          └─▶ CountPaidOrderWhenOrderPaid (PaidOrders++)                                    │ LoyaltyAccount.Earn
                                                                                            ▼ TierUpgraded
 MoveCustomerToTierWhenMembershipChanged ◀── ordering.loyalty-events ◀── loyalty.events ◀──(outbox) MembershipTierChanged
          │ customer.MoveToTier(Gold)
          ▼ checkout: Gold 5%, segment VipMembers
```

- Handler **chỉ dịch và load/save**: `OrderPaidIntegrationEvent` → `MemberId` + `Money` → `account.Earn(...)`.
- Chỉ **một** domain event của Loyalty đi ra ngoài: `TierUpgraded` → `MembershipTierChangedIntegrationEvent` (tên hạng).
  `PointsEarned`/`PointsReversed` ở lại bên trong: không ai ngoài Loyalty cần từng điểm, và publish chúng sẽ biến chúng thành
  contract phải giữ mãi.
- `Customer.RecordPaidOrder()` giờ chỉ đếm đơn (`CountPaidOrderWhenOrderPaid`); hạng của `Customer` là **bản sao** do Loyalty
  quyết định.

**Hai handler cho `OrderPaidIntegrationEvent` trong một process.** Saga `OrderFulfilment` (Lab 31) và
`EarnPointsWhenOrderPaid` cùng xử lý một message type. Wolverine 6 mặc định **gộp** mọi handler của một message type thành một
handler logic (một transaction: Loyalty lỗi thì saga cũng retry). `LoyaltyMessaging` dùng **sticky handler**:
`ListenToRabbitQueue("loyalty.order-events").AddStickyHandler(typeof(EarnPointsWhenOrderPaid))`; local thì
`LocalQueue(...).AddStickyHandler(...)` + một route `PublishMessage<OrderPaidIntegrationEvent>().ToLocalQueue(...)` thứ hai.
Mỗi handler một queue, lỗi riêng, retry riêng. (Wolverine 7 đổi mặc định thành "mỗi handler một chain", xem 📚.)

**Hai cái bẫy chỉ lộ ra với RabbitMQ thật** (test in-process vẫn xanh, `PostgresApiTests` đỏ chập chờn khi chạy cả suite):

1. **Fanout = mọi queue nhận mọi event.** Lab 29–35 dùng exchange fanout `ordering.events`: từ Lab 31 chỉ còn một subscriber
   (saga) nên không sao. Thêm queue của Loyalty → `OrderPlaced`, `OrderCancelled` cũng vào `loyalty.order-events` (test
   `An_order_is_saved_by_Ordering_and_its_stock_held_by_Inventory_through_RabbitMQ` thấy `OrderPlaced` ở queue của Loyalty),
   và handler **không sticky** của saga được phép chạy ở bất kỳ queue nào nhận message đó. Sửa: exchange **topic** `ordering.events.topic`, mỗi event một routing
   key (`OrderingTopology.Topics`: `order.placed`, `order.paid`, `order.cancelled`, `order.refunded`, là một phần của
   contract); mỗi subscriber bind **đúng các key nó xử lý**. Tên exchange mới vì RabbitMQ không cho khai báo lại một exchange
   đã có với type khác.
2. **Inbox khử trùng theo id.** Cùng **một** envelope `OrderPaid` (cùng id) đến **hai** queue của **một** process. Durable inbox
   mặc định nhận diện message bằng id: queue nào lưu trước thì thắng, queue kia **bỏ message như bản trùng**, không lỗi, không
   log. Loyalty "thỉnh thoảng" không có điểm. Sửa (trong `UseShopFlowMessaging`):
   `opts.Durability.MessageIdentity = MessageIdentity.IdAndDestination`. Tài liệu Wolverine ghi đúng trường hợp này: một
   process nhận cùng message từ nhiều listener, "may be necessary for some Modular Monolith approaches".

### Bước 5: `Promotion`: một aggregate có lifecycle

```
  Draft ──Activate(now)──▶ Active ──Pause()──▶ Paused ──Activate(now)──▶ Active
    │                        │                    │
    └────────── End() ───────┴──────── End() ─────┴──▶ Ended (cuối, idempotent)
```

- Invariant khi tạo: mã (trim + upper), 1–50%, kết thúc sau bắt đầu. `Activate` khi đã Ended → `promotion.ended`; khi khung
  giờ đã qua → `promotion.window_over`. Mỗi quyết định là **một** event; lặp lại không raise thêm.
- `IsRunningAt(now)` = Active **và** `StartsAt <= now` **và** (không có `EndsAt` hoặc `now < EndsAt`). Chiến dịch hẹn giờ thứ
  Sáu được bật từ thứ Hai, **tự chạy** khi đến giờ, không cần job.
- `PromotionSegment` là **smart enum** (Lab 22) giữ một **Specification** (Lab 23): `Everyone`, `VipMembers`, `FirstTimeBuyers`,
  `VipMembersOrFirstTimeBuyers`. Lưu bằng **tên**; client chỉ gửi tên, không bao giờ gửi một rule.
- `IPromotionRepository.ListActiveAsync` + `IsRunningAt` thay `PromotionCatalog.Running` trong `CheckoutCart`/`PlaceOrder`.
  WELCOME-VIP được seed bằng migration `AddPromotions` (cùng id).
- API task-based (không phải `PUT /promotions/{code}` với cả object):

| Endpoint | Kết quả |
|---|---|
| `GET /api/v1/promotions` | danh sách (code, %, ngưỡng, segment, trạng thái, khung giờ) |
| `POST /api/v1/promotions` | 201 `{ code, status: "Draft" }`; mã trùng 409 `promotion.code_taken`; segment lạ 400 |
| `POST /api/v1/promotions/{code}/activate` · `/pause` · `/end` | 204; 409 `promotion.ended` / `promotion.window_over` / `promotion.not_active` |
| `GET /api/v1/promotions/{code}/audience` | số khách thuộc segment (đếm bằng SQL, Lab 23) |
| `GET /api/v1/loyalty/members/{customerId}` | tier, balance, nextTier, pointsToNextTier, history (mới nhất trước); 404 `loyalty.member_not_found` |

### Bước 6: Tách điểm khỏi `Customer` bằng expand/contract

- **Expand** (Lab 36): Loyalty có bảng riêng; `Customer` bỏ property `LoyaltyPoints`, nhưng **cột** `Customers.LoyaltyPoints` vẫn
  còn (EF shadow property `customer.Property<int>("LoyaltyPoints")`). Bản đang chạy cũ vẫn đọc/ghi được trong lúc deploy.
- **Migrate**: hai khách demo được đưa sang `loyalty."Accounts"` bằng migration `InitialLoyalty` (Linh: Gold, 5.000 điểm).
- **Contract** (bản sau): khi không còn ai đọc cột cũ → migration xoá cột.

Fitness function `Loyalty_points_live_only_in_the_Loyalty_context` (architecture test) chặn việc "thêm lại cho tiện" vào
`Customer`.

### Bước 7: Test

| Test | Kiểm tra gì |
|---|---|
| `LoyaltyAccountTests` (21, nhanh) | luật điểm, hạng, hoàn điểm ở bảng Bước 3 |
| `LoyaltyHandlerTests` (7, nhanh) | handler qua DI + `DeliverAsync`: mở tài khoản ở đơn đầu, giao lại 2 lần cộng 1 lần, message cũ không có khách, **chỉ một** fact khi lên hạng, refund vào history, 404 |
| `LoyaltyPersistenceTests` (3, Docker) | migration tạo schema `loyalty` + khách demo; ledger JSON round-trip; hai message cùng sửa một account → một bên thua (xmin) |
| `PromotionLifecycleTests` (nhanh) | vòng đời, khung giờ, invariant, một event mỗi quyết định, segment → spec |
| `PromotionApiTests` (8) | bật → giảm ở checkout kế tiếp, tạm dừng → hết; chiến dịch hẹn giờ tự chạy; Ended 409; mã trùng 409; segment lạ 400; audience |
| `LoyaltyApiTests` (2) | **hành trình xuyên 2 context**: An trả 112,5 triệu → 11.250 điểm → Gold → Ordering thấy Gold (audience VIP 1 → 2) → hoàn 50 triệu → 6.250 điểm, vẫn Gold |
| `PostgresApiTests` | thêm: điểm đến Loyalty **qua RabbitMQ** thật |
| `ModuleBoundaryTests` (+3) | Loyalty chỉ map bảng của mình trong schema của mình; Ordering ↔ Loyalty chỉ qua `*.Contracts`; điểm chỉ ở Loyalty |

### Bước 8: Review bằng checklist

[`solution/docs/ddd-review-checklist.md`](solution/docs/ddd-review-checklist.md): 23 câu hỏi theo 4 nhóm (strategic,
tactical, tích hợp & dữ liệu, test) + bảng 6 anti-pattern + danh sách những gì Lab 36 **cố ý không làm**. Dùng nó cho PR
thật của bạn.

### `start/`: bạn làm gì

`start/` = `solution/` cộng 5 `// TODO Lab 36`. Build xanh, **23** test nhanh đỏ.

1. `LoyaltyAccount.Earn`: một đơn một lần, hệ số theo hạng, event, gọi lên hạng.
2. `LoyaltyAccount.Reverse`: hệ số của lần cộng, hai mức trần, một refund một lần.
3. `LoyaltyAccount.PromoteIfQualified`: chỉ lên, một event dù nhảy hạng.
4. `LoyaltyIntegrationEvents`: `TierUpgraded` → `MembershipTierChangedIntegrationEvent` (và không gì khác).
5. `Promotion.IsRunningAt`: khung giờ (`StartsAt` ≤ now < `EndsAt`).

Gợi ý thứ tự: 1 → 3 → 2 (test domain), rồi 4 (test handler + `LoyaltyApiTests`), rồi 5 (test lifecycle + API).

## ⚖️ So sánh phương án

### Promotions: context riêng hay ở lại Ordering?

| | Context/module riêng | **Ở lại Ordering (chọn)** |
|---|---|---|
| Tính giá lúc checkout | phải hỏi qua contract (đồng bộ) hoặc giữ bản sao (trễ) | đọc cùng DbContext, cùng transaction |
| Mai tự quản lý | được | được (endpoint task-based) |
| Chi phí | thêm contract, thêm đồng bộ dữ liệu, thêm lỗi "promotion vừa tắt mà checkout vẫn áp" | thêm một aggregate |
| Khi nào đổi | khi promotion có team riêng, rules engine riêng, nhiều kênh bán dùng chung | — |

Quy tắc: **dữ liệu cần cho một quyết định đồng bộ** nên ở cùng context với quyết định đó.

### Loyalty: context riêng hay vài cột trong `Customer`?

Cột trong `Customer`: nhanh nhất hôm nay, nhưng chính là god aggregate. Context riêng: thêm module, thêm eventual consistency
(điểm hiện sau vài giây). Ta chọn context riêng vì điểm có **expert, ngôn ngữ, nhịp thay đổi** riêng và **không** cần đồng bộ
với đặt đơn. Chưa tách microservice: không có team riêng, tải riêng (Lab 35: chỉ tách khi có lý do thật).

### Ledger trong aggregate hay event sourcing?

| | Ledger JSON trong một row (chọn) | Event-sourced (Marten, Lab 32) |
|---|---|---|
| Lịch sử | có (Earned/Reversed) | có, đầy đủ mọi event |
| Truy vấn số dư | đọc cột `Balance` | projection |
| Chi phí | thấp, cùng EF Core như Ordering | event store, projection, versioning |
| Khi nào đổi | khi lịch sử **là** model (hết hạn theo lô, kiểm toán từng thay đổi luật) | — |

### Segment: tên trong danh sách hay rules engine?

Rules engine (Marketing tự viết điều kiện) linh hoạt, nhưng mỗi rule là code không được review, không có test, khó dịch sang
SQL để đếm audience. 4 segment có tên + specification: thêm segment = thêm một dòng code + test. Đổi khi Marketing cần segment
mới **mỗi tuần**.

### Hạng: ai sở hữu?

Loyalty tính hạng từ điểm → Loyalty sở hữu. Ordering giữ **bản sao** (`Customer.Tier`) cập nhật bằng event, vì checkout cần hạng
**đồng bộ** và không được phụ thuộc Loyalty còn sống. Phương án khác: Ordering hỏi Loyalty mỗi checkout (HTTP) → coupling thời
gian, giống Lab 35. Đổi lại: bản sao có thể trễ vài giây (khách vừa lên Gold, đơn ngay sau đó vẫn giá Silver). Mai chấp nhận.

### Ngân sách promotion ("tối đa 1.000 lượt"): vì sao chưa làm?

Một bộ đếm trên `Promotion` nghĩa là **mọi checkout** ghi vào **cùng một row** → hot aggregate, xung đột concurrency giờ cao
điểm. Hướng đi: đếm bất đồng bộ (event `OrderPlaced` → counter), chấp nhận vượt nhẹ, hoặc phát hành trước N mã coupon.
Ghi là hot spot H4.

## 💥 Break & Fix

Cả bốn kịch bản đã chạy thật trên bản copy của `solution/`.

**Kịch bản 1 (từ SPEC): anemic: "bỏ cái check thừa đi, đơn nào cũng chỉ trả tiền một lần mà".** Xoá dòng guard một đơn một lần
trong `LoyaltyAccount.Earn`:

```
LoyaltyAccountTests  total: 21, failed: 1
  An_order_earns_once_however_many_times_its_payment_is_delivered
LoyaltyHandlerTests  total: 7,  failed: 1
  A_redelivered_payment_earns_once
```

Đơn chỉ trả tiền một lần, nhưng **message** về việc đó có thể đến nhiều lần (at-least-once, Lab 28). Đây chính là khách được
cộng điểm hai lần của anh Nam. Nếu luật nằm trong một `LoyaltyService` thay vì aggregate, ai đó viết thêm job "cộng điểm bù"
sẽ không đi qua guard nào cả. Sửa: guard ở lại trong aggregate; mỗi đường vào đều phải qua `Earn`.

**Kịch bản 2 (từ SPEC): shared database: "Ordering đọc thẳng bảng điểm, cùng database mà".** Ordering.Infrastructure reference
Loyalty.Infrastructure và đọc `LoyaltyDbContext.Accounts`:

```
ModuleBoundaryTests  total: 16, failed: 2
  A_module_uses_other_modules_only_through_their_contracts(module: "Ordering")
  Ordering_and_Loyalty_know_each_other_only_through_their_contracts
```

Build xanh, chạy xanh. Hôm nay. Ngày Loyalty đổi `Entries` sang bảng riêng, Ordering vỡ mà team Loyalty không biết họ có
consumer. Fowler: integration database biến schema thành **điểm coupling sâu**, nên tránh. Sửa: cần hạng → nghe
`MembershipTierChanged`; cần số dư → hỏi qua contract.

**Kịch bản 3 (từ SPEC): CRUD event: "publish `LoyaltyAccountUpdated` mỗi lần đổi, ai cần gì tự lấy".** Map cả `PointsEarned` và
`PointsReversed` thành `LoyaltyAccountUpdatedIntegrationEvent(CustomerId, Balance)`:

```
LoyaltyHandlerTests  total: 7, failed: 1
  Reaching_a_tier_publishes_one_fact_for_Ordering
    Published should be empty but had 1 item [LoyaltyAccountUpdatedIntegrationEvent { … Balance = 900 … }]
```

Ordering nhận một event **mỗi đơn** và phải tự đoán: "hạng có đổi không?" → tự tính lại từ `Balance` → luật hạng bị **chép**
sang Ordering. `Balance` thành contract, không đổi được nữa. Sửa: publish **sự kiện nghiệp vụ** bên ngoài cần
(`MembershipTierChanged`), không publish trạng thái.

**Kịch bản 4 (thêm): god aggregate quay lại: "thêm `LoyaltyPoints` vào `Customer` cho màn hình hồ sơ".**

```
ModuleBoundaryTests  total: 16, failed: 1
  Loyalty_points_live_only_in_the_Loyalty_context
```

Fitness function giữ một **quyết định** (không chỉ một quy tắc layer). Màn hình hồ sơ cần điểm → gọi
`GET /loyalty/members/{id}` hoặc compose ở UI/BFF.

## 🔭 Quan sát

```powershell
docker compose up -d postgres rabbitmq
```

```powershell
dotnet run --project labs/36-capstone-promotions-loyalty/solution/src/ShopFlow.Bootstrapper
```

1. **Hai schema, không bảng chung**: trong `psql`, `\dt ordering.*` có `Promotions`; `\dt loyalty.*` có `Accounts`; cột
   `ordering."Customers"."LoyaltyPoints"` vẫn còn (expand), nhưng không code nào đọc.
2. **Ledger**: `SELECT "Balance", "Tier", "Entries" FROM loyalty."Accounts";` sau một đơn: `Entries` là mảng JSON với `Kind`,
   `OrderId`, `Points`, `Multiplier`.
3. **Queue riêng cho từng handler**: RabbitMQ management (http://localhost:15672): exchange topic `ordering.events.topic`
   bind tới `ordering.fulfilment` với 3 key (`order.placed`, `order.paid`, `order.cancelled`) và tới `loyalty.order-events`
   với 2 key (`order.paid`, `order.refunded`); exchange `loyalty.events` → `ordering.loyalty-events`. Bảng
   `wolverine.wolverine_incoming_envelopes` có cột `received_at` (queue đã nhận): với `IdAndDestination` nó là một phần của
   identity.
4. **Promotion lifecycle**: `POST /api/v1/promotions` với `startsAt` ngày mai → `activate` → checkout hôm nay **không** áp;
   đổi `startsAt` về quá khứ (tạo mã mới) → áp ngay.
5. **Eventual consistency có chủ đích**: trả tiền rồi `GET /api/v1/loyalty/members/{id}` ngay lập tức có thể 404; vài trăm ms
   sau thì có. Ordering không chờ Loyalty.

## ✅ Kiểm chứng

```powershell
dotnet test --solution labs/36-capstone-promotions-loyalty/solution/ShopFlow.slnx -- --filter-not-trait "Category=Integration" --ignore-exit-code 8
```

```powershell
dotnet test --solution labs/36-capstone-promotions-loyalty/solution/ShopFlow.slnx
```

- Không Docker: **772/772** xanh.
- Có Docker (Testcontainers + Aspire): **833/833** xanh.
- `start/`: build xanh, **23** test nhanh đỏ (5 TODO).

## 🎤 Góc phỏng vấn

**1. Bạn bắt đầu một tính năng mới theo DDD thế nào?**
Không bắt đầu từ bảng. Event Storming với domain expert: domain event theo dòng thời gian, rồi command, actor, policy, aggregate,
hot spot. Tìm **pivotal event** để vẽ ranh giới context. Rồi mới chọn aggregate, rồi pattern, rồi test. DDD Starter Modelling
Process gom lại thành 8 bước: Understand → Discover → Decompose → Strategize → Connect → Organise → Define → Code.

**2. Nhận ra god aggregate thế nào? Tách ra sao?**
Dấu hiệu: nhiều team cùng sửa một class, nhiều invariant không liên quan, xung đột concurrency giữa thao tác không liên quan,
load chậm. Tách theo **invariant phải nhất quán cùng lúc**: điểm và hạng nhất quán với nhau, không cần nhất quán với email.
Tham chiếu bằng id, đồng bộ bằng event. Với dữ liệu đang chạy: expand/contract.

**3. Idempotency nên nằm ở đâu: inbox table hay domain?**
Cả hai được. Inbox (Lab 28) chặn **cùng một message** đến hai lần. Domain chặn **cùng một sự việc** hai lần, kể cả khi đến
bằng hai message khác nhau (job bù, replay). Lab 36 dùng domain: một đơn tối đa một entry `Earned`. Khi có được key tự nhiên
(order id, refund id), idempotency trong domain rẻ và chắc hơn.

**4. Domain event và integration event khác nhau thế nào? Publish gì ra ngoài?**
Domain event là chi tiết bên trong context, đổi tự do. Integration event là **contract** (published language), phải version.
Chỉ publish thứ context khác cần để ra quyết định (`MembershipTierChanged`), không publish mọi thay đổi trạng thái (CRUD event).

**5. CRUD event sai ở đâu?**
`AccountUpdated { Balance }` không nói **chuyện gì đã xảy ra**; consumer phải so sánh trạng thái để đoán → chép luật của bạn
sang bên họ; mọi field thành contract. Fowler gọi một biến thể khác là "event như command trá hình". Event tốt có ý định
nghiệp vụ, thì quá khứ, ít field.

**6. Anemic domain model là gì? Bao giờ thì chấp nhận được?**
Entity chỉ có dữ liệu, luật nằm trong service (transaction script đội lốt OO). Chấp nhận được khi nghiệp vụ thật sự là CRUD
(generic/supporting đơn giản): khi đó dùng transaction script cho thẳng thắn, đừng giả làm domain model.

**7. Vì sao không dùng shared database giữa các context?**
Schema thành contract ngầm của mọi bên; không ai đổi được; không biết ai đọc gì; mất encapsulation của aggregate. Database per
context (cùng server cũng được, khác schema/user), giao tiếp qua API hoặc event.

**8. Hai context cùng có khái niệm "tier". Dùng chung class được không?**
Không nên. Cùng tên (published language), khác model: Loyalty hỏi "cần bao nhiêu điểm, nhân mấy", Ordering hỏi "giảm bao
nhiêu". Dùng chung thì mỗi thay đổi quyền lợi là một thay đổi luật điểm, và ngược lại (shared kernel ngoài ý muốn).

**9. Thế nào là over-engineering trong DDD? Ví dụ trong dự án của bạn?**
Áp pattern khi chưa có áp lực tương ứng: CQRS + event sourcing + microservice cho một form CRUD. Ở capstone: promotion **không**
event-sourced, **không** tách service, **không** rules engine; mỗi lựa chọn có lý do và điều kiện để đổi.

**10. Làm sao giữ một quyết định kiến trúc không bị "trôi" sau 6 tháng?**
Ghi lại (ADR, Event Storming board) **và** viết fitness function: architecture test fail khi ai đó reference module khác ngoài
contract, hoặc đặt lại điểm vào `Customer`. Quyết định được test thì không bị quên.

**11. Hai module trong một process cùng subscribe một event qua broker. Có gì phải để ý?**
(1) Mỗi module một queue, chỉ bind các loại event nó xử lý (topic/routing key), nếu không handler của module này chạy ở
queue của module kia. (2) Hai bản sao **cùng message id**: inbox/dedup phải nhận diện theo **id + queue**, nếu không bản thứ
hai bị bỏ như bản trùng (Wolverine: `MessageIdentity.IdAndDestination`). (3) Mỗi handler retry và lỗi riêng (sticky handler).
Lab 36 gặp cả ba; chỉ test với broker thật mới lộ ra.

**12. Bạn review một PR theo DDD thế nào?**
Checklist: luật ở aggregate hay handler? aggregate có nhỏ? event có ý nghĩa nghiệp vụ? message lặp có an toàn? context có đọc
bảng của nhau? contract có tương thích ngược? có test cho invariant và cho ranh giới? (Xem `docs/ddd-review-checklist.md`.)

## 📚 Đọc thêm

- ⭐ [DDD Starter Modelling Process](https://github.com/ddd-crew/ddd-starter-modelling-process) — DDD Crew: 8 bước Understand →
  Code; Discover không bỏ qua được; không phải quy trình tuyến tính.
- ⭐ [Aggregate Design Canvas](https://github.com/ddd-crew/aggregate-design-canvas) — DDD Crew: 9 mục (invariants, corrective
  policies, throughput, size…); dùng cho `LoyaltyAccount` ở `docs/`.
- ⭐ [Anemic Domain Model](https://martinfowler.com/bliki/AnemicDomainModel.html) — Fowler (2003): túi getter/setter, luật ở
  service, service layer phải mỏng.
- ⭐ [What do you mean by "Event-Driven"?](https://martinfowler.com/articles/201701-event-driven.html) — Fowler (2017): Event
  Notification, Event-Carried State Transfer, Event Sourcing, CQRS; bẫy event là command trá hình.
- [Integration Database](https://martinfowler.com/bliki/IntegrationDatabase.html) — Fowler (2004): một DB nhiều ứng dụng,
  phải gộp các bounded context, coupling sâu; nên tránh.
- [Parallel Change](https://martinfowler.com/bliki/ParallelChange.html) — Danilo Sato (2014): expand → migrate → contract; cần
  kỷ luật để làm nốt bước contract.
- [Sticky Handler to Endpoint Assignments — Wolverine](https://wolverinefx.net/guide/handlers/sticky.html) — trước 7.0 các
  handler của một message type được gộp; `AddStickyHandler` gắn handler vào một endpoint. (Trang viết cho 7.x; lab dùng 6.68.4.)
- [Effective Aggregate Design](https://www.dddcommunity.org/library/vernon_2011/) — Vernon: aggregate nhỏ, tham chiếu bằng id,
  eventual consistency giữa aggregate (đã dùng ở Lab 08–09).

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| Migration lỗi `Sequence contains no elements` ở `GetPropertyMappings` | `InsertData`/`HasData` không đặt tên được cột của complex type (`Threshold`) hay cột JSON (`Entries`) | Seed bằng `migrationBuilder.Sql("INSERT …")` |
| Cột `Entries` là `NULL` sau khi seed bằng `HasData` | `HasData` bỏ qua complex collection | Seed bằng SQL với `'[]'` |
| Loyalty không bao giờ nhận `OrderPaid` (local) | Chỉ có route tới `ordering.fulfilment` | Route thứ hai `PublishMessage<OrderPaidIntegrationEvent>().ToLocalQueue("loyalty.order-events")` |
| Loyalty lỗi làm saga retry theo | Wolverine 6 gộp hai handler thành một | `AddStickyHandler` trên endpoint của Loyalty |
| `No service for IIntegrationEventHandler<…>` trong test | `AddHandlersFrom` cố ý bỏ qua integration handler | TestKit `DeliverAsync(assembly, message)` |
| Điểm cộng hai lần | Guard một đơn một lần bị bỏ (💥 1) | Guard trong aggregate |
| Khách vừa lên Gold, đơn ngay sau vẫn giá Silver | Bản sao hạng ở Ordering cập nhật bất đồng bộ | Có chủ đích (⚖️ Hạng); nếu không chấp nhận được thì hỏi đồng bộ |
| Chiến dịch hẹn giờ áp từ hôm nay | `IsRunningAt` chỉ xét `Status` (TODO 5) | Xét cả `StartsAt`/`EndsAt` |
| Loyalty thỉnh thoảng không nhận `OrderPaid` qua RabbitMQ (đỏ khi chạy cả suite, xanh khi chạy riêng), không có log lỗi | Durable inbox nhận diện message chỉ bằng id; saga lưu trước, Loyalty bị coi là bản trùng | `opts.Durability.MessageIdentity = MessageIdentity.IdAndDestination` |
| Saga nhận `OrderPlaced` hai lần; `TrackActivity` thấy `OrderPlaced` ở `loyalty.order-events` | Exchange fanout: queue Loyalty nhận mọi event, handler không sticky chạy ở đó | Topic exchange + routing key; bind đúng key cần |
| `PRECONDITION_FAILED - inequivalent arg 'type' for exchange` | Broker local còn exchange cũ cùng tên nhưng khác type | Lab 36 dùng tên mới `ordering.events.topic`; hoặc xoá exchange cũ trong management UI |
| Kịch bản Break & Fix chạy ngoài repo báo `MSB1001 Unknown switch` | Thiếu `global.json` → SDK khác, không phải Microsoft.Testing.Platform | Copy `global.json`, `Directory.*.props` vào thư mục cha |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md): 30 câu (tiếng Anh), đạt **≥ 25/30**.
