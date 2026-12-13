# Lab 27 — Modular Monolith: "Module Ordering đọc thẳng bảng của Inventory"

> Module 4 · ~4 giờ · Yêu cầu: Lab 26 · Jira: `TECH-203`

## 🎫 Ticket

> **SF-2701** · Người báo: **Hùng (Trưởng kho)** · Ưu tiên: **High**
>
> "Flash sale tối qua: **iPhone 16 Pro 1TB** (`IP16-PRO-1TB`) trong kho chỉ còn **2 chiếc**, nhưng web bán ra **5 đơn**. Sáng nay
> CSKH phải gọi xin lỗi 3 khách. Từ nay:
> 1. Đặt **nhiều hơn số còn bán được** thì phải bị từ chối **ngay lúc đặt**.
> 2. Đơn đã đặt phải **giữ hàng** (reserve). Đơn bị huỷ thì **trả hàng về kho**.
> 3. Đội kho cần API để **nhập hàng** và **xem tồn** từng SKU."
>
> Bình luận của Tú (dev Ordering): "Dễ thôi, trong query checkout em `JOIN inventory.stock_items` là xong, 10 phút."
>
> Bình luận của chị Minh (Tech Lead): "**Không.** Quý sau đội Kho đổi cấu trúc bảng tồn và có thể tách Kho thành service riêng.
> Ordering không được biết bảng của Kho. Nhân dịp này tách ShopFlow thành **các module**: Ordering, Inventory, Catalog. Vẫn **một**
> ứng dụng, **một** lần deploy."

**Bạn sẽ học:**
- **Modular Monolith**: một deployable, nhiều module. Mỗi module là một Bounded Context.
- **Public contract** (`*.Contracts`): cửa duy nhất một module mở cho module khác.
- **Schema / `DbContext` riêng** cho mỗi module, migrations riêng.
- Hai cách module nói chuyện: **đồng bộ** qua interface module và **bất đồng bộ** qua integration event.
- **Architecture test** giữ tường giữa các module.

## 🔍 Vì sao vấn đề này xảy ra

### Đến Lab 26: một khối, ai cũng thấy hết

Từ Lab 05 ShopFlow có bốn project: `Domain`, `Application`, `Infrastructure`, `Api`. Các tầng được giữ đúng chiều phụ thuộc (Lab 05),
nhưng **bên trong mỗi tầng không có ranh giới nghiệp vụ**:
- Giá sản phẩm là một class `InMemoryCatalogPrices` nằm trong Infrastructure **của Ordering**.
- Một `ShopFlowDbContext` chứa mọi bảng.
- Ai muốn đọc gì cũng chỉ cần thêm một `DbSet`.

Đề xuất `JOIN inventory.stock_items` của Tú chạy được ngay, và đó chính là cái bẫy. Kamil Grzybek gọi kiểu tích hợp này là
**Shared Database Data**: đơn giản nhất, phổ biến nhất trong monolith, và **coupling cao nhất**. Khi đội Kho đổi tên cột, Ordering
vỡ **lúc chạy**, trong khi mọi test của Kho vẫn xanh (💥 2).

### "Monolith" không có nghĩa là "một cục bùn"

Grzybek định nghĩa **monolith** là hệ thống có **đúng một đơn vị deploy**. Định nghĩa này không nói gì về chất lượng.
**Modular monolith** là monolith được thiết kế theo module. Một module tốt phải:
- **độc lập**: ít phụ thuộc, phụ thuộc yếu, và chỉ vào thứ ổn định;
- **bao trọn một mảng nghiệp vụ** (vertical slice), không phải một tầng kỹ thuật;
- **đóng gói**: mặc định là `internal`;
- **có contract rõ ràng**: một facade để gọi đồng bộ, hoặc event được publish để báo bất đồng bộ.

Microservices biến **ranh giới logic** của modular monolith thành **ranh giới mạng**. Martin Fowler (*Monolith First*) nhận xét gần như
mọi câu chuyện microservices thành công đều **bắt đầu từ một monolith**. Lý do: ranh giới đúng rất khó vẽ từ đầu, và refactor qua ranh
giới service khó hơn nhiều so với trong một process. Ông cũng nói rõ monolith đó phải **modular cả ở API lẫn ở cách lưu dữ liệu**.
Lab này làm đúng điều đó.

