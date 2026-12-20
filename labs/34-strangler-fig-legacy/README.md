# Lab 34 — Strangler Fig: "Refactor app CRUD cũ (Lab 00) mà không dừng bán hàng"

> Module 5 · ~4–5 giờ · Yêu cầu: Lab 00 (app legacy + characterization tests), Lab 04/30 (Anti-Corruption Layer), Lab 27
> (module Inventory), Lab 32–33 (Inventory event-sourced) · Docker chỉ cần cho test PostgreSQL · Jira: `TECH-210`

## 🎫 Ticket

> **SF-3401** · Người báo: **chị Minh (Tech Lead)** · Ưu tiên: **High**
>
> "App bán hàng cũ (`ShopFlow.Legacy`, Lab 00) vẫn đang chạy production: app mobile, màn hình kho và connector marketplace
> đều gọi `/api/products`, `/api/orders`, `/api/import/...`. Bug SF-1001 (bán quá tồn kho qua **hai cửa**) vẫn còn đó. Hệ
> thống mới (modular monolith Lab 27–33) đã có Inventory event-sourced, không bao giờ bán quá.
>
> Đề xuất 'viết lại toàn bộ rồi chuyển một lần' bị từ chối: lần trước làm vậy mất 9 tháng, ngày chuyển thì mất 3 tính năng
> không ai nhớ là có. Lần này:
> 1. Đặt một **facade** trước app cũ. Client không đổi URL, không biết gì.
> 2. Chuyển **từng capability một** sang code mới. Bắt đầu bằng **tồn kho**, vì đó là nơi bug đắt nhất.
> 3. Mọi hành vi khác phải **y hệt** như cũ, kể cả bug mà ta chưa sửa. Khác biệt nào cũng phải là **có chủ ý** và được ghi lại.
> 4. App cũ vẫn chạy, vẫn giữ đơn hàng. Ngày nào tắt được nó thì tắt, không phải hôm nay."
>
> Bình luận của chị Hoa (Kho): "Tôi chỉ cần một điều: số tồn trên màn hình là số thật, và không cửa nào bán được cái đã hết."

**Bạn sẽ học:**
- **Strangler Fig**: facade chặn request, định tuyến từng phần sang hệ thống mới; hệ thống cũ "chết dần" chứ không bị thay một lần.
- Tìm **seam** (đường nối): ở đây là **HTTP contract** của app cũ, cộng một thay đổi nhỏ nhất trong app cũ để test được.
- **Characterization tests** (Lab 00) thành **bảng so sánh hành vi**: chạy cùng kịch bản qua app cũ và qua facade, so từng request.
- **Branch by abstraction** ở mức HTTP: một **công tắc** cho mỗi capability (`Strangler:Stock = Legacy | New`).
- **YARP direct forwarding** (`IHttpForwarder`) cho phần chưa chuyển; **response composition** cho phần chuyển một nửa.
- **Đồng bộ dữ liệu tạm thời**: initial load lúc cutover, đồng bộ khi huỷ đơn cũ, **reconciliation** để phát hiện lệch.
- **ACL** giữa legacy và model mới: int product id ↔ SKU, int order id ↔ Guid hold, JSON cũ ↔ lệnh của Inventory.

## 🔍 Vì sao vấn đề này xảy ra

### Big-bang rewrite thất bại vì hệ thống cũ chính là spec

Khi một hệ thống đã chạy production lâu năm, **nó trở thành spec của chính nó** (Feathers). Không ai còn nhớ đơn marketplace
không tính phí ship, SKU lạ bị bỏ qua lặng lẽ, hay `/api/products` trả về `weightKg` cho màn hình kho. Viết lại từ đầu nghĩa là
**đoán lại** toàn bộ những điều đó. Ngày chuyển đổi là ngày phát hiện ra mình đoán sai. Và vì chuyển một lần, quay lại cũng rất khó.

### Hệ thống mới có thể đúng hơn, nhưng "đúng hơn" phải là quyết định có chủ ý

Facade chạy hệ thống mới sẽ **khác** hệ thống cũ ở vài chỗ: đó là lý do ta làm (SF-1001). Vấn đề là phân biệt khác biệt **có chủ
ý** (sửa bug bán quá) với khác biệt **vô tình** (quên một field). Không có danh sách so sánh, cả hai trông giống nhau cho tới khi
khách hàng gọi điện.

### Một fact, hai nơi lưu: tạm thời nhưng không tránh được

