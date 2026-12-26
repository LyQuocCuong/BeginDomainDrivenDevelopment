# Lab 37 — Bulk operations: "5.000 đơn một lúc, và DDD có còn dùng được không?"

> Module 5 · ~4–5 giờ · Yêu cầu: Lab 09 (một transaction, một aggregate), 18 (optimistic concurrency), 23 (specification),
> 26 (huỷ đơn quá hạn), 28–29 (outbox), 31 (saga giữ hàng) · Docker cho test integration · Jira: `TECH-254`

## 🎫 Ticket

> **SF-3701** · Người báo: **chị Thảo (Vận hành)** · Ưu tiên: **High**
>
> "Ba việc đang chậm đến mức không dùng được:
> 1. Sàn **Chợ Mây (hư cấu)** gửi file **vài nghìn đơn** mỗi sáng. Import xong thì mất cả buổi, có file **một dòng sai email** là cả file bị
>    từ chối, và hôm qua sàn gửi lại file cũ thì ta có **hai đơn cho cùng một mã**.
> 2. Sau đợt sale có **5.000 đơn quá hạn thanh toán**. Job huỷ mỗi giờ chỉ làm được 100 đơn. Hàng bị giữ mà không ai mua.
> 3. Danh sách đơn của back office có cả đơn từ mấy năm trước. Đơn đã đóng **quá 2 năm** thì cất đi."
>
> Bình luận của một dev: "DDD không hợp với bulk. Viết thẳng một câu `UPDATE` là xong, nhanh gấp trăm lần."
>
> Chị Minh (Tech Lead): "Câu đó đúng cho **một** trong ba việc. Việc nào, và vì sao hai việc kia không được?"

**Bạn sẽ học:**
- **Ba mức** xử lý bulk, và câu hỏi để chọn mức: *có ai cần biết từng cái đã đổi không?*
- Thứ làm chậm thường **không phải domain** mà là số **round trip** tới database. Đo trước, tối ưu sau.
- Gom nhiều aggregate vào một transaction: khi nào được phép, và khi một cái xung đột thì cứu các cái còn lại thế nào.
- Dùng **Specification** làm `WHERE` của một câu `UPDATE`, để luật không bị viết hai lần.
- Import file: **staging + `COPY`**, báo lỗi từng dòng, chạy lại không tạo trùng.
- Round trip **ẩn** của outbox mà log EF Core không cho bạn thấy.

## 🔍 Vì sao vấn đề này xảy ra

### DDD tối ưu cho "một", không phải cho "nhiều"

Mẫu chuẩn của ta: load **một** aggregate → gọi **một** method → save **một** transaction. Rất tốt cho một người bấm một nút. Khi chạy
trong vòng lặp 1.000 lần, nó thành 1.000 `SELECT` + 1.000 `UPDATE` + 1.000 message outbox. Khorikov viết đúng điều này: thao tác hàng
loạt nằm ngoài "vùng thoải mái" của DDD.

### Nhưng cái chậm là gì?

Đo trên PostgreSQL trong container, cùng máy (nên round trip đã rất rẻ; qua mạng thật chênh lệch còn lớn hơn):

| Huỷ 1.000 đơn | Thời gian | Lệnh gửi tới DB | Domain event |
|---|---:|---:|---|
| Từng đơn (chunk = 1) | 4.646 ms | 2.000 | ✅ đủ 1.000 |
| Chunk 10 | 865 ms | 200 | ✅ đủ 1.000 |
| **Chunk 100** | **511 ms** | **20** | ✅ đủ 1.000 |
| Một câu `UPDATE` | 55 ms | 1 | ❌ không có |

Cả ba dòng đầu chạy **cùng một code domain**: cùng `order.Cancel(policy)`, cùng số event. Chỉ khác số lần hỏi database, mà nhanh hơn
**9 lần**. Vậy "DDD chậm" ở đây thật ra là "**hỏi database từng cái một** thì chậm".

