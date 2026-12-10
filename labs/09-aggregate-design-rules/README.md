# Lab 09 — Aggregate design rules: "Aggregate Customer ôm hết Orders → chậm & lỗi concurrency"

> Module 1 · ~3 giờ · Yêu cầu: Lab 08 · Jira: `TECH-185`

## 🎫 Ticket

> **SF-1105** · Người báo: **Tuấn (Tech Lead)** · Ưu tiên: **High**
>
> "Bản prototype cho `Customer` chứa **giỏ hàng và toàn bộ đơn hàng** ('đơn thuộc về khách mà'). Khách thân thiết đổi tên
> mất 2 giây vì phải load 300 đơn cũ. Giờ cao điểm log đầy `DbUpdateConcurrencyException`: khách vừa thêm hàng vào giỏ trên
> điện thoại, cùng lúc cổng thanh toán xác nhận một đơn khác — **hai thao tác không liên quan đụng cùng một aggregate**."

**Nhiệm vụ:** tách `Customer`, `Cart`, `Order` thành **ba aggregate**, tham chiếu nhau bằng **ID**; điền **Aggregate Design
Canvas** cho Order. 6 test đỏ phải xanh.

## 🔍 Vì sao vấn đề này xảy ra

### Nhầm "có quan hệ" với "cùng aggregate"

Prototype vẽ aggregate theo **quan hệ dữ liệu** (khách có giỏ, có đơn → gom lại). Nhưng ranh giới aggregate phải vẽ theo
**invariant cần nhất quán ngay lập tức trong một transaction**. Đổi tên khách và thanh toán đơn không có luật nào ràng buộc
nhau — chúng không cần chung một boundary.

### 4 quy tắc của Vaughn Vernon (*Effective Aggregate Design*)

| # | Quy tắc | Áp vào ShopFlow |
|---|---|---|
| 1 | **Bảo vệ invariant thật** trong consistency boundary | Order giữ luật của dòng hàng/tổng tiền; không có luật nào cần Customer + Order cùng lúc |
| 2 | **Thiết kế aggregate nhỏ** | Customer chỉ còn Name/Email (~4 object), Order ~12 object |
| 3 | **Tham chiếu aggregate khác bằng ID** | `Order.CustomerId`, `Cart.CustomerId` — không giữ object `Customer` |
| 4 | **Ngoài boundary dùng eventual consistency** | "Tối đa 3 đơn chưa thanh toán" kiểm tra lúc đặt + job sửa sai; xoá giỏ sau khi đặt bằng event (Lab 12) |

Hệ quả: **1 transaction sửa 1 aggregate**. Muốn sửa nhiều → nhiều transaction nối bằng domain event / process (Lab 12, 27).

### Chi phí đo được

Đo bằng `ObjectGraph.Count` (số object phải load và theo dõi thay đổi):

| | Số object |
|---|---|
| Customer "god" mới tạo (`start/`) | 9 |
| Customer "god" sau 30 đơn đã thanh toán | **343** — và tăng mãi |
| Customer sau khi tách | ~4 |
| Order 1 dòng | ~12 |

Concurrency: mỗi aggregate có **một version** (Lab 18). Aggregate to = nhiều thao tác độc lập cùng tăng một version → xung
đột giả. Aggregate nhỏ → hai người chỉ đụng nhau khi thật sự sửa cùng một thứ.

### Tham chiếu bằng ID hay bằng object? (hai trường phái)

| | Vernon: **ID** | Khorikov: **object reference** (mặc định) |
|---|---|---|
| Lý do | Boundary rõ, không thể vô tình sửa aggregate khác, load nhỏ, dễ tách service | Persistence ignorance: domain không nên biết khái niệm "Id"; ORM lazy-load được |
| Rủi ro | Domain logic cần dữ liệu aggregate khác phải được truyền vào (domain service — Lab 10) | Dễ vô tình load/sửa aggregate khác trong cùng transaction |
| ShopFlow chọn | ✅ — kết hợp strongly-typed ID (Lab 07), hợp với hướng tách microservice (Module 4) | |

Khorikov cũng thừa nhận: ở repository và application service, ID là lựa chọn duy nhất.

### Aggregate Design Canvas

Công cụ của DDD Crew để thiết kế aggregate có chủ đích: **Name · Description · State Transitions · Enforced Invariants ·
Corrective Policies · Handled Commands · Created Events · Throughput · Size**. Hai ô cuối chính là chỗ "Customer god" lộ
ra: throughput cao (giỏ hàng sửa liên tục) và size tăng không giới hạn.