Trong lúc chuyển, tồn kho tồn tại ở **hai** chỗ: cột `Products.Stock` của app cũ (vẫn bị app cũ cập nhật mỗi khi đặt/huỷ đơn) và
stream event của Inventory. Phải chọn rõ **ai là nguồn sự thật** từ lúc cutover, và có cách **phát hiện** khi hai bên lệch nhau.
Đây là "transitional architecture": code tạm, sinh ra để chết cùng app cũ.

### Đọc và ghi của cùng một dữ liệu phải chuyển cùng nhau

Chuyển `GET /api/products` sang Inventory mà để `POST /api/orders` vẫn trừ kho trong app cũ = màn hình hiển thị một con số mà
không ai trừ (💥 2). Đơn vị chuyển là **capability** (đọc + ghi của một dữ liệu), không phải từng endpoint.

## 🛠️ Giải quyết

```
   client cũ (mobile, kho, marketplace)  — URL không đổi —
                │
                ▼
   ┌──────────────────── ShopFlow.Bootstrapper (host mới) ───────────────────────┐
   │  /api/v1/...            → các module mới (như Lab 33)                       │
   │  Strangler facade (legacy contract):                                        │
   │    Stock = New:  GET  /api/products               ┐                         │
   │                  POST /api/orders                 │ LegacyStockGate (ACL)   │──► Inventory (HoldStock, ReleaseHold,
   │                  POST /api/orders/{id}/cancel     │  + gọi app cũ qua HTTP  │    ReceiveStock, AdjustStock)
   │                  POST /api/import/marketplace-…   ┘                         │
   │    còn lại:       /api/orders/{**}, /api/admin/{**}, /api/import/{**}       │──► YARP IHttpForwarder ──► ShopFlow.Legacy
   │  POST /api/strangler/stock/sync  (initial load / reconciliation)            │       (SQLite, giữ đơn hàng)
   └─────────────────────────────────────────────────────────────────────────────┘
```

### Bước 1: Đưa app cũ vào solution, đổi **một** dòng (seam)

`src/Legacy/ShopFlow.Legacy` là app của Lab 00, giữ nguyên. Thay đổi duy nhất: một marker `LegacyEntryPoint` để test khởi động
được cả hai app trong cùng một test project. Từ .NET 10, `Program` sinh từ top-level statements của web app là `public`, nên hai
app có hai `Program` trùng tên. Test project tham chiếu app cũ qua **extern alias** (`Aliases="legacy"`). Characterization tests
của Lab 00 (`tests/ShopFlow.Legacy.Tests`) chạy lại y nguyên: chúng là lưới an toàn.

Kiến trúc: `The_new_code_never_references_the_legacy_app`. Code mới chỉ nói chuyện với app cũ qua **HTTP**. Tham chiếu project cũ
"để dùng lại entity/DbContext cho nhanh" sẽ hàn chết hai bên, và app cũ không bao giờ tắt được.

### Bước 2: Facade + YARP: bước 0 là không đổi gì cả

`Strangler/StranglerEndpoints.cs`:

```csharp
services.AddHttpForwarder();
services.AddHttpClient<LegacyApi>(LegacyApi.ClientName, http => http.BaseAddress = legacyBase)
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        UseCookies = false, AllowAutoRedirect = false,
        AutomaticDecompression = DecompressionMethods.None, UseProxy = false,
    });
...
foreach (var pattern in forwarded)   // "/api/orders/{**rest}", "/api/import/{**rest}", "/api/admin/{**rest}" (+ 2 khi Stock = Legacy)
    app.Map(pattern, ForwardToLegacyAsync);

static async Task ForwardToLegacyAsync(HttpContext context, IHttpForwarder forwarder, IHttpMessageHandlerFactory handlers, ...)
{
    using var invoker = new HttpMessageInvoker(handlers.CreateHandler(LegacyApi.ClientName), disposeHandler: false);
    await forwarder.SendAsync(context, legacyBase, invoker, ForwarderRequestConfig.Empty, HttpTransformer.Default);
}
```

- `IHttpForwarder` chỉ **chuyển tiếp**: không routing, không load balancing, không retry. Routing là endpoint của ASP.NET Core.
- `HttpMessageInvoker`, không phải `HttpClient` (HttpClient buffer response). Handler lấy từ `IHttpMessageHandlerFactory` theo
  tên `"legacy"`, nên test thay bằng handler của `TestServer` mà không đổi code facade.
- `UseCookies = false`: proxy không được trộn cookie của người dùng này sang người khác. App cũ sập thì YARP trả **502**.
- Không cấu hình `Strangler:LegacyBaseAddress` thì không có facade (môi trường test cũ, production chưa cutover).

