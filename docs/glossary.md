# Glossary — Thuật ngữ DDD & ngôn ngữ chung của ShopFlow

> Hai phần: (1) thuật ngữ **DDD** — bổ sung dần theo lab; (2) **Ubiquitous Language của ShopFlow** — xây ở Lab 01, mở rộng
> khi thêm bounded context. Thuật ngữ giữ tiếng Anh, giải thích tiếng Việt.

## 1. Thuật ngữ DDD

| Thuật ngữ | Nghĩa ngắn | Lab |
|---|---|---|
| Domain | Lĩnh vực nghiệp vụ mà phần mềm phục vụ (bán hàng online của ShopFlow) | 00 |
| Domain Model | Mô hình (khái niệm + luật) của domain, thể hiện bằng code | 00 |
| Anemic Domain Model | Model chỉ có dữ liệu (getter/setter), luật nằm ở service/controller — anti-pattern | 00 |
| Big Ball of Mud | Hệ thống không có cấu trúc rõ ràng, mọi thứ phụ thuộc lẫn nhau | 00 |
| Transaction Script | Mỗi use case là một thủ tục thao tác trên dữ liệu (Fowler, PoEAA) | 00 |
| Characterization Test | Test ghi lại hành vi hiện tại của code legacy, kể cả bug — lưới an toàn khi refactor | 00, 34 |
| Strategic / Tactical Design | Strategic: chia hệ thống (context, ngôn ngữ). Tactical: building block trong một context | 00 |
| Domain Expert | Người hiểu nghiệp vụ (PO, trưởng kho, kế toán…), cùng dev xây model | 01 |
| Ubiquitous Language | Ngôn ngữ chung, chặt chẽ giữa dev và domain expert, dùng ở mọi nơi kể cả code; đúng trong một context | 01 |
| Polyseme | Một từ nhiều nghĩa ở các phần khác nhau của business ("Product", "Customer") | 01, 03 |
| Event Storming | Workshop cộng tác (Brandolini) khám phá domain bằng sticky note quanh domain event | 02 |
| Domain Event | Việc đã xảy ra mà domain expert quan tâm, thì quá khứ (*Order placed*) | 02, 12 |
| Command | Yêu cầu làm gì đó, có thể bị từ chối (*Place order*) | 02, 14 |
| Policy (Event Storming) | Phản ứng tự động "hễ X xảy ra thì làm Y" — khác *Policy* của Lab 26 | 02 |
| Read Model | Thông tin người dùng cần nhìn để ra quyết định | 02, 17 |
| Hotspot | Mâu thuẫn / câu hỏi mở đánh dấu trong workshop | 02 |
| Pivotal Event | Vài event quan trọng nhất chia timeline thành giai đoạn | 02 |
| Subdomain | Một mảng nghiệp vụ (problem space): core / supporting / generic | 03 |
| Core Domain | Subdomain tạo khác biệt cạnh tranh — đầu tư nhiều nhất | 03 |
| Bounded Context | Ranh giới (solution space) trong đó một model và một ngôn ngữ nhất quán | 03 |
| Bounded Context Canvas | Mẫu một trang mô tả một context (DDD Crew) | 03 |
| Context Map | Sơ đồ các context và quan hệ tích hợp giữa chúng | 04 |
| Upstream / Downstream | Bên ảnh hưởng / bên bị ảnh hưởng trong một quan hệ | 04 |
| Partnership · Shared Kernel · Customer–Supplier · Conformist | Các pattern quan hệ giữa context (xem Lab 04) | 04 |
| Anticorruption Layer (ACL) | Lớp dịch ở phía downstream, cách ly model bên ngoài; gồm Facade + Adapter + Translator (Lab 30: SaoPay, VíXanh → `PaymentResult`) | 04, 30 |
| Open Host Service · Published Language | API chung của upstream · định dạng trao đổi có tài liệu, có version | 04 |
| Separate Ways | Không tích hợp, mỗi bên tự làm | 04 |
| Clean Architecture · Dependency Rule | Phụ thuộc chỉ hướng vào trong: Api → Infrastructure → Application → Domain | 05 |
| Port · Adapter · Composition Root | Interface ở trong (`IOrderRepository`, `IEmailSender`) · hiện thực ở ngoài · nơi duy nhất nối chúng (`Program.cs`) | 05 |
| Value Object | Không identity, bất biến, so sánh theo giá trị, tự validate (`Money`, `Sku`, `Email`) | 06 |
| Primitive Obsession | Dùng `decimal`/`string` cho khái niệm nghiệp vụ → nhầm VND/USD, email sai | 06 |
| Entity · Strongly-typed ID | Có identity + vòng đời, bằng nhau theo Id · `OrderId(Guid)` thay cho `Guid` trần | 07 |
| Aggregate · Aggregate Root · Invariant | Cụm object nhất quán, chỉ sửa qua root; luật luôn đúng sau mọi command | 08 |
| Consistency Boundary | Phạm vi một transaction: 1 transaction = 1 aggregate | 08, 09 |
| Eventual Consistency | Aggregate khác được cập nhật sau (qua domain event) | 09, 12 |
| Domain Service · Application Service | Nghiệp vụ không thuộc entity nào (`PricingService`) · điều phối use case, không chứa luật | 10 |
| Double Dispatch | Truyền domain service vào method của aggregate: `order.Place(pricing, …)` | 10, 26 |
| Factory · Reconstitution | Tạo aggregate hợp lệ ngay (`Cart.Checkout`) · dựng lại object đã tồn tại từ DB (`Customer.Reconstitute`) | 11 |
| Test Data Builder | `OrderBuilder.AnOrder().Paid().Build()` — tạo dữ liệu test qua method domain | 11, 20 |
| Raise · Dispatch (domain event) | Aggregate ghi lại event · application phát tới handler sau khi lưu | 12 |
| Integration Event | Event vượt ranh giới module/service (bus in-process ở Lab 27, broker từ Lab 29), là hợp đồng công khai có version; domain event chỉ ở trong module | 12, 27, 28 |
| Result pattern · Error code | Lỗi dự kiến trả về như giá trị (`Result`) với mã ổn định (`order.not_paid`) | 13 |
| CQS · CQRS | Method hoặc đổi trạng thái hoặc trả dữ liệu · tách hẳn mô hình ghi (command → aggregate) và mô hình đọc (query → DTO) | 14, 17 |
| Use case · Command/Query handler | Một hành động của người dùng = một class handler (`PlaceOrderHandler`) | 14 |
| Mediator · Dispatcher | Đối tượng trung gian chuyển command/query tới handler; ShopFlow tự viết `IDispatcher` (không MediatR) | 14 |
| Pipeline behavior | Lớp bọc quanh mọi handler (logging, validation, concurrency) — Decorator / Chain of Responsibility | 15, 25 |
| Input validation · Business rule | Kiểm định dạng request (FluentValidation, trước handler) · luật nghiệp vụ (trong aggregate) | 15 |
| Repository | Ảo giác "collection trong bộ nhớ" của aggregate root; port ở Domain, không có Save | 16 |
| Unit of Work | Gom mọi thay đổi trong một use case thành một transaction (`IUnitOfWork.SaveChangesAsync`) | 16 |
| Complex type · Owned type · JSON column | Cách EF Core map value object: cột phẳng · bảng/cột của chủ sở hữu · jsonb | 16 |
| Migration | Lịch sử thay đổi schema có version, áp cùng một cách ở dev, test, production | 16 |
| Read model · Projection | Dữ liệu dạng màn hình cần · `Select` chỉ các cột cần, không dựng aggregate | 17 |
| N+1 query · AsNoTracking | 1 query danh sách + N query chi tiết · đọc không theo dõi thay đổi | 17 |
| Offset / Keyset pagination | `Skip/Take` (dễ, chậm dần ở trang sâu) · "sau Id X" (ổn định, nhanh) | 17 |
| Lost update | Hai giao dịch đọc cùng bản, bản ghi sau đè bản trước | 18 |
| Optimistic / Pessimistic concurrency | Kiểm version khi ghi, xung đột → báo lỗi · khoá khi đọc | 18 |
| Concurrency token · `xmin` | Cột version EF đưa vào `WHERE` khi UPDATE · cột hệ thống của PostgreSQL dùng làm version | 18 |
| Presentation layer · Contract | Lớp dịch HTTP ⇄ use case · request/response công khai, có version, tách khỏi command | 19 |
| Problem Details (RFC 9457) | Định dạng lỗi chuẩn `application/problem+json`: type, title, status, detail + extension | 19 |
| Test pyramid | Nhiều unit test nhanh ở đáy, ít test integration/E2E ở đỉnh | 20 |
| Test double · Fake ở port | Thứ thay thế dependency thật · repository in-memory viết tay thay vì giả DB | 20 |
| Object Mother | Lớp trả về vài đối tượng mẫu có tên (`CustomerMother.Linh()`) | 20 |
| Testcontainers | Thư viện chạy DB thật trong container dùng-một-lần cho test | 16, 20 |
| Specification | Object đóng gói một luật "candidate có thoả không" (`IsSatisfiedBy`); dùng cho validation, selection (query), building to order (Evans & Fowler). Viết bằng `Expression` để EF dịch sang SQL | 23 |
| Composite (Specification) | Ghép luật nhỏ (lá) thành cây bằng nút And / Or / Not; client dùng lá và cây như nhau | 23 |
| Decorator | Object cùng interface bọc object khác, thêm việc trước/sau rồi luôn gọi tiếp (không chặn luồng như CoR). Ghép bằng Scrutor `Decorate` — lệnh cuối là lớp ngoài cùng | 25 |
| Cache-aside | Đọc cache; trượt thì đọc nguồn rồi nạp vào cache. Chỉ dùng cho reference data / read model, **không** cho aggregate sắp sửa | 25 |
| Transient fault · Idempotent | Lỗi tạm thời (503) có thể thử lại · thao tác gọi nhiều lần cho cùng kết quả. Timeout không rõ kết quả → chỉ retry khi có idempotency key | 25, 28 |
| Policy (domain) | Luật nghiệp vụ có tên trong UL, đóng gói thành object thay được cho nhau (Evans: *Strategy a.k.a. Policy*). Lab 26: `ICancellationPolicy` quyết định "người này có được huỷ đơn này không" | 26 |
| Double Dispatch | Hành vi phụ thuộc kiểu runtime của HAI object: `order.Cancel(policy)` → `policy.Allows(this)`; cách truyền domain service/policy vào method của aggregate | 10, 26 |
| Visitor | `element.Accept(visitor)` → `visitor.Visit(this)`: thêm thao tác cho một hierarchy đóng mà không sửa nó; thêm kiểu mới thì phải sửa mọi visitor | 26 |
| Chain of Responsibility | Chuỗi handler; mỗi handler làm phần của mình rồi TỰ quyết định chuyển tiếp hay dừng. Khác Pipeline (vòng lặp chạy mọi bước) và rules engine (luật là dữ liệu + priority) | 24 |
| State Pattern · State Machine | Mỗi trạng thái một class, đổi **hành vi** theo trạng thái (GoF) · mô hình trạng thái + trigger + luật chuyển (FSM). ShopFlow chọn **bảng transition** (`OrderLifecycle`), Stateless chỉ để so sánh | 21 |
| Transition · Trigger · Guard | Một dòng "từ trạng thái X, nhận trigger T, sang Y" · sự kiện gây chuyển (`RequestReturn`) · điều kiện phải đúng thì mới được chuyển (`PermitIf`) | 21 |
| Strategy | Họ thuật toán cùng interface, hoán đổi lúc chạy; client/factory chọn, context không biết loại cụ thể. Lab 22: `IShippingFeeStrategy` theo hãng ship, chọn qua keyed DI | 22 |
| Smart Enum · Enumeration class | Tập giá trị **đóng** là object có dữ liệu + hành vi (`MembershipTier.Gold.DiscountRate`), lưu bằng `Name`; thay `switch` trên `enum` | 22 |
| Modular Monolith | **Một** đơn vị deploy chia thành **module theo nghiệp vụ** (thường = một Bounded Context): mỗi module độc lập, đóng gói, có contract và dữ liệu riêng. Lab 27: Ordering, Inventory, Catalog + Bootstrapper | 27 |
| Module Contract (`*.Contracts`) | Thứ duy nhất module khác được reference: facade đồng bộ (`IInventoryModule`) + integration event; kiểu nguyên thuỷ, không reference project nào | 27 |
| Schema per module | Mỗi module một schema / `DbContext` / chuỗi migrations / unit of work; không FK, không transaction xuyên module | 27 |
| Integration Styles | Shared Database Data (coupling cao nhất) · Direct Call (facade, nhất quán mạnh) · Messaging (coupling thấp, eventually consistent) · File Transfer (Grzybek, theo EIP) | 27 |
| Bootstrapper | Host duy nhất của modular monolith: chỉ ráp module và map endpoint, không chứa nghiệp vụ | 27 |
| Dual-write problem | Một use case ghi vào hai hệ thống không chung transaction (DB + bus): lỗi giữa hai lần ghi → mất event (commit rồi publish) hoặc event ma (publish rồi commit) | 28 |
| Transactional Outbox · Relay | Ghi integration event vào bảng outbox **cùng transaction** với aggregate · tiến trình nền đọc bảng và publish, lỗi thì thử lại (polling publisher hoặc transaction log tailing) | 28, 29 |
| At-least-once · Exactly-once | Không mất nhưng có thể trùng (outbox) · "đúng một lần" thực tế = at-least-once + consumer idempotent | 28, 29 |
| Inbox · Idempotent Consumer | Bảng ghi `(EventId, Handler)` đã xử lý, commit cùng thay đổi của handler → nhận trùng chỉ xử lý một lần | 28, 29 |
| Ghost event | Event về một thay đổi đã bị rollback (publish trước commit) | 28, 29 |
| Message broker · Exchange · Queue · Binding | Hệ thống trung gian giữ message độc lập với bên gửi/nhận (RabbitMQ) · nơi publisher gửi tới, route theo loại (fanout/direct/topic/headers) · nơi message chờ consumer · luật nối exchange với queue | 29 |
| Fanout exchange | Bỏ qua routing key, copy message cho **mọi** queue bind vào (Lab 29: `ordering.events`) | 29 |
| Ack · Redelivery | Consumer báo broker đã xử lý xong · consumer chết trước khi ack → broker giao lại (nguồn của nhận trùng) | 29 |
| Dead-letter queue (DLQ) | Nơi chứa message lỗi mãi (hết retry) để người xem và replay; không mất, không retry vô hạn | 29 |
| Envelope | Message + metadata (id, kiểu, đích, số lần thử) mà Wolverine lưu và gửi; inbox Wolverine chống trùng theo envelope id | 29 |
| Retry policy · Cooldown | Luật thử lại theo loại exception · khoảng chờ giữa các lần thử | 29 |
| Tolerant reader | Consumer bỏ qua field lạ, chỉ đọc cái mình cần → producer thêm field không làm vỡ consumer | 29 |
| Translator (ACL) | Phần của ACL đổi khái niệm mô hình ngoài ↔ mô hình trong (`SaoPayTranslator`: `"00"` → `PaymentResult.Succeeded`, x100 → `Money`); hàm thuần, không chứa business rule | 30 |
| Gateway (Fowler) | Đối tượng bọc truy cập tới hệ thống ngoài, do phía client viết cho chính mình, nói ngôn ngữ của ta (`IPaymentGateway`) | 16, 25, 30 |
| Conformist | Quan hệ context mà downstream chấp nhận nguyên mô hình của upstream (ngược với ACL) | 04, 30 |
| Webhook · IPN | Nhà cung cấp gọi ngược URL của ta khi có sự kiện (Instant Payment Notification); phải kiểm chữ ký, idempotent, trả phản hồi đúng định dạng của họ | 30 |
| Saga | Chuỗi **local transaction** (mỗi cái commit trong một module/service); bước sau thất bại thì chạy compensating transaction cho bước trước. Eventual consistency, **không có isolation** (Lab 31: giữ hàng → chờ tiền → xác nhận) | 31 |
| Choreography · Orchestration | Hai cách phối hợp saga: mỗi bên nghe event và tự phản ứng (Lab 27–30) · một process manager gửi command, chờ reply, giữ state (Lab 31) | 28, 31 |
| Process Manager | Object có trạng thái nhận message và quyết định bước tiếp theo của một quy trình (Lab 31: `OrderFulfilment`, Wolverine saga, mỗi đơn một instance) | 31 |
| Compensating Transaction | Hành động **nghiệp vụ** mới để hoàn tác một bước đã commit (huỷ đơn, trả hàng, hoàn tiền) — không phải rollback; phải idempotent | 31 |
| Compensable · Pivot · Retryable | Loại bước của saga (Azure): hoàn tác được · điểm không quay lại (ShopFlow: thanh toán) · sau pivot, phải retry tới khi xong | 31 |
| Reservation pattern · Hold | Giữ tài nguyên **có hạn** (lease), quá hạn chưa xác nhận thì tự mở (Lab 31: `HoldUntil` = deadline + 1h grace, lazy expiry) | 31 |
| Timeout message | Message hẹn giờ gửi cho chính saga (Wolverine `TimeoutMessage`; Lab 31: `PaymentDeadline` 24h); saga đã chuyển bước thì bị bỏ qua | 31 |
| Correlation (saga identity) | Cách tìm đúng instance saga cho một message (Wolverine: `[SagaIdentity]`, `[SagaIdentityFrom]`, `{Saga}Id`, `SagaId`, `Id`) | 31 |
| Event Sourcing | Lưu **chuỗi event** làm nguồn sự thật duy nhất; state = fold các event (Lab 32: `StockItem`, Marten) | 32 |
| Event store · Stream | Kho event chỉ thêm vào (append-only) · chuỗi event của **một** aggregate, có version (Lab 32: một stream mỗi SKU, `inventory.mt_events`) | 32 |
| Fold · Rehydration | Dựng state bằng cách Apply lần lượt từng event từ đầu (hoặc từ snapshot) | 32 |
| Decide · Apply | Method quyết định kiểm tra luật rồi raise event · `Apply` chỉ áp dụng fact, không luật, không đồng hồ, không throw | 32 |
| Expected version | Version stream phải có để append được (optimistic concurrency theo stream; Marten: version **sau** khi append) | 32 |
| Snapshot (ES) | State đã fold tại version N, lưu để load nhanh; là **cache**, xoá được, có `Shape` để vô hiệu hoá khi `Apply` đổi | 32 |
| Upcasting · Event versioning | Đọc event kiểu cũ thành kiểu mới lúc đọc, không sửa dữ liệu đã lưu (Lab 32: `stock_adjusted` v1 → `StockAdjusted` v2) | 32 |
| Compensating event · Adjustment | Sửa sai bằng một event mới (`StockAdjusted`, `ReceiptCorrection`), event cũ giữ nguyên | 32 |
| Temporal query | Hỏi state tại một version/thời điểm quá khứ bằng cách replay tới đó | 32 |
| Projection · Read model (ES) | Document **suy ra** từ event, hình dạng theo một câu hỏi đọc; là cache, xoá và rebuild được (Lab 33: `StockLevelView`, `StockActivityView`) | 33 |
| Inline projection | Cập nhật trong **cùng transaction** với event: đọc ngay thấy (strong), write chậm hơn, lỗi làm lệnh thất bại | 33 |
| Async projection · Async daemon | Cập nhật **sau** commit bởi tiến trình nền (Marten: `AddAsyncDaemon`, `IHostedService`): eventual consistency | 33 |
| Checkpoint · Progression | Position cuối một projection đã xử lý, để chạy tiếp sau restart (Marten: `inventory.mt_event_progression`) | 33 |
| High water mark | Position cao nhất mà mọi event trước nó đã commit; daemon không đọc vượt mốc này để không bỏ sót | 33 |
| Rebuild (projection) | Xoá view + checkpoint, chiếu lại mọi event từ đầu; cần projection tất định và idempotent | 33 |
| Idempotent projection | Event đến lần hai không đổi kết quả (Lab 33: view nhớ version đã áp dụng) | 33 |
| Read-your-writes | Người vừa ghi thấy thay đổi của mình; Lab 33: token `position` + `GET /dashboard?position=N` | 33 |
| Throttle · Debounce | Throttle: tối đa một lần mỗi khoảng thời gian. Debounce: chờ yên lặng đủ lâu, có thể không bao giờ chạy nếu luồng không ngừng (Lab 33: `OrderChangeBroadcaster`) | 33 |
| Asynchronous Request-Reply | `202 Accepted` + `Location` + `Retry-After`, client poll tới khi xong (Azure pattern) | 33 |
| Microservice | Một service deploy độc lập, sở hữu một capability và dữ liệu của nó (Lewis & Fowler); Lab 35: Inventory | 35 |
| MicroservicePremium · Monolith First | Chi phí của hệ phân tán (mạng, vận hành, consistency); vì vậy bắt đầu bằng monolith (modular) rồi tách khi có lý do (Fowler) | 35 |
| Database per service | Mỗi service một database; không service nào JOIN/transaction vào dữ liệu của service khác (Lab 35: `shopflow`, `inventory`) | 35 |
| Cascading failure | Service chậm/chết làm caller chậm/chết theo, lan ngược lên (gọi đồng bộ dây chuyền) | 35 |
| Timeout · Circuit breaker | Bỏ một lời gọi quá chậm · ngừng gọi một service khi tỉ lệ lỗi vượt ngưỡng (Closed → Open → Half-open) | 35 |
| Retry storm | Retry làm tải tăng lên đúng lúc service đang quá tải | 35 |
| Fail open · Fail closed | Không có câu trả lời thì cho qua · thì chặn; chọn theo việc check là advisory hay quyết định cuối | 35 |
| Tolerant reader | Consumer chỉ đọc field cần, bỏ qua field lạ → provider thêm field không cần version mới | 35 |
| Contract test · Consumer-driven contract | Test client thật với provider thật · consumer công bố kỳ vọng, provider chạy trong CI (Pact) | 35 |
| Service discovery | Gọi service theo tên; địa chỉ do orchestrator cấp (Aspire: `services__inventory__http__0`) | 35 |
| Aspire AppHost · ServiceDefaults | Code mô tả resource + quan hệ (WithReference, WaitFor), chạy dev + dashboard · cấu hình chung OTel/health/discovery | 35 |
| Distributed tracing | Một trace id đi theo request qua HTTP và message giữa các service (OpenTelemetry) | 35 |
| Strangler Fig | Thay hệ thống cũ **dần dần**: facade chặn request, chuyển từng capability sang hệ thống mới, tới khi tắt được bản cũ (Fowler; Lab 34) | 34 |
| Strangler facade | Lớp đứng trước app cũ, giữ nguyên URL; route đã chuyển do code mới trả lời, còn lại forward (Lab 34: YARP `IHttpForwarder`) | 34 |
| Seam | Chỗ có thể thay hành vi mà không sửa code xung quanh (Feathers); Lab 34: HTTP contract của app cũ | 34 |
| Branch by abstraction | Đặt abstraction trước phần cần thay, viết bản mới sau nó, chuyển dần, xoá bản cũ; luôn release được (Lab 34: công tắc `Strangler:Stock`) | 34 |
| Response composition | Facade lấy câu trả lời của app cũ và chỉ thay phần mình sở hữu (Lab 34: `stock` trong `/api/products`) | 34 |
| Behaviour comparison · Parallel run | Chạy cùng kịch bản qua bản cũ và bản mới, so output; khác biệt phải nằm trong danh sách có chủ ý | 34 |
| Cutover · Initial load | Thời điểm một dữ liệu đổi nguồn sự thật; nạp số của hệ thống cũ sang hệ thống mới lúc đó | 34 |
| Reconciliation | So hai nơi lưu cùng một fact để phát hiện lệch (Lab 34: dry-run stock sync); lệch = chỗ cần điều tra | 34 |
| Transitional architecture | Code tạm cho cũ và mới cùng tồn tại (facade, sync, ACL); xoá cùng app cũ | 34 |
| God aggregate | Aggregate ôm nhiều invariant không liên quan của nhiều team; xung đột concurrency, mọi thay đổi chạm cùng một class (Lab 36: `Customer` có điểm → tách `LoyaltyAccount`) | 36 |
| Pivotal event | Event bản lề trên bảng Event Storming, nơi trách nhiệm đổi chủ; gợi ý ranh giới context (Lab 36: Order Paid, Tier Upgraded) | 36 |
| Hot spot | Sticky hồng: câu hỏi chưa có lời đáp, xung đột, rủi ro; ghi lại để quyết định có chủ đích (Lab 36: H1–H6) | 36 |
| Ledger (trong aggregate) | Sổ các lần cộng/trừ giữ trong aggregate, cho lịch sử + idempotency + luật hoàn (Lab 36: `PointsEntry` Earned/Reversed, cột JSON) | 36 |
| CRUD event | Event kiểu `XxxUpdated { state }`: không nói chuyện gì đã xảy ra, consumer phải đoán, mọi field thành contract (anti-pattern, Lab 36 💥 3) | 36 |
| Integration database · Shared database | Một DB cho nhiều ứng dụng/context; schema thành điểm coupling sâu — nên tránh (Fowler; Lab 36 💥 2) | 36 |
| Expand/contract · Parallel change | Đổi không tương thích qua 3 bước: expand (cũ + mới cùng chạy) → migrate → contract (xoá cũ) (Lab 36: cột `LoyaltyPoints`) | 36 |
| Fitness function | Test giữ một quyết định kiến trúc (Lab 36: `Loyalty_points_live_only_in_the_Loyalty_context`) | 36 |
| Sticky handler | Wolverine: gắn một handler vào một endpoint, để nhiều handler của cùng message type chạy riêng (queue, transaction, retry riêng) | 36 |
| Topic exchange · Routing key | RabbitMQ: message mang key (`order.paid`), queue bind theo key → mỗi subscriber chỉ nhận event nó xử lý (Lab 36 thay fanout) | 36 |
| Message identity (inbox) | Inbox nhận diện bản trùng theo id hay id + queue; một process nhận cùng message ở hai queue cần `IdAndDestination` (Lab 36) | 36 |
| Bulk operation · Chunk | Thay đổi hoặc tạo nhiều aggregate một lượt · nhóm kỹ thuật (100 cái) load và save chung để bớt round trip, không mang nghĩa nghiệp vụ (Lab 37: `SendInChunksAsync`) | 37 |
| Set-based update | Một câu `UPDATE … WHERE` cho mọi row, không load aggregate: rất nhanh, không domain event, không tự kiểm concurrency (Lab 37: `ExecuteUpdate` + `ArchivableOrder`) | 37 |
| Staging table | Bảng chứa dữ liệu nhận được nguyên trạng, chưa phán xét; domain tạo aggregate từ đó sau (Lab 37: `MarketplaceImportRows`) | 37 |
| `COPY` | Giao thức nạp hàng loạt của PostgreSQL: một lệnh, một luồng dữ liệu; với Npgsql phải gọi `Complete` (Lab 37) | 37 |
| Round trip | Một lần đi về tới database; thứ thường làm job bulk chậm, không phải domain model (Lab 37: 2.000 → 20) | 37 |
| Semantic lock | Countermeasure cho thiếu isolation: đánh dấu bản ghi đang bị một saga dở dang thay đổi (reservation là một dạng) | 31 |
| HMAC · Constant-time compare | Chữ ký bằng hàm băm + secret chung · so sánh không lộ thời gian (`CryptographicOperations.FixedTimeEquals`) | 30 |
| Typed HttpClient | Lớp nhận `HttpClient` qua constructor, đăng ký `AddHttpClient<T>` (transient; đừng giữ trong singleton) | 30 |
| Keyed services | DI .NET 8+: đăng ký nhiều implementation của một interface theo key (`AddKeyedScoped`, `GetKeyedService`) | 22 |

