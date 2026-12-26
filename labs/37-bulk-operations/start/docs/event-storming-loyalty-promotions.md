# Event Storming — Loyalty points & Promotions (Lab 36)

Phiên **Design-Level Event Storming** 2 giờ, ngày 2026-12-20. Người tham gia: Mai (Marketing), anh Nam (Kế toán),
Linh (PO), chị Minh (Tech Lead), team Ordering. Bảng được chép lại theo màu sticky của DDD Crew:

| Màu | Ý nghĩa |
|---|---|
| 🟧 cam | Domain Event: điều đã xảy ra, thì quá khứ |
| 🟦 xanh dương | Command: ý định của ai đó |
| 🟨 vàng nhạt | Actor (người) |
| 🟪 tím | Policy: "**mỗi khi** X **thì** Y" |
| 🟨 vàng đậm | Aggregate: nơi command được nhận và luật được giữ |
| 🟩 xanh lá | Read model: thứ actor nhìn để quyết định |
| 🟥 hồng | Hot spot: câu hỏi chưa có lời đáp, xung đột, rủi ro |
| ⬛ hồng nhạt | External system / context khác |

## 1. Big picture: dòng thời gian (chaotic exploration → sắp xếp)

```
🟧 Promotion Drafted ─▶ 🟧 Promotion Activated ─▶ (🟧 Promotion Paused ⇄ 🟧 Promotion Activated) ─▶ 🟧 Promotion Ended
                               │
                               ▼  (checkout đọc các promotion đang chạy)
🟧 Cart Checked Out ─▶ 🟧 Order Placed ─▶ 🟧 Order Paid ─▶ 🟧 Points Earned ─▶ 🟧 Tier Upgraded ─▶ 🟧 Membership Tier Changed
                                              │                                                          │
                                              ▼                                                          ▼
                                       🟧 Order Refunded ─▶ 🟧 Points Reversed                 (Ordering) 🟧 Customer Moved To Tier
```

Hai **pivotal event** (sự kiện bản lề, nơi trách nhiệm đổi chủ):
- **Order Paid**: trước đó là việc của Ordering (giỏ, giá, đơn); sau đó Loyalty bắt đầu tính điểm.
- **Tier Upgraded**: Loyalty quyết định hạng; Ordering chỉ **dùng** hạng để tính giá.

Hai pivotal event này là gợi ý đầu tiên cho **ranh giới bounded context**.

## 2. Process modelling: command → aggregate → event → policy

### Promotions (Marketing)

| Actor | 🟦 Command | 🟩 Read model nhìn trước | 🟨 Aggregate | 🟧 Event | Luật (invariant) |
|---|---|---|---|---|---|
| Mai | Draft Promotion | danh sách promotion | `Promotion` | Promotion Drafted | mã duy nhất; 1–50%; ngày kết thúc sau ngày bắt đầu; segment phải có thật |
| Mai | Activate Promotion | audience của segment (bao nhiêu khách nhận) | `Promotion` | Promotion Activated | không kích hoạt lại chiến dịch đã kết thúc; không kích hoạt khi khung giờ đã qua |
| Mai | Pause Promotion | — | `Promotion` | Promotion Paused | chỉ dừng được chiến dịch đang Active |
| Mai | End Promotion | — | `Promotion` | Promotion Ended | idempotent; Ended là trạng thái cuối |
| Khách | Check Out Cart | giỏ hàng + promotion **đang chạy** | `Order` | Order Placed | promotion chỉ áp khi Active **và** trong khung giờ **và** khách thuộc segment |

### Loyalty (Kế toán + Marketing)

| Trigger | 🟪 Policy | 🟨 Aggregate | 🟧 Event | Luật |
|---|---|---|---|---|
| Order Paid (Ordering) | **Mỗi khi** đơn được trả tiền **thì** cộng điểm cho chủ đơn | `LoyaltyAccount` | Points Earned | 1 điểm / 10.000đ (làm tròn xuống), nhân hệ số của hạng hiện tại; **một đơn chỉ cộng một lần** (message có thể giao lại) |
| Points Earned | **Mỗi khi** số dư vượt ngưỡng **thì** lên hạng | `LoyaltyAccount` | Tier Upgraded | Silver 1.000 · Gold 5.000 · Platinum 20.000; chỉ đi **lên**; một đơn lớn nhảy 2 hạng = **một** event |
| Order Refunded (Ordering) | **Mỗi khi** hoàn tiền **thì** trừ điểm số tiền đó đã sinh ra | `LoyaltyAccount` | Points Reversed | dùng hệ số **lúc cộng**, không phải hệ số hôm nay; không trừ quá số đơn đó đã cộng; không âm; một refund chỉ trừ một lần |
| Tier Upgraded | **Mỗi khi** hạng đổi **thì** báo cho Ordering | — (integration event) | Membership Tier Changed | chỉ hạng đi ra ngoài; điểm từng đơn ở lại trong Loyalty |
| Membership Tier Changed (Loyalty) | **Mỗi khi** Loyalty báo hạng mới **thì** cập nhật bản sao hạng của khách | `Customer` (Ordering) | — | Ordering không tự tính hạng nữa |