**Bước 0** (`Stock = Legacy`): mọi URL cũ được forward. Test `Step_0_a_facade_that_owns_nothing_changes_nothing_not_even_the_bugs`
chứng minh facade **trong suốt**, kể cả bug bán quá vẫn còn. Đặt facade là một deploy riêng, rủi ro gần bằng 0.

### Bước 3: Capability tồn kho: ACL `LegacyStockGate`

Một **công tắc** `Strangler:Stock = New` (branch by abstraction ở mức HTTP) bật 4 route chặn:

| Route cũ | Facade làm gì |
|---|---|
| `GET /api/products` | **Response composition**: lấy danh sách của app cũ, **chỉ thay** `stock` bằng `Available` của Inventory. Mọi field khác (`name`, `price`, `weightKg`, `isActive`) đi qua nguyên vẹn. |
| `POST /api/orders` | Map `productId → SKU` (danh sách sản phẩm của app cũ) → `FindShortagesAsync` → thiếu: **409** (app cũ không thấy request) → đủ: forward → đọc `id` mới → `HoldStockCommand(LegacyIds.Order(id))`. Hold bị từ chối (thua race) → **huỷ lại** đơn trong app cũ (compensation) + 409. |
| `POST /api/import/marketplace-orders` | **Cùng luật**. Forward **từng** đơn marketplace một (để biết id nào của đơn nào). SKU lạ vẫn để app cũ bỏ qua (hành vi cũ). Đơn thiếu hàng bị bỏ, `externalId` nằm trong header `X-Stock-Refused`. |
| `POST /api/orders/{id}/cancel` | Đọc đơn → forward → nếu chưa từng `Canceled`: `ReleaseHoldCommand` → trả về **0** (đơn từ **trước** cutover, không có hold) → `ReceiveStockCommand` từng dòng. |

Chi tiết ACL:
- **Id**: `LegacyIds.Order(42)` = `1e9ac000-0000-4000-8000-000000000042`. Guid **tất định** từ id cũ: không cần bảng mapping để
  đồng bộ, retry và cancel luôn tìm đúng hold.
- **JSON thô** (`JsonObject`/`JsonArray`) thay vì DTO: facade chuyển tiếp **mọi** field nó không sở hữu, kể cả field không ai nhớ.
  DTO có kiểu sẽ lặng lẽ làm rơi chúng (💥 1).
- Cái gì facade không hiểu (đơn rỗng, product id lạ) thì **forward nguyên**: câu trả lời của app cũ (400, 500) vẫn là câu trả lời.
  Facade đổi **một** hành vi, không đổi cách xử lý lỗi.
- "Check rồi mới ghi" không phải lock: hai request cùng lấy chiếc iPhone cuối có thể cùng qua check. Hold sau khi app cũ lưu là
  quyết định thật. Thua thì **compensate** (huỷ đơn cũ vừa tạo), giống saga Lab 31.

Inventory thêm hai use case đồng bộ (`Holds.cs`):
- `HoldStockCommand(OrderId, Lines)`: giữ hàng **không hết hạn** (`holdUntil: null`), tất cả các dòng hoặc không gì cả, gọi lại
  cùng order thì không đổi gì.
- `ReleaseHoldCommand(OrderId, Skus, Reason)`: trả lại, và **trả lời bao nhiêu** đơn vị đã về (0 = đơn không giữ gì).

Vì sao không dùng message `ReserveStock` của Lab 31? Client cũ chờ **câu trả lời ngay** trong cùng request HTTP, và đơn cũ không
có bước thanh toán để xác nhận hold.

### Bước 4: Đồng bộ dữ liệu tạm thời: `LegacyStockSync`

`POST /api/strangler/stock/sync?dryRun=true|false`:

```json
[
  { "sku": "IP16-128", "legacyStock": 1,   "availableBefore": 50, "availableAfter": 50, "action": "adjust -49" },
  { "sku": "APP-PRO2", "legacyStock": 10,  "availableBefore": 500, "availableAfter": 500, "action": "adjust -490" },
  { "sku": "CBL-USBC", "legacyStock": 100, "availableBefore": 0,  "availableAfter": 0,  "action": "receive 100" }
]
```

- **Initial load** (lúc cutover, `dryRun=false`): Inventory được đưa về số của app cũ. SKU chưa có thì `ReceiveStock`, có rồi thì
  `AdjustStock(Stocktake)`. Tồn âm của app cũ (đã bán quá) tính là 0. Mỗi bước tối đa ±999 (luật Lab 32).