## 🛠️ Giải quyết

```powershell
cd labs/09-aggregate-design-rules/start
dotnet test   # 6 đỏ — đọc comment TODO ở Customer.cs và Cart.cs
```

### Bước 1 — Điền canvas trước khi sửa code

Copy `docs/aggregate-design-canvas-template.md`, điền cho **Order** và cho **Customer "god"**. So sánh ô *Throughput*, *Size*
và *Corrective Policies*. Đáp án: [`solution/docs/aggregate-design-canvas-order.md`](solution/docs/aggregate-design-canvas-order.md).

### Bước 2 — Customer chỉ còn dữ liệu của chính nó

Xoá `_orders`, `Orders`, `Cart`, `StartOrder()` khỏi `Customer`. Luật "tối đa 3 đơn chưa thanh toán" tạm thời không ở đâu —
Lab 10 đưa vào **domain service** (cần đếm đơn qua repository, không cần ôm đơn trong Customer).

### Bước 3 — Cart là aggregate riêng

```csharp
public sealed class Cart : Entity<CartId>
{
    public CustomerId CustomerId { get; }          // ID, không phải Customer
    public void AddItem(Sku sku, Quantity quantity) { /* cộng dồn, tối đa 50 sản phẩm */ }
    public void RemoveItem(Sku sku) { ... }
}
```

`CartItem` **không có giá**: giá quyết định lúc checkout (Pricing — Lab 10), không đóng băng trong giỏ.

### Bước 4 — Order biết khách qua `CustomerId`

```csharp
public static Order StartCheckout(CustomerId customerId, Email customerEmail)
```

`CustomerEmail` là **bản sao lúc checkout** (gửi hoá đơn tới đâu), không phải liên kết sống tới Customer — khách đổi email
sau đó không làm hoá đơn cũ đổi theo. `PlaceOrderCommand` thêm `CustomerId`.

```powershell
dotnet test   # solution: 107 test xanh
```

`AggregateDesignRuleTests` quét mọi aggregate root trong Domain: không field nào giữ (hoặc chứa collection của) aggregate
khác; kiểm tra kích thước object graph.

## 💥 Break & Fix

1. Một dev thấy tiện, thêm vào `Order`:
   ```csharp
   public Customer Customer { get; private set; } = null!;   // "để lấy tên khách in hoá đơn"
   ```
2. `dotnet test` → `Aggregates_reference_each_other_only_by_identity` **đỏ**: `Order.<Customer>k__BackingField holds Customer`.
3. Hậu quả nếu lọt: lưu Order có thể vô tình lưu cả Customer (2 aggregate / 1 transaction), load Order kéo theo Customer.
4. **Fix:** giữ `CustomerId`. Cần tên khách để in hoá đơn → query riêng ở read side (Lab 14/22), hoặc chụp lại dữ liệu cần
   thiết lúc checkout như `CustomerEmail`.
5. Thử đo: ở `start/`, tạo khách, gọi `StartOrder()` 30 lần rồi `ObjectGraph.Count(customer)` → 343.

## 🔭 Quan sát

- `dotnet test --filter AggregateDesignRuleTests` ở `start/` → thông báo lỗi liệt kê đúng `Customer._orders holds Order`,
  `Customer.<Cart>k__BackingField holds Cart`.
- So sánh canvas của Order và Customer "god": ô *Size* của Customer không có giới hạn trên.
- Tìm trong solution: không file nào trong `ShopFlow.Domain/Ordering` `using ShopFlow.Domain.Carts` — Order và Cart không biết
  nhau.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ.
- [ ] Canvas Order đã điền đủ 9 ô; giải thích được vì sao "3 đơn chưa thanh toán" là *corrective policy*.
- [ ] Nêu được 4 quy tắc của Vernon kèm ví dụ ShopFlow.
- [ ] Trình bày được tranh luận "tham chiếu bằng ID vs object" và lựa chọn của mình.

## 🎤 Góc phỏng vấn

<details><summary>1. Làm sao xác định ranh giới aggregate?</summary>

Theo invariant phải nhất quán **ngay lập tức** trong một transaction, không theo quan hệ dữ liệu hay màn hình UI. Bắt đầu
nhỏ (thường một entity), chỉ gom thêm khi có luật thật sự buộc chúng thay đổi cùng nhau. Đánh giá thêm throughput (xung đột)
và size (bộ nhớ/hiệu năng).
</details>

