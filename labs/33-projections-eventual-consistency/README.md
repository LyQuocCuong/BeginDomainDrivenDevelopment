# Lab 33 — Projections & Eventual Consistency: "Dashboard tồn kho phải tính từ event"

> Module 5 · ~5 giờ · Yêu cầu: Lab 32 (Inventory event-sourced bằng Marten), Lab 17 (read model / CQRS), Lab 28 (eventual
> consistency giữa module) · Docker chỉ cần cho test PostgreSQL · Jira: `TECH-209`

## 🎫 Ticket

> **SF-3301** · Người báo: **anh Phúc (Trưởng kho)** · Ưu tiên: **High**
>
> "Từ khi tồn kho chuyển sang event (Lab 32), tôi cần một **dashboard**: mọi SKU, còn bao nhiêu, cái nào **sắp hết**, tháng này
> nhập bao nhiêu, huỷ/mất bao nhiêu, bao nhiêu lần giữ hàng **hết hạn**. Hiện mở trang nào cũng phải hỏi từng SKU một, và chậm."
>
> Bình luận của chị Minh (Tech Lead): "Lab 32 trả lời 'còn bao nhiêu' bằng cách **replay cả stream** mỗi lần hỏi
> (`EventSourcedStockReadModel`). Một SKU thì được, 2 000 SKU trên một màn hình thì không. Event là nguồn sự thật, nhưng **đọc** thì
> phải từ **projection**: những document dựng sẵn từ event, đúng hình dạng màn hình cần.
> 1. Số tồn mà Ordering hỏi trước khi nhận đơn **không được trễ**: dùng projection **inline** (cùng transaction với event).
> 2. Số liệu hoạt động trên dashboard **được phép trễ một chút**: dùng projection **async** (async daemon chạy nền). Write path không
>    phải trả giá cho nó.
> 3. Projection phải **rebuild** được: sửa bug projection thì xoá đi, dựng lại từ event.
> 4. Projection phải **idempotent**: một event được giao hai lần chỉ được tính một lần."
>
> Bình luận của chị Lan (Frontend): "Hôm qua anh kho bấm 'Điều chỉnh -2', dashboard chưa đổi, anh ấy bấm thêm lần nữa thành
> **-4**. API cần nói rõ: **'đã ghi nhận, đang cập nhật'**, và cho tôi biết khi nào dashboard đã có thay đổi đó."
>
> Bình luận của chị Lan (thêm 2026-12-26): "Trang **danh sách đơn** tự tải lại khi có đơn đổi (SignalR). Sáng nay job huỷ đơn quá hạn
> chạy, 100 đơn đổi trạng thái, mỗi đơn bắn một tin. 50 người đang mở trang, mỗi người query lại 100 lần. Database **chết luôn**."

**Bạn sẽ học:**
- **Projection / read model** dựng từ event: hàm thuần `(view, event) → view`, viết một lần, Marten và bản in-memory dùng chung.
- **Inline** (strong consistency, cùng transaction) vs **async** (eventual consistency, daemon + **checkpoint**).
- **Rebuild**: xoá view + checkpoint, chiếu lại mọi event. Rebuild phải ra **đúng** con số của projection chạy live.
- **Idempotent projection**: mỗi view nhớ version cuối đã áp dụng. Event đến lần hai (daemon crash trước khi lưu checkpoint, rebuild
  bị ngắt rồi chạy tiếp) bị bỏ qua.
- **Eventual consistency trên UI**: `202 Accepted` + `Location` + **polling**, trạng thái `"processing"` / `"updating"`
  (Asynchronous Request-Reply pattern). Đây là **read-your-writes** bằng *position*.
- **Push qua SignalR mà không spam**: 100 domain event vẫn là 100 event, nhưng màn hình chỉ nhận **một** tin và query **một** lần.

## 🔍 Vì sao vấn đề này xảy ra

### Event tốt cho việc ghi, dở cho việc đọc

Lab 32 cho ta một nguồn sự thật không thể chối cãi: mọi thay đổi là một event. Nhưng câu hỏi của màn hình không phải "điều gì đã
xảy ra với SKU này", mà là "**mọi** SKU **bây giờ** ra sao, cái nào dưới 10". Trả lời bằng event = load và fold **mọi** stream ở mỗi
request. Chi phí tăng theo số event, không theo số dòng trên màn hình.

CQRS (Lab 14, 17) đã nói: **model để ghi** (aggregate, kiểm tra luật) và **model để đọc** (hình dạng màn hình) là hai thứ khác nhau.
Với Event Sourcing, model đọc được **dựng từ event**: đó là **projection**.

### Projection không phải bản sao thứ hai của sự thật

Projection là một **cache bền vững** (durable cache), **suy ra** từ event. Nếu projection sai (bug), ta không "sửa dữ liệu": ta sửa
code rồi **rebuild**. Muốn vậy, projection phải **tất định**: cùng chuỗi event phải luôn ra cùng document, hôm nay hay năm sau. Đọc
`DateTimeOffset.UtcNow`, gọi API ngoài, hay đọc một bảng khác bên trong projection đều phá điều này (💥 2).

### Async thì phải chấp nhận "chưa kịp"

Một projection async chạy **sau** khi transaction ghi event đã commit. Giữa hai thời điểm đó, ai đọc dashboard sẽ thấy dữ liệu
**cũ**. Đây không phải bug, đây là **eventual consistency**: sớm muộn sẽ khớp. Bug thật nằm ở UI **giả vờ** là đã khớp. Người dùng
không thấy thay đổi, nghĩ là chưa ăn, bấm lại. Lệnh không idempotent (`-2` là một **delta**) thế là thành `-4`.

### "Ít nhất một lần" là mặc định của mọi thứ chạy nền

Daemon đọc một batch event, ghi view, **rồi** lưu checkpoint. Nếu view và checkpoint không cùng một transaction (projection ra một
store khác: search index, reporting DB, cache), một lần crash giữa hai bước nghĩa là batch đó được đọc **lại**. Projection
`Received += quantity` không nhớ gì sẽ **cộng hai lần**. Rebuild bị ngắt rồi chạy tiếp cũng vậy (💥 1).

### Mỗi event một tin SignalR = tự DDoS mình

`CancelOverdueOrdersHandler` (Lab 26) huỷ tới 100 đơn, **mỗi đơn một transaction** (Lab 09), nên có 100 `OrderCancelled`. Domain
không sai: đó là 100 sự thật, email và tồn kho cần từng cái. Sai ở chỗ **dịch 1-1** ra màn hình:

> 100 đơn × 50 trình duyệt đang mở = **5 000** câu query danh sách, gần như cùng một lúc

Màn hình không cần biết "điều gì đã xảy ra với từng đơn". Nó chỉ cần một **gợi ý**: "danh sách của bạn có thể đã cũ". Gợi ý thì gộp
được, mất một cái cũng không sao. Vì vậy ta gộp ở **tầng thông báo**, không đụng vào domain.

## 🛠️ Giải quyết

```
                      ┌─────────────── cùng transaction ───────────────┐
POST /adjustments ──► │ StockItem.Adjust → StockAdjusted → mt_events   │
                      │                    StockLevelProjection (INLINE)│──► mt_doc_stocklevelview ◄── Ordering (IStockReadModel)
                      └────────────────────────────────────────────────┘
                                   │ (một lúc sau)
                      async daemon: đọc event sau checkpoint
                                   ▼
                      StockActivityProjection (ASYNC) ──► mt_doc_stockactivityview ◄── GET /dashboard
                      mt_event_progression: "StockActivity:All" = position cuối đã chiếu
```

### Bước 1: Projection là hàm thuần (Application)

`ShopFlow.Inventory.Application/Projections.cs`:

```csharp
public sealed record ProjectedEvent(long Position, long Version, DateTimeOffset RecordedAt, IDomainEvent Data);

public sealed record StockLevelView(string Id, int OnHand, int Reserved, long Version, DateTimeOffset UpdatedAt)
{
    public const int LowStockBelow = 10;
    public int Available => Math.Max(0, OnHand - Reserved);
    public bool IsLow => Available < LowStockBelow;
}

public static class StockLevelProjection
{
    public static StockLevelView Evolve(StockLevelView? view, string sku, ProjectedEvent e)
    {
        view ??= new StockLevelView(sku, 0, 0, 0, e.RecordedAt);
        if (e.Version <= view.Version) return view;   // already applied: an event counts ONCE

        var next = e.Data switch
        {
            StockReceived received => view with { OnHand = view.OnHand + received.Quantity },
            StockAdjusted adjusted => view with { OnHand = view.OnHand + adjusted.Delta },
            StockReserved reserved => view with { Reserved = view.Reserved + reserved.Quantity },
            ReservationReleased released => view with { Reserved = view.Reserved - released.Quantity },
            _ => view,
        };
        return next with { Version = e.Version, UpdatedAt = e.RecordedAt };   // the event's time, never the clock
    }
}
```

- **Position** = vị trí của event trong **toàn bộ** store (Marten: `seq_id`, tăng dần qua mọi stream). Daemon đếm tiến độ bằng nó.
- **Version** = vị trí trong **stream** của SKU. View là một document per SKU (per stream), nên version là đủ cho idempotency:
  "event có version ≤ version tôi đã áp dụng thì bỏ qua".
- `StockActivityView` (Received, WrittenOff, Found, ReservationsMade, HoldsExpired, ReservationsReleased) theo cùng mẫu.
- Không có dependency vào Marten: test projection là test hàm thuần (`A_projection_applies_an_event_delivered_twice_only_once`).

### Bước 2: Marten: inline và async là **một dòng đăng ký**

`MartenProjections.cs`: adapter mỏng quanh hàm thuần:

```csharp
public sealed class StockLevelMartenProjection : SingleStreamProjection<StockLevelView, string>
{
    public const string ProjectionName = "StockLevel";
    public StockLevelMartenProjection() => Name = ProjectionName;

    public override StockLevelView? Evolve(StockLevelView? snapshot, string id, IEvent e) =>
        StockLevelProjection.Evolve(snapshot, id, MartenEvents.Projected(e));   // e.Sequence, e.Version, e.Timestamp
}
```

`InventoryEventStore.Configure`:

```csharp
opts.Projections.Add(new StockLevelMartenProjection(), ProjectionLifecycle.Inline);
opts.Projections.Add(new StockActivityMartenProjection(), ProjectionLifecycle.Async);
```

`DependencyInjection`: `AddMarten(...).UseLightweightSessions().AddAsyncDaemon(DaemonMode.Solo)`. Daemon là một `IHostedService`.
**Solo** = một node chạy mọi projection. Nhiều node thì dùng `HotCold` (bầu leader bằng advisory lock) hoặc để Wolverine phân phối.

- Inline: `SaveChangesAsync` của unit of work (Lab 32) ghi event **và** `mt_doc_stocklevelview` trong **một** transaction. Ordering
  đọc nó qua `ProjectedStockReadModel` thay cho fold của Lab 32: không replay, một `LoadManyAsync`.
- Async: daemon đọc event sau mark của nó trong `mt_event_progression` (`StockActivity:All`), ghi document, dời mark.

### Bước 3: Daemon in-memory: thấy rõ checkpoint, batch, crash

Test nhanh không có PostgreSQL. `InMemoryProjectionDaemon` làm đúng việc của một daemon, đủ nhỏ để đọc hết:

```csharp
while (streams.After(Checkpoint, BatchSize) is { Count: > 0 } batch)
{
    foreach (var (sku, recorded) in batch)
        _views[sku] = StockActivityProjection.Evolve(_views.GetValueOrDefault(sku), sku, recorded.ToProjected());

    if (CrashBeforeCheckpoint?.Invoke() == true)
        throw new ProjectionDaemonCrashedException();   // the views moved, the checkpoint did not

    _checkpoint = batch[^1].Event.Position;
}
```

Hai bước **cố ý tách rời**, giống projection ra một store khác. Hook `CrashBeforeCheckpoint` cho test giết daemon đúng chỗ đau
nhất. `RebuildAsync` = xoá view + checkpoint = 0 + `CatchUpAsync`. Trong API không có database, `InMemoryProjectionDaemonService`
(`BackgroundService`) gọi `CatchUpAsync` mỗi 100 ms.

`InMemoryEventStreams.Commit` (Lab 32) giờ gán **position** toàn cục cho mỗi event và cập nhật `StockLevelView` **dưới cùng lock**:
đó là "inline" của bản in-memory.

### Bước 4: Dashboard nói thật về độ trễ