- **Reconciliation** (sau cutover, `dryRun=true`): app cũ vẫn tự cập nhật cột `Stock` mỗi khi facade forward một đơn hoặc một lần
  huỷ, nên hai con số **phải bằng nhau**. Lệch = có một đường đi **vòng qua facade**: script SQL, endpoint bị quên, hoặc bug cũ.
  Test `After_a_day_of_trading_both_stores_agree_until_a_legacy_bug_makes_them_drift`: mọi thứ khớp, cho tới khi một đơn bị huỷ
  **hai lần**. App cũ cộng kho hai lần (bug Lab 00), facade thì không. Báo cáo chỉ ra `CBL-USBC: adjust +7`. Đó là **chỗ cần
  xem**, không phải lệnh cần chạy: sau cutover, **Inventory là sự thật**.
- Đơn đặt **trước** cutover bị huỷ sau cutover: số đã bị trừ trong initial load, nên huỷ phải **nhận lại** hàng (bước 3).

Tất cả đây là code tạm (scaffolding). Nó sẽ bị xoá cùng app cũ.

### Bước 5: Bảng so sánh hành vi

`BehaviourComparisonTests`: **16 kịch bản** (lấy từ characterization tests và `docs/legacy-rule-inventory.md` của Lab 00). Mỗi
kịch bản chạy hai lần trên dữ liệu mới: thẳng vào app cũ, và qua facade sau cutover. Kết quả là transcript (method, path, status,
body JSON bỏ `createdAt`/`traceId`; lỗi 5xx chỉ so status).

| Kịch bản | Kết quả |
|---|---|
| danh sách sản phẩm; 1 cáp (ship 30 000, trừ kho); miễn ship từ 3 món | **giống** |
| bug 2 coupon giảm cả ship; bug 2b đổi địa chỉ mất coupon; bug 3 đơn huỷ vẫn giao | **giống** (chưa thuộc slice này) |
| thanh toán rồi giao; huỷ thì trả kho; đơn rỗng 400; đơn lạ 404; sản phẩm lạ 5xx | **giống** |
| marketplace: SKU lạ bị bỏ qua; không phí ship, `source = Marketplace` | **giống** |
| bug 1: web bán quá | **khác có chủ ý**: 409, tồn vẫn 1 |
| bug 1b: marketplace bán quá | **khác có chủ ý**: `[]`, tồn vẫn 1 |
| huỷ hai lần cộng kho hai lần | **khác có chủ ý**: chỉ trả một lần |

`IntendedDifferences` ghi lý do của từng khác biệt. Mọi khác biệt **không** có trong danh sách làm test đỏ.

### Bước 6: Test

| Test | Kiểm tra gì |
|---|---|
| `ShopFlow.Legacy.Tests` (6) | characterization tests Lab 00, y nguyên, trên app cũ |
| `BehaviourComparisonTests` (21) | 13 kịch bản giống + 3 khác có chủ ý (mỗi cái một test) + bước 0 trong suốt (3) + app cũ thật sự được gọi + danh sách khác biệt hợp lệ |
| `StranglerFacadeTests` (7) | dry run thấy khoảng lệch, sync đóng nó lại; hold trong Inventory, đơn thứ hai 409 trước khi tới app cũ; hai cửa một luật; huỷ đơn sau/trước cutover; reconciliation; compensation khi thua race (check giả "luôn đủ hàng") |
| `HoldTests` (4) | hold không hết hạn, tất cả hoặc không, gọi lại không đổi gì, release trả lời số đơn vị |
| Kiến trúc (+1) | code mới không tham chiếu app cũ |

### `start/`: bạn làm gì

`start/` = `solution/` với 4 method của `LegacyStockGate` chỉ **forward** (`// TODO Lab 34`). Build xanh, **8** test nhanh đỏ.

1. `ListProductsAsync`: response composition, `stock` từ Inventory.
2. `PlaceOrderAsync`: map dòng → check → forward → hold hoặc compensate.
3. `ImportMarketplaceOrdersAsync`: cùng luật, từng đơn một, header `X-Stock-Refused`.
4. `CancelOrderAsync`: release, hoặc receive cho đơn trước cutover; bỏ qua đơn đã huỷ.

## ⚖️ So sánh phương án

### Strangler Fig hay big-bang rewrite?