Câu `UPDATE` còn nhanh hơn 9 lần nữa. Nhưng nó rẻ vì nó **làm ít việc hơn**: không ai được báo là đơn đã huỷ, nên hàng vẫn bị giữ
(💥 1).

### Ba mức

```mermaid
flowchart TD
  Q1{"Có ai cần biết TỪNG cái đã đổi?<br/>(event, email, trả hàng về kho)"}
  Q1 -- "Có" --> L1["Mức 1: chunk aggregate<br/>1 load + 1 save mỗi 100 đơn"]
  Q1 -- "Không" --> Q2{"Luật diễn đạt được<br/>bằng một WHERE?"}
  Q2 -- "Không" --> L1
  Q2 -- "Có" --> Q3{"Đo rồi, mức 1<br/>có đủ nhanh không?"}
  Q3 -- "Đủ" --> L1
  Q3 -- "Không" --> L2["Mức 2: một câu UPDATE<br/>WHERE = specification"]
  N["Dữ liệu MỚI, số lượng lớn"] --> L3["Mức 3: COPY vào staging<br/>rồi tạo aggregate theo chunk"]
```

| | Việc trong ticket | Mức | Lý do |
|---|---|---|---|
| Huỷ đơn quá hạn | 2 | **1** | Mỗi đơn huỷ phải trả hàng về kho (saga, Lab 31) |
| Cất đơn cũ | 3 | **2** | Không ai phản ứng với "đơn đã được cất"; luật là một `WHERE` |
| Import từ sàn | 1 | **3 rồi 1** | Nhận file phải nhanh và nguyên vẹn; nhưng **đơn hàng** vẫn phải do domain tạo |

### "Một transaction, một aggregate" thì sao?

Lab 09 nói vậy, giờ ta save 100 đơn trong một transaction. Vernon liệt kê bốn lý do chính đáng để phá luật, và lý do đầu tiên chính là
đây: tạo nhiều aggregate cùng lúc cho tiện người dùng thì vô hại, vì **không có invariant nào nằm giữa chúng**. Chunk chỉ là cách rẻ hơn
để làm 100 việc độc lập.

Cái giá: 100 đơn **cùng thành công hoặc cùng thất bại**. Một khách trả tiền đúng lúc job chạy → `xmin` đổi → cả chunk rollback. Nên phải
có bước cứu (bước 2).

## 🛠️ Giải quyết

### Bước 1: Mức 1, chunk aggregate

Repository thêm một câu hỏi cho nhiều id ([`EfRepositories.cs`](solution/src/Modules/Ordering/ShopFlow.Ordering.Infrastructure/Persistence/EfCore/EfRepositories.cs)):

```csharp
public async Task<IReadOnlyList<Order>> GetManyAsync(IReadOnlyCollection<OrderId> ids, CancellationToken ct = default) =>
    await db.Orders.Where(o => ids.Contains(o.Id)).ToListAsync(ct);      // WHERE "Id" = ANY (@ids)
```

Handler của một chunk ([`CancelOverdueOrders.cs`](solution/src/Modules/Ordering/ShopFlow.Ordering.Application/Orders/CancelOverdueOrders.cs)):

```csharp
var policy = new OverduePaymentCancellation(clock.GetUtcNow());
var loaded = await orders.GetManyAsync([.. command.OrderIds.Select(id => new OrderId(id))], ct);   // 1 SELECT

foreach (var order in loaded)
    if (order.Cancel(policy).IsSuccess)      // DOMAIN quyết định từng đơn, y như mọi cửa vào khác
        cancelled.Add(order.Id.Value);

await unitOfWork.SaveChangesAsync(ct);       // EF Core gom 100 UPDATE vào một lệnh
```

Domain **không đổi một dòng**. EF Core tự gom các câu lệnh của một `SaveChanges` vào một batch; ta chỉ cần đừng gọi `SaveChanges` trong
vòng lặp.