### Ba câu hỏi, ba chủ sở hữu

| Câu hỏi | Chủ sở hữu | Ordering hỏi bằng cách nào |
|---|---|---|
| "SKU này **giá bao nhiêu**?" | **Catalog** | Gọi đồng bộ `ICatalogModule.GetCurrentPricesAsync` |
| "Còn **đủ hàng** không?" | **Inventory** | Gọi đồng bộ `IInventoryModule.FindShortagesAsync` |
| "Đơn **đã đặt** / **đã huỷ**" | **Ordering** (công bố sự thật) | Publish `OrderPlacedIntegrationEvent` / `OrderCancelledIntegrationEvent`; Inventory **tự** giữ / trả hàng |

## 🛠️ Giải quyết

### Bước 1: Bố cục mới (SPEC §4)

```
src/
├── BuildingBlocks/
│   ├── ShopFlow.BuildingBlocks.Domain        Entity, AggregateRoot, Result, Error, IDomainEvent
│   ├── ShopFlow.SharedKernel                 Money, Currency, Sku, Quantity, Email   (dùng chung, rất ít, rất ổn định)
│   └── ShopFlow.BuildingBlocks.Application   Dispatcher, pipeline behaviors, IIntegrationEventBus (in-process)
├── Modules/
│   ├── Ordering/   ShopFlow.Ordering.{Domain, Application, Infrastructure, Contracts}
│   ├── Inventory/  ShopFlow.Inventory.{Domain, Application, Infrastructure, Contracts}   ← module MỚI
│   └── Catalog/    ShopFlow.Catalog + ShopFlow.Catalog.Contracts                        ← module 1 project
└── ShopFlow.Bootstrapper                      (trước là ShopFlow.Api) chỉ ráp các module + map endpoint
```

- Code cũ của Ordering chuyển nguyên sang `Modules/Ordering`. Namespace đổi từ `ShopFlow.Domain.Ordering` sang
  `ShopFlow.Ordering.Domain.Orders`.
- `ShopFlowDbContext` đổi tên thành `OrderingDbContext`.
- Mỗi module có hàm đăng ký riêng: `AddOrderingModule`, `AddInventoryModule`, `AddCatalogModule`.

**Không phải module nào cũng cần 4 tầng.** Catalog hiện chỉ là bảng giá, nên **một project + Contracts** là đủ. Đội Catalog thêm
tầng khi có nghiệp vụ thật. Bên ngoài chỉ thấy `ShopFlow.Catalog.Contracts`, nên bên trong đổi thế nào cũng không ai bị ảnh hưởng.

### Bước 2: Contracts: thứ duy nhất module khác được biết

`*.Contracts` là project **không tham chiếu project ShopFlow nào**. Nó chỉ chứa record kiểu nguyên thuỷ và interface:

```csharp
// ShopFlow.Inventory.Contracts
public interface IInventoryModule
{
    Task<IReadOnlyList<StockShortage>> FindShortagesAsync(IReadOnlyCollection<RequestedItem> items, CancellationToken ct = default);
    Task<StockLevel?> GetStockLevelAsync(string sku, CancellationToken ct = default);
}
public sealed record RequestedItem(string Sku, int Quantity);
public sealed record StockShortage(string Sku, int Requested, int Available);

// ShopFlow.Ordering.Contracts
public sealed record OrderPlacedIntegrationEvent(Guid EventId, Guid OrderId, Guid CustomerId,
    IReadOnlyList<OrderedItem> Items, DateTimeOffset OccurredAt);
```

Vì sao là `string Sku` chứ không phải value object `Sku`? Vì contract phải **ổn định** và **không kéo theo domain** của ai. Bên nhận
tự dịch sang model của mình. Đây là **Anti-Corruption Layer** nhỏ (Lab 04): `CatalogModulePrices` dịch `CatalogPrice` sang
`PriceList`/`Money` của Ordering.