`GetInventoryDashboardQuery` ghép hai projection: tồn kho (inline, chính xác) + hoạt động (async, có thể trễ) và kèm
`ProjectionProgress(ProjectedPosition, LatestPosition)` với `Behind`. Progress được đọc **trước** dữ liệu, nên dữ liệu trả về **ít
nhất** mới bằng progress.

Marten: `ProjectedPosition` = `Sequence` của shard `StockActivity:All` (`store.Advanced.AllProjectionProgress()`);
`LatestPosition` = `max(seq_id)` của `mt_events` (sequence của Marten có thể đã vượt event cuối nếu một append thất bại).

### Bước 5: API: 202 + Location + polling

```
POST /api/v1/inventory/APP-PRO2/adjustments   {"delta":-5,"reason":"Lost"}
→ 202 Accepted
  Location: /api/v1/inventory/dashboard?position=1043
  {"position":1043}

GET /api/v1/inventory/dashboard?position=1043        (projection chưa tới 1043)
→ 202 Accepted   Retry-After: 1
  {"status":"processing","position":1043,"projectedPosition":1040}

GET /api/v1/inventory/dashboard?position=1043        (đã tới)
→ 200 OK  {"status":"upToDate","projectedPosition":1043,"latestPosition":1043,"behind":0,"rows":[...]}
```

- Lệnh **đã được ghi** khi trả 202 (event + stock level inline đã commit). 202 ở đây nghĩa là "**read model** chưa có", không phải
  "lệnh chưa chạy". Validation lỗi vẫn trả 400 ngay (Asynchronous Request-Reply pattern: validate trước, rồi mới 202).
- `position` là **read-your-writes token**: client chỉ hiển thị dashboard có position ≥ position lệnh của mình. Trong lúc chờ, UI
  hiện "đang cập nhật…" và khoá nút, nên không ai bấm hai lần.
- `position` lấy bằng `max(seq_id)` **sau** khi commit. Nếu có request khác ghi cùng lúc, nó có thể lớn hơn event của ta một chút.
  Như vậy vẫn an toàn: client chờ lâu hơn vài ms, không bao giờ thấy dữ liệu thiếu thay đổi của mình.
- `GET /dashboard` không có `position` → luôn 200, kèm `status: "updating"` nếu `behind > 0`.
- `POST /api/v1/inventory/projections/stock-activity/rebuild` → `RebuildStockActivityCommand`. Với Marten, rebuild đi qua daemon
  **đang chạy** (`IProjectionCoordinator.DaemonForMainDatabase()`), không có host thì dựng daemon tạm (`BuildProjectionDaemonAsync`).

### Bước 6: Database của Lab 32 chưa có view

Projection inline chỉ thấy event **mới** ghi qua nó. Một database tạo ở Lab 32 có stream nhưng không có `StockLevelView`.
`InventoryEventStore.PrepareAsync` (chạy lúc khởi động Development) kiểm tra: có event mà chưa có view nào → `RebuildProjectionAsync("StockLevel")`
một lần. Ở production, đây là bước deploy ("thêm projection = rebuild projection"), không phải code khởi động.

### Bước 7: SignalR cho danh sách đơn: nhiều event, ít tin, ít query

Tất cả nằm ở `ShopFlow.Bootstrapper/Realtime` (presentation). Không file nào của Ordering phải sửa: ta chỉ **subscribe** thêm vào domain
event đã có.

```mermaid
flowchart LR
    E["100 × OrderCancelled<br/>(sau commit)"] --> H["ReportOrderChange<br/>chỉ ghi lại id"]
    H --> F[("OrderChangeFeed<br/>Channel trong bộ nhớ")]
    F --> B["OrderChangeBroadcaster<br/>gom 500 ms, bỏ trùng"]
    B -- "1 tin OrdersChanged" --> G["mỗi trình duyệt<br/>createReloader"]
    G -- "1 query, trễ ngẫu nhiên 0–2 s" --> Q["GET /api/v1/orders"]
```

**Server** (`OrderChangeBroadcaster`, một `BackgroundService`):

```csharp
while (await feed.Reader.WaitToReadAsync(stoppingToken))
{
    await Task.Delay(Window, clock, stoppingToken);        // 500 ms, tính từ thay đổi ĐẦU TIÊN

    var changed = new HashSet<Guid>();                     // một đơn đổi ba lần = một dòng cần tải lại
    while (feed.Reader.TryRead(out var id)) changed.Add(id);

    await AnnounceAsync(new OrderListChange(changed.Count, changed.Count <= MaxListedOrders ? [.. changed] : null));
}
```

- **Tối đa 2 tin mỗi giây**, dù có bao nhiêu đơn đổi. Giá phải trả: tin đến trễ tới 500 ms.
- Đếm từ thay đổi **đầu tiên** (throttle), không phải "đợi yên lặng 500 ms" (debounce). Lúc đơn đổi liên tục, debounce không bao giờ
  gửi (💥 5).
- Quá 100 đơn thì `OrderIds = null`, nghĩa là "cứ tải lại". Một trang danh sách không hiện quá 100 dòng (`MaxPageSize`).
- Tin chỉ có **id**, không có dữ liệu đơn: không lộ gì, không phải lo tin nào đến trước. Dữ liệu vẫn đi qua API (phân quyền, lọc, sắp xếp).
- `AnnounceAsync` bắt lỗi rồi log. Exception thoát khỏi `ExecuteAsync` sẽ **dừng cả host** (mặc định của .NET).
- Feed nằm **trong bộ nhớ**, cố ý không qua outbox: process chết thì kết nối SignalR cũng đứt, trình duyệt nối lại và tự tải lại.

**Trình duyệt** (`wwwroot/orders-grid.js`): server gửi ít tin là chưa đủ, mỗi trang còn phải biến ít tin thành ít query:

1. **Mỗi lúc chỉ một query.** Có tin mới khi đang tải thì ghi nhớ, tải xong mới tải thêm **đúng một** lần.
2. **Trễ ngẫu nhiên 0–2 giây** (jitter): 50 trình duyệt nhận tin cùng lúc nhưng không query cùng lúc.
3. **Chỉ tự tải lại khi dòng đang hiện bị đổi.** Còn lại (đơn mới, đơn ở trang khác) thì hiện nút "New data — reload".
4. **`onreconnected` → tải lại.** Mặc định, tin gửi lúc mất kết nối không được gửi bù.