**Mỗi chunk một scope DI** ([`IsolatedDispatcher.cs`](solution/src/BuildingBlocks/ShopFlow.BuildingBlocks.Application/IsolatedDispatcher.cs)).
`DbContext` sinh ra cho **một** unit of work. Chạy cả job trong một scope thì change tracker giữ mọi đơn từng load, và tệ hơn: sau một lần
save thất bại nó **vẫn giữ các thay đổi hỏng**, nên mọi lần save sau cũng thất bại (💥 4).

### Bước 2: Một đơn xung đột không được làm hỏng 99 đơn kia

```csharp
var outcome = await dispatcher.SendInOwnScopeAsync(commandFor(chunk), ct);
if (outcome.IsSuccess || chunk.Length == 1 || outcome.Error != ConcurrencyConflict.Error)
{
    outcomes.Add((chunk, outcome));
    continue;
}
foreach (var item in chunk)                  // chunk đã rollback: gửi lại TỪNG cái, trên dữ liệu mới
    outcomes.Add(([item], await dispatcher.SendInOwnScopeAsync(commandFor([item]), ct)));
```

Ba điều cần để ý:
- Gửi lại **cả command** (load lại, hỏi lại policy), không phải ép `SaveChanges` lần nữa. Đơn vừa được trả tiền sẽ bị policy từ chối.
- **Chỉ** thử lại khi lỗi là xung đột. Lỗi validation gửi lại vẫn ra đúng lỗi đó.
- Đường chậm chỉ chạy khi có xung đột, nên bình thường không tốn gì.

### Bước 3: Mức 2, một câu `UPDATE` mà luật vẫn ở domain

Nỗi sợ chính đáng về SQL bulk: luật bị viết **hai lần**, một trong C#, một trong SQL, rồi lệch nhau. Lab 23 đã có sẵn lời giải:
Specification là một `Expression`, vừa chạy trong bộ nhớ vừa dịch ra SQL.

```csharp
public sealed class ArchivableOrder(DateTimeOffset now) : Specification<Order>     // domain
{
    public override Expression<Func<Order, bool>> ToExpression()
    {
        var cutoff = _cutoff;
        return order => order.ArchivedAt == null
                        && (order.Status == OrderStatus.Delivered || order.Status == OrderStatus.Cancelled || order.Status == OrderStatus.Refunded)
                        && order.PlacedAt < cutoff;
    }
}
```

Hai nơi dùng nó: `Order.Archive(now)` hỏi về một đơn, và adapter đưa nó làm `WHERE`
([`EfOrderArchive.cs`](solution/src/Modules/Ordering/ShopFlow.Ordering.Infrastructure/Persistence/EfCore/EfOrderArchive.cs)):

```csharp
db.Orders.Where(which.ToExpression())
    .ExecuteUpdateAsync(set => set.SetProperty(o => o.ArchivedAt, at.ToUniversalTime()), ct);
```

Port `IOrderArchive` nhận **specification**, không nhận tiêu chí riêng, nên adapter không có chỗ để tự nghĩ ra luật.

`ExecuteUpdate` bỏ qua change tracker và không tự kiểm `xmin`. Vì sao ở đây vẫn an toàn?
- Điều kiện nằm **trong `WHERE`**. Ở READ COMMITTED, nếu row vừa bị người khác sửa, PostgreSQL chờ rồi **đánh giá lại `WHERE`** trên
  bản mới.
- Câu `UPDATE` làm `xmin` đổi, nên ai đã load đơn **trước đó** sẽ không save đè được (có test).

### Bước 4: Mức 3, nhận file bằng `COPY` rồi để domain tạo đơn

```
POST /orders/imports            → COPY cả file vào ordering."MarketplaceImportRows"  (nhanh, chưa phán xét) → 202 + id
POST /orders/imports/{id}/process → mỗi chunk 100 dòng: domain tạo đơn, ghi trạng thái dòng CÙNG transaction
GET  /orders/imports/{id}       → ví dụ: 4.987 imported, 9 duplicate, 4 rejected (dòng nào, vì sao)
```

