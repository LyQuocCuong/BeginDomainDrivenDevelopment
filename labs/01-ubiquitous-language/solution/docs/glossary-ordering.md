# Glossary — Ordering (ShopFlow)

Phạm vi: **Ordering context** (Lab 03 sẽ chốt ranh giới). Một từ chỉ có nghĩa **trong context này**.

| Thuật ngữ (code) | Nghĩa | Ví dụ | Không dùng | Domain expert |
|---|---|---|---|---|
| **Order** | Đơn hàng của một khách, gồm các dòng hàng | Đơn của An gồm 1 AirPods | "OrderData", "record" | Linh |
| **Checkout** / `StartCheckout` | Bước khách chọn hàng trước khi đặt; tạo đơn **Draft** | An bắt đầu checkout | "init", "new order" | Linh |
| **Draft** | Đơn còn đang soạn, chưa hứa gì với khách | Đơn chưa bấm "Đặt hàng" | "new", status `0` | Linh |
| **Order Line** / `AddLine` | Một dòng hàng: SKU × số lượng × đơn giá lúc đặt | 1 × APP-PRO2 × 5.000.000 | "item data", "Qty", "Amt" | Linh |
| **SKU** | Mã định danh mặt hàng bán được | `IP16-128` | "code" | Linh, chị Hoa |
| **Place (an order)** | Khách bấm "Đặt hàng": khoá giá, gửi email, chờ tiền | — | "submit", "confirm", `type = 1` | Linh |
| **Awaiting Payment** | Đã đặt, chưa nhận đủ tiền | — | "confirmed", "submitted", `1` | Linh, anh Nam |
| **Confirm Payment** | Ghi nhận đã nhận **đủ** tiền (khớp tổng đơn) | Nhận 5.000.000 cho đơn 5.000.000 | "confirm" (một mình), `type = 2` | Anh Nam |
| **Paid** | Đã nhận đủ tiền; kho được soạn hàng | — | "confirmed", `3` | Anh Nam, chị Hoa |
| **Ready for Fulfillment** | Kho được phép soạn hàng (= Paid) | Màn hình kho | "flag", `CheckFlag` | Chị Hoa |
| **Cancel** | Khách huỷ đơn **chưa** thanh toán; đơn vẫn được lưu | — | "delete", `9` | Linh |
| **Cancelled** | Trạng thái sau khi huỷ | — | "deleted", "Canceled" | Linh, chị Hoa |
| **Refund** | Trả tiền lại cho đơn **đã** thanh toán (quy trình khác, Lab 21) | — | "cancel" | Anh Nam |
| **Total Amount** | Tổng tiền đơn = Σ (số lượng × đơn giá) | — | "amt" | Anh Nam |

## Từ bị cấm

- **"Confirmed"** — Sales hiểu là *đã đặt*, Kho hiểu là *đã thanh toán*. Thay bằng **Placed/Awaiting Payment** hoặc **Paid**.
- **"Deleted"** — đơn không bao giờ bị xoá, chỉ **Cancelled**.
- **Mã số trạng thái và mã lỗi** (`1`, `3`, `ERR_02`) — thay bằng tên trạng thái và câu phát biểu luật.

## Ngoài phạm vi Ordering (để dành cho context khác)

- **Soạn hàng / đóng gói (pick, pack)** → Fulfillment / Inventory (Lab 03).
- **Hoàn tiền (refund)** → Payment + Ordering (Lab 21, 31).
- **Giá, khuyến mãi** → Pricing & Promotions (Lab 03, Module 3).
