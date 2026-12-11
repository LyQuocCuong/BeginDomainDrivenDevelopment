# Lab 18 — Optimistic concurrency: "Hai nhân viên cùng duyệt hoàn tiền một đơn"

> Module 2 · ~3 giờ · Yêu cầu: Lab 17, Docker đang chạy · Jira: `TECH-194`

## 🎫 Ticket

> **SF-1401** · Người báo: **Kế toán** · Ưu tiên: **Highest**
>
> "Đơn 4.500.000 đ của chị Linh bị hoàn **6.000.000 đ**. Hai bạn CSKH cùng mở đơn, mỗi người bấm hoàn 3.000.000 đ trong vòng một
> giây. Hệ thống cho cả hai qua, còn DB chỉ ghi 'đã hoàn 3.000.000'. Phải chặn ngay."

**Nhiệm vụ:**
- Domain: `Order.Refund` — hoàn một phần hoặc toàn bộ, không bao giờ vượt số đã trả.
- Infrastructure: phát hiện ghi đè đồng thời bằng **optimistic concurrency** (`xmin` của PostgreSQL).
- Application: xung đột → `409 concurrency.conflict`, tiền chỉ đi **một lần**.

12 test đỏ phải xanh.

## 🔍 Vì sao vấn đề này xảy ra

### Invariant đúng trong MỘT instance, nhưng có HAI instance

```
Agent A                         DB (RefundedAmount)        Agent B
load order  (refunded = 0)  ←──  0
                                 0  ──→                    load order (refunded = 0)
Refund(3tr): 3tr ≤ 4,5tr ✔                                 Refund(3tr): 3tr ≤ 4,5tr ✔   ← cả hai đều "đúng"
save: SET refunded = 3tr    ──→  3tr
dispatch → bank: −3tr                                       save: SET refunded = 3tr  ──→ 3tr  (ghi đè!)
                                                            dispatch → bank: −3tr
                                 → DB nói 3tr, ngân hàng đã chuyển 6tr  (LOST UPDATE)
```

Aggregate bảo vệ invariant **trong bộ nhớ của một request**. Hai request song song mỗi bên có bản sao riêng. Không có lỗi nào
trong code domain cả: thứ còn thiếu là kiểm tra **"dữ liệu có còn như lúc tôi đọc không?"** ngay lúc ghi.

### Optimistic concurrency: kiểm tra phiên bản lúc ghi

Mỗi aggregate có một **version**. Câu UPDATE kèm điều kiện "version vẫn là cái tôi đã đọc":

```sql
UPDATE "Orders" SET "RefundedAmount" = @p0
WHERE "Id" = @p1 AND xmin = @p2          -- @p2 = xmin lúc đọc
RETURNING xmin;                          -- 0 dòng → EF ném DbUpdateConcurrencyException
```

PostgreSQL có sẵn cột hệ thống **`xmin`** (id transaction ghi dòng gần nhất), nên **không cần thêm cột**. Map một shadow property
`uint`. Domain không biết gì:

```csharp
order.Property<uint>("Version").IsRowVersion();   // Npgsql → cột xmin
```

### ⚖️ Optimistic hay pessimistic?

| | Optimistic (Lab 18) | Pessimistic (`SELECT … FOR UPDATE`, lock) |
|---|---|---|
| Giả định | Xung đột **hiếm** | Xung đột **thường xuyên** |
| Cơ chế | Không khoá; phát hiện lúc ghi (version) | Khoá dòng từ lúc đọc tới lúc commit |
| Người đến sau | Nhận lỗi → reload, quyết định lại | **Chờ** người trước xong |
| Rủi ro | Phải xử lý xung đột (409, retry) | Deadlock, giữ transaction lâu, khó scale; không dùng được khi người dùng "suy nghĩ" giữa đọc và ghi |
| Hợp với | Web, aggregate nhỏ, nhiều người đọc | Hàng đợi/kho tranh chấp cao, thao tác cực ngắn trong một transaction |

ShopFlow chọn optimistic: hai người cùng hoàn tiền một đơn là chuyện **hiếm**, nhưng khi xảy ra thì **phải** phát hiện.

### Xử lý xung đột: báo người dùng, hay retry?

- **Báo người dùng (409)**: mặc định của lab. Người thứ hai thấy "dữ liệu vừa thay đổi, tải lại", rồi nhìn số đã hoàn trước khi
  quyết định.
- **Retry tự động**: chỉ an toàn khi chạy **lại cả use case** trên dữ liệu mới (scope mới, DbContext mới), để invariant được
  kiểm tra lại. Test `After_a_conflict_running_the_use_case_again…` cho thấy kết quả là `order.refund_exceeds_paid`, không có
  lần hoàn thứ hai.