Kết quả với 100 đơn và 50 trình duyệt: từ 5 000 query xuống **tối đa khoảng 50**, rải ra trong 2 giây. Nếu 50 query đó vẫn nặng thì vấn
đề nằm ở **câu query**: index, read model riêng (Lab 17, và chính lab này), hoặc cache 1–2 giây ở server.

> Phần này là mở rộng riêng của Lab 33. Lab 34–36 **không** mang theo thư mục `Realtime/`.

### Bước 8: Test

| Test | Kiểm tra gì |
|---|---|
| `ProjectionTests` (8, nhanh) | inline cập nhật cùng commit; inline khớp aggregate; async trễ đến khi daemon chạy; crash trước checkpoint vẫn đếm một lần; rebuild = live (kể cả 30 ngày sau); rebuild bị ngắt + chạy tiếp = live; event hai lần; dashboard ghép + `Behind` |
| `MartenProjectionTests` (5, Docker) | inline có ngay, async chưa; daemon thật bắt kịp + `mt_event_progression`; rebuild thay view sai; Prepare rebuild cho DB Lab 32; Ordering đọc view inline, version = stream |
| `InventoryApiTests` (+3) | 202 + Location, poll tới 200 có `writtenOff`; `?position` chưa tới → 202 + `Retry-After` + `"processing"`; `lowStock` |
| `PostgresApiTests` (+1) | daemon của Marten trong host thật đưa điều chỉnh lên dashboard |
| `OrderChangeBroadcasterTests` (5, nhanh) | 100 thay đổi = 1 tin; một đơn đổi 3 lần = 1 id; quá 100 → `null`; thay đổi không ngừng vẫn có tin; gửi lỗi không làm im luôn |
| `OrderGridUpdateTests` (2, nhanh) | HTTP `cancel-overdue` 100 đơn → client SignalR thật nhận **1** tin; mọi domain event của đơn đều được báo (reflection) |
| `MartenEventStoreTests` (sửa) | event v1 của "tháng trước" ghi **không qua** projection → view không có → rebuild → đúng 7 |

### `start/`: bạn làm gì

`start/` = `solution/` bỏ 5 phần (`// TODO Lab 33`). Build xanh, **10** test nhanh đỏ.

1. `StockActivityProjection.Evolve` (`Projections.cs`): idempotency + các case (theo mẫu `StockLevelProjection`).
2. `InventoryEventStore.Configure`: đăng ký `StockLevelMartenProjection` **Inline**, `StockActivityMartenProjection` **Async**.
   (Test Docker.)
3. `InventoryEventStore.PrepareAsync`: rebuild `StockLevel` khi có event mà chưa có view. (Test Docker.)
4. `InventoryEndpoints.GetDashboard`: `?position` chưa tới → 202 + `Retry-After: 1` + `"processing"`.
5. `OrderChangeBroadcaster.ExecuteAsync`: bản có sẵn gửi mỗi thay đổi một tin. Gộp lại: tối đa một tin mỗi `Window`.

## ⚖️ So sánh phương án

### Inline hay async?

| | Inline | Async |
|---|---|---|
| Khi nào cập nhật | Trong transaction ghi event | Sau commit, bởi daemon |
| Consistency | Strong: đọc ngay thấy | Eventual: có thể trễ |
| Chi phí write path | Mỗi lệnh trả thêm thời gian ghi view | Không |
| Lỗi projection | Làm **lệnh thất bại** (rollback cả event) | Daemon retry/pause shard; lệnh vẫn thành công |
| Hợp với | Dữ liệu dùng để **ra quyết định** (Ordering hỏi tồn kho) | Báo cáo, dashboard, search, multi-stream (gom nhiều stream) |

ShopFlow chọn **cả hai** theo câu hỏi: con số Ordering dùng để nhận đơn thì không được trễ. Đếm "tháng này huỷ bao nhiêu" thì trễ một
giây không ai thiệt. Lưu ý: aggregate (`StockItem`) **vẫn** tự load từ stream/snapshot để quyết định. Không bao giờ ra quyết định ghi
dựa trên một view async.

### Live aggregation, snapshot hay projection?

- **Live** (`AggregateStreamAsync`, fold của Lab 32): luôn đúng, không lưu gì, chậm khi stream dài và không query được "mọi SKU".
- **Snapshot** (Lab 32): tối ưu **load aggregate** để ghi. Hình dạng = aggregate, không phải màn hình.
- **Projection**: hình dạng theo **câu hỏi đọc**, query được (lọc `IsLow`, sắp xếp), có thể nhiều projection cho một stream.

### Idempotency bằng gì?

| Cách | Ưu | Nhược |
|---|---|---|
| **Version per stream trong view** (lab này) | Đơn giản, không bảng phụ; đúng khi view = một stream | View gom nhiều stream (multi-stream) cần một version **mỗi stream** |
| **Global position trong view** | Một số cho mọi stream | Chỉ đúng nếu event đến **theo thứ tự**; sai với partition song song |
| **Bảng event id đã xử lý** (như inbox Lab 28) | Tổng quát nhất, cho cả side effect | Bảng lớn dần, cần dọn; thêm một lần đọc/ghi |
| **View + checkpoint cùng transaction** (Marten async ghi cùng PostgreSQL) | Không có "đọc lại batch" | Chỉ khi view nằm cùng database với checkpoint |

Marten ghi document và progression trong cùng transaction PostgreSQL. Ta vẫn viết projection idempotent vì: (1) bản in-memory/store
khác không có đảm bảo đó, (2) rebuild và replay một phần (rebuild một SKU, blue/green) có thể chiếu lại event, (3) chi phí chỉ là
một dòng `if`.

### Báo cho UI biết "đã cập nhật" bằng gì?

| Cách | Khi nào |
|---|---|
| **202 + Location + polling** (lab này) | Đơn giản, qua mọi proxy, không giữ kết nối; trễ = chu kỳ poll |
| Trả **state mới** ngay trong response của lệnh | Khi UI chỉ cần đúng SKU vừa sửa (ta có thể trả `StockLevelView` inline) |
| Server **chờ** projection (có timeout) rồi mới trả | Trễ nhỏ, ít request; giữ thread/kết nối, timeout vẫn phải xử lý |
| Push: SignalR / Server-Sent Events | Nhiều người xem cùng màn hình; cần hạ tầng kết nối lâu |
| UI lạc quan (optimistic UI) | Trải nghiệm nhanh, nhưng phải xử lý khi server từ chối |

