# Lab 02 — Event Storming: "Không ai nắm toàn bộ quy trình từ giỏ hàng tới giao hàng"

> Module 0 · ~3 giờ · Yêu cầu: Lab 01 · Jira: `TECH-178`

## 🎫 Ticket

> **SF-1003** · Người báo: **Tuấn (Tech Lead)** · Ưu tiên: **High**
>
> "Trước khi refactor, tôi muốn **cả công ty** nhìn thấy quy trình từ lúc khách thêm hàng vào giỏ tới lúc nhận hàng và
> đổi trả. Hiện mỗi người chỉ biết khúc của mình: Linh biết checkout, chị Hoa biết kho, anh Nam biết tiền, Mai biết khuyến
> mãi. Chuẩn bị giúp tôi một buổi **Event Storming**: tôi đã phỏng vấn trước từng người
> ([`start/docs/interviews.md`](start/docs/interviews.md)). Đầu ra: board, danh sách điểm nóng, và đề xuất chia hệ thống."
>
> Ghi chú thêm: bản nháp event do một bạn dev viết từ **bảng database** (`OrderUpdated`, `CartUpdated`…) — xem có dùng
> được không.

## 🔍 Vì sao vấn đề này xảy ra

### Tri thức nằm rải rác trong đầu nhiều người

Không ai sai, nhưng **không ai có bức tranh toàn cảnh**. Hậu quả: luật mâu thuẫn nhau mà không ai biết (kho soạn đơn COD
chưa trả tiền ↔ Ordering cấm soạn đơn chưa trả), và việc "rơi giữa hai ghế" (thu hồi điểm thưởng khi hoàn tiền — không ai
làm). Phỏng vấn từng người riêng lẻ không lộ ra các mâu thuẫn này; **đặt mọi người trước cùng một bức tường** thì lộ ngay.

### Event Storming là gì

**Event Storming** (Alberto Brandolini) là một **workshop cộng tác** để khám phá domain phức tạp: domain expert và dev
cùng dán **sticky note** lên một cuộn giấy dài (hoặc Miro), lấy **domain event** làm trung tâm. Vì sao bắt đầu bằng
event? Vì ai cũng kể được "chuyện gì đã xảy ra" bằng ngôn ngữ của mình, không cần biết thiết kế.

| Sticky | Màu (quy ước DDD Crew) | Ý nghĩa | Ví dụ ShopFlow |
|---|---|---|---|
| **Domain Event** | Cam | Việc **đã xảy ra**, động từ **thì quá khứ** | *Order placed*, *Stock reserved* |
| **Command** | Xanh dương | Yêu cầu làm gì đó (có thể bị từ chối) | *Place order*, *Reserve stock* |
| **Actor** | Vàng nhỏ | Người ra quyết định / gửi command | Khách, nhân viên kho, anh Nam |
| **Policy** | Tím (lilac) | Phản ứng tự động: **"hễ X xảy ra thì làm Y"** | Hễ *Order placed* → giữ hàng |
| **External System** | Hồng (rộng) | Hệ thống bên ngoài | Cổng thanh toán, hãng vận chuyển |
| **Read model / Query model** | Xanh lá | Thông tin người ta cần **nhìn** để quyết định | Danh sách chờ soạn |
| **Hotspot** | Hồng/đỏ neon | Mâu thuẫn, câu hỏi chưa ai trả lời | "Giữ hàng 30' hay 24h?" |
| **Constraint** (xưa gọi là *Aggregate*) | Vàng nhạt lớn | Thứ ra quyết định / giữ luật | `Order`, `StockItem` |

**Pivotal event:** vài event **quan trọng nhất** chia dòng thời gian thành các giai đoạn (*Order placed*, *Order shipped*…)
— thường cũng là nơi ranh giới context đi qua.

### Ba cấp độ

| Cấp | Ai tham gia | Mục tiêu | Đầu ra cho ShopFlow |
|---|---|---|---|
| **Big Picture** | Cả công ty (10–30+ người) | Hiểu toàn bộ business, tìm điểm nóng, ứng viên bounded context | Timeline từ giỏ hàng → đổi trả, hotspot H1–H7 |
| **Process Modelling** | Nhóm nhỏ quanh một quy trình | Mô tả quy trình đầy đủ: event → policy → command → event, tìm nút thắt | Bảng timeline thanh toán online + COD |
| **Software Design** (Design level) | Dev + domain expert | Thêm **aggregate/constraint**, luật, read model → sẵn sàng code | Ứng viên aggregate `Order`, `StockItem`, `Payment`… (Lab 08–09) |

### Quy trình workshop (theo cheat sheet của DDD Crew)

