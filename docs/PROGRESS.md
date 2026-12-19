# PROGRESS — Trạng thái project

> Đọc file này đầu tiên mỗi session. Cập nhật sau mỗi lab hoặc mỗi quyết định mới.

## Trạng thái hiện tại

- **Giai đoạn:** Module 0 (Lab 00–04), Module 1 (Lab 05–13), Module 2 (Lab 14–20), Module 3 (Lab 21–26) và **Module 4
  (Lab 27–31)** đã soạn xong: code start/solution, README, QUIZ (tiếng Anh), Confluence — Module 4 xong 2026-12-17.
- **Module 4 đã tổng kết (2026-12-17):** glossary (Modular Monolith, Outbox, Inbox, broker, ACL, Saga, Compensation,
  Pivot, Reservation pattern…), interview bank Lab 27–31 (40 câu), trang Confluence `223739907`.
- **Module 3 đã tổng kết (2026-12-13):** glossary (State/State Machine, Transition·Trigger·Guard, Strategy, Smart Enum, Keyed
  services + UL vòng đời sau thanh toán, Carrier), interview bank Lab 21–26, trang Confluence `223248386`.
- **Module 4:** Lab 27 Modular Monolith (2026-12-13), Lab 28 Outbox & Integration Events (2026-12-16), Lab 29
  Messaging RabbitMQ + Wolverine (2026-12-16), Lab 30 Anti-Corruption Layer (2026-12-17) và **Lab 31 Saga / Process Manager
  (2026-12-17)** đã soạn xong. Lab 31: solution 657 test xanh (615 không cần Docker), `start/` 7 test nhanh đỏ ở 5 chỗ `TODO Lab 31`. Lab 30: solution 621 test
  xanh (580 không cần Docker), `start/` 21 test nhanh đỏ ở 5 chỗ `TODO Lab 30` (VíXanh để nguyên làm mẫu). Lab 29: solution 582 test xanh (541 không cần Docker; integration dùng
  Testcontainers PostgreSQL + RabbitMQ), `start/` 7 test nhanh đỏ (10 tính cả integration) ở 5 chỗ `TODO Lab 29`.
- **Module 5:** **Lab 32 Event Sourcing (2026-12-19)** đã soạn xong: solution 683 test xanh (637 không cần Docker), `start/`
  8 test nhanh đỏ ở 6 chỗ `TODO Lab 32` (5 việc; việc 4–5 chỉ lộ ra ở test Docker). **Lab 33 Projections & eventual consistency
  (2026-12-19)** đã soạn xong: solution 700 test xanh (648 không cần Docker), `start/` 6 test nhanh đỏ ở 4 chỗ `TODO Lab 33`
  (việc 2–3 chỉ lộ ra ở test Docker). **Lab 34 Strangler Fig (2026-12-19)** đã soạn xong: solution 739 test xanh (687 không
  cần Docker), `start/` 8 test nhanh đỏ ở 4 chỗ `TODO Lab 34`.
- **Bước tiếp theo:** Lab 35 Tách microservice + Aspire. Confluence Module 5 tạo sau khi xong Lab 32–36.

## Bảng tiến độ

| Lab | Tên | Trạng thái |
|---|---|---|
| 00 | Big Ball of Mud — vì sao cần DDD | 🟨 |
| 01 | Ubiquitous Language | 🟨 |
| 02 | Event Storming | 🟨 |
| 03 | Subdomains & Bounded Contexts | 🟨 |
| 04 | Context Mapping | 🟨 |
| 05 | Clean Architecture skeleton | 🟨 |
| 06 | Value Objects | 🟨 |
| 07 | Entities & Identity | 🟨 |
| 08 | Aggregates & Invariants | 🟨 |
| 09 | Aggregate design rules | 🟨 |
| 10 | Domain Services | 🟨 |
| 11 | Factories | 🟨 |
| 12 | Domain Events | 🟨 |
| 13 | Errors & Result pattern | 🟨 |
| 14 | CQRS & use cases | 🟨 |
| 15 | Pipeline behaviors | 🟨 |
| 16 | Repository & UoW với EF Core | 🟨 |
| 17 | Read side queries | 🟨 |
| 18 | Optimistic concurrency | 🟨 |
| 19 | API layer | 🟨 |
| 20 | Testing strategy | 🟨 |
| 21 | State Pattern vs State Machine | 🟨 |
| 22 | Strategy & Smart Enum | 🟨 |
| 23 | Specification + Composite | 🟨 |
| 24 | Chain of Responsibility (promotions) | 🟨 |
| 25 | Decorator (cross-cutting) | 🟨 |
| 26 | Policy & Double Dispatch | 🟨 |
| 27 | Modular Monolith | 🟨 |
| 28 | Outbox & Integration Events | 🟨 |
| 29 | Messaging với RabbitMQ (Wolverine) | 🟨 |
| 30 | Anti-Corruption Layer | 🟨 |
| 31 | Saga / Process Manager | 🟨 |
| 32 | Event Sourcing (Marten) | 🟨 |
| 33 | Projections & eventual consistency | 🟨 |
| 34 | Strangler Fig — refactor legacy | 🟨 |
| 35 | Tách microservice + Aspire | ⬜ |
| 36 | Capstone: Promotions & Loyalty | ⬜ |