## 2. Ubiquitous Language của ShopFlow

> Bản đầy đủ theo context nằm trong lab: Ordering — `labs/01-ubiquitous-language/solution/docs/glossary-ordering.md`;
> event của toàn công ty — `labs/02-event-storming/solution/docs/event-storming-board.md`.

| Thuật ngữ | Context | Nghĩa | Không dùng |
|---|---|---|---|
| Order / Order Line | Ordering | Đơn hàng của khách / một dòng: SKU × số lượng × đơn giá lúc đặt | OrderData, item data |
| Cancelled by Customer · Support · System | Ordering | Ai huỷ đơn (Lab 26): khách chỉ huỷ đơn của mình; CSKH phải ghi lý do; hệ thống chỉ huỷ đơn quá hạn thanh toán | "admin xoá đơn" |
| Placed At · Payment Window | Ordering | Thời điểm đặt (UTC) · 24 giờ để thanh toán, hết hạn thì hệ thống tự huỷ (Lab 26) | "ngày tạo" |
| Fulfilment · Ready to Ship | Ordering | Quy trình sau khi đặt đơn: giữ hàng → chờ tiền → xác nhận giữ hàng → sẵn sàng giao; kết thúc bằng Ready to Ship, Cancelled hoặc Refunded (Lab 31, `FulfilmentStep`) | "xử lý đơn" |
| Draft · Awaiting Payment · Paid · Cancelled | Ordering | Trạng thái đơn (Lab 01; mở rộng ở Lab 21) | "confirmed", "deleted", số |
| Packed · Shipped · Delivered · Return Requested · Returned · Refunded | Ordering | Vòng đời sau thanh toán (Lab 21): đơn đã giao chỉ được hoàn tiền qua luồng trả hàng; từ chối trả hàng quay về Delivered. Sơ đồ chuẩn: `docs/order-lifecycle.md` | "done", "closed" |
| Carrier · Shipping Fee · Zone | Shipping | Hãng ship (EcoPost, FastLane, CityNow — hư cấu), phí ship theo hãng, vùng giao (`Urban` / `Suburban` / `Remote`). Hãng có thể từ chối vùng (`shipping.zone_not_served`) (Lab 22) | "shipper" (là người giao) |
| Place · Confirm Payment · Cancel · Refund | Ordering | Động từ nghiệp vụ trên đơn | submit, process, delete |
| SKU | Shared Kernel | Mã mặt hàng — khoá chung duy nhất giữa các context | code |
| Stock Item · On Hand · Reserved · Available | Inventory | Tồn thực tế, đã giữ cho đơn, còn hứa được | Quantity (mơ hồ) |
| Reservation · Hold Until · Confirm | Inventory | Giữ hàng cho một đơn (Lab 27: tối đa một lần mỗi đơn, trả lại khi đơn huỷ) · hạn giữ: quá hạn chưa thanh toán thì tự mở (Lab 31) · đơn đã trả tiền → giữ tới khi giao | lock |
| Receive (stock) · Out of Stock | Inventory · Ordering | Kho nhập hàng (`POST /inventory/{sku}/receipts`) · đặt nhiều hơn số còn hứa được → `order.out_of_stock` (Lab 27) | "hết hàng" cho cả trường hợp chưa từng nhập |
| Shippable Item · Packed Weight · Chargeable Weight | Shipping | Kiện hàng, cân nặng đã đóng thùng, cân nặng tính phí (max thực / quy đổi) | WeightKg (mơ hồ) |
| Price List Entry · List Price · Sale Price · Bulky Surcharge | Pricing | Giá niêm yết, giá khuyến mãi, phụ phí cồng kềnh | — |
| Product (Catalog) | Catalog | Nội dung hiển thị: tên, mô tả, thương hiệu, đã đăng bán | — |
| Promotion · Coupon · Redeem | Promotions | Chương trình khuyến mãi, mã giảm giá, dùng mã | — |
| Payment Provider · Payment Result · Decline Reason | Payments (Ordering) | Cổng thanh toán (SaoPay, VíXanh — hư cấu) · kết quả thanh toán **theo lời ShopFlow** (Succeeded / Declined) · lý do từ chối mà ShopFlow xử lý khác nhau (khách huỷ, không đủ tiền, nghi gian lận, khác) | response code, "00" |
| Provider Reference | Payments (Ordering) | Mã giao dịch phía nhà cung cấp, chỉ để đối soát | — |
| VIP Member · First-time Buyer | Promotions | VIP = hạng Gold trở lên; mua lần đầu = chưa có đơn nào **đã thanh toán** (`PaidOrders == 0`) (Lab 23) | "khách xịn", "khách mới đăng ký" |
| Percent-off Coupon · Amount-off Coupon | Promotions | Coupon giảm % / trừ một số tiền. Tối đa **một coupon mỗi loại** cho một đơn (Lab 24) | voucher (mơ hồ) |
| Discount Order | Pricing | Thứ tự áp giảm giá do kế toán chốt (Lab 24): kiểm coupon → giảm theo hạng → 1 khuyến mãi tốt nhất → coupon % → coupon trừ tiền → trần; mỗi % tính trên **phần còn lại** | "giảm hết một lượt" |
| Discount Cap | Pricing | Tổng giảm giá ≤ **50%** giá trị hàng (subtotal); hoá đơn vẫn ghi từng dòng giảm, kèm "capped at 50%" (Lab 24) | — |
| Loyalty Account · Points Entry | Loyalty | Tài khoản điểm của **một** thành viên (id = id khách) · một dòng sổ: Earned hoặc Reversed, kèm đơn, số điểm, hệ số đã dùng (Lab 36) | "ví điểm" |
| Earn · Reverse (Claw back) | Loyalty | Cộng 1 điểm / 10.000đ **đã trả** × hệ số hạng, một lần mỗi đơn · hoàn tiền thì trừ đúng số điểm số tiền đó đã sinh ra, theo hệ số **lúc cộng** (Lab 36) | "trừ điểm" (không rõ trừ bao nhiêu) |
| Loyalty Tier · Membership Tier | Loyalty · Ordering | Cùng tên Regular/Silver/Gold/Platinum: Loyalty quyết định (ngưỡng 1.000/5.000/20.000, hệ số ×1/×1/×2/×3); Ordering giữ **bản sao** để tính giá (Lab 36) | "rank" |
| Promotion lifecycle · Segment · Window | Promotions | Draft → Active ⇄ Paused → Ended · nhóm khách có tên (Everyone, VipMembers, FirstTimeBuyers…) · khung giờ chạy StartsAt–EndsAt (Lab 36) | "campaign đang bật" (mơ hồ: Active ≠ đang chạy) |
| Marketplace Reference · Imported Order | Ordering | Tên sàn + mã đơn của sàn, duy nhất · đơn sàn đã bán hộ: giá theo sàn, không email, không giỏ hàng, vẫn giữ hàng (Lab 37) | "đơn ngoài" |
| Archived Order | Ordering | Đơn đã đóng (giao, huỷ, hoàn tiền) quá 2 năm, không còn hiện trong danh sách back office; không bị xoá (Lab 37) | "đơn đã xoá" |
