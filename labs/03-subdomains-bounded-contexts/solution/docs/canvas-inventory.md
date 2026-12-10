# Bounded Context Canvas — Inventory

| Mục | Nội dung |
|---|---|
| **Name** | Inventory |
| **Purpose** | Biết chính xác ShopFlow đang có bao nhiêu hàng mỗi SKU và đã hứa bao nhiêu cho đơn, để không bao giờ bán thứ không có. |
| **Strategic classification** | Domain: **supporting** · Business model: **compliance enforcer** (đúng số liệu kho, kiểm toán) · Evolution: **product** (có thể thay bằng WMS) |
| **Domain roles** | Execution context (giữ hàng / nhập / xuất); nguồn sự thật về tồn kho cho các context khác |
| **Inbound communication** | Ordering → **OrderPlaced** (event) → giữ hàng · Ordering → **OrderCancelled** (event) → nhả hàng · Shipping → **OrderShipped** (event) → trừ hẳn · Nhân viên kho → *Receive stock*, *Adjust stock* (command) · Storefront → *Get availability* (query) |
| **Outbound communication** | **StockReserved**, **StockReservationFailed**, **StockReleased** → Ordering · **StockAdjusted** → Kế toán (báo cáo) · Availability (Published Language, Lab 04) → Ordering, Storefront |
| **Ubiquitous language** | Stock Item, On Hand, Reserved, Available, Reservation, Reservation Expiry, Receive, Restock, Stock Count, Adjustment |
| **Business decisions** | Available = On hand − Reserved, không bao giờ âm; giữ hàng có hạn; hàng trả về chỉ nhập lại sau khi kiểm tra |
| **Assumptions** | Một kho (nhiều kho ở Module 4); SKU là khoá chung với các context khác |
| **Verification metrics** | Số lần bán quá tồn (mục tiêu: 0); chênh lệch sau kiểm kê |
| **Open questions** | H1 thời gian giữ hàng; giữ hàng cho marketplace thế nào? |