### Bước 3: Module Inventory

- **Aggregate `StockItem`** (một SKU trong kho): `OnHand`, và danh sách `Reservation(OrderId, Quantity)` lưu dạng jsonb giống
  `Order.Lines`. `Available = OnHand − Reserved`.
- **Bất biến**: không giữ quá số đang có.
- `Reserve` **idempotent theo đơn**: cùng một đơn reserve hai lần thì vẫn chỉ giữ một lần.
- `Release` trả đúng phần đơn đó giữ, gọi lần hai không có tác dụng.
- Concurrency dùng `xmin` (Lab 18).
- `IInventoryUnitOfWork` là **unit of work của riêng module**: Inventory không bao giờ commit hộ Ordering, và ngược lại.
- **Facade** `InventoryModule : IInventoryModule` để `internal`. Nó chỉ dịch lời gọi của module khác thành **query của chính
  Inventory** (`GetStockLevelsQuery`) qua dispatcher, nên query đó đi qua pipeline (log, validate) như mọi use case khác.

### Bước 4: Gọi đồng bộ: hỏi trước khi đặt

```csharp
// Ordering.Application/Orders/StockCheck.cs
var shortages = await inventory.FindShortagesAsync(
    order.Lines.Select(line => new RequestedItem(line.Sku.Value, line.Quantity.Value)).ToList(), ct);
return shortages.FirstOrDefault() is { } shortage
    ? OrderErrors.OutOfStock(shortage.Sku, shortage.Requested, shortage.Available)   // order.out_of_stock → 409
    : Result.Success();
```

`CheckoutCartHandler` và `PlaceOrderHandler` gọi bước kiểm tra này **trước** `order.Place(...)`.

> **Câu trả lời này chỉ mang tính tư vấn.** Hàng chỉ thật sự được giữ khi Inventory xử lý event (bước 5), tức là một khoảnh khắc sau.
> Hai khách cùng mua chiếc cuối cùng có thể cùng qua được bước kiểm tra. Khi đó handler reserve của người đến sau thất bại, và hôm
> nay chỉ **log warning**. Lab 31 (Saga) biến tình huống đó thành luồng bù trừ: huỷ đơn hoặc chuyển sang back-order. Đừng hứa với
> Kho rằng "không bao giờ oversell" nếu chưa có Lab 31.

### Bước 5: Gọi bất đồng bộ: Ordering công bố sự thật, Inventory tự phản ứng

```
Order.Place() ─raise→ OrderPlaced (domain event, nội bộ Ordering)
   └─ sau commit (Lab 16) → PublishOrderPlaced ─publish→ OrderPlacedIntegrationEvent (Ordering.Contracts)
                                └─ InProcessIntegrationEventBus → ReserveStockWhenOrderPlaced (Inventory, scope + transaction riêng)
```

- **Domain event** (`OrderPlaced`) ở lại **trong** module. Nó chỉ mang id và dùng kiểu của domain.
- **Integration event** là **contract công khai**: tự đủ nghĩa (có cả các dòng), kiểu nguyên thuỷ, có `EventId`. Grzybek khuyên nó
  **càng nhỏ càng tốt** vì nó là API công khai. Tránh "Fat Events".
- `InProcessIntegrationEventBus` chạy **mỗi subscriber trong một DI scope mới**, tức DbContext và transaction riêng. Subscriber lỗi
  **không làm hỏng** đơn đã commit: lỗi chỉ được log và **event đó mất**. Lab 28 vá chỗ này bằng **Outbox**, Lab 29 thay bus bằng
  RabbitMQ.
- Ordering **không biết ai nghe**: hôm nay là Inventory, mai có thể là Shipping hay Analytics, và Ordering không phải sửa gì.
- Handler reserve làm **tất cả hoặc không gì**: kiểm tra mọi dòng bằng `CanReserve` trước, rồi mới `Reserve`. Kiểm tra trước là cần,
  vì fake in-memory không có rollback (xem 🔭).