<details><summary>2. Vì sao "một transaction chỉ sửa một aggregate"?</summary>

Giữ aggregate là đơn vị nhất quán và đơn vị khoá/version; giảm xung đột concurrency; cho phép phân tán (mỗi aggregate có thể ở
service/database khác). Thay đổi nhiều aggregate → domain event + eventual consistency, hoặc saga.
</details>

<details><summary>3. Luật cần dữ liệu của nhiều aggregate (ví dụ tối đa 3 đơn chưa thanh toán) thì đặt ở đâu?</summary>

Không phình aggregate để chứa nó. Kiểm tra trong domain service (đếm qua repository) lúc thực hiện command; chấp nhận khả năng
lọt khi đồng thời và có corrective policy (job huỷ đơn quá hạn). Nếu nghiệp vụ đòi tuyệt đối → cân nhắc lại boundary hoặc
khoá ở mức khác — và đo chi phí.
</details>

<details><summary>4. Eventual consistency có đáng sợ không? Thuyết phục business thế nào?</summary>

Hỏi business: "nếu hai việc này lệch nhau vài giây thì sao?" — thường là chấp nhận được (giỏ hàng xoá chậm 1 giây, điểm thưởng
cộng sau vài giây). Thế giới thật vốn eventual (giấy tờ, chuyển khoản). Chỉ giữ strong consistency cho invariant thật.
</details>

<details><summary>5. Aggregate Design Canvas giúp gì?</summary>

Buộc trả lời các câu hỏi thiết kế trước khi code: trạng thái, invariant thật, luật nào nới ra ngoài (corrective policies),
command/event, throughput và size. Hai ô cuối thường phát hiện aggregate quá lớn.
</details>

**Mẫu STAR:**
> **S:** Aggregate Customer chứa giỏ và mọi đơn; đổi tên mất 2 giây, giờ cao điểm lỗi concurrency. **T:** Thiết kế lại ranh
> giới. **A:** Dùng Aggregate Design Canvas và 4 quy tắc của Vernon: tách Customer/Cart/Order, tham chiếu bằng strongly-typed
> ID, luật "3 đơn chưa thanh toán" thành policy kiểm tra + sửa sai; thêm test chặn tham chiếu object giữa aggregate.
> **R:** Load customer từ 343 xuống ~4 object, xung đột giả biến mất.

## 📚 Đọc thêm

- ⭐ [Effective Aggregate Design — Vaughn Vernon](https://www.dddcommunity.org/library/vernon_2011/) — 4 quy tắc (Part I–III, PDF).
- [Aggregate Design Canvas — DDD Crew](https://github.com/ddd-crew/aggregate-design-canvas) — mẫu canvas và giải thích từng ô.
- [Link to an aggregate: reference or Id? — Vladimir Khorikov](https://enterprisecraftsmanship.com/posts/link-to-an-aggregate-reference-or-id/) — quan điểm đối lập có lý lẽ.
- [DDD_Aggregate — Martin Fowler](https://martinfowler.com/bliki/DDD_Aggregate.html) — nhắc lại: transaction không vượt ranh giới aggregate.
- [Using tactical DDD to design microservices — Azure](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/tactical-ddd) — mục *Aggregates*.

## 🧯 Lỗi thường gặp

| Lỗi / hiểu lầm | Nguyên nhân | Cách sửa |
|---|---|---|
| Vẽ aggregate theo sơ đồ ER/khoá ngoại | Nhầm quan hệ dữ liệu với invariant | Hỏi: luật nào cần nhất quán **ngay** trong 1 transaction? |
| `Order.Customer` "để tiện lấy tên" | Tham chiếu object giữa aggregate | `CustomerId` + query/đọc riêng hoặc chụp dữ liệu lúc checkout |
| Lưu Order và Customer trong một `SaveChanges` | Một transaction nhiều aggregate | Mỗi use case sửa một aggregate; phần còn lại qua event |
| Nhét luật "3 đơn chưa thanh toán" vào Customer | Một luật kéo cả lịch sử vào boundary | Domain service + corrective policy |
| Giá nằm trong giỏ hàng | Đóng băng giá sai thời điểm | Giá quyết định lúc checkout |
| Aggregate quá nhỏ, invariant thật bị tách đôi | Áp quy tắc "nhỏ" máy móc | Invariant thật phải nằm trọn trong một boundary (quy tắc 1 đứng đầu) |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) — 30 câu, đạt **≥ 25/30**.
