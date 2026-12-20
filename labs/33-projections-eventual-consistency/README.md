# Lab 33 — Projections & Eventual Consistency: "Dashboard tồn kho phải tính từ event"

> Module 5 · ~4 giờ · Yêu cầu: Lab 32 (Inventory event-sourced bằng Marten), Lab 17 (read model / CQRS), Lab 28 (eventual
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

**Bạn sẽ học:**
- **Projection / read model** dựng từ event: hàm thuần `(view, event) → view`, viết một lần, Marten và bản in-memory dùng chung.
- **Inline** (strong consistency, cùng transaction) vs **async** (eventual consistency, daemon + **checkpoint**).
- **Rebuild**: xoá view + checkpoint, chiếu lại mọi event. Rebuild phải ra **đúng** con số của projection chạy live.
- **Idempotent projection**: mỗi view nhớ version cuối đã áp dụng. Event đến lần hai (daemon crash trước khi lưu checkpoint, rebuild
  bị ngắt rồi chạy tiếp) bị bỏ qua.
- **Eventual consistency trên UI**: `202 Accepted` + `Location` + **polling**, trạng thái `"processing"` / `"updating"`
  (Asynchronous Request-Reply pattern). Đây là **read-your-writes** bằng *position*.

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

### Bước 7: Test

| Test | Kiểm tra gì |
|---|---|
| `ProjectionTests` (8, nhanh) | inline cập nhật cùng commit; inline khớp aggregate; async trễ đến khi daemon chạy; crash trước checkpoint vẫn đếm một lần; rebuild = live (kể cả 30 ngày sau); rebuild bị ngắt + chạy tiếp = live; event hai lần; dashboard ghép + `Behind` |
| `MartenProjectionTests` (5, Docker) | inline có ngay, async chưa; daemon thật bắt kịp + `mt_event_progression`; rebuild thay view sai; Prepare rebuild cho DB Lab 32; Ordering đọc view inline, version = stream |
| `InventoryApiTests` (+3) | 202 + Location, poll tới 200 có `writtenOff`; `?position` chưa tới → 202 + `Retry-After` + `"processing"`; `lowStock` |
| `PostgresApiTests` (+1) | daemon của Marten trong host thật đưa điều chỉnh lên dashboard |
| `MartenEventStoreTests` (sửa) | event v1 của "tháng trước" ghi **không qua** projection → view không có → rebuild → đúng 7 |

### `start/`: bạn làm gì

`start/` = `solution/` bỏ 4 phần (`// TODO Lab 33`). Build xanh, **6** test nhanh đỏ.

1. `StockActivityProjection.Evolve` (`Projections.cs`): idempotency + các case (theo mẫu `StockLevelProjection`).
2. `InventoryEventStore.Configure`: đăng ký `StockLevelMartenProjection` **Inline**, `StockActivityMartenProjection` **Async**.
   (Test Docker.)
3. `InventoryEventStore.PrepareAsync`: rebuild `StockLevel` khi có event mà chưa có view. (Test Docker.)
4. `InventoryEndpoints.GetDashboard`: `?position` chưa tới → 202 + `Retry-After: 1` + `"processing"`.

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

### Marten projection hay tự viết projector?

Marten cho sẵn: daemon, progression, high water mark (không bỏ sót event của transaction đang mở), retry, pause shard lỗi, rebuild,
blue/green. Tự viết (như `InMemoryProjectionDaemon`) chỉ đáng khi store không có (hoặc để học). Phần **nghiệp vụ**, tức hàm
`Evolve`, vẫn là của ta, nằm ở Application, không phụ thuộc Marten.

## 💥 Break & Fix

Cả ba kịch bản đã chạy thật trên bản copy của `solution/` (bộ test nhanh 648; kịch bản 3 chạy bộ đầy đủ 700, có Docker).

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

## ✅ Kiểm chứng

```powershell
dotnet test --solution labs/33-projections-eventual-consistency/solution/ShopFlow.slnx -- --filter-not-trait "Category=Integration" --ignore-exit-code 8
```

```powershell
dotnet test --solution labs/33-projections-eventual-consistency/solution/ShopFlow.slnx
```

- Không Docker: **648/648** xanh.
- Có Docker (PostgreSQL + RabbitMQ qua Testcontainers): **700/700** xanh.
- `start/`: build xanh, **6** test nhanh đỏ (4 TODO).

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