Theo Asynchronous Request-Reply pattern, endpoint trạng thái có thể trả `303 See Other` về resource kết quả khi xong. Ở đây resource
trạng thái **chính là** dashboard, nên trả 202 khi chưa tới, 200 khi đã tới: một round-trip ít hơn.

### Update hàng loạt: chống spam SignalR ở đâu?

| Cách | Nhận xét |
|---|---|
| **Gộp theo cửa sổ thời gian ở tầng thông báo** (lab này) | Domain không đổi; gộp được cả các request khác nhau; tin trễ tới 500 ms |
| Gộp ngay sau `SaveChanges` | Đơn giản, nhưng vô dụng ở đây: mỗi đơn một `SaveChanges`, nên vẫn 100 tin |
| Thêm event `OrdersBulkUpdated` | Chỉ đúng khi "cả lô" là khái niệm nghiệp vụ thật. Đừng sửa domain để chiều màn hình |
| Chỉ debounce ở trình duyệt | Bớt query, nhưng server vẫn gửi 100 tin × số kết nối; client nào quên thì lại sập |
| Gửi luôn dữ liệu của dòng đã đổi | Không cần query lại; đổi lại phải tự lo phân quyền, bộ lọc, sắp xếp và thứ tự tin |
| Bỏ push, poll mỗi 10–30 giây | Đơn giản nhất, tải đều và đoán được; đủ dùng nếu màn hình không cần "tức thì" |

**Nhiều server:** mỗi server chỉ gửi tới client đang nối với **nó**, nên cần backplane (Redis) hoặc Azure SignalR Service, và thường cần
sticky session. Mỗi server tự gom riêng, nên trần số tin nhân theo số server.

### Marten projection hay tự viết projector?

Marten cho sẵn: daemon, progression, high water mark (không bỏ sót event của transaction đang mở), retry, pause shard lỗi, rebuild,
blue/green. Tự viết (như `InMemoryProjectionDaemon`) chỉ đáng khi store không có (hoặc để học). Phần **nghiệp vụ**, tức hàm
`Evolve`, vẫn là của ta, nằm ở Application, không phụ thuộc Marten.

## 💥 Break & Fix

Cả năm kịch bản đã chạy thật trên bản copy của `solution/`. Kịch bản 1–3 chạy **trước** khi có phần SignalR (bộ nhanh lúc đó 648 test,
bộ đầy đủ 700); kịch bản 4–5 chỉ chạy các test nhanh của `ShopFlow.Api.Tests` (39 test).

**Kịch bản 1 (từ SPEC): projection không idempotent → rebuild ra số sai.** Trong `StockActivityProjection.Evolve`, xoá dòng
`if (e.Version <= view.Version) return view;`:

```
total: 648, failed: 3
ProjectionTests.A_daemon_that_crashes_before_saving_its_checkpoint_still_counts_each_event_once
    Shouldly.ShouldAssertException : Activity("IP16-128").Received   (100 thay vì 50)
ProjectionTests.A_rebuild_interrupted_by_a_crash_and_resumed_gives_the_same_numbers
ProjectionTests.A_projection_applies_an_event_delivered_twice_only_once
```

Không có lỗi nào khi chạy bình thường. Mọi thứ chỉ sai khi một batch được đọc **lại**: daemon crash sau khi ghi view nhưng trước khi
lưu checkpoint, hoặc rebuild bị ngắt rồi chạy tiếp. Lúc đó "nhập 50" thành "nhập 100", **không ai báo lỗi**, và con số sai nằm im
trên dashboard. Nguy hiểm nhất là: chạy rebuild để "sửa" lại có thể làm số sai **lần nữa** nếu rebuild bị ngắt.

**Kịch bản 2: projection đọc đồng hồ thay vì event.** Trong `StockActivityProjection.Evolve`, viết
`LastActivityAt = DateTimeOffset.UtcNow`:

```
total: 648, failed: 3
ProjectionTests.The_async_activity_is_behind_until_the_daemon_catches_up
ProjectionTests.A_rebuild_gives_exactly_the_views_the_live_projection_built
ProjectionTests.A_rebuild_interrupted_by_a_crash_and_resumed_gives_the_same_numbers
```

"Hoạt động cuối lúc 08:00" thành "lúc tôi rebuild". Rebuild không còn tái tạo được view. Projection phải là **hàm của event**: thời
gian lấy từ `e.RecordedAt`, ngưỡng (`LowStockBelow`) là hằng của code, không đọc cấu hình runtime hay database khác.

**Kịch bản 3: số tồn Ordering dựa vào lại để async.** Trong `InventoryEventStore.Configure`, đăng ký `StockLevelMartenProjection` với
`ProjectionLifecycle.Async`:

```
total: 700, failed: 13
MartenProjectionTests.The_inline_projection_is_written_in_the_events_transaction_and_the_async_one_is_not
MartenProjectionTests.The_stock_levels_Ordering_reads_come_from_the_inline_view_and_match_the_stream
MartenEventStoreTests.Reservations_and_their_hold_survive_a_reload_from_the_stream_and_from_a_snapshot
WolverineOutboxTests.The_order_is_committed_with_its_message_which_Inventory_then_handles
PostgresApiTests.* (7: fixture khởi động thất bại)
...
```