| | Big-bang rewrite | Strangler Fig |
|---|---|---|
| Giá trị đến khi nào | Ngày chuyển (thường trễ) | Từng capability, sớm |
| Rủi ro ngày chuyển | Tất cả cùng lúc, khó quay lại | Một công tắc, tắt là quay lại |
| Chi phí thêm | Ít code tạm | Facade, ACL, sync, so sánh (code tạm) |
| Phát hiện tính năng bị quên | Sau khi chuyển, từ khách hàng | Trước khi chuyển, từ bảng so sánh |
| Hợp khi | Hệ thống nhỏ, đơn giản, phải bỏ gấp | Hệ thống lớn, đang chạy, không được dừng |

Azure cũng nói Strangler Fig **không** hợp khi không chặn được request, hệ thống nhỏ dễ thay, hoặc phải tắt bản cũ rất nhanh.

### Facade ở đâu: YARP trong host mới, gateway riêng, hay sửa app cũ?

| Cách | Ưu | Nhược |
|---|---|---|
| **Facade trong host mới** (lab này) | Một deploy; route chặn dùng thẳng module mới; test trong một process | Host mới chịu tải của cả app cũ; facade phải bền (single point of failure) |
| Gateway riêng (YARP config-based, API gateway) | Tách biệt, scale riêng, đổi route bằng config | Thêm một hop, một hệ thống để vận hành; route chặn vẫn cần code ACL ở đâu đó |
| Sửa app cũ gọi code mới (branch by abstraction **bên trong** legacy) | Không thêm hop | Phải sửa code cũ (rủi ro, cần build/deploy app cũ); nhiều app cũ không sửa nổi |

### Đơn vị chuyển: endpoint, capability hay dữ liệu?

Chuyển theo **endpoint** dễ chia nhỏ nhưng dễ tách đọc khỏi ghi (💥 2). Chuyển theo **capability** (tồn kho: đọc + mọi cửa ghi)
đúng ranh giới dữ liệu, gần với Bounded Context. Ta để **đơn hàng** ở lại app cũ: đơn hàng, giá, coupon, địa chỉ là slice tiếp theo,
kèm sửa bug 2/2b. Back office (bug 3) là slice sau đó.

### Đồng bộ dữ liệu: initial load + reconciliation, dual-write, hay CDC?

| Cách | Khi nào |
|---|---|
| **Initial load + reconciliation** (lab này) | Một nguồn sự thật rõ ràng sau cutover; lệch thì báo, người quyết định |
| Dual-write (facade ghi cả hai) | Đơn giản nhưng không atomic: một bên lỗi là lệch (đúng vấn đề outbox Lab 28 giải quyết) |
| CDC (change data capture) từ DB cũ | Khi có đường ghi không đi qua facade (job, SQL), cần đồng bộ liên tục; thêm hạ tầng (Debezium…) |

### Id: bảng mapping hay id tất định?

`LegacyIds.Order(int)` tất định: không bảng, không đồng bộ, idempotent. Bảng mapping cần khi hệ thống mới **tạo** thực thể mà
hệ thống cũ cũng phải biết (ví dụ khi đơn hàng chuyển sang Ordering, id cũ của client phải trỏ tới Guid mới). Lúc đó bảng
mapping là một phần của ACL.

## 💥 Break & Fix

Cả ba kịch bản đã chạy thật trên bản copy của `solution/` (project `ShopFlow.Api.Tests`, 60 test nhanh).

**Kịch bản 1 (từ SPEC): big-bang rewrite → tính năng bị sót.** Viết lại `ListProductsAsync` "từ đầu" trên module mới (một danh
sách SKU + `stock` từ Inventory, không lấy danh sách của app cũ):

```
total: 60, failed: 6
BehaviourComparisonTests.Through_the_facade_…(scenario: "the product list")
BehaviourComparisonTests.Through_the_facade_…(scenario: "one cable: standard shipping, stock taken")
BehaviourComparisonTests.Through_the_facade_…(scenario: "a cancel gives the stock back")
BehaviourComparisonTests.Through_the_facade_…(scenario: "a marketplace order: no shipping fee, source Marketplace")
BehaviourComparisonTests.Intended_bug_1_the_web_shop_no_longer_oversells
BehaviourComparisonTests.Intended_a_second_cancel_gives_nothing_back
```

Bản viết lại "chỉ là danh sách sản phẩm" đã làm mất `name`, `price`, `weightKg` (màn hình kho dùng để tính cước), `isActive`.
Code mới đúng về tồn kho, nhưng **sai về mọi thứ khác**. Không có bảng so sánh, ta chỉ biết điều đó khi màn hình kho trắng trơn.
Bài học: **giữ mọi thứ mình không sở hữu**, chỉ thay phần mình đã chuyển (response composition).