- **Không bao giờ** "ép" chính câu `SaveChanges` đó chạy lại bằng cách lấy version mới: đó là **client wins**, lost update quay
  lại (xem 💥).

### Ai làm gì

| Tầng | Việc |
|---|---|
| Domain | `Order.Refund` + invariant; không biết version |
| Infrastructure | `IsRowVersion` (xmin); `EfUnitOfWork` bắt `DbUpdateConcurrencyException` → ném `ConcurrencyConflictException` |
| Application | `ConcurrencyConflictException` (không phụ thuộc EF); `ConcurrencyConflictBehavior` → `Result` lỗi `concurrency.conflict` |
| Api | `ErrorType.Conflict` → 409 (mapping từ Lab 13) |

Event `OrderRefunded` → `IssueRefundWhenOrderRefunded` → `IPaymentGateway`. Event chỉ dispatch **sau commit** (Lab 16), nên request
thua cuộc không gửi tiền.

## 🛠️ Giải quyết

```powershell
cd labs/18-optimistic-concurrency/start
dotnet test   # 12 đỏ — TODO ở Domain/Ordering/Order.cs, EfUnitOfWork.cs, Behaviors/ConcurrencyConflictBehavior.cs
```

### Bước 1 — `Order.Refund` (domain)

```csharp
if (Status is not (OrderStatus.Paid or OrderStatus.Shipped)) return OrderErrors.NotRefundable(Status);
if (amount.Currency != Currency) return OrderErrors.CurrencyMismatch(Currency, amount.Currency);
if (amount == Money.Zero(Currency)) return OrderErrors.RefundNotPositive;
if (amount > RefundableAmount) return OrderErrors.RefundExceedsPaid(RefundableAmount);

RefundedAmount += amount;
if (RefundedAmount == AmountDue) Status = OrderStatus.Refunded;
Raise(new OrderRefunded(Id, CustomerId, amount, reason));
return Result.Success();
```

### Bước 2 — Đọc mapping & migration

- `OrderConfiguration`: `RefundedAmount` là complex type; `Property<uint>("Version").IsRowVersion()`.
- Migration `AddOrderRefunds`: Npgsql **không** tạo cột cho `xmin` (`migrations script` để xem). Có một bước **migration dữ liệu**:
  `UPDATE "Orders" SET "RefundedCurrency" = "Currency"`. Nếu thiếu bước này, các đơn cũ có currency `""` và
  `Currency.FromCode("")` ném lỗi khi load.

### Bước 3 — `EfUnitOfWork`: dịch exception

```csharp
try { await db.SaveChangesAsync(ct); }
catch (DbUpdateConcurrencyException conflict)
{
    throw new ConcurrencyConflictException("… changed by another request since they were loaded.", conflict);
}
```

Một transaction → không có gì được ghi; ném exception → không tới bước dispatch event.

### Bước 4 — `ConcurrencyConflictBehavior`

```csharp
try { return await next(); }
catch (ConcurrencyConflictException) when (FailureFactory.TryCreate<TResult>(Conflict, out var failure))
{
    return failure;   // concurrency.conflict → 409
}
```

Đăng ký **trong cùng** (sau Validation): `Logging(Validation(Concurrency(handler)))`. Request thua vẫn được log là "refused".

```powershell
dotnet test   # solution: 272 test xanh
```

## 💥 Break & Fix

1. PO phàn nàn "user ghét lỗi 409". Ai đó sửa `EfUnitOfWork`:
   ```csharp
   catch (DbUpdateConcurrencyException conflict)
   {
       foreach (var entry in conflict.Entries)
           entry.OriginalValues.SetValues((await entry.GetDatabaseValuesAsync(ct))!);   // "lấy version mới"
       await db.SaveChangesAsync(ct);                                                   // và ghi lại
   }
   ```
2. `dotnet test` → **2 test đỏ**: `Two_agents_refunding_at_once_send_the_money_back_only_once` (gateway nhận **6.000.000 đ**) và
   `The_second_of_two_overlapping_saves_is_refused`.
3. Đây là **client wins**: giá trị của B (`refunded = 3tr`, tính trên dữ liệu cũ) ghi đè giá trị của A. Lost update quay lại, chỉ
   là có thêm vài dòng code.
4. **Fix:** trả về `throw new ConcurrencyConflictException(...)`. Muốn tự động thì **chạy lại cả use case** trong scope mới, để
   domain kiểm tra invariant trên dữ liệu mới.

## 🔭 Quan sát