### Bước 6: Mỗi module một schema, một `DbContext`, một chuỗi migrations

| | Ordering | Inventory |
|---|---|---|
| `DbContext` | `OrderingDbContext`: `HasDefaultSchema("ordering")` | `InventoryDbContext`: `HasDefaultSchema("inventory")` |
| Migration của lab | `MoveOrderingToItsOwnSchema`: `EnsureSchema` + `RenameTable(..., newSchema: "ordering")`, **dữ liệu giữ nguyên** | `InitialInventory` + seed tồn kho demo |
| Bảng lịch sử migration | `public."__EFMigrationsHistory"` (**giữ chỗ cũ**) | `inventory."__EFMigrationsHistory"` (`MigrationsHistoryTable`) |

**Vì sao Ordering giữ bảng lịch sử ở chỗ cũ?** EF đọc bảng lịch sử **trước** khi migrate. Database của bạn từ Lab 16–26 đã ghi
migrations của Ordering ở `public`. Nếu đổi chỗ, EF thấy một bảng lịch sử rỗng và chạy lại `InitialCreate` lên các bảng đã có, và
lệnh đó lỗi. Docs EF ghi rõ: đổi bảng lịch sử **sau khi** đã có migration thì bạn phải tự chuyển bảng cũ. Module **mới** thì không có
gánh nặng đó, nên Inventory đặt bảng lịch sử trong schema riêng ngay từ đầu.

Vẫn **một** database PostgreSQL. Tách schema chưa phải tách database, nhưng làm "đường nứt" lộ rõ: Ordering không có `DbSet` nào trỏ
sang `inventory.*`, và test kiểm tra điều đó (bước 8). Sau này muốn chuyển Inventory sang database riêng, chỉ cần đổi connection
string của `AddInventoryModule`.

### Bước 7: Bootstrapper chỉ ráp

```csharp
var connectionString = builder.Configuration.GetConnectionString("ShopFlow");
builder.Services.AddCatalogModule();
builder.Services.AddInventoryModule(connectionString);
builder.Services.AddOrderingModule(connectionString);
// … Development: mỗi module migrate schema của mình
v1.MapInventoryEndpoints();   // GET /api/v1/inventory/{sku}, POST /api/v1/inventory/{sku}/receipts
```

Dispatcher, pipeline behavior và bus nằm ở BuildingBlocks và được đăng ký bằng `TryAdd`, nên module nào gọi `AddBuildingBlocks()`
trước cũng được, và không bị đăng ký hai lần.

### Bước 8: Architecture test là bức tường

Mọi thứ build ra **một** process, nên **compiler không chặn** `Ordering.Application` thêm reference tới `Inventory.Domain`. Chỉ test
chặn được. `ModuleBoundaryTests` có 4 luật:
1. Module chỉ được tham chiếu module khác qua **`*.Contracts`**. Kiểm tra trên reference đã biên dịch, nên reference thừa mà không
   dùng thì không tính.
2. `*.Contracts` không tham chiếu project ShopFlow nào.
3. BuildingBlocks không biết module nào.
4. `DbContext` của module chỉ map **type của module mình**, **trong schema của mình**.

`LayerDependencyTests` (Lab 05) giờ là `Theory` cho cả **Ordering** lẫn **Inventory**: luật Clean Architecture áp dụng **bên trong**
mỗi module.

### `start/`: bạn làm gì

`start/` đã có bố cục mới, Inventory domain/infrastructure, các contract và architecture test. Có 5 chỗ `// TODO Lab 27` (đang
no-op, app vẫn chạy):

| File | Việc |
|---|---|
| `Inventory.Application/StockLevels.cs` | `InventoryModule.FindShortagesAsync`: cộng dồn cùng SKU, SKU lạ có 0 hàng |
| `Ordering.Application/Orders/StockCheck.cs` | Hỏi Inventory, trả `OrderErrors.OutOfStock` |
| `Ordering.Application/Orders/IntegrationEventPublishers.cs` | Publish `OrderPlaced…`/`OrderCancelledIntegrationEvent` |
| `Inventory.Application/OrderingEventHandlers.cs` (×2) | Reserve (tất cả hoặc không gì), Release |