1. **Chaotic exploration** — mọi người tự dán event, không tranh luận, không sắp xếp.
2. **Enforce the timeline** — sắp xếp từ trái sang phải, luồng song song xếp trên/dưới; lộ ra chỗ thiếu, chỗ trùng.
3. **Hotspots** — đánh dấu mâu thuẫn và câu hỏi, **không** cố giải quyết ngay.
4. **Add concepts when needed** — thêm command, actor, policy, read model, external system, rồi pivotal event, rồi
   nhóm thành aggregate/bounded context.

### "OrderUpdated" — vì sao event CRUD vô dụng

```csharp
// ❌ Viết từ bảng database: chuyện gì đã xảy ra? Phải đoán qua NewStatus.
public sealed record OrderUpdated(Guid OrderId, string NewStatus, DateTimeOffset OccurredAt) : IDomainEvent;

// ✅ Viết từ workshop: mỗi event là một sự thật nghiệp vụ, mang đúng dữ liệu cần thiết.
[Pivotal]
public sealed record PaymentConfirmed(Guid OrderId, decimal Amount, DateTimeOffset OccurredAt) : IDomainEvent;
public sealed record OrderCancelled(Guid OrderId, string Reason, DateTimeOffset OccurredAt) : IDomainEvent;
```

Event CRUD làm mất **ý định** (khách huỷ? hết hạn? thanh toán?), buộc người nghe phải so sánh trạng thái cũ/mới, và không
gắn được policy ("hễ *Order updated* thì…" — thì sao?).

## 🛠️ Giải quyết

Code: [`start/`](start) · đáp án: [`solution/`](solution).

### Bước 1 — Chạy workshop trên giấy

Đọc `start/docs/interviews.md`, rồi điền `start/docs/board-template.md` theo 4 bước ở trên (có thể dùng Miro/Excalidraw
miễn phí rồi chép lại). Mẹo khi đọc transcript:

- Câu "khi khách **bấm Đặt hàng**…" → command *Place order* + event *Order placed*.
- Câu "**hễ** đơn đã thanh toán thì màn hình kho hiện…" → policy + read model.
- Câu "**chưa chốt**", "**ai quyết?**", "**không ai làm**" → hotspot.

So với đáp án: [`solution/docs/event-storming-board.md`](solution/docs/event-storming-board.md) (timeline 17 bước,
Mermaid, 7 hotspot, 4 pivotal event, 6 ứng viên context).

### Bước 2 — Event catalog

Đưa event tìm được vào code (`src/ShopFlow.EventCatalog`), mỗi khu vực một namespace:

```csharp
namespace ShopFlow.EventCatalog.Ordering;

/// <summary>Pivotal: from here on prices are locked and ShopFlow owes the customer something.</summary>
[Pivotal]
public sealed record OrderPlaced(Guid OrderId, string CustomerEmail, decimal TotalAmount, string PaymentMethod,
    DateTimeOffset OccurredAt) : IDomainEvent;
```

`EventNamingTests` kiểm tra quy ước của workshop: event **thì quá khứ**, **không** dùng từ CRUD (`Updated`, `Saved`,
`Processed`…), đúng 4 pivotal event được đánh dấu, và event được chia theo **≥ 4 khu vực**.

```powershell
cd labs/02-event-storming/start
dotnet test      # 4 test đỏ với bản nháp "từ database"
cd ../solution
dotnet test      # 4 test xanh
```

> Catalog này chỉ là **bản ghi lại kết quả workshop**. Domain event thật (do aggregate phát ra, có dispatcher) được làm ở
> Lab 12.

## 💥 Break & Fix

1. Một dev thêm vào solution:
   ```csharp
   namespace ShopFlow.EventCatalog.Ordering;
   public sealed record OrderUpdated(Guid OrderId, string NewStatus, DateTimeOffset OccurredAt) : IDomainEvent;
   ```
   với lý do "gộp lại cho gọn, khỏi phải tạo nhiều event".
2. `dotnet test` → `No_event_uses_crud_words` **đỏ**.
3. Hỏi lại trong workshop: "*updated* như thế nào?" → ra 3 sự thật khác nhau: *Payment confirmed*, *Order cancelled*,
   *Unpaid order expired* — mỗi cái có policy riêng (soạn hàng / nhả hàng / báo khách).
4. **Fix:** xoá `OrderUpdated`, dùng các event có ý nghĩa đã có.

## 🔭 Quan sát

- Đếm event theo namespace ở solution: khu vực nào nhiều event nhất? (gợi ý: nơi phức tạp nhất — ứng viên core domain).
- Xem bảng timeline: **ngôn ngữ đổi** ở đâu? (Linh "đặt hàng", chị Hoa "soạn, đóng gói, xuất kho", anh Nam "đối soát").
  Ranh giới ngôn ngữ ≈ ranh giới bounded context.
- Hotspot H2 (COD) sẽ quay lại ở Lab 21 khi thiết kế state machine cho đơn hàng.

## ✅ Kiểm chứng