Dùng `COPY` vào bảng **staging**, không vào bảng `Orders`. Đây là điểm mấu chốt: dòng trong staging **chưa phải là đơn hàng**, nó chỉ là
"thứ sàn đã viết". Không luật nào bị bỏ qua vì chưa có luật nào áp vào đó.

```csharp
await using (var copy = await connection.BeginBinaryImportAsync("COPY ordering.\"MarketplaceImportRows\" (…) FROM STDIN (FORMAT BINARY)", ct))
{
    foreach (var row in rows)
    {
        await copy.StartRowAsync(ct);
        await copy.WriteAsync(id, NpgsqlDbType.Uuid, ct);     // luôn ghi rõ kiểu
        …
    }
    await copy.CompleteAsync(ct);                             // quên dòng này = rollback, không có lỗi nào
}
```

| Lưu 10.000 dòng | Thời gian | Lệnh |
|---|---:|---:|
| `AddRange` + `SaveChanges` | 825–1.293 ms | 11 |
| `COPY` | 322–341 ms | 5 |

Nhanh hơn khoảng 3 lần, chứ không phải 100 lần: EF Core đã gom batch rất tốt. Với file vài trăm dòng, `AddRange` là đủ.

Rồi **domain** tạo đơn, qua factory `Order.ImportFromMarketplace`: cùng `AddLine`, cùng `Place`, cùng invariant. Tạo 100 object trong bộ nhớ
tốn micro giây; import 1.000 đơn theo chunk 100 mất 769 ms so với 6.295 ms khi làm từng dòng.

**Một sự việc khác thì event khác.** Đơn từ sàn raise `MarketplaceOrderImported`, không raise `OrderPlaced`. Handler của `OrderPlaced` gửi
email xác nhận và xoá giỏ hàng: 5.000 email cho những người mua **không** đặt ở shop của ta. Ra ngoài context thì nó vẫn thành
`OrderPlacedIntegrationEvent`, vì với Inventory một đơn là một đơn: phải giữ hàng.

**Không bao giờ tạo trùng**, hai lớp:
1. Hỏi trước, một câu cho cả chunk (`AlreadyImportedAsync`): bắt được gần hết và cho báo cáo đẹp.
2. **Unique index** trên `MarketplaceReference`: tiếng nói cuối cùng khi hai import chạy song song. Vi phạm index được dịch thành
   `ConcurrencyConflictException`, nên đi đúng con đường cứu ở bước 2, và lần thử lại nó thành `Duplicate`.

### Bước 5: Round trip mà bạn không nhìn thấy

Làm xong bước 1, log EF Core rất đẹp: 1 `SELECT`, 1 batch. Nhưng đếm bằng tracing của **Npgsql** thì khác:

| Huỷ 1.000 đơn, chunk 100 | Thời gian | Lệnh thật |
|---|---:|---:|
| Mặc định | 959 ms | **1.040** |
| + `MapWolverineEnvelopeStorage` | 511 ms | **20** |

Outbox của Wolverine ghi **mỗi message một `INSERT` riêng** trên connection của DbContext, đi vòng qua EF Core nên interceptor không thấy.
Một dòng trong `OnModelCreating` đưa bảng envelope vào model, và các message đi chung batch với đơn hàng:

```csharp
modelBuilder.MapWolverineEnvelopeStorage(MessagingSettings.WolverineSchema);
```

Architecture test của Lab 27 ("DbContext chỉ map bảng của mình") đỏ ngay. Ta thêm **một** ngoại lệ có lý do: schema `wolverine` là của thư
viện messaging, không của module nào.

### `start/`: bạn làm gì

