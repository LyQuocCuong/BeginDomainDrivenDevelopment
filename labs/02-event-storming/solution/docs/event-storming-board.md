# Event Storming board — ShopFlow (đáp án Lab 02)

Nguồn: `interviews.md` (Linh, chị Hoa, anh Nam, Mai, Support). Màu theo quy ước DDD Crew:
🟧 domain event · 🟦 command · 🟨 actor · 🟪 policy · 🩷 external system · 🟩 read model · 🟥 hotspot.

## Bước 1 — Chaotic exploration (mọi người dán event, chưa sắp xếp)

Item added to cart · Item removed from cart · Coupon applied · Order placed · Stock reserved · Stock reservation failed ·
Payment requested · Payment confirmed · Payment failed · Bank transfer reconciled · Unpaid order expired · Stock released ·
Order cancelled · Order picked · Order packed · Order shipped · Delivery failed · Order delivered · Parcel returned to
warehouse · Cash on delivery collected · Loyalty points earned · Membership tier upgraded · Return requested · Returned item
restocked · Refund issued · Loyalty points clawed back · Stock received · Stock adjusted · Promotion launched · Coupon issued ·
Coupon redeemed · Loyalty points redeemed.

> Đã loại khỏi board: "Order updated", "Cart updated", "Shipment saved" — đó là **thao tác trên bảng database**, không
> phải sự kiện nghiệp vụ. Hỏi lại "updated thế nào?" thì ra event thật: *Payment confirmed*, *Order cancelled*…

## Bước 2 — Enforce the timeline (Process level, luồng thanh toán online)

| # | Actor 🟨 | Command 🟦 | Hệ thống / Aggregate | Domain Event 🟧 | Policy 🟪 (hễ… thì…) | Read model 🟩 | Hotspot 🟥 |
|---|---|---|---|---|---|---|---|
| 1 | Khách | Add item to cart | Cart | **Item added to cart** | | Product page (giá, còn hàng?) | |
| 2 | Khách | Apply coupon | Cart → Promotions | **Coupon applied** | | Cart summary | H3 coupon có giảm phí ship? |
| 3 | Khách | Place order | Order | **Order placed** ⭐ | Hễ đơn được đặt → giữ hàng; hễ dùng mã → trừ lượt mã | Checkout summary | |
| 4 | (policy) | Reserve stock | StockItem | **Stock reserved** / **Stock reservation failed** | Hễ giữ hàng thất bại → huỷ đơn, báo khách | Tồn khả dụng | H1 giữ 30 phút hay 24 giờ? |
| 5 | (policy) | Redeem coupon | Coupon | **Coupon redeemed** | | Lượt mã còn lại | H6 2 khách dùng lượt cuối cùng lúc |
| 6 | Khách | Pay | Cổng thanh toán 🩷 | **Payment requested** | | | |
| 7 | Cổng thanh toán 🩷 | (callback) | Payment | **Payment confirmed** ⭐ / **Payment failed** | Hễ thanh toán xong → đưa vào danh sách chờ soạn; hễ quá hạn chưa trả → huỷ đơn + nhả hàng | | Số tiền lệch tổng đơn? |
| 7b | Anh Nam | Reconcile bank transfer | Payment | **Bank transfer reconciled** → **Payment confirmed** | | Sao kê ngân hàng | |
| 8 | (đồng hồ) | Expire unpaid order | Order | **Unpaid order expired** → **Order cancelled** → **Stock released** | | | |
| 9 | Nhân viên kho | Pick order | Fulfillment | **Order picked** | | Danh sách chờ soạn (theo giờ thanh toán) | H4 hết hàng thật khi soạn |
| 10 | Nhân viên kho | Pack order | Fulfillment | **Order packed** | | | |
| 11 | Nhân viên kho | Hand over to carrier | Shipment / Hãng vận chuyển 🩷 | **Order shipped** ⭐ | | | |
| 12 | Hãng vận chuyển 🩷 | (webhook) | Shipment | **Delivery failed** (×3 → **Parcel returned to warehouse**) / **Order delivered** ⭐ | Hễ giao thành công → cộng điểm | Tra cứu trạng thái đơn (Support) | Đơn giao thất bại 3 lần ở trạng thái gì? |
| 13 | (policy) | Earn points | LoyaltyAccount | **Loyalty points earned** → **Membership tier upgraded** | | Khách sắp lên hạng (Mai) | H5 cộng điểm ngay hay sau 7 ngày đổi trả? |
| 14 | Khách | Request return | Order | **Return requested** | | | |
| 15 | Nhân viên kho | Receive returned item | StockItem | **Returned item restocked** | Hễ kho nhận lại hàng → hoàn tiền | | |
| 16 | Anh Nam | Issue refund | Payment | **Refund issued** | Hễ hoàn tiền → thu hồi điểm | | |
| 17 | (policy) | Claw back points | LoyaltyAccount | **Loyalty points clawed back** | | | H5 hiện không ai làm |

**Luồng phụ (không theo đơn):** Mai *Launch promotion* → **Promotion launched**, *Issue coupon* → **Coupon issued**;
Kho *Receive supplier delivery* → **Stock received**; *Count stock* → **Stock adjusted**.

**Luồng COD (khác biệt):** Order placed → Stock reserved → **(soạn hàng ngay)** → Order shipped → Order delivered →
**Cash on delivery collected** (hãng chuyển tiền hằng tuần) → Payment confirmed. → Mâu thuẫn với luật "chỉ soạn đơn đã
thanh toán" (H2).