```powershell
docker compose up -d postgres
dotnet run --project src/ShopFlow.Api      # request Lab 18 cuối ShopFlow.Api.http, dán id của một đơn Paid
docker exec -it shopflow-postgres psql -U shopflow -d shopflow -c 'SELECT "Id","Status","RefundedAmount", xmin FROM "Orders";'
```

- Log EF: `UPDATE "Orders" SET "RefundedAmount" = @p0 WHERE "Id" = @p1 AND xmin = @p2 RETURNING xmin;`
- `xmin` đổi sau **mỗi** lần ghi dòng đó.
- Hoàn lần 2 vượt số còn lại → 409 `order.refund_exceeds_paid` (invariant). Hai request **chồng nhau** → 409
  `concurrency.conflict` (version).

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ.
- [ ] Vẽ được timeline lost update của ticket.
- [ ] Giải thích `WHERE … AND xmin = @original` và vì sao 0 dòng = xung đột.
- [ ] Phân biệt optimistic/pessimistic; retry use case vs "ép" SaveChanges.

## 🎤 Góc phỏng vấn

<details><summary>1. Lost update là gì? Aggregate có tự chống được không?</summary>

Hai transaction cùng đọc một bản, cùng sửa, bản ghi sau đè bản trước. Aggregate chỉ bảo vệ invariant trong một instance; giữa hai
request phải có concurrency control (version/optimistic lock hoặc lock).
</details>

<details><summary>2. Optimistic concurrency trong EF Core hoạt động thế nào?</summary>

Một property là concurrency token (rowversion hoặc `IsConcurrencyToken`). EF đọc nó cùng entity, thêm `AND token = @original`
vào UPDATE/DELETE; 0 dòng bị ảnh hưởng → `DbUpdateConcurrencyException`. PostgreSQL: dùng `xmin`.
</details>

<details><summary>3. Bắt được DbUpdateConcurrencyException rồi làm gì?</summary>

Tuỳ nghiệp vụ: báo người dùng (409, reload); retry cả use case với dữ liệu mới; hoặc merge từng field nếu nghiệp vụ cho phép.
Không ghi đè mù quáng (client wins) với dữ liệu tiền bạc.
</details>

<details><summary>4. Version thuộc về đâu trong DDD?</summary>

Mỗi aggregate một version (ranh giới nhất quán = ranh giới khoá). Có thể là shadow property (domain không biết) như lab, hoặc
version tường minh trên aggregate khi cần đưa ra API (ETag / If-Match) cho kịch bản người dùng mở form rất lâu.
</details>

<details><summary>5. Khi nào chọn pessimistic lock?</summary>

Xung đột thường xuyên, thao tác ngắn, nằm trong một transaction (giữ chỗ tồn kho cực nóng…). Trả giá: chờ, deadlock, khó scale,
không dùng được khi người dùng "suy nghĩ" giữa đọc và ghi.
</details>

**Mẫu STAR:**
> **S:** Một đơn bị hoàn tiền gấp đôi do hai nhân viên thao tác cùng lúc. **T:** Không bao giờ hoàn vượt số đã trả, kể cả khi
> song song. **A:** Invariant trong `Order.Refund`; optimistic concurrency bằng `xmin`; unit of work dịch lỗi EF sang exception
> của Application; behavior trả 409; tiền chỉ gửi sau commit; test hai scope chồng nhau trên PostgreSQL thật. **R:** Request thứ
> hai nhận 409, ngân hàng chỉ chuyển một lần.

## 📚 Đọc thêm

- ⭐ [EF Core — Handling concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency)
- [Npgsql — Concurrency tokens (xmin)](https://www.npgsql.org/efcore/modeling/concurrency.html)
- [Optimistic Offline Lock — Martin Fowler (PoEAA)](https://martinfowler.com/eaaCatalog/optimisticOfflineLock.html)

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| Không bao giờ có xung đột | Chưa cấu hình concurrency token | `Property<uint>("Version").IsRowVersion()` |
| `PendingModelChangesWarning` khi migrate | Đổi mapping (thêm/bỏ token) mà không tạo migration | `dotnet ef migrations add …` |
| `Currency '' is not supported` khi load đơn cũ | Cột mới NOT NULL có default `''` | Migration dữ liệu điền giá trị đúng |
| Test "xung đột" vẫn xanh dù không có token | Cả hai thao tác dùng cùng DbContext | Hai DbContext/scope riêng |
| Retry vẫn hoàn tiền hai lần | Retry `SaveChanges` thay vì cả use case | Scope mới, chạy lại handler |
| Application `using Microsoft.EntityFrameworkCore` để bắt exception | Rò rỉ hạ tầng | Infrastructure dịch sang `ConcurrencyConflictException` |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) — 30 câu, đạt **≥ 25/30**.