**Kịch bản 2: chuyển đọc mà không chuyển ghi.** Chỉ chặn `GET /api/products`, còn `POST /api/orders`, cancel và import vẫn forward:

```
total: 60, failed: 9
StranglerFacadeTests.A_web_order_holds_its_units_in_Inventory_and_the_next_one_is_refused_…
StranglerFacadeTests.Both_doors_obey_the_same_stock_rule
StranglerFacadeTests.Cancelling_an_order_placed_before_the_cutover_brings_its_units_back_as_a_receipt
StranglerFacadeTests.After_a_day_of_trading_both_stores_agree_until_a_legacy_bug_makes_them_drift
StranglerFacadeTests.An_order_that_loses_the_race_for_the_last_unit_is_cancelled_again_in_the_legacy_app
BehaviourComparisonTests.Through_the_facade_…(scenario: "one cable: standard shipping, stock taken")
BehaviourComparisonTests.Through_the_facade_…(scenario: "a marketplace order: no shipping fee, source Marketplace")
BehaviourComparisonTests.Intended_bug_1_the_web_shop_no_longer_oversells
BehaviourComparisonTests.Intended_bug_1b_the_marketplace_import_no_longer_oversells
```

Màn hình đọc Inventory, nhưng app cũ mới là nơi trừ kho. Bán một cáp: app cũ còn 99, màn hình vẫn ghi 100. Bug bán quá vẫn còn
nguyên ở cả hai cửa. Một dữ liệu có **hai sự thật**. Đọc và ghi của một capability phải đổi chủ **cùng lúc**.

**Kịch bản 3: quên một quirk của app cũ.** Bỏ dòng kiểm tra "đơn đã `Canceled` thì không trả kho nữa" trong `CancelOrderAsync`:

```
total: 60, failed: 2
StranglerFacadeTests.After_a_day_of_trading_both_stores_agree_until_a_legacy_bug_makes_them_drift
BehaviourComparisonTests.Intended_a_second_cancel_gives_nothing_back
```

Huỷ lần hai: Inventory thấy hold đã trả (0 đơn vị), tưởng là đơn từ trước cutover, và **nhận lại** hàng thêm lần nữa. Code mới vừa
**sao chép** bug cũ qua một con đường khác. Logic đồng bộ tạm phải biết rõ hành vi của app cũ. Reconciliation và bảng so sánh là
nơi phát hiện ra.

## 🔭 Quan sát

1. Bật hạ tầng của host mới: `docker compose up -d postgres rabbitmq`.
2. Chạy app cũ (cổng 5080, SQLite `shopflow-legacy.db` trong thư mục chạy):

   ```powershell
   dotnet run --project labs/34-strangler-fig-legacy/solution/src/Legacy/ShopFlow.Legacy
   ```

3. Ở terminal khác, chạy host mới (cổng 5090; `appsettings.Development.json` có `Strangler: { LegacyBaseAddress: http://localhost:5080, Stock: New }`):

   ```powershell
   dotnet run --project labs/34-strangler-fig-legacy/solution/src/ShopFlow.Bootstrapper
   ```

4. Dry run rồi cutover:

   ```powershell
   Invoke-RestMethod -Method Post -Uri "http://localhost:5090/api/strangler/stock/sync?dryRun=true"
   ```

   ```powershell
   Invoke-RestMethod -Method Post -Uri "http://localhost:5090/api/strangler/stock/sync?dryRun=false"
   ```

5. Đặt 3 iPhone **qua facade** (409), rồi **thẳng vào app cũ** (201, tồn âm). Đây là con đường vòng qua facade:

   ```powershell
   $order = '{"customerEmail":"a@example.com","shippingAddress":"HCMC","items":[{"productId":1,"quantity":3}]}'
   Invoke-WebRequest -Method Post -Uri http://localhost:5090/api/orders -ContentType application/json -Body $order -SkipHttpErrorCheck | Select-Object StatusCode, Content
   Invoke-WebRequest -Method Post -Uri http://localhost:5080/api/orders -ContentType application/json -Body $order | Select-Object StatusCode
   ```

   (`-SkipHttpErrorCheck` cần PowerShell 7; với Windows PowerShell 5.1, bọc lệnh trong `try { … } catch { $_.Exception.Response.StatusCode }`.)
6. Chạy lại dry run: `IP16-128` lệch (`legacyStock` 0, vì âm tính là 0, còn Inventory vẫn 1). Reconciliation tìm ra đơn đi
   vòng. Đổi `Stock` thành `Legacy`, khởi động lại host mới: mọi thứ như Lab 00 (công tắc quay lại).
