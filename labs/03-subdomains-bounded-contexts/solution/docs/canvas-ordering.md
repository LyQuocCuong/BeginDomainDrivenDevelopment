# Bounded Context Canvas — Ordering

| Mục | Nội dung |
|---|---|
| **Name** | Ordering |
| **Purpose** | Biến ý định mua của khách thành một đơn hàng có giá đã khoá, và dẫn đơn qua vòng đời tới khi giao xong hoặc hoàn tiền. |
| **Strategic classification** | Domain: **core** · Business model: **revenue generator** · Evolution: **custom built** |
| **Domain roles** | Execution context (thực thi quy trình đặt hàng); điều phối các context khác qua event |
| **Inbound communication** | Khách → *Place order* (command) · Khách → *Get order status* (query) · Payment → **PaymentConfirmed** (event) · Inventory → **StockReservationFailed** (event) · Shipping → **OrderShipped**, **OrderDelivered** (event) |
| **Outbound communication** | **OrderPlaced** → Inventory (giữ hàng), Promotions (trừ lượt mã) · **OrderCancelled** → Inventory (nhả hàng) · *Request payment* (command) → Payment · **OrderDelivered** → Loyalty (cộng điểm) |
| **Ubiquitous language** | Order, Order Line, Draft, Place, Awaiting Payment, Paid, Cancel, Refund, Return Request (xem `glossary-ordering.md` Lab 01) |
| **Business decisions** | Đơn phải có ≥ 1 dòng; ≤ 20 dòng; một đơn một loại tiền; không sửa dòng sau khi đặt; đơn đã trả tiền không "huỷ" mà hoàn tiền; hết hạn chưa trả → tự huỷ |
| **Assumptions** | Giá lấy từ Pricing tại thời điểm đặt là cuối cùng; Inventory phản hồi giữ hàng trong vài giây |
| **Verification metrics** | Tỉ lệ đơn bị huỷ vì hết hàng sau khi đặt; số ticket "sai tổng tiền" (mục tiêu: 0) |
| **Open questions** | H1 thời gian giữ hàng theo phương thức thanh toán? H2 COD đi luồng nào? H4 giao thiếu hay huỷ cả đơn? |
