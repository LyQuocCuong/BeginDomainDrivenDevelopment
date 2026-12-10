# Aggregate Design Canvas — Order (ShopFlow, Lab 09)

> Theo [Aggregate Design Canvas](https://github.com/ddd-crew/aggregate-design-canvas) (DDD Crew).

## 1. Name
**Order** — Bounded Context *Ordering*.

## 2. Description
Một lần mua hàng của khách: các dòng hàng với giá chốt lúc checkout, tổng tiền, và tiến trình từ nháp đến khi giao.
Tham chiếu khách hàng bằng `CustomerId`.

## 3. State Transitions
`Draft → AwaitingPayment → Paid → Shipped`; `Draft | AwaitingPayment → Cancelled`.
(5 trạng thái, chuyển tiếp tuyến tính — enum + guard là đủ; Lab 21 xem lại khi có Delivered/Returned/Refunded.)

## 4. Enforced Invariants
- Chỉ sửa dòng hàng khi `Draft`.
- Tối đa 20 dòng; 1 SKU = 1 dòng; mọi dòng cùng tiền tệ với đơn.
- Đặt hàng cần ≥ 1 dòng và tổng > 0.
- Số tiền thanh toán phải bằng tổng đơn.
- Đã thanh toán thì không huỷ (phải hoàn tiền).

## 5. Corrective Policies
- **"Khách tối đa 3 đơn chưa thanh toán"** — KHÔNG đưa vào boundary (sẽ phải load mọi đơn của khách). Kiểm tra lúc đặt
  bằng domain service (Lab 10); nếu hai đơn lọt qua cùng lúc thì chấp nhận 4 đơn và **job huỷ đơn chưa thanh toán sau 24h**
  sửa dần (eventual consistency).
- **Tồn kho** thuộc aggregate `StockItem` của Inventory; giữ hàng là bước riêng (Lab 27 saga, Lab 18 concurrency).
- **Giỏ hàng** được xoá sau khi đặt bằng một bước riêng (domain event `OrderPlaced` — Lab 12), không cùng transaction.

## 6. Handled Commands
`StartCheckout`, `AddLine`, `ChangeQuantity`, `RemoveLine`, `Place`, `ConfirmPayment`, `Ship`, `Cancel`.

## 7. Created Events
(Lab 12) `OrderPlaced`, `OrderPaid`, `OrderShipped`, `OrderCancelled`.

## 8. Throughput
Một đơn được sửa bởi **một khách** (vài thao tác/phút lúc checkout) và vài hệ thống (thanh toán, kho) — thường lần lượt.
Khả năng hai người sửa cùng **một** đơn cùng lúc: **thấp** → optimistic concurrency là đủ (Lab 18).
So sánh: Customer "god" bị sửa bởi giỏ hàng (liên tục), hồ sơ, mọi đơn → xung đột **cao**.

## 9. Size
1–20 dòng, không tăng theo thời gian sau khi đặt. ~12 object trong bộ nhớ cho đơn 1 dòng (test `ObjectGraph`).
So sánh: Customer "god" với 30 đơn cũ ≈ **343** object — và tăng mãi theo lịch sử mua hàng.