7. So `GET http://localhost:5080/api/products` và `GET http://localhost:5090/api/products`: cùng field, chỉ `stock` có thể khác.

## ✅ Kiểm chứng

```powershell
dotnet test --solution labs/34-strangler-fig-legacy/solution/ShopFlow.slnx -- --filter-not-trait "Category=Integration" --ignore-exit-code 8
```

```powershell
dotnet test --solution labs/34-strangler-fig-legacy/solution/ShopFlow.slnx
```

- Không Docker: **687/687** xanh.
- Có Docker (PostgreSQL + RabbitMQ qua Testcontainers): **739/739** xanh.
- `start/`: build xanh, **8** test nhanh đỏ (4 TODO).

## 🎤 Góc phỏng vấn

**1. Strangler Fig pattern là gì?**
Thay hệ thống cũ **dần dần**: đặt một facade (proxy) trước nó, chuyển từng phần chức năng sang hệ thống mới, facade định tuyến
request theo phần. Client không đổi. Khi không còn gì đi vào hệ thống cũ thì tắt nó (và thường bỏ luôn facade). Tên lấy từ cây
sung bóp cổ, mọc quanh cây chủ cho tới khi thay thế nó.

**2. Vì sao không viết lại toàn bộ?**
Hệ thống đang chạy là spec thật. Viết lại phải đoán lại mọi hành vi, kể cả hành vi không ai ghi. Giá trị chỉ đến vào ngày chuyển,
rủi ro dồn hết vào ngày đó, và quay lại rất khó. Strangler đem giá trị sớm, rủi ro nhỏ từng bước, đổi lại là chi phí code tạm.

**3. Seam là gì? Seam của lab này là gì?**
Chỗ có thể thay hành vi mà không sửa code xung quanh (Feathers). Ở đây: **HTTP contract** của app cũ. Facade chen vào giữa client
và app cũ, không cần sửa logic cũ. Thay đổi duy nhất trong app cũ là một marker để test khởi động được nó.

**4. Characterization test khác unit test thông thường thế nào?**
Nó ghi lại hệ thống **đang làm gì**, kể cả bug, chứ không phải nó **nên** làm gì. Dùng làm lưới an toàn khi refactor. Khi sửa bug
có chủ ý, test được viết lại theo luật đúng. Lab này biến chúng thành bảng so sánh hành vi giữa cũ và mới.

**5. Branch by abstraction là gì? Khác feature branch thế nào?**
Đặt một lớp trừu tượng trước phần cần thay, chuyển client sang gọi qua nó, viết bản mới sau cùng abstraction, chuyển dần, rồi xoá bản
cũ. Mọi thứ nằm trên trunk, luôn build và release được. Feature branch thì để thay đổi lớn sống riêng rồi merge một lần. Ở đây
abstraction là route HTTP + công tắc `Strangler:Stock`.

**6. Làm sao biết hệ thống mới không làm mất tính năng?**
Chạy cùng kịch bản trên cả hai (parallel run / shadow traffic), so sánh output. Mọi khác biệt phải nằm trong danh sách khác biệt
có chủ ý. Kịch bản lấy từ characterization tests, log production, và rule inventory.

**7. Trong lúc chuyển, dữ liệu ở hai nơi thì xử lý thế nào?**
Chọn rõ nguồn sự thật cho từng dữ liệu, tại thời điểm cutover. Initial load sang bên mới, đồng bộ tạm cho các đường còn đi qua bên
cũ (huỷ đơn cũ), và reconciliation để phát hiện lệch. CDC khi có đường ghi không đi qua facade. Tránh dual-write không atomic.

**8. ACL đóng vai trò gì trong Strangler?**
Dịch giữa model cũ và mới: id (int ↔ Guid/SKU), hình dạng JSON, khái niệm (đơn "New" ↔ hold không hết hạn). Không có ACL, model
mới bị kéo theo hình dạng của model cũ, và cái mới sẽ lại thành "big ball of mud".

**9. Facade có rủi ro gì?**
Single point of failure và nút cổ chai: mọi request đi qua nó. Facade phải theo kịp tiến độ migration (route mới, route bỏ). Nó
cũng có xu hướng sống mãi. Phải có kế hoạch bỏ nó, hoặc giữ có chủ ý như adapter cho client cũ.

**10. Khi nào KHÔNG dùng Strangler Fig?**
Không chặn được request của hệ thống cũ; hệ thống nhỏ, thay một lần dễ hơn; phải tắt bản cũ ngay; hoặc không có điểm tích hợp
nào để chen vào.