9 test nhanh đang đỏ: `InventoryModuleTests`, `ModuleCommunicationTests` và một test API.

## ⚖️ So sánh phương án

### Ordering lấy thông tin tồn kho bằng cách nào?

| | **Shared Database Data** (`JOIN inventory.…`) | **Direct call** qua `IInventoryModule` ✅ | **Messaging** (integration event) ✅ |
|---|---|---|---|
| Coupling | Rất cao: phụ thuộc **tên bảng, tên cột** | Trung bình: phụ thuộc **contract** | Thấp nhất: chỉ phụ thuộc **event** |
| Độ tươi dữ liệu | Tức thì | Tức thì | Trễ (eventually consistent) |
| Độ phức tạp | Thấp nhất | Thấp | Cao: bus, outbox, idempotency (Lab 28–29) |
| Inventory đổi cấu trúc bảng | **Ordering vỡ lúc chạy** (💥 2) | Không ảnh hưởng | Không ảnh hưởng |
| Inventory sập hoặc chậm | Không liên quan (đọc DB trực tiếp) | Checkout lỗi hoặc chậm theo (temporal coupling) | Đơn vẫn đặt được; giữ hàng làm sau |
| Tách thành service sau này | Phải viết lại | Facade thành HTTP/gRPC client | Bus thành broker |
| Dùng trong lab cho | ❌ | **Câu hỏi** cần trả lời ngay ("còn hàng không?") | **Sự thật** đã xảy ra ("đơn đã đặt" → giữ hàng) |

Grzybek gợi ý: hệ thống phức tạp, coi trọng tính module thì dùng **Messaging** nếu chấp nhận được eventual consistency, và **Direct
call** khi cần nhất quán mạnh. **Trộn cả hai là bình thường.** Lab trộn đúng như vậy. Kho của kgrzybek thì chọn cực đoan hơn: **chỉ
messaging**, cấm gọi trực tiếp giữa module. Hai lựa chọn này đánh đổi khác nhau, không có cái nào luôn đúng.

### Mỗi module mấy project?

| | 1 project / module | **4 project / module** (Domain, Application, Infrastructure, Contracts) ✅ cho Ordering, Inventory |
|---|---|---|
| Luật tầng (Domain không biết EF) | Chỉ test chặn được (NetArchTest theo namespace) | Compiler chặn: Domain không reference EF |
| Số project | Ít | 4 × số module (lab có 14 project `src`) |
| Hợp với | Module nhỏ, CRUD (Catalog) | Module có domain giàu luật |

### Monolith nhiều tầng, Modular Monolith hay Microservices?

| | Monolith nhiều tầng (Lab 05–26) | **Modular Monolith** (Lab 27) | Microservices |
|---|---|---|---|
| Deploy | 1 | 1 | N |
| Ranh giới nghiệp vụ | Không có (chỉ có tầng) | Logic: project + test | Vật lý: mạng |
| Gọi giữa các phần | Gọi hàm | Gọi hàm qua contract / bus in-process | HTTP, gRPC, broker |
| Transaction xuyên ranh giới | Dễ (và hay bị lạm dụng) | **Cấm** (mỗi module một UoW) | Không thể (cần Saga, Lab 31) |
| Chi phí vận hành | Thấp | Thấp | Cao ("MicroservicePremium", Fowler) |

## 💥 Break & Fix

Cả ba kịch bản đã chạy thật trên một bản copy của `solution/`.

**Kịch bản 1: "JOIN cho nhanh" (đúng như SPEC).** Thêm vào `OrderingDbContext.OnModelCreating`:

```csharp
modelBuilder.Entity<StockRow>().HasNoKey().ToTable("StockItems", "inventory", t => t.ExcludeFromMigrations());
```

Build xanh, test nghiệp vụ xanh. Chỉ architecture test đỏ:

```
ModuleBoundaryTests.A_module_DbContext_maps_only_its_own_tables_in_its_own_schema(module: "Ordering")
  ["StockRow (ShopFlow.Ordering.Infrastructure) → inventory.StockItems"]
```