```mermaid
flowchart LR
    classDef event fill:#ffb74d,stroke:#e65100,color:#000
    classDef command fill:#64b5f6,stroke:#0d47a1,color:#000
    classDef policy fill:#ce93d8,stroke:#4a148c,color:#000
    classDef actor fill:#fff59d,stroke:#f57f17,color:#000
    classDef system fill:#f48fb1,stroke:#880e4f,color:#000
    classDef hotspot fill:#ef5350,stroke:#b71c1c,color:#fff

    C([Khách]):::actor --> PO[Place order]:::command --> OP[Order placed ⭐]:::event
    OP --> P1{{Hễ đơn được đặt → giữ hàng}}:::policy --> SR[Stock reserved]:::event
    SR -.-> H1[/H1: giữ 30' hay 24h?/]:::hotspot
    C --> PAY[Pay]:::command --> GW[(Cổng thanh toán)]:::system --> PC[Payment confirmed ⭐]:::event
    PC --> P2{{Hễ đã thanh toán → chờ soạn}}:::policy --> PK[Order picked]:::event --> PA[Order packed]:::event
    PA --> SH[Order shipped ⭐]:::event --> CR[(Hãng vận chuyển)]:::system --> OD[Order delivered ⭐]:::event
    OD --> P3{{Hễ giao xong → cộng điểm}}:::policy --> LE[Loyalty points earned]:::event
    OP -.-> H2[/H2: COD soạn trước khi trả tiền?/]:::hotspot
```

## Bước 3 — Hotspots

| # | Hotspot | Ai liên quan | Hướng xử lý / người quyết |
|---|---|---|---|
| H1 | Thời gian giữ hàng cho đơn chưa trả: Kho muốn 30 phút, PO muốn 24 giờ (chuyển khoản) | Linh, chị Hoa | Giữ theo **phương thức thanh toán** (online 30', chuyển khoản 24h) → Linh chốt; mô hình hoá ở Lab 10/22 |
| H2 | COD: giao hàng **trước** khi có tiền, mâu thuẫn luật "chỉ soạn đơn đã thanh toán" | Chị Hoa, anh Nam, Linh | Luật thật là "chỉ soạn đơn **được phép giao**": online = đã trả; COD = đã giữ hàng. → State machine Lab 21 |
| H3 | Coupon có giảm phí ship không? (bug SF-1001) | Mai, anh Nam | Mai: không. Ghi vào glossary Pricing (Lab 22–24) |
| H4 | Hết hàng thật lúc soạn (kiểm kê lệch): giao thiếu hay huỷ cả đơn? | Chị Hoa, Linh | Chưa có câu trả lời → hỏi khách (Support). Ghi nhận, chưa code |
| H5 | Điểm thưởng: cộng khi giao hay sau 7 ngày đổi trả? Ai thu hồi khi hoàn tiền? | Mai, anh Nam | Cộng sau khi hết hạn đổi trả hoặc thu hồi bằng event → Lab 31, 36 |
| H6 | Mã giảm giá có giới hạn lượt bị dùng vượt (Black Friday) | Mai | Trừ lượt trong cùng nhất quán với `Coupon` → concurrency Lab 18 |
| H7 | "Đơn của tôi đang ở đâu?" — Support cần một màn hình gom trạng thái từ nhiều nơi | Support | Read model / projection → Lab 17, 33 |

## Bước 4 — Pivotal events → các giai đoạn

| Pivotal event | Kết thúc giai đoạn | Bắt đầu giai đoạn |
|---|---|---|
| **Order placed** | Mua sắm (giỏ, coupon) | Chờ thanh toán & giữ hàng |
| **Payment confirmed** | Thanh toán | Xử lý kho (soạn, đóng gói) |
| **Order shipped** | Xử lý kho | Vận chuyển |
| **Order delivered** | Vận chuyển | Hậu mãi (điểm thưởng, đổi trả) |

## Bước 5 — Ứng viên aggregate & bounded context

| Nhóm event | Ứng viên aggregate (từ Constraint / "ai quyết định?") | Ứng viên bounded context |
|---|---|---|
| Item added/removed, Coupon applied, Order placed/cancelled, Unpaid order expired, Return requested | `Cart`, `Order` | **Ordering** (core) |
| Promotion launched, Coupon issued/redeemed | `Promotion`, `Coupon` | **Pricing & Promotions** (core) |
| Stock reserved/failed/expired/released/received/adjusted, Returned item restocked | `StockItem` (theo SKU) | **Inventory** (supporting) |
| Payment requested/confirmed/failed, Bank transfer reconciled, COD collected, Refund issued | `Payment` | **Payment** (generic, tích hợp cổng ngoài) |
| Order picked/packed/shipped, Delivery failed, Order delivered, Parcel returned | `Shipment` | **Shipping / Fulfillment** (supporting) |
| Loyalty points earned/redeemed/clawed back, Tier upgraded | `LoyaltyAccount` | **Loyalty** (supporting) |

Nhận xét: ranh giới context trùng với chỗ **ngôn ngữ đổi** (Kho nói "soạn, đóng gói", Kế toán nói "đối soát, hoàn tiền")
và với **pivotal events**. Lab 03 sẽ kiểm tra lại bằng subdomain và Bounded Context Canvas.