Ký hiệu: ⬜ chưa làm · 🟨 đã soạn (solution build/test xanh), chờ người học · ✅ người học đã học xong.

## Atlassian

- Site: `henryit.atlassian.net` · cloudId `92c1001b-bcfa-49c1-ba09-80f0d1ce60ac`
- Jira project `TECH` · **Epic `TECH-175` "DDD"** (tạo 2026-12-10)
- Confluence space `TECH` (id `6750210`) · **trang cha "DDD" id `222494721`**
  (https://henryit.atlassian.net/wiki/spaces/TECH/pages/222494721/DDD)

Jira Story (Claude chỉ tạo; **người học tự cập nhật trạng thái**) — quy luật: **Lab NN = TECH-(176+NN)**:
00 TECH-176 · 01 TECH-177 · 02 TECH-178 · 03 TECH-179 · 04 TECH-180 · 05 TECH-181 · 06 TECH-182 · 07 TECH-183 ·
08 TECH-184 · 09 TECH-185 · 10 TECH-186 · 11 TECH-187 · 12 TECH-188 · 13 TECH-189 · 14 TECH-190 · 15 TECH-191 ·
16 TECH-192 · 17 TECH-193 · 18 TECH-194 · 19 TECH-195 · 20 TECH-196 · 21 TECH-197 · 22 TECH-198 · 23 TECH-199 ·
24 TECH-200 · 25 TECH-201 · 26 TECH-202 · 27 TECH-203 · 28 TECH-204 · 29 TECH-205 · 30 TECH-206 · 31 TECH-207 ·
32 TECH-208 · 33 TECH-209 · 34 TECH-210 · 35 TECH-211 · 36 TECH-212

Confluence — 1 trang con / module (tạo sau khi implement xong module):

| Module | Labs | Confluence page |
|---|---|---|
| 0 | 00–04 | `222625794` "DDD Module 0 – Why DDD & Strategic Design" (https://henryit.atlassian.net/wiki/spaces/TECH/pages/222625794) |
| 1 | 05–13 | `222691330` "DDD Module 1 – Tactical DDD & Clean Architecture" (https://henryit.atlassian.net/wiki/spaces/TECH/pages/222691330) |
| 2 | 14–20 | `223150082` "DDD Module 2 – Application Layer, Persistence & API" (https://henryit.atlassian.net/wiki/spaces/TECH/pages/223150082) |
| 3 | 21–26 | `223248386` "DDD Module 3 – Design Patterns × DDD" (https://henryit.atlassian.net/wiki/spaces/TECH/pages/223248386) |
| 4 | 27–31 | `223739907` "DDD Module 4 – Modules, Integration & Sagas" (https://henryit.atlassian.net/wiki/spaces/TECH/pages/223739907) |
| 5 | 32–36 | _(chưa tạo)_ |

## Phiên bản package (kiểm tra 2026-12-09, bản stable tương thích net10.0)

| Package | Version |
|---|---|
| .NET SDK (global.json) | 10.0.100, rollForward latestFeature (máy: 10.0.400) |
| Microsoft.EntityFrameworkCore / .Sqlite / .Design / .Relational | 10.0.16 (Relational tham chiếu trực tiếp ở Infrastructure — Npgsql 10.0.4 kéo Relational 10.0.15 gây lỗi load) |
| dotnet-ef (local tool, `dotnet-tools.json` gốc repo) | 10.0.16 — chạy `dotnet tool run dotnet-ef …` |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.4 |
| Microsoft.AspNetCore.Mvc.Testing / OpenApi | 10.0.16 |
| Microsoft.Extensions.DependencyInjection (+ .Abstractions, Logging.Abstractions, Hosting.Abstractions — Lab 28 BackgroundService; Lab 29 không dùng Hosting.Abstractions nữa) | 10.0.16 |
| Microsoft.Extensions.Http (Lab 30: typed `HttpClient` cho adapter SaoPay, chỉ Ordering.Infrastructure) | 10.0.16 |
| Microsoft.Extensions.TimeProvider.Testing | 10.11.1 (dòng 10.x cho .NET 10; bản mới nhất 11.1.0) |
| xunit.v3 | 4.0.4 |
| xunit.runner.visualstudio | 4.0.2 |
| Microsoft.NET.Test.Sdk | 18.13.0 |
| Shouldly | 4.3.0 |
| NetArchTest.Rules | 1.3.2 |
| FluentValidation | 12.2.0 |
| Stateless | 5.21.0 (Apache-2.0; kiểm tra lại 2026-12-12; dùng trong Domain.Tests — Domain không phụ thuộc) |
| Ardalis.SmartEnum | ~~9.0.0~~ **không dùng** — 9.0.0 là bản MIT cuối (release notes NuGet), bản sau thương mại; lab tự viết `Enumeration<T>` (kiểm tra 2026-12-12) |
| Scrutor | 7.0.0 (MIT, kiểm tra 2026-12-13; chỉ Infrastructure tham chiếu — Lab 25) |
| Testcontainers.PostgreSQL | 4.17.0 (image `postgres:17-alpine`; Ryuk `testcontainers/ryuk:0.14.0`) |
| Marten | **9.64.1** (MIT, phát hành 2026-12-13; kiểm tra NuGet 2026-12-19). Kéo JasperFx/JasperFx.Events 2.102.0 (= Wolverine 6.68.4) và Weasel.Postgresql 9.51.x (Npgsql ≥ 9.0.4 → dùng Npgsql 10 của EF). **Không dùng 10.x** (10.0–10.4): Weasel 10 → **Npgsql 11**, giống Wolverine 7. Không thêm `WolverineFx.Marten`. Chỉ Inventory.Infrastructure tham chiếu |
| WolverineFx, WolverineFx.RabbitMQ, .EntityFrameworkCore, .Postgresql, .RuntimeCompilation | **6.68.4** (MIT, 2026-12-12; kiểm tra NuGet 2026-12-16). **Không dùng 7.x** (7.1.1, 2026-12-14): `WolverineFx.Postgresql 7.x` → Weasel 10 → **Npgsql 11** → Microsoft.Extensions 11 → `NU1605` trên .NET 10/EF Core 10/Npgsql 10. Kéo theo RabbitMQ.Client 7.2.2, JasperFx 2.102 |
| Yarp.ReverseProxy | **2.3.0** (MIT, phát hành 2025-02-27, bản mới nhất; kiểm tra NuGet 2026-12-19; lib `net8.0` chạy trên net10). Chỉ Bootstrapper tham chiếu (`IHttpForwarder`, `AddHttpForwarder`) — Lab 34 |
| Testcontainers.RabbitMq | 4.17.0 (image `rabbitmq:4-alpine` trong test; docker-compose dùng `rabbitmq:4-management-alpine`) |

## Nhật ký quyết định

| Ngày | Quyết định |
|---|---|
| 2026-12-19 | Lab 34 — **Strangler facade trong Bootstrapper, capability tồn kho chuyển sang Inventory**. App Lab 00 copy vào `src/Legacy/ShopFlow.Legacy` (+ `tests/ShopFlow.Legacy.Tests`, characterization tests y nguyên); thay đổi duy nhất: marker `ShopFlow.Legacy.LegacyEntryPoint` thay `public partial class Program` (từ .NET 10 `Program` top-level là public → CS0433 khi test tham chiếu hai web app → `ProjectReference Aliases="legacy"` + `extern alias`). Cấu hình `Strangler: { LegacyBaseAddress, Stock: Legacy\|New }` (không base address → không facade; Testing env không có). YARP 2.3.0 direct forwarding: `AddHttpForwarder`, `IHttpForwarder.SendAsync(ctx, prefix, new HttpMessageInvoker(handlerFactory.CreateHandler("legacy"), false), ForwarderRequestConfig.Empty, HttpTransformer.Default)`; handler `SocketsHttpHandler{UseCookies=false, AllowAutoRedirect=false, AutomaticDecompression=None, UseProxy=false}`; forward `/api/orders/{**rest}`, `/api/import/{**rest}`, `/api/admin/{**rest}` (+ `/api/products`, `/api/orders` khi Stock=Legacy). Stock=New: `LegacyStockGate` (ACL, JSON thô `JsonObject`): GET products = response composition (`stock` = Available); POST orders = map productId→SKU, `FindShortagesAsync` → 409 `legacy.out_of_stock`, forward, `HoldStockCommand(LegacyIds.Order(id))`, thua → POST cancel legacy + 409; import = từng đơn một, SKU lạ forward, thiếu → header `X-Stock-Refused`; cancel = GET trước, đã `Canceled` → không trả kho, `ReleaseHoldCommand` → 0 thì `ReceiveStockCommand`. `LegacyIds.Order(int)` = Guid `1e9ac000-0000-4000-8000-{id:D12}`. Inventory thêm `HoldStockCommand` (Reserve `holdUntil: null`, tất cả hoặc không) + `ReleaseHoldCommand` (→ `Result<int>` số đơn vị), lỗi `inventory.cannot_hold`. `LegacyStockSync` + `POST /api/strangler/stock/sync?dryRun` (mặc định true): initial load / reconciliation, legacy âm → 0, Receive (chưa có) / Adjust(Stocktake) bước ±999. Đơn hàng, giá, coupon, địa chỉ, admin ở lại legacy (bug 2, 2b, 3 giữ nguyên). Test: `BehaviourComparisonTests` (16 kịch bản, 3 khác có chủ ý, transcript bỏ `createdAt`/`traceId`, lỗi server so `5xx` vì in-memory YARP trả 502 còn app cũ ném exception), `StranglerFacadeTests` (7), `HoldTests` (4), arch `The_new_code_never_references_the_legacy_app`. B&F đã chạy (60 test nhanh Api.Tests): (1) big-bang rewrite products → 6 đỏ; (2) chỉ chuyển đọc → 9 đỏ; (3) bỏ guard đơn đã huỷ → 2 đỏ. |
| 2026-12-19 | Lab 33 — **Projection Marten thay fold của Lab 32**. Hàm thuần ở Application (`Projections.cs`): `ProjectedEvent(Position, Version, RecordedAt, Data)`, `StockLevelProjection` / `StockActivityProjection.Evolve(view, sku, e)`; **idempotent bằng version per stream** (`e.Version <= view.Version` → bỏ qua), thời gian từ event (không đồng hồ). `StockLevelView` (OnHand, Reserved, Available, `IsLow` < 10) **Inline**; `StockActivityView` (Received, WrittenOff, Found, ReservationsMade, HoldsExpired, ReservationsReleased) **Async**. Marten: `SingleStreamProjection<TView, string>` override `Evolve(snapshot, id, IEvent)` gọi hàm thuần, `Name` = "StockLevel"/"StockActivity"; `opts.Projections.Add(..., ProjectionLifecycle.Inline/Async)`; `AddAsyncDaemon(DaemonMode.Solo)`. Progress = `store.Advanced.AllProjectionProgress()` (shard `"StockActivity:All"`, so phần trước `:`) vs `max(seq_id)` của `mt_events`. Rebuild qua `IProjectionCoordinator.DaemonForMainDatabase()` nếu có, không thì `BuildProjectionDaemonAsync()` (coordinator cần `ILogger` → test thêm `AddLogging()`). `PrepareAsync` rebuild "StockLevel" khi có event mà chưa có view (DB Lab 32). `EventSourcedStockReadModel` → `ProjectedStockReadModel` (đọc view inline). In-memory: `InMemoryEventStreams` gán position toàn cục + cập nhật StockLevel dưới cùng lock; `InMemoryProjectionDaemon` (checkpoint, `BatchSize`, hook `CrashBeforeCheckpoint`, `RebuildAsync`) + `InMemoryProjectionDaemonService` (100 ms). `RecordedStockEvent` thêm `Position`. Use case: `GetInventoryDashboardQuery(LowStockOnly)` (progress đọc **trước** view), `GetProjectionProgressQuery`, `RebuildStockActivityCommand`. API: `POST /adjustments` → **202** + `Location: /dashboard?position=N` + `{position}`; `GET /inventory/dashboard?lowStock&position` → 202 + `Retry-After: 1` + `"processing"` khi chưa tới, 200 + `upToDate`/`updating` + `behind`; `POST /inventory/projections/stock-activity/rebuild`. Test upcast Lab 32 sửa: event ghi bằng store "tháng trước" không có view → rebuild → 7. B&F đã chạy: (1) bỏ idempotency → 3 đỏ (crash + đọc lại batch: 100 thay vì 50); (2) `LastActivityAt = UtcNow` → 3 đỏ (rebuild ≠ live); (3) StockLevel Async → 13 đỏ (Docker). |
| 2026-12-19 | Lab 32 — **`StockItem` event-sourced trên Marten 9.64.1**. BuildingBlocks.Domain thêm `EventSourcedAggregate` (Raise = Apply + Version++ + pending; `Apply` trừu tượng; `LoadFromHistory`; `PersistedVersion` = expected version; `RestoreVersion` cho snapshot). Identity = SKU (stream key string), **bỏ `StockItemId`**. Event (`StockEvents.cs`, field nguyên thuỷ): `StockReceived`, `StockReserved(…, HoldUntil)`, `StockReservationConfirmed`, `ReservationReleased(…, Reason)` (thay `StockReleased`; `Release(orderId, reason)` nhận lý do của `ReleaseStock`), `StockAdjusted(Sku, Delta, AdjustmentReason)` v2. `Available = max(0, OnHand − Reserved)` (kiểm kê có thể thấy ít hơn số giữ). `StockSnapshot(Sku, Version, OnHand, Reservations, Shape)` + `CurrentShape`. Port `IStockItemRepository` giữ nguyên (chuyển xuống cuối `StockItem.cs`); port mới `IStockEventLog` + `RecordedStockEvent`. Use case mới `AdjustStockCommand` (validator: ≠ 0, ≤ 999, lý do ≠ `Unspecified`) và `GetStockHistoryQuery` (replay từng event bằng `Apply`). Infrastructure: **bỏ EF Core** (`InventoryDbContext`, 3 migration, EF inbox); `IStockEventStore` internal (Read sau version, FindSnapshot, Append(expected), Store, Commit) với 2 adapter `MartenStockEventStore` / `InMemoryStockEventStore` (+ `InMemoryEventStreams` singleton, kiểm tra version giống Marten); `EventSourcedStockItemRepository` (public, identity map theo scope), `EventSourcedInventoryUnitOfWork`, `SnapshotPolicy(Every)` mặc định 50, `EventSourcedStockReadModel` (fold; Lab 33 thay bằng projection). Marten: schema `inventory`, `StreamIdentity.AsString`, STJ camelCase + enum string, `MapEventType` tường minh, v2 = `stock_adjusted_v2` + `Upcast<StockAdjusted>("stock_adjusted", JsonTransformations.Upcast(...))`, snapshot document identity `Sku`, inbox = document `InventoryInboxRecord` (Id `handler/eventId`, `Insert`) cùng session. `Append(key, loaded + n, events)` (expected = version **sau** append, theo tài liệu Marten); `StartStream` khi version 0. Đổi `ConcurrencyException`, cả `Marten.Exceptions.` lẫn `JasperFx.Events.ExistingStreamIdCollisionException` (Marten 9 ném kiểu của nó) và `DocumentAlreadyExistsException` → `ConcurrencyConflictException`. `AddMarten(...).UseLightweightSessions()` (module duy nhất dùng Marten; module thứ hai sẽ cần `AddMartenStore<T>`). `PrepareInventoryStoreAsync()` / `InventoryEventStore.PrepareAsync(store)` (dev + test): `ApplyAllConfiguredChangesToDatabaseAsync` + demo stock = event đầu mỗi stream, idempotent. API: `POST /inventory/{sku}/adjustments` (`reason` là chuỗi, endpoint parse, từ chối chuỗi số), `GET /inventory/{sku}/history`. Arch test: DbContext theory chỉ còn Ordering; thêm `Only_the_Inventory_infrastructure_knows_the_event_store`. Test helper saga phải `SaveChangesAsync` (trước đây sửa object in-memory dùng chung). Marten 9 chỉ async (`Marten.QueryableExtensions.CountAsync` gọi tên đầy đủ vì trùng EF). B&F đã chạy: (1) bỏ upcaster → 1 đỏ (Docker; `InvalidCastException` vì Marten tìm theo `mt_dotnet_type`); (2) `Adjust` sửa `OnHand` không raise → 5 đỏ; (3) `Apply` dùng `new Quantity` → 1 đỏ; (4) `Append` không expected version → 1 đỏ (Docker). |
| 2026-12-17 | Tổng kết Module 4: interview bank thêm 40 câu (Lab 27–31, lấy từ 🎤 của từng README); trang Confluence `223739907` theo SPEC §6b (H2 mỗi lab, What/How/Why/Can it be better, code thật từ `solution/`, B&F, Q&A, Gotchas, Read more, My notes). Không thêm Remix/infographic để giữ cùng kiểu với trang Module 0–3. |
| 2026-12-17 | Lab 31 — **Choreography → orchestration**. Saga `OrderFulfilment` (Wolverine `Saga`, Ordering.Infrastructure, Id = OrderId) điều phối: `ReserveStock` → `ReservationMade`/`Refused`; `OrderPaid` (giờ được publish thành `OrderPaidIntegrationEvent`) → `ConfirmReservation` → `Confirmed`/`Lost`; `PaymentDeadline : TimeoutMessage(24h)`; `OrderCancelled` → `ReleaseStock`. Bù trừ: hết hàng → `CancelOrderForFulfilmentCommand(OutOfStock)` (policy mới `OutOfStockCancellation`); quá hạn → huỷ đơn **trước** (policy Lab 22 có quyền từ chối) rồi release; mất hàng sau thanh toán → `RefundOrderCommand`; `NotFound(ReservationMade)` → release. State machine thuần `FulfilmentLifecycle` (Application, bảng dữ liệu như Lab 21); `FulfilmentStep` lưu bằng tên. Inventory **không còn tham chiếu Ordering.Contracts**: hợp đồng `Inventory.Contracts/StockMessages.cs` (3 command + 4 reply), handler `IIntegrationCommandHandler<TCommand, TReply>` (interface mới BuildingBlocks), inbox theo `CommandId`, command gửi lại vẫn được trả lời từ trạng thái hiện tại. **Reservation pattern**: `Reservation.HoldUntil` = OccurredAt + 24h + 1h grace, lazy `ReleaseExpired`, `Confirm` bỏ hạn; migration `ReservationHoldUntil` rỗng (jsonb). Durable: `AddSagaType<OrderFulfilment>("order_fulfilment")` → `wolverine.order_fulfilment`. RabbitMQ: `ordering.fulfilment` (bind `ordering.events`), `inventory.commands`, exchange `inventory.replies` → `ordering.stock-replies`; local: một queue sequential. Test deadline: tua `FakeTimeProvider` + `InvokeAsync(PaymentDeadline)` (publish sẽ lên lịch lại). B&F đã chạy: (1) không release khi quá hạn → 2 đỏ; (2) release trước khi huỷ → 1 đỏ; (3) bỏ `NotFound` → 1 đỏ; (4) không gỡ hold hết hạn → 2 đỏ. |
| 2026-12-17 | Lab 30 — **ACL cho cổng thanh toán** (nhà cung cấp hư cấu **SaoPay**: IPN GET `sp_*`, mã `00/24/51/07`, tiền x100, `sp_TxnRef` = Guid "N", HMAC-SHA512 trên field sắp ordinal; **VíXanh**: webhook JSON, `SUCCESS/CANCELLED/INSUFFICIENT_BALANCE`, tiền nguyên, HMAC-SHA256). Application: `PaymentResult` (`Succeeded(OrderId, Money, ProviderReference)` / `Declined(OrderId, PaymentDeclineReason)`), port `IPaymentNotificationChannel` (Read + Acknowledge), use case `RecordPaymentCommand` (idempotent: đơn đã trả đúng số tiền → Success), `PaymentRefusedException`. Infrastructure `Payments/SaoPay/` (Wire `internal`, Signature, Translator, Notifications = facade vào, Client = adapter HTTP typed client, PaymentGateway = facade hoàn tiền: `91/75/99` → Unavailable → retry Lab 25; `94` = đã xử lý; mã khác → Refused) và `Payments/ViXanh/`. `PaymentProviderOptions` truyền qua `AddOrderingModule(conn, payments)`; Bootstrapper đọc `Payments:SaoPay:{MerchantCode,SecretKey,ApiBaseUrl}`, `Payments:ViXanh:SecretKey` (secret từ user-secrets/env, **không** trong appsettings); không secret → provider không nối. SaoPay thành `IPaymentGateway` chỉ khi có `ApiBaseUrl` (transient, typed client); không thì `InMemoryPaymentGateway`. Endpoint `GET/POST /api/v1/payments/{provider}/notifications` luôn 200 + body của nhà cung cấp. Test kiến trúc `A_payment_provider_s_model_stays_inside_its_anti_corruption_layer` (quét chữ ký + IL thân hàm, quy kiểu lồng về kiểu ngoài cùng để bắt code trong async). `POST /orders/{id}/payments` thủ công giữ nguyên. |
| 2026-12-16 | Lab 29 — **Wolverine thay outbox/bus tự viết**. Project mới `ShopFlow.BuildingBlocks.Messaging` (chỉ Infrastructure + Bootstrapper tham chiếu; test kiến trúc `Only_infrastructure_knows_the_message_broker`): `MessagingSettings(Postgres?, RabbitMq?)`, `UseShopFlowMessaging` (DisableConventionalDiscovery, TypeLoadMode.Dynamic, `ServiceLocationPolicy.AlwaysAllowed` vì adapter internal/lambda, `DurabilityMode.Solo`, Postgres schema `wolverine` + `UseEntityFrameworkCoreTransactions` + durable outbox/inbox/local queues, `UseRabbitMq(uri).AutoProvision()`, retry `ConcurrencyConflictException` 50/100/250 ms và mọi lỗi 100/500/1000 ms rồi dead-letter), `IncludeIntegrationEventHandlersFrom(assembly)`. Xoá `OutboxMessage/OutboxProcessor/OutboxBackgroundService/AddOutboxRelay/IIntegrationEventBus/InProcessIntegrationEventBus`; giữ `IntegrationEventMapper.ToIntegrationEvents`, `IIntegrationEventHandler<T>` (không còn đăng ký DI, Wolverine tạo), inbox nghiệp vụ. `EfUnitOfWork(db, events, mapper, IDbContextOutbox)`: `Enroll` → `PublishAsync` → `SaveChangesAndFlushMessagesAsync(AllowMultiples)`; không `MapWolverineEnvelopeStorage`. Migration `RetireHandWrittenOutbox` xoá `ordering."OutboxMessages"`. `InMemoryUnitOfWork` ghi `InMemoryIntegrationEventLog` + publish qua `IMessageBus?` (local queue). Topology: exchange fanout `ordering.events` (`OrderingTopology` trong Contracts) → queue `inventory.ordering-events` (Inventory khai báo, `ListenerCount(1)`). Không có RabbitMq → local queue. `docker-compose` thêm `rabbitmq`. Test: `ModularMonolith` (host Wolverine in-memory + tracked session), `MessagingTests`, `IntegrationEventContractTests`, `WolverineOutboxTests` (Postgres; fixture có host Wolverine cấp `IDbContextOutbox`), API test qua RabbitMQ thật; TestKit `IntegrationEventDelivery.DeliverAsync`. |
| 2026-12-16 | Lab 28 — **Transactional Outbox tự viết** trong BuildingBlocks (`OutboxMessage`, `IntegrationEventMapper`, `OutboxProcessor<TStore>`, `OutboxBackgroundService<TStore>`, `AddOutboxRelay<T>`, `InboxMessage`); mỗi module bảng riêng trong schema của mình (`ordering."OutboxMessages"`, `inventory."InboxMessages"`), không có project `BuildingBlocks.Infrastructure`. UoW ghi outbox **trước** `SaveChanges` (cùng transaction), domain event trong module vẫn dispatch sau commit. Thứ tự gửi = cột `Sequence` (identity), lỗi thì dừng lượt, `MaxAttempts` 5. Bus in-process ném `IntegrationEventDeliveryException` sau khi chạy hết subscriber; inbox `(EventId, Handler)` commit cùng UoW của handler. Domain event `OrderPlaced/OrderCancelled` mang `Lines`. Test in-memory gọi relay tường minh; API test dùng `Eventually.Until` và `Outbox:PollingIntervalMs=50`. |
| 2026-12-13 | Lab 27 — **bố cục modular monolith** (từ đây code tiến hoá trên bố cục này): `src/BuildingBlocks/` (BuildingBlocks.Domain, SharedKernel, BuildingBlocks.Application), `src/Modules/{Ordering,Inventory}/ShopFlow.<M>.{Domain,Application,Infrastructure,Contracts}`, `src/Modules/Catalog/ShopFlow.Catalog(+.Contracts)`, `src/ShopFlow.Bootstrapper` (đổi tên từ Api; `.http` → `ShopFlow.Bootstrapper.http`). Namespace `ShopFlow.Ordering.Domain.Orders` (folder Ordering → Orders), `OrderingDbContext`, `AddOrderingModule/AddInventoryModule/AddCatalogModule`. Test project: `ShopFlow.Ordering.{Domain,Application,Infrastructure}.Tests`, `ShopFlow.Inventory.Tests` mới; `InMemoryCatalogPrices` và `FakeInventoryModule` ở TestKit. Giao tiếp: đồng bộ qua contract + integration event qua `IIntegrationEventBus` in-process (lỗi subscriber chỉ log — Lab 28 sửa). Mỗi module một UoW. Schema `ordering`/`inventory`; history table của Ordering **giữ ở `public`** (DB cũ Lab 16–26 nâng cấp được — đã thử: 2 khách giữ nguyên); Inventory history table trong schema riêng. Logger ở BuildingBlocks/Inventory là optional (`NullLogger`) như các lab trước. |
| 2026-12-13 | **QUIZ.md viết toàn bộ bằng tiếng Anh** (người học yêu cầu): đã viết lại 27 quiz Lab 00–26 (giữ nguyên đáp án và vị trí A–D, link, 📖 trỏ về mục README bằng tên tiếng Anh). Từ Lab 27 trở đi viết tiếng Anh ngay. Quy ước ghi ở CLAUDE.md và SPEC §6a. |
| 2026-12-13 | Lab 26: `Order.Cancel(ICancellationPolicy)` (bỏ `Cancel()` không tham số) — lifecycle trước, rồi hỏi policy (double dispatch). Policy trong Domain, thuần: `CustomerCancellation` (đơn của người khác → `order.not_found`/404), `SupportCancellation` (bắt buộc lý do), `OverduePaymentCancellation(now)` (≥ 24 h). `Order.PlacedAt` (UTC, **nullable** cho đơn cũ; migration `AddOrderPlacedAt` + index `(Status, PlacedAt)`); `Place(..., DateTimeOffset now, ...)` thay `DateOnly today`. `OrderCancelled` thêm `CancelledBy`, `Reason`. `CancelOrderCommand(OrderId, CustomerId?, AgentId?, Reason?)` — đúng một người huỷ; job `CancelOverdueOrdersCommand` (query tìm ứng viên, policy quyết định, mỗi đơn một transaction). API: route khách `/customers/{id}/orders/{orderId}/cancel`; route back office `/orders/{id}/cancel` giờ **bắt buộc body** (phá v1 có chủ đích — vá bảo mật); `/orders/cancel-overdue` cho scheduler. |
| 2026-12-13 | Lab 25: cross-cutting bằng **Decorator quanh port**, ghép bằng Scrutor `Decorate` trong Infrastructure: `CachedCatalogPrices` (cache-aside, TTL 60 s đã chốt với Pricing, chỉ cache giá tìm thấy), `Retrying(Logging(InMemoryPaymentGateway))` — retry chỉ `PaymentGatewayUnavailableException` (khai báo cạnh port ở Application), **không** retry timeout (cần idempotency key, Lab 28). Thời gian qua `TimeProvider`. Aggregate repository **không bao giờ** cache (test rào chắn + test integration `PaidOrders`). `LoggingCommandHandler` của SPEC chỉ làm mô hình trong test (`AuditingCommandHandler`, open generic) vì `LoggingBehavior` đã có. |
| 2026-12-12 | Lab 24: giảm giá **cộng dồn** (thay cho "lấy mức tốt nhất") bằng Chain of Responsibility `DiscountChain.Standard` (Domain): CouponRules → hạng → 1 khuyến mãi tốt nhất → coupon % → coupon trừ tiền → trần 50%; mỗi % trên phần còn lại; tối đa 1 coupon mỗi `CouponKind`. `Quote`/`Place` nhận `IReadOnlyCollection<Coupon>?`. API thêm `couponCodes` (optional, không phá v1). Cột `DiscountReason` 100 → 250 (migration `WidenDiscountReason`). Pipeline và rules engine chỉ nằm trong test để so sánh. Glossary: *Discount Order*, *Discount Cap*. |
| 2026-12-12 | Lab 23: `Specification<T>` tự viết trên `Expression` (ghép bằng thay parameter). Luật khuyến mãi cần lịch sử mua → `Customer.PaidOrders` (migration `AddCustomerPaidOrders`), `PricingService.Quote`/`Order.Place` nhận `Customer` + danh sách promotion (best-of, Lab 24 cho cộng dồn). Promotion có `Audience` (chạy SQL) tách khỏi `Eligibility`. Selection qua read side `ICustomerReadModel` (không qua repository). `PromotionCatalog` static trong Domain (Lab 36 chuyển sang store). |
| 2026-12-12 | Lab 22: **không thêm Ardalis.SmartEnum** (9.0.0 là bản MIT cuối, các bản sau thương mại) → `Domain/Common/Enumeration<TSelf>` tự viết; `CustomerTier` enum → `MembershipTier` smart enum (lưu bằng Name, không migration). Phí ship = Strategy trong Domain, chọn qua keyed DI bằng factory `ShippingCarriers` (Application). Hãng hư cấu: EcoPost, FastLane, CityNow. |
| 2026-12-09 | Lộ trình 37 lab / 6 module được người học duyệt; thêm Module 3 "Design Patterns × DDD" theo yêu cầu (State vs State Machine…). |
| 2026-12-09 | Case ShopFlow (e-commerce). Jira Epic tên **"DDD"**. Commit + push `develop` sau mỗi phần. |
| 2026-12-09 | License: MediatR ≥ 13 và MassTransit v9 cần license key (thương mại) → không dùng trong code lab; tự viết dispatcher (Lab 14), dùng Wolverine + Marten (MIT). Nguồn: jimmybogard.com (MediatR community edition < $5M doanh thu), masstransit.io/introduction/v9-announcement. |
| 2026-12-10 | Test chạy bằng **Microsoft.Testing.Platform** (`global.json` → `"test": {"runner": "Microsoft.Testing.Platform"}`): .NET 10 SDK + xUnit v3 báo lỗi VSTest nếu thiếu. Version package tập trung ở `Directory.Packages.props`, cấu hình chung ở `Directory.Build.props` (gốc repo). |
| 2026-12-10 | Module 0 là các mini-solution độc lập (mỗi lab một `.slnx`); code "tiến hoá liên tục" (start N ≈ solution N-1) bắt đầu từ Lab 05. Lab 02 thêm event catalog + test đặt tên event; Lab 03 dùng namespace làm context + NetArchTest; Lab 04 tách project thật (Contracts/OHS, ACL `PayGate.Sdk`). |
| 2026-12-10 | Module 1: codebase `ShopFlow.*` 4 project + 3 test project, tiến hoá từ Lab 05. `start/` = solution của lab đó với phần mới bị stub (`NotImplementedException("TODO Lab NN")` hoặc throw thay vì return), test giữ nguyên → đỏ. Break & Fix của mỗi lab được chạy thử trên bản copy trước khi viết README. |
| 2026-12-10 | Lab 12 phát domain event **sau** khi lưu thành công (Khorikov), dispatcher reflection tự viết; Lab 16 giữ nguyên thứ tự "lưu rồi phát", Lab 28 thêm Outbox. Lab 13: lỗi dự kiến = `Result`/`Error(Code, Message, ErrorType)`; VO vẫn throw cho input sai định dạng (Lab 15 validate trước). |
| 2026-12-12 | **Module 2 (Lab 14–20):** dispatcher tự viết + quét handler (Lab 14); pipeline behavior Logging → Validation (FluentValidation, validator dùng lại luật VO) → ConcurrencyConflict (Lab 15, 18). Lab 16: repository **không có Save**, `IUnitOfWork` ở Application, `EfUnitOfWork` commit rồi mới dispatch event; `Money` = complex type, `Order.Lines` = complex collection jsonb, `PriceQuote?` = optional complex type có discriminator; domain chỉ nhượng bộ constructor private không tham số (`OrderLine`, `PriceQuote`). Lab 17: read side `IOrderReadModel` (AsNoTracking + projection, 2 SQL/trang), offset paging theo Guid v7. Lab 18: token `xmin` (shadow `uint` `IsRowVersion()`), conflict → 409 `concurrency.conflict`. Lab 19: endpoint group `/api/v1`, RFC 9457 Problem Details cho Result/exception/status code. Lab 20: `ShopFlow.TestKit`, `PostgresApi` (WebApplicationFactory + Testcontainers), trait `Category=Integration`. |
| 2026-12-12 | Break & Fix đổi so với SPEC (ghi ở "Đã làm thêm" của SPEC): Lab 18 "client wins re-save" thay cho "tắt token"; Lab 19 "crash lộ connection string" thay cho "lỗi nghiệp vụ thành 500"; Lab 20 "filter không dịch được SQL" thay cho "EF InMemory provider" (package này bị cấm bởi convention test). |
| 2026-12-12 | Postgres local: `docker-compose.yml` gốc repo (`shopflow-postgres`, cổng 5433, user/password demo `shopflow`/`shopflow_dev`); API migrate tự động chỉ trong Development; test luôn dùng Testcontainers (không đụng DB local). |
| 2026-12-09 | DB: Lab 00 legacy dùng SQLite (không cần Docker); từ Lab 16 dùng PostgreSQL trong Docker (Rancher Desktop của người học). |

## Việc còn mở

- [x] Docker daemon: `check-env.ps1` ngày 2026-12-10 thấy server 29.9.2 đang chạy (cần lại từ Lab 16).
- [ ] Rancher Desktop không tự bật sau khi khởi động lại máy → trước khi chạy test integration (Lab 16+) phải mở Rancher Desktop
  (`%LOCALAPPDATA%\Programs\Rancher Desktop\Rancher Desktop.exe`), chờ ~15 s.
- [ ] Lab 31: `/orders/cancel-overdue` (Lab 22/26) vẫn còn song song với `PaymentDeadline` của saga — cố ý giữ làm lớp an toàn
  thứ hai; nếu bỏ thì cập nhật README Lab 31 ⚖️ "timeout".
- [ ] Cảnh báo `xUnit1051` (nên truyền `TestContext.Current.CancellationToken`) có từ Lab 14 trong Application.Tests — không ảnh
  hưởng kết quả; có thể dọn ở Module 3.