Vừa nhận hàng xong, hỏi tồn kho vẫn ra số cũ (hoặc không có SKU). Ordering kiểm tra "còn hàng không?" trên một con số **trễ**: có
thể từ chối đơn hợp lệ, hoặc hứa hàng không còn. Chọn lifecycle là quyết định **nghiệp vụ** ("ai dùng con số này, trễ bao lâu thì
chấp nhận được?"), không phải tối ưu hiệu năng.

**Kịch bản 4: mỗi event một tin SignalR (đúng sự cố trong ticket).** Trong `OrderChangeBroadcaster.ExecuteAsync`, thay vòng `while` bằng:

```csharp
await foreach (var id in feed.Reader.ReadAllAsync(stoppingToken))
    await AnnounceAsync(new OrderListChange(1, [id]));
```

```
total: 39, failed: 4
OrderChangeBroadcasterTests.A_burst_of_changes_is_ONE_message
OrderChangeBroadcasterTests.An_order_that_changed_three_times_is_listed_once
OrderChangeBroadcasterTests.Too_many_changes_to_list_just_say_reload
OrderGridUpdateTests.Cancelling_100_overdue_orders_tells_an_open_grid_once
```

Code này trông rất hợp lý, và chạy tốt trên máy dev với một đơn, một trình duyệt. Tải tăng theo **tích** của số đơn và số người đang
xem, nên nó chỉ sập ở production, đúng lúc job chạy.

**Kịch bản 5: gộp bằng debounce ("đợi yên rồi mới gửi").** Đổi vòng lặp thành: gom, chờ `Window`, nếu trong lúc chờ có thêm thay đổi thì
gom và chờ **tiếp**:

```
total: 39, failed: 1
OrderChangeBroadcasterTests.Changes_that_never_stop_are_still_announced
```

Bốn test kia vẫn xanh, vì một đợt rồi im thì debounce chạy đúng. Nhưng ngày sale, cứ 100 ms lại có một đơn đổi: không bao giờ yên, nên
**không tin nào được gửi**. Màn hình đứng im đúng lúc bận nhất. Muốn dùng debounce thì phải kèm thời gian chờ tối đa.

## 🔭 Quan sát

1. Bật PostgreSQL (`docker compose up -d postgres`), chạy API (Development: tạo bảng Marten, demo stock, rebuild `StockLevel` nếu DB
   từ Lab 32):

   ```powershell
   dotnet run --project labs/33-projections-eventual-consistency/solution/src/ShopFlow.Bootstrapper
   ```

2. Điều chỉnh và xem 202:

   ```powershell
   Invoke-WebRequest -Method Post -Uri http://localhost:5090/api/v1/inventory/CASE-01/adjustments -ContentType application/json -Body '{"delta":-3,"reason":"Damaged"}' | Select-Object StatusCode, Headers, Content
   ```

   → `StatusCode 202`, header `Location: /api/v1/inventory/dashboard?position=N`.
3. Gọi ngay URL trong `Location`: thường đã là 200 (daemon nhanh). Gọi với position lớn hơn, ví dụ `?position=999999`, để thấy
   `202` + `Retry-After: 1` + `"status":"processing"`.
4. Xem bằng SQL (`psql -h localhost -p 5433 -U shopflow shopflow`, mật khẩu demo `shopflow_dev`):

   ```sql
   SELECT id, data FROM inventory.mt_doc_stocklevelview ORDER BY id;
   SELECT id, data FROM inventory.mt_doc_stockactivityview ORDER BY id;
   SELECT name, last_seq_id FROM inventory.mt_event_progression;
   SELECT max(seq_id) FROM inventory.mt_events;
   ```

   → `StockActivity:All` = position daemon đã chiếu tới; `HighWaterMark` = mốc daemon biết là an toàn để đọc (không còn "lỗ" của
   transaction đang mở).
5. "Bug projection": sửa tay một view rồi rebuild:

   ```sql
   UPDATE inventory.mt_doc_stockactivityview SET data = jsonb_set(data, '{received}', '999') WHERE id = 'CASE-01';
   ```

   ```powershell
   Invoke-RestMethod -Method Post -Uri http://localhost:5090/api/v1/inventory/projections/stock-activity/rebuild
   ```

   → `received` trở lại đúng con số từ event. View là **cache**, event là sự thật.
6. Checkpoint sống qua restart: dừng API (Ctrl+C), ghi một event trực tiếp bằng một lần chạy test khác hoặc chỉ ghi nhớ
   `last_seq_id` hiện tại, rồi chạy lại API. `StockActivity:All` tiếp tục từ mốc cũ (không chiếu lại từ đầu), `GET /dashboard`
   trả `behind: 0` sau vài trăm ms.

7. **Danh sách đơn qua SignalR** (không cần Docker). Chạy API bằng adapter in-memory:

   ```powershell
   $env:ASPNETCORE_ENVIRONMENT='Testing'; dotnet run --no-launch-profile --project labs/33-projections-eventual-consistency/solution/src/ShopFlow.Bootstrapper --urls http://localhost:5099
   ```

   Mở `http://localhost:5099/orders-grid.html` (trang tải script SignalR từ unpkg nên cần mạng), rồi ở terminal khác đặt và thanh toán
   50 đơn:

   ```powershell
   $api = "http://localhost:5099/api/v1"
   1..50 | ForEach-Object {
     $order = Invoke-RestMethod -Method Post -Uri "$api/orders" -ContentType application/json -Body (@{ customerId = "0193f0aa-0000-7000-8000-000000000001"; lines = @(@{ sku = "CASE-01"; quantity = 1; unitPrice = 150000 }) } | ConvertTo-Json -Depth 3)
     $due = (Invoke-RestMethod "$api/orders/$($order.id)").amountDue
     Invoke-RestMethod -Method Post -Uri "$api/orders/$($order.id)/payments" -ContentType application/json -Body (@{ amountReceived = $due } | ConvertTo-Json) | Out-Null
   }
   ```

   → 100 domain event, nhưng trang ghi `orders changed: 50 · SignalR messages: 1` (máy chậm hơn thì 2–3 tin). Chưa có dòng nào đang hiện
   bị đổi, nên trang không tự query mà hiện nút "New data — reload". Bấm nút, rồi hoàn tiền 20 đơn đang hiện:

   ```powershell
   (Invoke-RestMethod "$api/orders?pageSize=20").items | ForEach-Object { Invoke-RestMethod -Method Post -Uri "$api/orders/$($_.id)/refunds" -ContentType application/json -Body (@{ amount = $_.amountDue; reason = "Demo" } | ConvertTo-Json) | Out-Null }
   ```

   → thêm **1** tin và **1** query, 20 dòng cùng chuyển sang `Refunded`. Thử lại với code của 💥 4 để thấy số tin nhảy theo từng event.
   Xong thì đóng terminal đó, hoặc `Remove-Item Env:ASPNETCORE_ENVIRONMENT`.

## ✅ Kiểm chứng

```powershell
dotnet test --solution labs/33-projections-eventual-consistency/solution/ShopFlow.slnx -- --filter-not-trait "Category=Integration" --ignore-exit-code 8
```

```powershell
dotnet test --solution labs/33-projections-eventual-consistency/solution/ShopFlow.slnx
```

- Không Docker: **655/655** xanh.
- Có Docker (PostgreSQL + RabbitMQ qua Testcontainers): **707/707** xanh.
- `start/`: build xanh, **10** test nhanh đỏ (5 TODO).

## 🎤 Góc phỏng vấn

**1. Projection / read model trong Event Sourcing là gì?**
Một document (hoặc bảng) được **suy ra** từ event, có hình dạng theo một câu hỏi đọc. Nó không phải nguồn sự thật: xoá đi và
rebuild từ event là ra lại. Một stream có thể có nhiều projection, mỗi màn hình hay mỗi câu hỏi một cái.

**2. Inline và async projection khác nhau thế nào? Chọn ra sao?**
Inline chạy trong transaction ghi event: đọc ngay là thấy, nhưng write chậm hơn và lỗi projection làm lệnh thất bại. Async chạy sau
bởi daemon: write nhanh, nhưng có độ trễ. Chọn theo **ai dùng con số và trễ bao lâu thì chấp nhận được**: dữ liệu để ra quyết định
thì inline (hoặc load aggregate), báo cáo/dashboard thì async.

**3. Eventual consistency là gì? Xử lý trên UI ra sao?**
Read model sẽ khớp với write model "sau một lúc". UI không được giả vờ là đã khớp: trả `202 Accepted` + `Location` + token
(position), client poll tới khi read model đạt token, trong lúc đó hiện "đang cập nhật" và khoá thao tác lặp. Cách khác: trả state
mới trong response, push qua SignalR/SSE, optimistic UI.

**4. Vì sao projection phải idempotent? Làm thế nào?**
Mọi thứ chạy nền là at-least-once: crash giữa "ghi view" và "lưu checkpoint", retry, rebuild bị ngắt đều có thể giao lại event.
Cách làm: view nhớ version (per stream) hoặc position cuối đã áp dụng và bỏ qua event cũ hơn; hoặc bảng event id đã xử lý; hoặc ghi
view + checkpoint trong cùng transaction.

**5. Rebuild projection là gì? Khi nào cần?**
Xoá view + checkpoint, chiếu lại mọi event từ đầu. Cần khi: sửa bug projection, thêm projection mới cho dữ liệu cũ, đổi hình dạng
view. Điều kiện: projection **tất định** (không đọc đồng hồ, không gọi ngoài) và idempotent. Hệ thống lớn dùng blue/green (projection
version mới ghi bảng mới, đổi sang khi bắt kịp) để không có lúc trống.

**6. Checkpoint / high water mark là gì?**
Checkpoint (Marten: `mt_event_progression`) = position cuối mà một projection đã xử lý, để chạy lại từ đó sau restart. High water
mark = position cao nhất mà **mọi** event trước nó đã commit. Sequence có thể có "lỗ" do transaction đang mở hoặc đã rollback;
daemon không đọc vượt high water mark để không bỏ sót event commit muộn.

**7. Có nên để aggregate ra quyết định dựa trên read model async?**
Không. Read model có thể trễ. Quyết định ghi (còn hàng không?) phải dựa trên aggregate load từ stream (có expected version), hoặc ít
nhất một view inline cùng transaction. Ở ShopFlow, `StockItem` vẫn tự load để `Reserve`; Ordering chỉ dùng view inline để **hỏi
trước**, và Inventory vẫn quyết định cuối cùng.

**8. 202 Accepted khác 201 Created / 200 OK thế nào trong ngữ cảnh này?**
202 = "đã nhận, việc chưa xong", kèm nơi để theo dõi (`Location`) và gợi ý `Retry-After`. Ở lab này, **lệnh** đã xong (event đã ghi),
nhưng **read model** chưa có. 202 nói thật về phần chưa xong. Request không hợp lệ vẫn phải trả 400 ngay, không trả 202.

**9. Projection có được gửi email / gọi API ngoài không?**
Không nên trong projection (rebuild sẽ gửi lại email cho cả năm). Side effect thuộc về **subscription** / handler có inbox (Lab 28),
không bị rebuild chạy lại. Marten còn có cổng chặn side effect khi chạy projection version mới (blue/green).

**10. Multi-stream projection là gì? Idempotency khác gì?**
View gom event của **nhiều** stream (vd. tổng tồn theo nhóm hàng, theo kho). Version của một stream không còn đủ: cần nhớ version
**mỗi stream đóng góp**, hoặc position toàn cục (khi chắc chắn thứ tự), hoặc event id đã xử lý.

**11. Read-your-writes consistency là gì?**
Người vừa ghi phải thấy được thay đổi của chính mình, dù người khác có thể thấy trễ hơn. Thực hiện bằng token (position/version)
trả về sau lệnh: lần đọc sau mang token, server chờ hoặc trả "processing" tới khi read model đạt token.

**12. Update 100 đơn thì có 100 domain event, mỗi event bắn một tin SignalR làm màn hình query 100 lần. Sửa thế nào?**
Giữ nguyên 100 domain event, vì chúng là 100 sự thật và handler khác cần. Gộp ở tầng thông báo: handler chỉ ghi lại id, một background
service gom trong một cửa sổ ngắn (500 ms), bỏ trùng rồi gửi **một** tin. Ở client: mỗi lúc một query, trễ ngẫu nhiên, chỉ tải lại khi
dòng đang hiện bị đổi. Tải khi đó không còn là số đơn × số người xem.

**13. Throttle và debounce khác nhau thế nào? Chọn cái nào ở server?**
Debounce đợi đến khi **yên lặng** đủ lâu; throttle cho phép **tối đa một lần mỗi khoảng** thời gian. Với luồng thay đổi không ngừng, debounce có
thể không bao giờ chạy. Ở server chọn throttle (hoặc debounce có thời gian chờ tối đa).

**14. Tin SignalR có cần đi qua outbox không?**
Không, nếu nó chỉ là gợi ý "hãy tải lại": mất một tin thì lần tải sau vẫn đúng, và client tự tải lại khi nối lại. Outbox dành cho thứ
**không được mất** (integration event, email xác nhận). Nếu một nghiệp vụ phụ thuộc vào việc tin SignalR phải đến thì thiết kế đó đã sai.

## 📚 Đọc thêm

- ⭐ [Projections — Marten](https://martendb.io/events/projections/) — ba lifecycle Live / Inline / Async; inline cùng unit of work,
  async chạy nền = eventual consistency; write model cần strong consistency, read model cho UI; CQRS và ES không bắt buộc đi cùng;
  inline ở append mode "Quick" không có `Sequence`/`Version` đầy đủ (xem 🧯).
- ⭐ [Async Projections Daemon — Marten](https://martendb.io/events/projections/async-daemon.html) — daemon là `IHostedService`, tắt
  mặc định; `AddAsyncDaemon(DaemonMode.Solo | HotCold)`; projection shard, high water mark; HotCold = failover bằng advisory lock chứ
  không chia tải.
- [Rebuilding Projections — Marten](https://martendb.io/events/projections/rebuilding.html) — `BuildProjectionDaemonAsync()` +
  `RebuildProjectionAsync(name)`, rebuild cho cả inline và async; huỷ giữa chừng để progression nhất quán, rebuild lại sẽ reset trước;
  blue/green bằng `Version` của projection; rebuild một stream (`RebuildSingleStreamAsync`).
- ⭐ [Asynchronous Request-Reply pattern — Azure](https://learn.microsoft.com/en-us/azure/architecture/patterns/async-request-reply)
  — validate trước (400), rồi 202 + `Location` + `Retry-After`; endpoint trạng thái 200 khi đang chạy, 303 See Other khi xong;
  `Idempotency-Key`; không trả 404 khi đang chờ.
- ⭐ [CQRS pattern — Azure](https://learn.microsoft.com/en-us/azure/architecture/patterns/cqrs) — event store là write model, read
  model là materialized view dựng từ event, regenerate bằng replay; eventual consistency → người dùng có thể thấy dữ liệu cũ; consumer
  read model phải idempotent.
- [Event Sourcing pattern — Azure](https://learn.microsoft.com/en-us/azure/architecture/patterns/event-sourcing) — (Lab 32) phần
  materialized view và handler idempotent.
- [Host ASP.NET Core SignalR in background services](https://learn.microsoft.com/en-us/aspnet/core/signalr/background-services?view=aspnetcore-10.0)
  — `BackgroundService` nhận `IHubContext<THub, TClient>` qua constructor và gửi tới client.
- [SignalR HubContext](https://learn.microsoft.com/en-us/aspnet/core/signalr/hubcontext?view=aspnetcore-10.0) — gửi từ ngoài hub; không có
  `Caller`, `Others`, `ConnectionId` vì không có ai gọi.
- [ASP.NET Core SignalR JavaScript client](https://learn.microsoft.com/en-us/aspnet/core/signalr/javascript-client?view=aspnetcore-10.0) —
  `withAutomaticReconnect` phải tự bật, thử lại sau 0, 2, 10, 30 giây rồi thôi; không thử lại lần `start()` đầu tiên.
- [SignalR production hosting and scaling](https://learn.microsoft.com/en-us/aspnet/core/signalr/scale?view=aspnetcore-10.0) — sticky
  session, Redis backplane, Azure SignalR Service, giới hạn số kết nối TCP.

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| `Inventory_handles_a_command_delivered_twice_only_once` thỉnh thoảng đỏ khi chạy cả suite | `TrackActivity()` mặc định chờ 5s, chuỗi cascade chạy lâu hơn khi máy bận (nhiều container) | `TrackActivity(TimeSpan.FromSeconds(30))` (sửa 2026-12-20, giống Lab 35) |
| Dashboard không bao giờ đổi, `mt_doc_stockactivityview` trống | Projection `Async` nhưng không gọi `AddAsyncDaemon` (mặc định `Disabled`) | `AddMarten(...).AddAsyncDaemon(DaemonMode.Solo)` |
| Test không có host: async view không bao giờ có | `ServiceProvider` không chạy `IHostedService` | Test dựng daemon: `BuildProjectionDaemonAsync()` + `StartAllAsync()` + `WaitForNonStaleProjectionDataAsync` |
| `Unable to resolve ILogger<ProjectionCoordinator>` | Rebuild qua coordinator trong container không có logging | `services.AddLogging()` (host thật đã có) |
| Số trên dashboard gấp đôi sau rebuild/crash | Projection không idempotent (💥 1) | Nhớ version đã áp dụng, bỏ qua event cũ |
| Rebuild ra số khác bản live | Projection đọc đồng hồ / cấu hình / bảng khác (💥 2) | Chỉ dùng dữ liệu của event (`RecordedAt`) |
| SKU của DB cũ không có trong `StockLevelView` | Projection mới chỉ thấy event mới | Rebuild khi thêm projection (`PrepareAsync`, hoặc bước deploy) |
| Ordering thấy tồn kho cũ ngay sau khi nhận hàng | Đăng ký view tồn kho là `Async` (💥 3) | Inline cho dữ liệu ra quyết định |
| So `ShardName` không khớp `"StockActivity"` | `ShardState.ShardName` là chuỗi `"StockActivity:All"` | So phần trước dấu `:` (hoặc so cả chuỗi `:All`) |
| `e.Sequence` = 0 trong projection inline | Append mode "Quick" không có sequence lúc chiếu inline (docs Marten) | Inline dùng `e.Version` (đã kiểm bằng test); cần `Sequence` thì dùng Rich mode hoặc async |
| Client poll mãi 202 | `position` lấy trước khi commit, hoặc daemon dừng/pause shard | Lấy position **sau** commit; theo dõi `Behind` và trạng thái shard |
| Người dùng bấm "-2" hai lần | UI không chờ read model, lệnh là delta | Khoá nút tới khi 200; hoặc `Idempotency-Key` cho lệnh |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md): 30 câu (tiếng Anh), đạt **≥ 25/30**.
| Database quá tải mỗi khi update hàng loạt | Mỗi domain event một tin SignalR, mỗi tin một lần tải lại (💥 4) | Gộp ở server theo cửa sổ thời gian; client mỗi lúc một query + jitter |
| Lúc bận nhất thì màn hình lại không cập nhật | Debounce không có thời gian chờ tối đa (💥 5) | Đếm cửa sổ từ thay đổi đầu tiên |
| Cả API tắt vì SignalR gửi lỗi | Exception thoát khỏi `BackgroundService.ExecuteAsync` dừng host | Bắt lỗi quanh lệnh gửi, log, chạy tiếp |
| Test SignalR với `WebApplicationFactory` không kết nối được | Client mở socket thật, trong khi `TestServer` chạy trong bộ nhớ | `HttpMessageHandlerFactory = _ => server.CreateHandler()` + `HttpTransportType.LongPolling` |
| Có 2 server, một nửa số người không thấy cập nhật | `Clients.All` chỉ gồm client nối với server đó | Redis backplane hoặc Azure SignalR Service |