`ExcludeFromMigrations` là API có thật. Docs EF gợi ý dùng nó khi **cùng một entity được map ở nhiều `DbContext`** (bounded
context). Ở đây nó làm vết nứt khó thấy hơn: migration của Ordering không đổi gì, nên review migration không bắt được.

**Kịch bản 2: đội Kho đổi tên cột.** Vẫn giữ lối tắt của kịch bản 1. Trong `InventoryDbContext`, đổi
`OnHand` → `HasColumnName("QuantityOnHand")` và thêm migration `RenameOnHand`:

```
ShopFlow.Inventory.Tests                → total: 15, failed: 0     ← đội Kho: mọi thứ xanh, merge
Ordering: db.Set<StockRow>().ToListAsync()
  Npgsql.PostgresException : 42703: column s.OnHand does not exist   ← Ordering vỡ, chỉ lúc chạy, trên Postgres thật
```

Chính vì thế chị Minh nói "không". **Fix** cho cả hai kịch bản: xoá `StockRow` và hỏi qua `IInventoryModule`. Contract
(`StockLevel.OnHand`) không đổi khi cột đổi tên.

**Kịch bản 3: "dùng luôn class của Kho".** Thêm reference `Ordering.Application` → `Inventory.Domain` và dùng `StockItem` để tự tính:

```
ModuleBoundaryTests.A_module_uses_other_modules_only_through_their_contracts(module: "Ordering")
  ["ShopFlow.Ordering.Application → ShopFlow.Inventory.Domain"]
```

**Fix:** dùng `Inventory.Contracts`. Nếu contract thiếu thông tin, **đề nghị đội Kho thêm vào contract**, đừng tự đi đường vòng.

## 🔭 Quan sát

- `ModuleCommunicationTests.A_failing_subscriber_does_not_fail_the_order_already_committed`:
  - một subscriber ném exception nhưng checkout vẫn thành công;
  - Inventory vẫn giữ hàng, vì mỗi subscriber chạy trong scope riêng;
  - event của subscriber lỗi **mất**, chỉ còn một dòng `LogError`. Đó là lỗ hổng mà Lab 28 sẽ vá.
- `InventoryModuleTests.A_reservation_is_all_or_nothing`: phiên bản đầu reserve từng dòng rồi `return` khi gặp dòng thiếu.
  - Trên EF thì đúng: không `SaveChanges` nghĩa là không có gì được lưu.
  - Trên fake in-memory thì sai: object đã bị sửa tại chỗ và **không có rollback**.
  - Cách sửa là để aggregate trả lời trước bằng `CanReserve`. Luật "tất cả hoặc không gì" giờ nằm trong code, không phụ thuộc vào
    tính năng của storage.
- `DispatcherTests.Domain_event_handlers_are_registered_by_scanning_too` đổi từ 2 thành **3** handler cho `OrderPlaced`: e-mail,
  dọn giỏ, và publish integration event. Domain event vẫn là cơ chế **trong** module.
- SQL log đã bật sẵn trong Development (`appsettings.Development.json`). Gọi `.http` rồi xem console: checkout chạy `SELECT … FROM inventory."StockItems"` từ
  **`InventoryDbContext`**. Sau commit của Ordering là `UPDATE inventory."StockItems" … WHERE xmin = …` trong một transaction khác.
- `PostgresApiTests.An_order_is_saved_by_Ordering_and_its_stock_held_by_Inventory_each_in_its_own_schema`: một database, hai
  schema, hai transaction.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ (cả integration nếu Docker đang chạy).
- [ ] `docker compose up -d postgres`, chạy Bootstrapper với connection string, rồi chạy 3 request Lab 27 trong
      `ShopFlow.Bootstrapper.http`: `409` → nhập hàng → `201` → tồn có `reserved: 3`.
