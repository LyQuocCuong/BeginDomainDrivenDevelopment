# Context Map — ShopFlow (đáp án Lab 04)

Ký hiệu: **U** = upstream (ảnh hưởng tới phía kia), **D** = downstream (bị ảnh hưởng). OHS = Open Host Service,
PL = Published Language, ACL = Anticorruption Layer, CF = Conformist, SK = Shared Kernel, C/S = Customer–Supplier.

```mermaid
flowchart LR
    subgraph ShopFlow
        Catalog["Catalog<br/>(supporting)"]
        Pricing["Pricing & Promotions<br/>(core)"]
        Ordering["Ordering<br/>(core)"]
        Inventory["Inventory<br/>(supporting)"]
        Shipping["Shipping<br/>(supporting)"]
        Loyalty["Loyalty<br/>(supporting)"]
    end
    PayGate[["PayGate (VNPay-like)<br/>external"]]
    Carrier[["Hãng vận chuyển (GHN-like)<br/>external"]]
    Identity[["Identity provider<br/>external"]]
    Legacy[("ShopFlow.Legacy<br/>Big Ball of Mud")]

    Inventory -- "U: OHS / PL (StockAvailabilityV1)<br/>C/S" --> Ordering
    Pricing -- "U: OHS / PL (PriceQuote)<br/>Partnership" --> Ordering
    Ordering -- "U: PL (OrderPlaced, OrderDelivered)" --> Loyalty
    Ordering -- "U: PL (OrderPaid)<br/>C/S" --> Shipping
    PayGate -- "U → D: ACL" --> Ordering
    Carrier -- "U → D: ACL" --> Shipping
    Identity -- "U → D: CF" --> Ordering
    Catalog -. "SK: Sku" .- Pricing
    Legacy -- "U → D: ACL (Lab 34)" --> Ordering
    Catalog -. "Separate Ways" .- Loyalty
```

## Bảng quan hệ

| Upstream (U) | Downstream (D) | Pattern | Dữ liệu / message | Lý do chọn |
|---|---|---|---|---|
| Inventory | Ordering | **Customer–Supplier** + **OHS / Published Language** | `StockAvailabilityV1` (Lab 04), sau này `StockReserved` event | Ordering là khách hàng quan trọng; Inventory cam kết giữ hợp đồng V1, đổi nội bộ tự do (SF-1005) |
| Pricing & Promotions | Ordering | **Partnership** + PL | Báo giá đơn hàng (giá, giảm giá, phí ship) | Hai core domain cùng tiến hoá, ra mắt khuyến mãi phải phối hợp; hai đội lên kế hoạch chung |
| Ordering | Shipping | **Customer–Supplier** + PL | `OrderPaid` / yêu cầu giao hàng | Shipping (downstream) đưa nhu cầu; Ordering (upstream) cân nhắc khi đổi |
| Ordering | Loyalty | **Published Language** (event) | `OrderDelivered`, `RefundIssued` | Loyalty chỉ lắng nghe; Ordering không cần biết Loyalty tồn tại |
| PayGate (bên thứ ba) | Ordering | **Anticorruption Layer** | Mã `vnp_ResponseCode`, số tiền ×100 | Model của vendor khác nghĩa, ta không đổi được nó → dịch ở biên (`ShopFlow.Ordering.AntiCorruption`) |
| Hãng vận chuyển | Shipping | **Anticorruption Layer** | Trạng thái vận đơn của hãng | Mỗi hãng một bộ mã; có thể đổi hãng (Lab 30) |
| Identity provider | Ordering, Loyalty | **Conformist** | `sub`, email trong token | Generic, chuẩn OIDC đủ tốt, không đáng dịch — chấp nhận model của họ |
| Catalog ↔ Pricing ↔ Inventory ↔ Shipping | — | **Shared Kernel** (rất nhỏ) | `Sku` | Khoá chung duy nhất (Lab 03); đổi `Sku` phải cả 4 đội đồng ý |
| ShopFlow.Legacy | Ordering mới | **ACL** quanh **Big Ball of Mud** | Đơn hàng cũ, `Status` string | Không để "bùn" lan sang model mới; strangle dần ở Lab 34 |
| Catalog | Loyalty | **Separate Ways** | — | Không có nhu cầu tích hợp; Loyalty tự giữ tên hạng, không cần danh mục |

## Quan hệ giữa các đội (team relationships)

| Cặp | Quan hệ | Hệ quả |
|---|---|---|
| Ordering ↔ Pricing | **Mutually dependent** | Phải giao cùng nhau → Partnership, họp kế hoạch chung |
| Inventory → Ordering | **Upstream / Downstream** | Inventory ảnh hưởng Ordering, không ngược lại → hợp đồng PL có version |
| Catalog ↔ Loyalty | **Free** | Đổi bên này không ảnh hưởng bên kia |

## Quyết định cho SF-1005

1. **Inventory công bố hợp đồng** `ShopFlow.Inventory.Contracts` (`StockAvailabilityV1`, `IStockAvailability`). Quy ước:
   không đổi tên / xoá field của V1; thay đổi lớn → thêm V2 song song, báo trước 1 sprint.
2. **Ordering chỉ tham chiếu Contracts**, không tham chiếu project Inventory (test `Ordering_references_Inventory_contracts_not_the_Inventory_project`).
3. **Ordering ghim hợp đồng** bằng test dạng JSON (`Stock_availability_v1_keeps_its_wire_format`) — consumer-side contract test.
4. **Cổng thanh toán đi qua ACL**: `IPaymentGateway` (ngôn ngữ Ordering) ← `PayGateAdapter` + `PayGateTranslator`. Mã lạ
   không biết → `Failed` (an toàn), không làm sập luồng.
