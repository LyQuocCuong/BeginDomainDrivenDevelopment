# Subdomains của ShopFlow (Problem space) — đáp án Lab 03

Hai câu hỏi cho mỗi subdomain: **(1)** nó có làm ShopFlow **khác biệt** với đối thủ không? (Linh, Mai trả lời)
**(2)** luật nghiệp vụ ở đây **phức tạp** cỡ nào? (dev trả lời, dựa vào board Lab 02).

| Subdomain | Mô tả ngắn | Loại | Khác biệt (1–5) | Phức tạp (1–5) | Mua / tự xây? |
|---|---|---|---|---|---|
| **Pricing & Promotions** | Giá bán, khuyến mãi xếp chồng, coupon, giá theo hạng thành viên | **Core** | 5 | 5 | Tự xây, đội giỏi nhất, DDD đầy đủ |
| **Ordering** | Giỏ hàng, đặt hàng, vòng đời đơn (COD, chuyển khoản, đổi trả) | **Core** | 4 | 4 | Tự xây, DDD đầy đủ |
| **Inventory** | Tồn kho, giữ hàng, nhập/xuất, kiểm kê | Supporting | 2 | 3 | Tự xây (gọn), có thể thay bằng WMS sau |
| **Loyalty** | Điểm thưởng, hạng thành viên | Supporting | 3 | 2 | Tự xây đơn giản |
| **Shipping** | Tính phí, tạo vận đơn, theo dõi giao hàng | Supporting → Generic | 2 | 2 | Tích hợp hãng (GHN-like) qua ACL |
| **Catalog** | Nội dung sản phẩm, ảnh, danh mục | Supporting | 2 | 1 | CRUD / headless CMS — không cần DDD |
| **Payment** | Thu tiền qua cổng, đối soát | **Generic** | 1 | 3 | Mua: cổng thanh toán (VNPay-like) + ACL |
| **Identity** | Đăng nhập, tài khoản | **Generic** | 1 | 2 | Mua: Entra ID / Keycloak |

## Core Domain Chart

```mermaid
quadrantChart
    title ShopFlow Core Domain Chart
    x-axis Low model complexity --> High model complexity
    y-axis Low differentiation --> High differentiation
    quadrant-1 Core
    quadrant-2 Core (simple) / Supporting
    quadrant-3 Generic / Supporting
    quadrant-4 Generic (complex) - buy
    Pricing & Promotions: [0.9, 0.92]
    Ordering: [0.75, 0.78]
    Loyalty: [0.35, 0.55]
    Inventory: [0.55, 0.35]
    Shipping: [0.4, 0.3]
    Catalog: [0.15, 0.3]
    Payment: [0.6, 0.12]
    Identity: [0.4, 0.08]
```

## Nhận xét

- **Đầu tư ở đâu:** Pricing & Promotions và Ordering — chỗ ShopFlow cạnh tranh (khuyến mãi Black Friday, COD, đổi trả).
  Đây là nơi dùng DDD tactical đầy đủ (Module 1–3).
- **Không phí công:** Catalog là CRUD (Lab 00 đã nói: anemic là đủ); Payment, Identity mua ngoài và bọc bằng ACL (Lab 30).
- **Subdomain ≠ Bounded Context:** subdomain nằm ở **problem space** (business chia thế nào), bounded context nằm ở
  **solution space** (ta chia model/code thế nào). Thường 1–1, nhưng không bắt buộc: Pricing & Promotions là 1 subdomain
  có thể thành 2 context (`Pricing`, `Promotions`) khi lớn lên; Payment là 1 subdomain nhưng phần lớn nằm trong hệ thống
  của bên thứ ba.
- **Phân loại thay đổi theo thời gian:** nếu ShopFlow tự mở dịch vụ giao hàng nhanh 2 giờ, Shipping có thể thành core.

## Heuristic tìm ranh giới bounded context đã dùng

1. **Ngôn ngữ đổi** → context đổi ("sản phẩm" của Marketing ≠ "mặt hàng tồn" của Kho ≠ "kiện hàng" của Shipping).
2. **Người sở hữu luật khác nhau** (Mai quyết phụ phí cồng kềnh, không phải đội Shipping) → SF-1004.
3. **Pivotal event** trên board Lab 02 (Order placed, Payment confirmed, Order shipped).
4. **Tốc độ thay đổi khác nhau** (giá đổi hằng ngày, nội dung catalog đổi hằng tháng).
5. **Dữ liệu chỉ cần chung khoá** (SKU) → chỉ chia sẻ khoá, không chia sẻ model.
