# Rule inventory — ShopFlow legacy (Lab 00)

Mỗi luật: phát biểu bằng ngôn ngữ nghiệp vụ → đang nằm ở đâu → lặp/thiếu ở đâu → ai nắm luật.

| # | Luật nghiệp vụ | Đang nằm ở đâu | Lặp / thiếu ở đâu | Domain expert |
|---|---|---|---|---|
| 1 | Không được bán quá số lượng tồn kho | **Không ở đâu cả.** `OrderService.CreateOrderAsync` trừ kho không kiểm tra (comment "controller đã check") | `ImportController` cũng trừ kho không kiểm tra; không có ràng buộc DB `Stock >= 0` | Chị Hoa (Kho) |
| 2 | Đơn phải có ít nhất 1 dòng hàng | `OrdersController.Create` (`Items.Count == 0`) | `ImportController` không kiểm (luôn 1 dòng nên "chạy được") | Linh (PO) |
| 3 | Miễn phí ship khi mua từ 3 sản phẩm, còn lại 30.000đ | `OrderService` (`>= 3`) | `ImportController` luôn ship = 0 (marketplace tự thu) — luật khác theo kênh bán, không ai ghi lại | Linh (PO) |
| 4 | Coupon chỉ giảm trên tiền hàng, không giảm phí ship | `OrderService` — **sai**: giảm trên (tiền hàng + ship) | `OrdersController.ChangeAddress` tính lại tổng và **bỏ mất** coupon | Mai (Marketing) |
| 5 | Tổng tiền = tiền hàng − giảm giá + phí ship | 3 công thức khác nhau: `OrderService`, `OrdersController.ChangeAddress`, `ImportController` | — | Anh Nam (Kế toán) |
| 6 | Đơn đã huỷ không được giao | `AdminController.Ship` so sánh `"Cancelled"` | `OrdersController.Cancel` ghi `"Canceled"` → luật không bao giờ chạy | Chị Hoa (Kho) |
| 7 | Huỷ đơn thì hoàn lại tồn kho | `OrdersController.Cancel` | Huỷ đơn đã giao vẫn cộng kho (không kiểm trạng thái) | Chị Hoa (Kho) |
| 8 | Chỉ đơn đã thanh toán mới được giao | **Không ở đâu cả** — `Ship` chấp nhận đơn "New" | — | Chị Hoa + Kế toán |
| 9 | Giá trên đơn là giá tại thời điểm đặt | `OrderItem.UnitPrice` copy từ `Product.Price` | Đúng — nhưng chỉ vì may mắn, không ai ghi luật | Linh (PO) |
| 10 | Trạng thái đơn hợp lệ: New → Paid → Shipped; New/Paid → Cancelled | Không ở đâu; `Status` là `string` tự do, ai cũng gán được | Mọi controller | Linh + Kho |

## Nhận xét

- **Luật không có "nhà"**: `Order` chỉ là túi dữ liệu (`public set` khắp nơi) nên luật trôi ra controller/service, mỗi
  "cửa" (web, marketplace, admin) tự viết lại một phiên bản. Đây chính là **Anemic Domain Model** + **Transaction Script**.
- **Không có ngôn ngữ chung**: "Canceled" vs "Cancelled", "New" nghĩa là gì? → Lab 01 (Ubiquitous Language).
- **Một model cho mọi thứ**: `Product` vừa là hàng trong catalog, vừa là tồn kho, vừa có cân nặng cho vận chuyển → Lab 03.
- **Hướng đi (DDD)**: đưa luật về **một chỗ duy nhất** — bên trong `Order` (aggregate, Lab 08) và các domain service
  (Lab 10) — để mọi cửa vào đều phải đi qua nó.