## 3. Từ bảng ra bounded context

- Sticky về **điểm, hạng, lịch sử điểm** đều nằm quanh hai pivotal event, có domain expert riêng (anh Nam đối soát điểm như
  một khoản nợ với khách), nhịp thay đổi riêng (luật hạng đổi mỗi năm) → **bounded context Loyalty**, module riêng, schema riêng.
- Sticky về **promotion** nằm sát Checkout: giá phải tính **đồng bộ** ngay lúc đặt đơn, chung transaction với `Order` →
  **Promotions ở lại Ordering** (một aggregate mới trong Ordering, không phải context mới). Xem README ⚖️.

### Context map (sau Lab 36)

```
            ┌──────────── Published Language: OrderPaid / OrderRefunded (Ordering.Contracts) ─────────────┐
            │                                                                                             ▼
   ┌─────────────────┐                                                                          ┌──────────────────┐
   │    Ordering     │  U ───────────────────────── Customer/Supplier ──────────────────────▶ D │     Loyalty      │
   │ (Order, Cart,   │                                                                          │ (LoyaltyAccount) │
   │  Customer,      │  D ◀──────────────── Conformist: MembershipTierChanged ──────────────── U │                  │
   │  Promotion)     │            (Loyalty.Contracts — Ordering nhận hạng, không cãi)            │                  │
   └─────────────────┘                                                                          └──────────────────┘
        ▲     │ saga (Lab 31)                                       RabbitMQ: ordering.events.topic (order.paid, order.refunded) → loyalty.order-events
        │     ▼                                                                loyalty.events  → ordering.loyalty-events
   ┌─────────────────┐
   │   Inventory     │  (Lab 32–35, service riêng)
   └─────────────────┘
```

- Hai context biết nhau **chỉ qua `*.Contracts`** (architecture test `Ordering_and_Loyalty_know_each_other_only_through_their_contracts`).
- Mỗi context một schema (`ordering`, `loyalty`), không ai đọc bảng của ai (test `The_Loyalty_DbContext_maps_only_its_own_tables_in_its_own_schema`).

## 4. Aggregate Design Canvas — `LoyaltyAccount`

| Mục | Nội dung |
|---|---|
| Name | `LoyaltyAccount` (id = id khách, `MemberId`) |
| Description | Số dư điểm và hạng của **một** thành viên, cùng sổ cái (ledger) các lần cộng/trừ |
| State transitions | Regular → Silver → Gold → Platinum (chỉ đi lên trong Lab 36) |
| Enforced invariants | một đơn cộng một lần; một refund trừ một lần; không trừ quá số đơn đã cộng; số dư ≥ 0; hạng = `LoyaltyTier.For(số dư)` khi đi lên |
| Corrective policies | refund một đơn chưa từng cộng điểm ở đây: không trừ gì, không lỗi; `OrderPaid` cũ không có khách (trước Lab 36): bỏ qua, log cảnh báo |
| Handled commands | `Earn(order, amount, at)`, `Reverse(order, refund, amount, at)` (gọi từ policy, không phải từ người) |
| Created events | `PointsEarned`, `PointsReversed`, `TierUpgraded` |
| Throughput | một khách hiếm khi trả 2 đơn cùng giây → xung đột thấp; queue `ListenerCount(1)` giữ thứ tự |
| Size | ledger tăng theo số đơn (vài trăm/khách/năm) → chấp nhận được; hot spot: cắt sổ theo năm khi có hết hạn điểm |

## 5. 🟥 Hot spots (chưa làm trong Lab 36, ghi lại để không quên)

| # | Câu hỏi | Ai trả lời | Hướng đi dự kiến |
|---|---|---|---|
| H1 | **Đổi điểm** lấy giảm giá lúc checkout: Ordering phải hỏi Loyalty đồng bộ? Hay giữ điểm (reserve) rồi xác nhận? | Linh + anh Nam | saga giống giữ kho (Lab 31): `ReservePoints` → `PointsReserved/Refused` |
| H2 | **Điểm hết hạn** sau 12 tháng | anh Nam | job theo ngày + ledger theo lô (FIFO); cắt aggregate theo năm |
| H3 | **Xét hạng lại hằng năm** (xuống hạng) | Mai | event `TierDowngraded`; Ordering đã conform nên chỉ cần thêm tên hạng |
| H4 | **Ngân sách promotion** ("tối đa 1.000 lượt") | Mai | bộ đếm trên `Promotion` = **hot aggregate** (mọi checkout ghi vào cùng một row) → đếm bất đồng bộ, chấp nhận vượt nhẹ |
| H5 | Refund **một phần** của đơn có nhiều promotion: điểm tính trên tiền đã trả hay giá gốc? | anh Nam | Lab 36: trên tiền **đã trả** (AmountPaid trong event) |
| H6 | Cột `Customers.LoyaltyPoints` cũ | team | expand/contract: Lab 36 giữ cột (shadow property), bản sau migrate số dư cũ sang Loyalty rồi mới xoá |