| TODO | Ở đâu | Test xanh lên |
|---|---|---|
| (1) Luật `ArchivableOrder` | Domain | `BulkRulesTests` |
| (2) `Order.ImportFromMarketplace` + event riêng | Domain | `BulkRulesTests` |
| (3) `GetManyAsync` một câu + một save mỗi chunk | Application, Infrastructure | `Cancelling_250_overdue_orders…` 🐳 |
| (4) Gửi lại từng cái khi chunk xung đột | BuildingBlocks | `One_conflict_costs_one_item…` |
| (5) Tạo đơn từ dòng import | Application | `BulkOperationTests`, `BulkApiTests` |
| (6) `MapWolverineEnvelopeStorage` | Infrastructure | `The_messages_of_a_chunk_travel…` 🐳 |
| (7) Archive bằng `ExecuteUpdateAsync` | Infrastructure | `Archiving_is_one_statement…` 🐳 |
| (8) Staging bằng `COPY` | Infrastructure | `A_file_is_received_with_COPY…` 🐳 |

🐳 = cần Docker. Ban đầu: 12 test nhanh đỏ và 6 test PostgreSQL đỏ. Phần có sẵn: migration, bảng staging, endpoint, validator, báo cáo.

## ⚖️ So sánh phương án

| | Mức 1: chunk aggregate | Mức 2: `ExecuteUpdate` | Mức 3: `COPY` |
|---|---|---|---|
| Số round trip | 2 mỗi chunk | 1 | 1 (một luồng dữ liệu) |
| Luật nghiệp vụ | Domain chạy | Chỉ thứ dịch được ra `WHERE` | Không có |
| Domain event | ✅ | ❌ | ❌ |
| Kiểm concurrency | ✅ `xmin` | Tự viết trong `WHERE` | Unique index, constraint |
| Khi một dòng hỏng | Chunk rollback, thử lại từng cái | Dòng không khớp thì bỏ qua | Cả lệnh `COPY` thất bại |
| Dùng khi | **Mặc định** | Luật đơn giản, không ai phản ứng | Nạp dữ liệu lớn |

**Vẫn cần event mà mức 1 không đủ nhanh?** Hai hướng, theo thứ tự nên thử:
1. Chia job cho nhiều worker, mỗi worker vài chunk.
2. Mức 2 trong một transaction do bạn tự quản: `UPDATE … RETURNING "Id"` rồi tự ghi **một** event cho cả mẻ vào outbox (`OrdersCancelledInBulk`
   kèm danh sách id). Khi đó mọi consumer phải học thêm một contract mới. Đừng làm vậy trước khi đo.

**Specification + Command (Khorikov).** Ông đi xa hơn: specification tự sinh SQL, command mang sẵn điều kiện, repository có `BulkUpdate(command)`.
Chính ông cũng nói với đa số dự án thì SQL thuần có lẽ vẫn là lựa chọn tốt hơn. EF Core dịch `Expression` giúp ta, nên ở đây ta được phần
lợi (một luật) mà không phải viết bộ sinh SQL.