- [ ] Board của bạn có ≥ 20 domain event, sắp theo thời gian, có command/actor/policy/read model/external system.
- [ ] Có ≥ 5 hotspot, mỗi cái ghi ai liên quan và ai quyết.
- [ ] Chỉ ra được 4 pivotal event và giai đoạn mà chúng phân chia.
- [ ] `dotnet test` ở `start/` xanh sau khi bạn viết lại event catalog.

## 🎤 Góc phỏng vấn

<details><summary>1. Event Storming là gì, vì sao lấy domain event làm trung tâm?</summary>

Workshop cộng tác của Alberto Brandolini để khám phá domain. Event (việc đã xảy ra, thì quá khứ) là thứ domain expert kể
được tự nhiên mà không cần biết thiết kế; sắp theo thời gian thì lộ ra quy trình, chỗ thiếu và mâu thuẫn.
</details>

<details><summary>2. Phân biệt command, event và policy.</summary>

Command: yêu cầu (có thể bị từ chối) — *Place order*. Event: sự thật đã xảy ra, không thể từ chối — *Order placed*.
Policy: phản ứng tự động "hễ event X thì gửi command Y" — hễ *Order placed* thì *Reserve stock*.
</details>

<details><summary>3. Pivotal event và hotspot dùng để làm gì?</summary>

Pivotal event: vài event quan trọng nhất, chia timeline thành giai đoạn — gợi ý ranh giới bounded context. Hotspot: đánh
dấu mâu thuẫn/câu hỏi mở để không bị kẹt tranh luận; xử lý sau với đúng người quyết.
</details>

<details><summary>4. Vì sao "OrderUpdated" là event tồi?</summary>

Nó mô tả thay đổi trên dòng database, không nói chuyện gì xảy ra trong nghiệp vụ; người nghe phải đoán qua trạng thái
mới; không gắn được policy rõ ràng; gom nhiều sự thật khác nhau vào một. Event tốt: *PaymentConfirmed*, *OrderCancelled*.
</details>

<details><summary>5. Từ board Event Storming ra aggregate và bounded context thế nào?</summary>

Nhóm các command/event quanh thứ **ra quyết định và giữ luật** (constraint/aggregate: `Order`, `StockItem`). Nhóm các
aggregate theo **ngôn ngữ** và **pivotal event** → ứng viên bounded context. Kiểm chứng lại bằng subdomain và Bounded
Context Canvas (Lab 03).
</details>

**Mẫu STAR:**
> **S:** Không ai nắm quy trình đầu-cuối, luật mâu thuẫn giữa các phòng ban. **T:** Có bức tranh chung trước khi
> refactor. **A:** Phỏng vấn trước 4 domain expert, chạy Event Storming Big Picture rồi Process level, đánh dấu 7 hotspot
> và 4 pivotal event, đề xuất 6 bounded context. **R:** Lộ ra mâu thuẫn COD và lỗ hổng thu hồi điểm thưởng — hai vấn đề
> trước đó không ai biết; roadmap refactor bám theo các context.

## 📚 Đọc thêm

- ⭐ [EventStorming — Alberto Brandolini](https://www.eventstorming.com/) — trang chính thức: các "style" của workshop, sách trên Leanpub.
- ⭐ [EventStorming Glossary & Cheat Sheet — DDD Crew](https://github.com/ddd-crew/eventstorming-glossary-cheat-sheet) — màu sticky, thuật ngữ, 3 cấp độ, các bước workshop, chuẩn bị phòng.
- [DDD Starter Modelling Process — DDD Crew](https://github.com/ddd-crew/ddd-starter-modelling-process) — Event Storming nằm ở bước nào trong 8 bước từ Understand → Code.
- 📖 Sách: *Introducing EventStorming* — Alberto Brandolini (Leanpub).

## 🧯 Lỗi thường gặp

| Lỗi / hiểu lầm | Nguyên nhân | Cách sửa |
|---|---|---|
| Event viết thì hiện tại / mệnh lệnh ("Create order") | Nhầm với command | Event = quá khứ: *Order placed* |
| Event kiểu CRUD ("Order updated") | Nghĩ theo bảng database | Hỏi "updated thế nào?" → tách thành event có nghĩa |
| Tranh luận cả buổi một chỗ | Cố giải quyết mâu thuẫn ngay | Dán hotspot, đi tiếp, xử lý sau |
| Chỉ có dev tham gia | Coi là buổi thiết kế kỹ thuật | Bắt buộc có domain expert; dev nghe nhiều hơn nói |
| Nhảy ngay vào aggregate | Bỏ qua Big Picture | Đi đúng thứ tự: event → timeline → hotspot → concept |
| `Events_are_grouped_by_business_area` đỏ | Để event ở namespace gốc | Mỗi khu vực một namespace (`...EventCatalog.Inventory`) |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) — 30 câu, đạt **≥ 25/30**.