- [ ] Database cũ (Lab 16–26) migrate lên được: các bảng chuyển sang schema `ordering`, dữ liệu còn nguyên.
- [ ] Giải thích được vì sao kiểm tra tồn lúc đặt **chưa** chống oversell tuyệt đối.
- [ ] Làm lại 💥 1 và 💥 3, thấy architecture test đỏ đúng dòng.

## 🎤 Góc phỏng vấn

<details><summary>1. Modular Monolith là gì? Khác monolith "thường" và microservices thế nào?</summary>

- Monolith = **một đơn vị deploy**. Định nghĩa này không nói gì về chất lượng.
- Modular monolith = monolith **chia thành module theo nghiệp vụ** (thường là một module cho mỗi Bounded Context). Module độc lập,
  đóng gói, chỉ lộ **contract**, có **dữ liệu riêng** (schema riêng).
- Khác monolith thường: có ranh giới nghiệp vụ được **ép bằng project + test**, chứ không chỉ chia tầng.
- Khác microservices: ranh giới là **logic**, không phải mạng. Không tốn serialization, không có lỗi mạng, deploy và debug đơn giản.
  Cái giá là scale và deploy cả khối.
</details>

<details><summary>2. Các module giao tiếp với nhau thế nào? Khi nào đồng bộ, khi nào bất đồng bộ?</summary>

- **Đồng bộ**: gọi facade trong contract (`IInventoryModule`). Dùng cho **câu hỏi** cần câu trả lời ngay (còn hàng không, giá bao
  nhiêu). Nhất quán mạnh, nhưng có **temporal coupling**: module kia chậm thì mình chậm theo.
- **Bất đồng bộ**: publish **integration event** (`OrderPlacedIntegrationEvent`). Dùng cho **sự thật** đã xảy ra, để module khác tự
  phản ứng. Coupling thấp, chịu lỗi tốt, nhưng **eventually consistent** và cần outbox/inbox để không mất event.
- Không bao giờ dùng **database chung** để giao tiếp.
</details>

<details><summary>3. Domain event khác integration event thế nào?</summary>

| | Domain event | Integration event |
|---|---|---|
| Phạm vi | Trong module / Bounded Context | Giữa các module / service |
| Kiểu dữ liệu | Kiểu domain (`OrderId`, `Money`) | Nguyên thuỷ, nằm trong `*.Contracts` |
| Thay đổi | Đổi thoải mái | **Là API công khai**: phải versioning, giữ tương thích |
| Khi nào gửi | Sau commit, cùng process (Lab 16) | Sau commit, qua bus (nên qua Outbox, Lab 28) |

Một handler của domain event **dịch** sự kiện đó thành integration event (`PublishOrderPlaced`).
</details>

<details><summary>4. Ranh giới module được giữ bằng cách nào khi mọi thứ build chung một solution?</summary>

- Project riêng, mặc định `internal`, chỉ public trong `*.Contracts`.
- **Architecture test**: chỉ được reference `*.Contracts` của module khác; Contracts không reference gì; `DbContext` chỉ map bảng
  trong schema của mình.
- Mỗi module có **schema / DbContext / migrations** và **unit of work** riêng, nên không có foreign key hay transaction xuyên module.
- Tuỳ chọn: mỗi module một DI container riêng (kgrzybek làm vậy).
</details>

<details><summary>5. Có nên bắt đầu dự án mới bằng microservices?</summary>

Thường là không (Fowler: *Monolith First*). Ranh giới đúng rất khó vẽ từ đầu, và sửa ranh giới giữa các service đắt hơn nhiều so với
trong một process. Nên bắt đầu bằng **modular monolith**, rồi tách module thành service khi có lý do thật: scale riêng, đội riêng,
nhịp deploy riêng. Một module đã có contract và dữ liệu riêng thì tách khá rẻ.
</details>