**Thư viện bulk?** Kiểm tra license trước khi thêm: `EFCore.BulkExtensions` chẳng hạn là dual license, công ty có doanh thu trên 1 triệu USD phải
mua bản thương mại ([license](https://nuget.org/packages/EFCore.BulkExtensions/8.1.2/license), xem 2026-12-26). Lab này chỉ dùng thứ có sẵn trong EF Core và Npgsql.

**Chunk bao nhiêu?** 10 → 100 giảm từ 865 xuống 511 ms. Chunk lớn hơn thì lợi thêm ít dần, mà transaction dài hơn, khoá nhiều row hơn, và mỗi
xung đột phải làm lại nhiều hơn. 100 là điểm bắt đầu hợp lý; đo trên dữ liệu của bạn.

## 💥 Break & Fix

Chạy sau mỗi lần phá (cần Docker):

```powershell
dotnet test --project tests/ShopFlow.Ordering.Infrastructure.Tests -- --filter-class "*BulkOperationsPostgresTests" --filter-class "*WolverineOutboxTests"
```

### 1. "Viết một câu UPDATE cho nhanh"

Thêm vào `IOrderArchive` một method `CancelAsync(ids)`, trong `EfOrderArchive` cài bằng `ExecuteUpdate`, rồi gọi nó trong
`CancelOverdueChunkHandler` thay cho vòng lặp:

```csharp
db.Orders.Where(o => ids.Contains(o.Id) && o.Status == OrderStatus.AwaitingPayment)
    .ExecuteUpdateAsync(set => set.SetProperty(o => o.Status, OrderStatus.Cancelled), ct);
```

Đơn huỷ thật, nhanh thật, không lỗi nào. Nhưng `Orders_cancelled_in_bulk_still_give_their_stock_back` đỏ: **reserved phải là 2 nhưng vẫn là 7**.
Không có `OrderCancelled` thì saga không trả hàng. Trên production, bạn chỉ biết khi kho báo "hết hàng" cho thứ đang nằm trên kệ.

**Sửa:** quay về mức 1. Trước khi chọn mức 2, tìm mọi nơi nghe event của aggregate đó.

### 2. Luật trong SQL trôi khỏi luật trong C#

Trong `EfOrderArchive`, bỏ specification và "viết thẳng cho dễ đọc":

```csharp
db.Orders.Where(o => o.ArchivedAt == null && o.PlacedAt <= at.ToUniversalTime().AddYears(-2)
                && (o.Status == OrderStatus.Delivered || o.Status == OrderStatus.Cancelled))
```

Hai lỗi nhỏ: quên `Refunded`, và `<=` thay cho `<`. `Archiving_is_one_statement_and_the_database_decides_like_the_domain` đỏ, chỉ rõ đơn nào
thiếu, đơn nào thừa. Test này so **cùng một tập đơn** qua hai con đường (SQL và `order.Archive`), gồm cả các giá trị sát biên.

**Sửa:** dùng `which.ToExpression()`. Nếu buộc phải viết SQL tay, hãy giữ lại đúng loại test này.

### 3. Bỏ bước thử lại từng cái

Trong `SendInChunksAsync`, luôn nhận kết quả của chunk (`if (true || outcome.IsSuccess …)`). Hai test đỏ:
- Import: mong đợi `(9, 1, 0)`, nhận được `(0, 0, 10)`. Một dòng tranh chấp làm **mười** dòng không vào.
- Huỷ đơn: một khách trả tiền đúng lúc → cả 20 đơn bị bỏ qua.

### 4. Cả job trong một scope

Cho `IsolatedDispatcher` gọi thẳng `IServiceProvider` của scope hiện tại, không tạo scope mới. Hai test trên đỏ **dù vẫn còn** bước thử lại:
sau lần save thất bại, change tracker vẫn giữ các đơn cũ với `xmin` cũ, nên mỗi lần thử lại đều gửi lại đúng những thay đổi hỏng.

### 5. Outbox âm thầm N + 1

Comment dòng `MapWolverineEnvelopeStorage`. Mọi hành vi vẫn đúng, chỉ có `The_messages_of_a_chunk_travel_in_the_same_batch_as_its_orders`
đỏ: **64 lệnh** thay vì dưới 10, cho 60 đơn.

## 🔭 Quan sát

- **`SqlRecorder`** (interceptor của EF Core) trả lời "EF gửi bao nhiêu lệnh". **`RoundTrips`** (tracing của Npgsql) trả lời "database nhận bao
  nhiêu lệnh". Khi hai con số khác nhau, có ai đó đang đi vòng qua EF.
- Test **đếm lệnh, không đo thời gian**: số lệnh giống nhau trên mọi máy, thời gian thì không.
- Tự đo trên máy bạn (bài đo là explicit test, không chạy trong lượt test thường):

```powershell
dotnet run --project tests/ShopFlow.Ordering.Infrastructure.Tests -- -explicit only -class "*BulkMeasurements" -showLiveOutput
```

- Bulk và giao diện realtime: 1.000 đơn huỷ là 1.000 event. Nếu có datagrid nghe SignalR, xem phần gom thông báo ở **Lab 33**.

## ✅ Kiểm chứng

- [ ] `dotnet test --solution ShopFlow.slnx -- --filter-not-trait "Category=Integration" --ignore-exit-code 8` xanh
- [ ] Bật Docker, `dotnet test --solution ShopFlow.slnx --max-parallel-test-modules 2` xanh
- [ ] Đã phá đủ 5 kịch bản 💥 và giải thích được vì sao test đỏ
- [ ] Đã tự chạy bài đo và so với bảng ở trên
- [ ] Nói được trong 1 phút: vì sao huỷ đơn dùng mức 1 mà cất đơn dùng mức 2

## 🎤 Góc phỏng vấn

**1. DDD có hợp với bulk update không?**
<details><summary>Gợi ý</summary>

Bulk không phải điểm mạnh của DDD, nhưng "chậm" thường do load/save từng cái, không do domain model. Đầu tiên gom round trip: load một
query, gọi domain, save theo chunk. Nếu đo thấy vẫn chưa đủ **và** không ai cần event thì dùng một câu `UPDATE` với luật lấy từ specification.
</details>

**2. `ExecuteUpdate` làm mất những gì so với load rồi save?**
<details><summary>Gợi ý</summary>

Domain event (nên mọi phản ứng phía sau), invariant trong method của aggregate, kiểm concurrency tự động, và sự đồng bộ với change tracker
(entity đang track bị cũ). Bù lại: điều kiện đặt trong `WHERE`, và kiểm số row bị ảnh hưởng.
</details>

**3. "Một transaction chỉ sửa một aggregate". Chunk 100 đơn có vi phạm không?**
<details><summary>Gợi ý</summary>

Có phá luật, và có lý do: không invariant nào nằm giữa các đơn, nên gộp lại chỉ để tiết kiệm round trip. Cái giá là cùng thành công cùng thất
bại; vì vậy khi xung đột phải thử lại từng cái. Vernon xem tạo hàng loạt là lý do chính đáng.
</details>

**4. Import file 50.000 dòng, thiết kế thế nào?**
<details><summary>Gợi ý</summary>

Tách nhận và xử lý. Nhận: `COPY` nguyên file vào staging, trả 202 + id. Xử lý: theo chunk, domain tạo aggregate, trạng thái dòng commit cùng
transaction với đơn. Dòng hỏng báo riêng, không từ chối cả file. Idempotent nhờ mã đơn của sàn + unique index. Dừng giữa chừng thì chạy tiếp
từ các dòng còn pending.
</details>

**5. Đã kiểm tra trùng bằng `SELECT` rồi, còn cần unique index không?**
<details><summary>Gợi ý</summary>

Cần. Giữa `SELECT` và commit luôn có khe hở cho một import khác. `SELECT` cho báo cáo đẹp trong trường hợp thường; index đảm bảo đúng trong mọi
trường hợp.
</details>

**6. Làm sao để luật không bị viết hai lần, ở C# và SQL?**
<details><summary>Gợi ý</summary>

Viết luật thành `Expression` (Specification): bộ nhớ thì compile, database thì EF dịch thành `WHERE`. Khi buộc phải viết SQL tay, viết một test
chạy cùng dữ liệu qua hai đường và so kết quả, gồm giá trị ở biên.
</details>

**STAR mẫu:** *S:* Job huỷ đơn quá hạn chỉ chạy được 100 đơn mỗi giờ, sau sale tồn 5.000 đơn giữ hàng. *T:* Tăng tốc mà không mất việc trả hàng về
kho. *A:* Đo số lệnh thay vì đoán: 2.000 lệnh cho 1.000 đơn. Gom load và save theo chunk 100, thử lại từng đơn khi xung đột; phát hiện outbox ghi
từng message và đưa nó vào cùng batch. Từ chối phương án một câu `UPDATE` vì saga cần event. *R:* Từ 4,6 giây xuống 0,5 giây cho 1.000 đơn, 20 lệnh,
domain không đổi, có test giữ số lệnh.

## 📚 Đọc thêm

- ⭐ [DDD and bulk operations](https://enterprisecraftsmanship.com/posts/ddd-bulk-operations/) — Vladimir Khorikov (2019): ba cách (tuần tự, SQL
  thuần, Specification + Command) và cái giá của từng cách.
- ⭐ [ExecuteUpdate and ExecuteDelete](https://learn.microsoft.com/en-us/ef/core/saving/execute-insert-update-delete) — Microsoft Learn: change
  tracking, transaction, concurrency, các giới hạn.
- ⭐ [Effective Aggregate Design: Reasons to Break the Rules](https://www.informit.com/articles/article.aspx?p=2020371&seqNum=6) — Vaughn Vernon:
  bốn lý do chính đáng để sửa nhiều aggregate trong một transaction.
- [Efficient Updating](https://learn.microsoft.com/en-us/ef/core/performance/efficient-updating) — Microsoft Learn: batching của `SaveChanges`,
  khi nào cần `ExecuteUpdate`.
- [COPY — Npgsql](https://www.npgsql.org/doc/copy.html) — binary import, phải `Complete`, ghi rõ `NpgsqlDbType`.
- [Populating a Database — PostgreSQL](https://www.postgresql.org/docs/current/populate.html) — nạp dữ liệu lớn: `COPY`, index, `ANALYZE`.
- [COPY — PostgreSQL](https://www.postgresql.org/docs/current/sql-copy.html) — xử lý lỗi, trigger, constraint.
- [Transaction Isolation — PostgreSQL](https://www.postgresql.org/docs/current/transaction-iso.html) — READ COMMITTED đánh giá lại `WHERE` khi row
  vừa bị sửa.
- [DbContext Lifetime](https://learn.microsoft.com/en-us/ef/core/dbcontext-configuration/) — một `DbContext` cho một unit of work.
- [Transactional Inbox and Outbox with EF Core — Wolverine](https://wolverinefx.net/guide/durability/efcore/outbox-and-inbox.html) —
  `MapWolverineEnvelopeStorage` và round trip.
- [Bulk update in CQRS](https://groups.google.com/g/dddcqrs/c/yZ7CnXvrBdk) — nhóm DDD/CQRS (2010–2011): cộng đồng cũng không có một đáp án chung.

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| `SaveChanges` trong vòng lặp | Copy từ use case một đơn | Một `SaveChanges` sau vòng lặp, chia chunk |
| Hàng vẫn bị giữ sau khi huỷ hàng loạt | `ExecuteUpdate` không raise event | Mức 1 (💥 1) |
| Sau một xung đột, mọi chunk sau đều lỗi | Dùng chung `DbContext` cho cả job | Mỗi chunk một scope (💥 4) |
| `COPY` chạy xong, bảng trống, không lỗi | Thiếu `CompleteAsync` | Gọi trước khi dispose |
| `COPY` báo sai kiểu hoặc dữ liệu lạ | Để Npgsql đoán kiểu | Luôn truyền `NpgsqlDbType` |
| Entity đang track vẫn mang giá trị cũ sau `ExecuteUpdate` | Nó không đụng tới change tracker | Không trộn hai kiểu trên cùng dữ liệu trong một `DbContext` |
| Job nạp trùng khi chạy lại | Không có khoá tự nhiên | Mã đơn của sàn + unique index |
| Mọi vi phạm unique đều thành "xung đột, thử lại" | Bắt `23505` mà không xem index nào | Chỉ dịch `IX_Orders_MarketplaceReference`; trùng email là lỗi thật |
| EF log 2 lệnh mà database nhận 60 | Outbox ghi ngoài EF Core | `MapWolverineEnvelopeStorage` (💥 5) |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md): 30 câu (tiếng Anh), đạt **≥ 25/30**.