**11. Đơn vị chuyển nên là gì?**
Một capability, tức đọc và ghi của cùng một dữ liệu, gần với một Bounded Context. Chuyển đọc mà để ghi lại bên cũ là tạo ra hai
sự thật (💥 2).

## 📚 Đọc thêm

- ⭐ [Strangler Fig — Martin Fowler](https://martinfowler.com/bliki/StranglerFigApplication.html) (2024) — thay thế like-for-like
  thường thất bại; bắt đầu bằng phần nhỏ xây bên trên nhưng tách khỏi code cũ; cần **seam**; transitional architecture là code tạm,
  đáng chi phí; bốn hoạt động (outcome, chia nhỏ, giao từng phần, đổi tổ chức theo Conway).
- ⭐ [Strangler Fig pattern — Azure](https://learn.microsoft.com/en-us/azure/architecture/patterns/strangler-fig) — façade
  chặn và định tuyến; 4 giai đoạn (đặt façade → chuyển dần → tắt hệ thống cũ → bỏ façade); dùng ACL; façade không được thành
  single point of failure; khi nào không dùng; tách database bằng ETL + CDC, kiểm tra nhất quán trước cutover.
- [Branch By Abstraction — Martin Fowler](https://martinfowler.com/bliki/BranchByAbstraction.html) — 4 bước (abstraction →
  client qua abstraction → supplier mới → xoá supplier cũ); luôn build và release được; feature flag để so sánh hai bản.
- [YARP Direct Forwarding — Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/servers/yarp/direct-forwarding)
  — `IHttpForwarder`, `AddHttpForwarder`, `MapForwarder`; không có routing/load balancing/retry; dùng `HttpMessageInvoker` (HttpClient
  buffer response); transformer mặc định bỏ `Host` gốc, thêm `X-Forwarded-*`; lỗi → `ForwarderError`, 5xx.
- [Characterization Testing — Michael Feathers](https://michaelfeathers.silvrback.com/characterization-testing) (2016) — mô tả
  hành vi thật chứ không phải hành vi mong muốn; cách viết (expected giả → đọc giá trị thật → đặt tên); phần khó nhất là cắt
  dependency để chạy được trong test harness.

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| `Inventory_handles_a_command_delivered_twice_only_once` thỉnh thoảng đỏ khi chạy cả suite | `TrackActivity()` mặc định chờ 5s, chuỗi cascade chạy lâu hơn khi máy bận (nhiều container) | `TrackActivity(TimeSpan.FromSeconds(30))` (sửa 2026-12-20, giống Lab 35) |
| `CS0433: The type 'Program' exists in both …` | Test project tham chiếu cả hai web app (.NET 10: `Program` sinh ra là public) | `Aliases="legacy"` cho project cũ + `extern alias legacy;` |
| `AmbiguousMatchException` cho `/api/products` | Vừa forward (`Map`, mọi method) vừa chặn (`MapGet`) cùng template | Template đã chặn thì không forward; catch-all `{**rest}` tự thua route cụ thể |
| Facade trả 502 | App cũ không chạy / sai `LegacyBaseAddress` | Chạy app cũ cổng 5080; kiểm tra cấu hình `Strangler` |
| Cookie của người A xuất hiện ở người B | Handler proxy dùng `UseCookies = true` (mặc định của HttpClientHandler) | `SocketsHttpHandler { UseCookies = false }` |
| Response mất field sau khi qua facade | Đọc JSON cũ bằng DTO có kiểu rồi serialize lại (💥 1) | `JsonObject`/`JsonArray`, chỉ thay field mình sở hữu |
| Màn hình tồn kho không đổi sau khi đặt hàng | Chuyển đọc nhưng không chuyển ghi (💥 2) | Chuyển cả capability bằng một công tắc |
| Kho tăng hai lần khi huỷ | Không chặn đơn đã `Canceled` (💥 3) | Đọc trạng thái trước khi huỷ |
| Sync "sửa" Inventory theo số sai của app cũ | Chạy `dryRun=false` sau cutover | Sau cutover chỉ dry run; lệch → điều tra đường đi vòng |
| Test in-memory: exception thay vì 500 | `TestServer` ném exception chưa xử lý của app ra caller | So lỗi server theo nhóm `5xx` |
| Hai đơn cùng lấy chiếc cuối, một đơn "mồ côi" trong app cũ | Chỉ check, không hold sau khi lưu | Hold sau khi lưu; thua thì huỷ đơn cũ (compensation) |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md): 30 câu (tiếng Anh), đạt **≥ 25/30**.