**Mẫu STAR:**
> **S:** Flash sale bán 5 chiếc iPhone trong khi kho còn 2. Dev đề xuất JOIN thẳng bảng tồn kho, trong khi đội Kho sắp đổi cấu trúc
> bảng. **T:** Chặn oversell lúc đặt mà không ràng Ordering vào bảng của Kho. **A:** Tách ShopFlow thành modular monolith (Ordering,
> Inventory, Catalog + Bootstrapper). Mỗi module có contract, schema, DbContext và unit of work riêng. Ordering hỏi tồn đồng bộ qua
> `IInventoryModule`, rồi publish `OrderPlacedIntegrationEvent` để Inventory giữ hàng trong transaction của nó. Architecture test
> chặn reference chéo và chặn DbContext map bảng của module khác. **R:** Đặt quá tồn bị từ chối 409. Đội Kho đổi tên cột mà Ordering
> không vỡ (đã tái hiện: lối tắt JOIN vỡ với `42703`). Ranh giới sẵn sàng để tách Kho thành service.

## 📚 Đọc thêm

- ⭐ [Modular Monolith: A Primer — Kamil Grzybek](https://www.kamilgrzybek.com/blog/posts/modular-monolith-primer) — monolith = một
  đơn vị deploy; module phải độc lập, theo nghiệp vụ, đóng gói, có contract.
- ⭐ [Modular Monolith: Integration Styles — Kamil Grzybek](https://www.kamilgrzybek.com/blog/posts/modular-monolith-integration-styles)
  — File Transfer, Shared Database Data, Direct Call, Messaging, so theo coupling, độ phức tạp, độ tươi dữ liệu.
- ⭐ [kgrzybek/modular-monolith-with-ddd](https://github.com/kgrzybek/modular-monolith-with-ddd) — ví dụ đầy đủ nhất: mỗi module
  một schema, chỉ messaging, outbox/inbox, NetArchTest.
- [What Is a Modular Monolith? — Milan Jovanović](https://www.milanjovanovic.tech/blog/what-is-a-modular-monolith) — bài ngắn: module
  gọi nhau in-memory qua public API, không dùng bảng của nhau, hai module "nói nhiều" thì có thể nên gộp.
- [Monolith First — Martin Fowler](https://martinfowler.com/bliki/MonolithFirst.html) — vì sao nên bắt đầu bằng monolith (YAGNI,
  ranh giới), và vì sao monolith đó phải modular cả ở dữ liệu.
- [Custom Migrations History Table — EF Core](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/history-table) —
  `MigrationsHistoryTable(name, schema)`; đổi sau khi đã migrate thì phải tự chuyển bảng cũ.
- [Entity Types — EF Core (Table schema, Excluding from migrations)](https://learn.microsoft.com/en-us/ef/core/modeling/entity-types)
  — `HasDefaultSchema`, `ToTable(name, schema)`, `ExcludeFromMigrations`.

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| `relation "Orders" does not exist` | SQL thô viết `"Orders"` không có schema | Viết `ordering."Orders"`. Bảng đã chuyển schema |
| `InitialCreate` chạy lại và báo bảng đã tồn tại | Đổi bảng lịch sử migration của một module đã có dữ liệu | Giữ chỗ cũ, hoặc tự chuyển bảng `__EFMigrationsHistory` trước |
| `PendingModelChangesWarning` khi migrate | Đổi model mà chưa thêm migration, hoặc map bảng của module khác | Thêm migration; **không** map bảng của module khác (💥 1) |
| `Unable to resolve … IInventoryModule` | Bootstrapper/test quên `AddInventoryModule()` | Ráp đủ module như Bootstrapper |
| Inventory sửa xong, Ordering vỡ lúc chạy | Ordering đọc bảng của Inventory | Chỉ đi qua contract (💥 2) |
| Contract kéo theo `Money`, `Sku` của SharedKernel | Muốn "tái dùng cho nhanh" | Contract dùng kiểu nguyên thuỷ; bên nhận tự dịch (ACL) |
| Một handler commit cả dữ liệu của Ordering lẫn Inventory | Dùng chung một `IUnitOfWork` | Mỗi module một UoW; module kia phản ứng qua event |
| Reserve "một nửa" đơn | Reserve từng dòng, gặp dòng thiếu thì dừng | Kiểm tra mọi dòng (`CanReserve`) trước rồi mới reserve |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md): 30 câu (tiếng Anh), đạt **≥ 25/30**.
