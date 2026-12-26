# SPEC — Bộ labs Domain-Driven Design + Clean Architecture (.NET 10)

> Tài liệu thiết kế gốc của toàn bộ project. Session mới đọc `docs/PROGRESS.md` trước, rồi đọc phần cần thiết ở đây.
> Thiết kế được người học duyệt qua trao đổi ngày 2026-12-09.

---

## 1. Mục tiêu

- Người mới học **DDD từ con số 0**: đủ khái niệm nền (Ubiquitous Language, Bounded Context, Entity, Value Object,
  Aggregate, Domain Service, Factory, Repository, Domain Event, Specification…) đến **nâng cao** (Outbox, Saga,
  Event Sourcing, Modular Monolith, tách microservice).
- Thấy được DDD **kết hợp Clean Architecture** trên .NET như thế nào (Domain / Application / Infrastructure / Api,
  dependency rule, CQRS).
- Biết **kết hợp Design Pattern** để giải bài toán domain (State vs State Machine, Strategy, Specification + Composite,
  Chain of Responsibility, Decorator, Policy/Double Dispatch, Adapter/Facade trong ACL) và **so sánh để chọn**.
- Mỗi lab giải **một ticket thực tế**, có **Break & Fix**, **câu hỏi phỏng vấn**, **link đọc thêm** đã kiểm tra, **Quiz 30 câu**.

## 2. Bối cảnh xuyên suốt: công ty "ShopFlow"

ShopFlow là startup thương mại điện tử bán đồ điện tử & phụ kiện tại Việt Nam. Công ty lớn dần → bài toán khó dần:

> App CRUD viết vội (Lab 00) → bug bán quá tồn kho, tính sai tiền, trạng thái đơn loạn → refactor theo DDD (Module 0–2)
> → khuyến mãi, phí ship, hạng thành viên phức tạp (Module 3) → nhiều kho, cổng thanh toán, hãng vận chuyển bên ngoài
> (Module 4) → kế toán đòi audit tồn kho & điểm thưởng, Black Friday phải tách service (Module 5).

**Bounded Contexts** (chốt ở Lab 03): `Catalog` · `Ordering` (core) · `Pricing & Promotions` (core) · `Inventory`
(supporting) · `Payment` (generic → tích hợp bên ngoài) · `Shipping` (supporting/generic) · `Loyalty` (supporting) ·
`Identity` (generic).

**Nhân vật** (người đưa ticket): Linh — PO; Tuấn — Tech Lead; chị Hoa — trưởng kho; anh Nam — kế toán; Support team;
Mai — Marketing (khuyến mãi); QA team.

**Ngôn ngữ chung** (glossary đầy đủ ở `docs/glossary.md`, xây ở Lab 01): Order (Đơn hàng), OrderLine, Cart (Giỏ hàng),
Checkout, Place Order (Đặt hàng), SKU, Stock (Tồn kho), Reservation (Giữ hàng), Fulfillment, Shipment, Parcel,
Promotion, Coupon, Membership Tier, Loyalty Points…

## 3. Tech stack

| Phần | Lựa chọn | Ghi chú |
|---|---|---|
| Ngôn ngữ / runtime | **C# / .NET 10 LTS** (pin bằng `global.json`) | Máy người học có cả SDK 11 |
| API | ASP.NET Core **Minimal API** (Lab 00 legacy dùng Controllers để thấy "fat controller") | ProblemDetails (RFC 9457) |
| Dữ liệu | Lab 00 legacy: **EF Core + SQLite**. Từ Lab 16: **EF Core 10 + PostgreSQL** (Docker) | `docker-compose.yml` trong lab |
| Mediator / CQRS | **Tự viết** dispatcher nhỏ (Lab 14) | MediatR ≥ 13 cần license key → chỉ giới thiệu, không dùng |
| Validation | **FluentValidation** (Lab 15) | |
| State machine | **Stateless** (Lab 21) | so sánh với State Pattern tự viết |
| Smart Enum | tự viết `Enumeration` + giới thiệu **Ardalis.SmartEnum** (Lab 22) | |
| Decorator DI | **Scrutor** (Lab 25) | |
| Messaging / Outbox / Saga | Lab 28 tự viết Outbox; Lab 29–31 **Wolverine** + RabbitMQ (Docker) | MassTransit v9 thương mại → không dùng |
| Event Sourcing | **Marten** trên PostgreSQL (Lab 32–33) | |
| Orchestration | **.NET Aspire** (Lab 35) | |
| Test | **xUnit v3**, **Shouldly**, **NetArchTest.Rules** (architecture test), **Testcontainers** (Lab 20+), `WebApplicationFactory` | |

Phiên bản package: chọn bản stable mới nhất **tương thích net10.0** lúc scaffold, ghi lại trong `docs/PROGRESS.md`.

## 4. Cấu trúc repo

```
BeginDDD/
├─ CLAUDE.md · README.md · global.json · .gitignore
├─ docs/
│  ├─ SPEC.md · PROGRESS.md · resources.md · glossary.md
│  └─ interview-bank.md           ← gom câu hỏi phỏng vấn (bổ sung dần)
└─ labs/
   └─ NN-<slug>/
      ├─ README.md                 ← theo template §6
      ├─ QUIZ.md                   ← 30 câu, quy ước §6a
      ├─ start/                    ← người học tự làm (có TODO, test đỏ)
      └─ solution/                 ← đáp án, build + test xanh
```

Cấu trúc solution .NET từ Lab 05 (Clean Architecture):

```
ShopFlow.sln
├─ src/
│  ├─ ShopFlow.Domain/          ← Entity, VO, Aggregate, Domain Service, Domain Event, interface Repository. KHÔNG tham chiếu gì.
│  ├─ ShopFlow.Application/     ← Use case (Command/Query handler), port (interface) ra ngoài. Chỉ tham chiếu Domain.
│  ├─ ShopFlow.Infrastructure/  ← EF Core, Repository impl, Outbox, gửi mail… Tham chiếu Application + Domain.
│  └─ ShopFlow.Api/             ← Minimal API, DI composition root. Tham chiếu tất cả.
└─ tests/
   ├─ ShopFlow.Domain.Tests/  ├─ ShopFlow.Application.Tests/
   ├─ ShopFlow.ArchitectureTests/  └─ ShopFlow.IntegrationTests/ (Lab 20+)
```

Từ Lab 27 (Modular Monolith): `src/Modules/<Context>/ShopFlow.<Context>.{Domain,Application,Infrastructure,Contracts}` +
`src/ShopFlow.Bootstrapper` (Api) + `src/BuildingBlocks/`.

## 5. Môi trường

- Lab 00–15: chỉ cần .NET SDK 10 (SQLite / in-memory). **Không cần Docker.**
- Lab 16+: **Docker** (Rancher Desktop đã cài trên máy người học — bật dockerd/moby) cho PostgreSQL; Lab 29+ thêm RabbitMQ.
- IDE: Visual Studio 2026 / Rider / VS Code + C# Dev Kit.
- Event Storming (Lab 02): giấy note hoặc Miro/Excalidraw (free); bản đáp án ở dạng Markdown + Mermaid.

## 6. Template README của một lab

```markdown
# Lab NN — <Tên>: "<câu ticket ngắn>"
> Module X · Thời lượng ước tính · Yêu cầu: lab trước · Jira: `TECH-xxx`

## 🎫 Ticket
<Mã ticket (SF-xxxx), người yêu cầu, mô tả như ticket thật, ưu tiên. Nhiệm vụ của người học.>

## 🔍 Vì sao vấn đề này xảy ra
<Lý thuyết vừa đủ: định nghĩa, bảng so sánh khái niệm dễ nhầm, sơ đồ Mermaid.>

## 🛠️ Giải quyết
<Các bước từ start/ → solution/, giải thích từng đoạn code quan trọng.>

## ⚖️ So sánh phương án   ← bắt buộc ở Module 3, tuỳ chọn ở lab khác
<2–4 cách giải, bảng ưu/nhược, "khi nào chọn cách nào".>

## 💥 Break & Fix
<Cố tình phá (vi phạm invariant, sai dependency rule…) → quan sát test/hành vi hỏng → sửa.>

## 🔭 Quan sát
<Test nào, log nào, architecture test nào giúp phát hiện vấn đề của lab.>

## ✅ Kiểm chứng
<Checklist + lệnh `dotnet test`.>

## 🎤 Góc phỏng vấn
<4–6 câu, đáp án gợi ý trong <details>. 1 mẫu kể chuyện STAR.>

## 📚 Đọc thêm
<Link từ docs/resources.md, ⭐ cho link nên đọc trước, mỗi link 1 câu "học được gì".>

## 🧯 Lỗi thường gặp
<Bảng lỗi / hiểu lầm → nguyên nhân → cách sửa.>

## 🧠 Quiz
<2 dòng trỏ tới QUIZ.md (30 câu, đạt ≥ 25/30).>
```

### 6a. Quy ước `labs/<lab>/QUIZ.md`

30 câu tự đánh giá, làm SAU khi học xong lab + đọc link 📚 (khác 🎤 = câu mở luyện nói).
**Viết toàn bộ bằng tiếng Anh** (từ 2026-12-13, áp dụng cả Lab 00–26): tiêu đề, hướng dẫn, câu hỏi, phương án, giải thích
(`<summary>Answer</summary>`), 📖 trỏ về mục README giữ emoji + tên mục. Part A / Part B thay cho Phần A / Phần B.

- **Phần A — 18 câu** kiến thức của lab (README + Confluence). **Phần B — 12 câu** từ các link 📚 (ưu tiên ⭐); mỗi câu ghi
  nguồn + section, link về đúng trang. Câu phần B viết từ nội dung **đã đọc thật** (không bịa).
- Dạng: chọn 1 (A–D), đúng/sai, tình huống "điều gì xảy ra nếu…", sắp xếp, "đoạn code này sai ở đâu". Mỗi câu: đáp án +
  giải thích + 📖 chỗ đọc lại, trong `<details><summary>Đáp án</summary>`.
- Câu chọn 1: **không** in đậm phương án đúng; vị trí đáp án đúng chia đều A–D; lời giải không nhắc chữ cái của phương án khác.
- Thang điểm: **≥ 25/30** đạt · 20–24 đọc lại phần sai · < 20 học lại lab.

### 6b. Template trang Confluence của một module (ENGLISH, giảng giải chi tiết)

Mỗi module = 1 trang con của trang "DDD", tiêu đề `DDD Module N – <Name>`, body HTML. Tạo sau khi implement xong module.
Confluence là **kho kiến thức**: giảng giải chi tiết, tổng hợp từ mọi nguồn (sách, Microsoft Learn, article) — không chép Jira.

Đầu trang: info panel (labs · repo path · mục tiêu module) → **TOC macro** → bảng tổng quan Lab / Ticket / Core idea.
Mỗi lab là **1 H2** `Lab NN – <Short title>`, dưới đó các H3:
1. Jira key · `labs/NN-slug/`; note panel **Problem** 1–2 câu.
2. **1. What is it** — định nghĩa, phân biệt khái niệm dễ nhầm (bảng).
3. **2. How it works** — cách làm từng bước, quy tắc thiết kế (bảng; Confluence Free không render Mermaid).
4. **3. Why it matters** — không làm thì hỏng gì; trích ngắn nguồn (Evans/Vernon/Microsoft).
5. **4. Can it be better?** — trade-off, lựa chọn thay thế, liên kết lab sau.
6. **Code that matters** — 1–3 đoạn code ngắn.
7. **Break & Fix lesson**. 8. **Interview Q&A** (expand). 9. **Gotchas**. 10. **Read more – what each source teaches**. 11. **My notes**.

## 7. Quy trình

- Làm **theo module**: code (start + solution, build/test xanh) → README → QUIZ → cập nhật docs → **commit + push** →
  trang Confluence module → cập nhật Jira story nếu khác spec.
- Jira Epic + 37 Story tạo một lần ở đầu (đề mục để học); Confluence tạo theo module.

---

## 8. Danh sách labs (38 labs, 00–37)

Ký hiệu: **T** = ticket · **L** = kiến thức · **B&F** = Break & Fix · **D** = sản phẩm của lab.

### Module 0 — Vì sao DDD & Strategic Design (Lab 00–04)

**Lab 00 — `00-big-ball-of-mud`: "Khách đặt được hàng dù đã hết hàng"**
- T: SF-1001 (Support, Highest): khách đặt 3 iPhone khi kho còn 1; tổng tiền đơn có coupon lệch; đơn đã huỷ vẫn được giao.
- L: Big Ball of Mud, Anemic Domain Model vs Rich Domain Model, Transaction Script, nghiệp vụ rải rác (controller, service,
  DB), DDD là gì / không là gì, **khi nào KHÔNG nên dùng DDD**, chi phí của DDD. Chuẩn bị môi trường.
- Code: `ShopFlow.Legacy` (Controllers + EF Core SQLite, entity toàn `public set`, `OrderService` 300 dòng).
  start: app + test project rỗng. solution: test tái hiện 3 bug (characterization tests) + `rule-inventory.md` liệt kê
  nghiệp vụ đang nằm ở đâu.
- B&F: sửa bug oversell ở controller → bug vẫn xảy ra qua endpoint khác (import đơn) → thấy hậu quả của rule rải rác.

**Lab 01 — `01-ubiquitous-language`: "Sales và Kho cùng nói 'đơn hàng' nhưng hiểu khác nhau"**
- T: SF-1002 (PO Linh): họp 2 giờ vì "Order confirmed" mỗi bên hiểu một kiểu; code có `Status = 3`, `ProcessData()`.
- L: Ubiquitous Language, domain expert, glossary, ngôn ngữ trong code (tên class/method = động từ nghiệp vụ), ngôn ngữ chỉ
  có nghĩa **trong một context** (dẫn tới Lab 03), cách phỏng vấn domain expert.
- Code: start = đoạn code legacy đặt tên kỹ thuật; solution = refactor theo glossary (`PlaceOrder`, `ConfirmPayment`,
  `OrderStatus.AwaitingPayment`…) + `docs/glossary.md` của ShopFlow + test đọc như câu nghiệp vụ.
- B&F: đổi tên thành thuật ngữ dev ("Process", "Handle", "Data") → review: domain expert không đọc được.

**Lab 02 — `02-event-storming`: "Không ai nắm toàn bộ quy trình từ giỏ hàng tới giao hàng"**
- T: SF-1003 (Tech Lead Tuấn): chuẩn bị workshop Event Storming.
- L: Event Storming Big Picture → Process Level → Design Level; domain event (quá khứ), command, actor, policy
  ("whenever… then…"), read model, external system, hotspot, pivotal event; từ sticky note ra aggregate.
- D: start = transcript phỏng vấn 4 domain expert + template board; solution = board hoàn chỉnh (bảng timeline + Mermaid),
  danh sách hotspot, pivotal events, ứng viên aggregate & bounded context. *(Đã làm thêm:)* `ShopFlow.EventCatalog` —
  start = event "từ database" (`OrderUpdated`, `CreateOrder`…), solution = event theo namespace khu vực + `[Pivotal]`;
  `EventNamingTests` (thì quá khứ, cấm từ CRUD, đúng 4 pivotal, ≥ 4 khu vực).
- B&F: viết event ở thì hiện tại / dạng CRUD ("OrderUpdated") → mất thông tin nghiệp vụ → sửa thành event có ý nghĩa.

**Lab 03 — `03-subdomains-bounded-contexts`: "Một model `Product` phải gánh mọi thứ"**
- T: SF-1004: class `Product` 60 thuộc tính dùng cho catalog, kho, ship, giá; sửa cân nặng làm vỡ trang giá.
- L: Problem space vs Solution space; Core / Supporting / Generic subdomain (Core Domain Chart); Bounded Context; một khái
  niệm nhiều model; Bounded Context Canvas; heuristic tìm ranh giới.
- Code: start = `Product` khổng lồ dùng chung; solution = `Catalog.Product`, `Inventory.StockItem`,
  `Shipping.ShippableItem`, `Pricing.PriceListEntry` (namespace riêng, dữ liệu riêng) + canvas cho Ordering & Inventory.
  *(Đã làm thêm:)* Shared Kernel `Sku`, `Storefront.ProductPage` ghép dữ liệu 3 context, NetArchTest canh phụ thuộc,
  `subdomains.md` có Core Domain Chart (Mermaid quadrantChart).
- B&F: thêm thuộc tính của Shipping vào `Catalog.Product` → test kiến trúc (namespace dependency) báo đỏ.

**Lab 04 — `04-context-mapping`: "Đội Kho đổi API làm sập trang đặt hàng"**
- T: SF-1005: team Inventory đổi field, Ordering vỡ; cổng thanh toán VNPay-like trả mã lỗi lạ.
- L: Context Map; Partnership, Shared Kernel, Customer–Supplier, Conformist, Anticorruption Layer, Open Host Service,
  Published Language, Separate Ways, Big Ball of Mud; upstream/downstream; team topology.
- D: context map của ShopFlow (Mermaid) + bảng quan hệ + quyết định; code nhỏ: `Contracts` (Published Language) giữa
  Inventory → Ordering và ACL tối giản bọc mã lỗi cổng thanh toán. *(Đã làm:)* project `ShopFlow.Inventory.Contracts`
  (`StockAvailabilityV1`, `IStockAvailability`), `InventoryOpenHostService`, `PayGate.Sdk` giả lập vendor,
  `ShopFlow.Ordering.AntiCorruption.PayGate` (Adapter + Translator), test JSON ghim Published Language.
- B&F: Ordering dùng thẳng DTO của Inventory → đổi field → compile/test vỡ; thêm contract + translator.

### Module 1 — Tactical Design: các khối cơ bản ở Domain layer (Lab 05–13)

Code: solution `ShopFlow` (Clean Architecture) — Module 1 chỉ làm **Domain** + **Domain.Tests** (+ ArchitectureTests).

**Lab 05 — `05-clean-architecture-skeleton`: "Controller gọi thẳng DbContext, sửa 1 chỗ vỡ 3 chỗ"**
- L: Clean Architecture (Uncle Bob), Onion/Hexagonal (Ports & Adapters), dependency rule, Domain thuần (không EF/ASP.NET),
  composition root, architecture tests (NetArchTest).
- Code: start = 1 project gộp; solution = 4 project + 3 test project, `ArchitectureTests` (Domain không phụ thuộc
  Application/Infrastructure/EF Core; Application không phụ thuộc Infrastructure).
- B&F: thêm `using Microsoft.EntityFrameworkCore` vào Domain → architecture test đỏ.
- **Đã làm thêm (2026-12-10):** Break & Fix thực tế: thêm package EF Core **và dùng** `[Index]` trên `Order` (chỉ `using` suông thì NetArchTest không bắt được vì không có tham chiếu IL).

**Lab 06 — `06-value-objects`: "Tổng tiền lệch vài đồng, nhầm VND với USD"**
- L: Value Object (không identity, bất biến, so sánh theo giá trị, tự validate), primitive obsession, `Money` (amount +
  currency, làm tròn, cộng khác tiền tệ → lỗi), `Address`, `Email`, `Quantity`, `Sku`; `record` vs base class
  `ValueObject`; side-effect-free functions.
- B&F: `Money` có `public set` → sửa giá trị của một biến dùng chung → tổng tiền 2 đơn cùng đổi.
- **Đã làm thêm (2026-12-10):** Break & Fix kiểm bằng `ValueObjectConventionTests` (không setter kể cả `init`, override Equals, không phải value type). `Address` kế thừa base `ValueObject`, các VO còn lại là `record`.

**Lab 07 — `07-entities-identity`: "Truyền nhầm `CustomerId` vào chỗ `OrderId`"**
- L: Entity (identity + vòng đời), equality theo Id, base class `Entity<TId>`, **strongly-typed ID** (`readonly record
  struct OrderId(Guid Value)`), sinh ID (Guid v7 `Guid.CreateVersion7()` vs DB identity), entity vs VO — cách quyết định.
- B&F: so sánh entity bằng reference → 2 instance cùng Id coi là khác → bug trong `HashSet`.
- **Đã làm thêm (2026-12-10):** Thêm `Customer` + `CustomerId`. Break & Fix: xoá equality khỏi `Entity<TId>` → 2 test HashSet đỏ (bug cộng điểm 2 lần). Test thứ tự Guid v7 dùng timestamp tường minh để không flaky.

**Lab 08 — `08-aggregates-invariants`: "Đơn đã giao vẫn sửa được dòng hàng"**
- L: Aggregate, Aggregate Root, invariant, consistency boundary, đóng gói (private setter, `IReadOnlyCollection`, chỉ sửa
  qua method của root), "Tell, don't ask", always-valid domain model; trạng thái đơn đơn giản (enum + guard).
- Order: `AddLine`, `RemoveLine`, `ChangeQuantity`, `Place`, `Cancel`, `MarkPaid`, `Ship`; invariants: tối đa 20 dòng,
  1 SKU = 1 dòng, không sửa sau khi Placed, tổng > 0, cùng currency.
- B&F: `order.Lines.Add(...)` từ ngoài → phá invariant; sửa bằng encapsulation.
- **Đã làm thêm (2026-12-10):** `MarkPaid` đổi thành `ConfirmPayment(Money)` (số tiền phải khớp). Trạng thái: Draft → AwaitingPayment → Paid → Shipped / Cancelled.

**Lab 09 — `09-aggregate-design-rules`: "Aggregate Customer ôm hết Orders → chậm & lỗi concurrency"**
- L: 4 quy tắc của Vaughn Vernon (bảo vệ invariant thật trong boundary; aggregate nhỏ; tham chiếu aggregate khác bằng ID;
  ngoài boundary dùng eventual consistency); 1 transaction = 1 aggregate; Aggregate Design Canvas.
- Code: start = `Customer` chứa `List<Order>` + `Cart`; solution = `Customer`, `Order`, `Cart` tách aggregate, tham chiếu
  `CustomerId`; rule "khách tối đa 3 đơn chưa thanh toán" chuyển ra domain service/policy (lab sau dùng).
- B&F: đo số object load khi thêm 1 dòng hàng (test đếm) → thấy aggregate lớn tốn kém.
- **Đã làm thêm (2026-12-10):** Thêm aggregate `Cart` (CartItem không có giá); tài liệu `aggregate-design-canvas-*.md`; test `ObjectGraph` đếm object (god Customer 30 đơn = 343 object, 1 Order = 12). Policy 3 đơn chưa trả chuyển sang Lab 10.

**Lab 10 — `10-domain-services`: "Logic tính giá dùng cả Product, Customer và Coupon thì đặt ở đâu?"**
- L: Domain Service (stateless, nghiệp vụ không thuộc tự nhiên về entity nào, tên theo UL) vs Application Service
  (điều phối use case, transaction, không chứa nghiệp vụ) vs Infrastructure Service; domain model purity vs completeness
  (DDD trilemma); truyền domain service vào method của aggregate.
- Code: `PricingService.CalculateOrderTotal(order, customerTier, coupon)`, `IUniqueSkuChecker`.
- B&F: nhét tính giá vào `OrderController`/Application → logic trùng ở 2 use case, lệch kết quả.
- **Đã làm thêm (2026-12-10):** Không làm `IUniqueSkuChecker`. Thay vào đó: `PricingService.Quote(...)` → `PriceQuote` (Coupon, CustomerTier, phí ship), `UnpaidOrdersPolicy` (tối đa 3 đơn chưa trả), `Order.Place(pricing, tier, coupon, today)` (double dispatch), `TimeProvider` + FakeTimeProvider trong test.

**Lab 11 — `11-factories`: "Tạo Order phức tạp, constructor 12 tham số"**
- L: Factory trong DDD (che giấu logic tạo phức tạp, đảm bảo aggregate hợp lệ ngay khi tạo): static factory method
  (`Order.Create`), Factory class/Domain service tạo aggregate từ aggregate khác (`Cart.Checkout()` → `Order`),
  reconstitution (EF Core dùng constructor private), Builder (để test, sang Lab 20).
- B&F: `new Order()` public + set từng thuộc tính → tạo được Order không có dòng hàng/địa chỉ.
- **Đã làm thêm (2026-12-10):** Không có `Order.Create`; factory chính là `Cart.Checkout(Email, PriceList)` + use case `CheckoutCart` + port `ICatalogPrices`. `Customer.Register` vs `Reconstitute`. Test Data Builder `OrderBuilder` giới thiệu ngay ở Lab 11 (Lab 20 dùng tiếp).

**Lab 12 — `12-domain-events`: "Đặt hàng xong phải gửi mail và cộng điểm"**
- L: Domain Event (thì quá khứ, bất biến, thuộc UL), aggregate **raise** (lưu vào danh sách) vs **dispatch** (sau khi lưu
  thành công), handler trong cùng process; so sánh cách Udi Dahan (static) vs Jimmy Bogard (collect & dispatch);
  domain event vs integration event (Lab 28).
- Code: `IDomainEvent`, `AggregateRoot.Raise()`, `OrderPlaced`, `OrderCancelled`, dispatcher in-memory (test).
- B&F: gửi mail ngay trong `Order.Place()` → domain phụ thuộc hạ tầng + gửi mail dù lưu thất bại.
- **Đã làm thêm (2026-12-10):** Thêm `OrderPaid`, `OrderShipped`, `CustomerRegistered`; `AggregateRoot.PullDomainEvents()`. Phát **sau** khi lưu thành công (cách Khorikov) qua `DomainEventDispatcher` (reflection, Lab 14 viết lại). Handler: mail xác nhận (port `IEmailSender`), xoá giỏ khi `OrderPlaced`, cộng điểm khi `OrderPaid` (`Customer.LoyaltyPoints`).
- **Bổ sung (2026-12-23):** mục "Đặt tên" (command vs event, command trá hình, `OrderPlacing`) và "Một event, nhiều handler"; bảng ⚖️ bốn cách
  xử lý khi một handler lỗi; `FailingHandlerTests` (3 test) chốt hành vi "dừng ở lỗi đầu"; 💥 kịch bản 2 (SMTP chết → hai đơn).

**Lab 13 — `13-errors-result-pattern`: "API trả 500 cho lỗi nghiệp vụ"**
- L: phân loại lỗi (vi phạm invariant / lỗi nghiệp vụ dự kiến / lỗi hạ tầng), Exception vs `Result<T>`, guard clauses,
  danh mục `DomainError` (code + message), khi nào throw khi nào return.
- Code: `Result`, `Result<T>`, `Error`, `OrderErrors.CannotModifyPlacedOrder`; refactor method của Order.
- B&F: dùng exception cho luồng nghiệp vụ thường xuyên (hết hàng) → khó đọc, chậm, bắt lẫn lộn.
- **Đã làm thêm (2026-12-10):** `Error(Code, Message, ErrorType)` với `ErrorType` Validation/NotFound/Conflict → 400/404/409 (`ErrorHttpMapping` ở Api); danh mục `OrderErrors`, `CartErrors`, `CustomerErrors`; VO vẫn throw khi input sai định dạng (Lab 15 chặn trước). Break & Fix thực tế: `PriceList.PriceOf` throw khi sản phẩm ngừng bán (chưa có tồn kho ở Module 1).

### Module 2 — Application & Infrastructure (Clean Architecture đầy đủ, Lab 14–20)

**Lab 14 — `14-cqrs-use-cases`: "Controller 400 dòng, không biết use case nào ở đâu"**
- L: Application layer, use case = Command/Query + Handler, CQRS (tách đọc/ghi ở mức code), tự viết dispatcher nhỏ
  (`ICommandHandler<TCommand,TResult>`, `IQueryHandler`) với DI; MediatR đã thương mại hoá (≥ 13, community edition) → biết
  để đọc code dự án khác.
- Code: `PlaceOrderCommand`, `CancelOrderCommand`, `GetOrderByIdQuery`; repository in-memory tạm (interface ở Domain).
- B&F: command trả về entity domain → Api phụ thuộc Domain model → thay bằng DTO/Id.
- **Đã làm thêm (2026-12-10):** Dispatcher tự viết (reflection một lần/loại request + cache), `AddHandlersFrom` scan assembly, `DomainEventDispatcher` viết lại cùng cách; thêm `CheckoutCart`/`ConfirmPayment` vào dispatcher, endpoint `/orders/{id}/cancel`, `/customers/{id}/checkout`. Break & Fix thực tế: `GetOrderForAdminQuery : IQuery<Order?>` → test convention `Use_cases_never_return_domain_objects` đỏ.

**Lab 15 — `15-pipeline-behaviors`: "Validation copy khắp nơi, quên log, quên transaction"**
- L: Decorator/pipeline quanh handler: validation (FluentValidation), logging, Unit of Work; **validation đầu vào** (format,
  required) vs **invariant domain**; fail-fast.
- B&F: bỏ validation behavior → input rác lọt vào domain → exception thay vì 400.
- **Đã làm thêm (2026-12-10):** Behaviors: Logging + Validation (FluentValidation 12.2, validator gọi `Sku.IsValid`/`Quantity.IsValid` của VO, lỗi `validation.failed` + `Error.Details`). **Unit of Work behavior dời sang Lab 16** (cần DbContext thật). Break & Fix: bỏ đăng ký ValidationBehavior → 5 test đỏ, API 500.

**Lab 16 — `16-repository-uow-efcore`: "Lưu aggregate xuống DB mà không phá domain"**
- L: Repository (1 / aggregate root, interface ở Domain, impl ở Infrastructure), Unit of Work (`DbContext`), persistence
  ignorance, mapping EF Core: `IEntityTypeConfiguration`, owned types/complex types cho VO, value converter cho strongly-typed
  ID, backing field cho collection, constructor private; dispatch domain event khi `SaveChanges`. PostgreSQL bằng Docker.
- B&F: thêm `public set` "cho EF dễ map" → phá encapsulation; sửa bằng backing field/private ctor.
- **Đã làm thêm (2026-12-10):** `IUnitOfWork` (Application) + `EfUnitOfWork` (commit → pull event từ ChangeTracker → dispatch) thay cho dispatch thủ công ở từng handler (đây là phần "UoW" dời từ Lab 15, gọi tường minh thay vì behavior); repository port bỏ `SaveChangesAsync` (test convention). Mapping: Money/PriceQuote = complex type (optional + `HasDiscriminator`), `Order.Lines` = complex collection **jsonb** (EF 10), `Cart.Items` = owned table để so sánh; 2 constructor rỗng private (OrderLine, PriceQuote). Test project mới `ShopFlow.Infrastructure.Tests` dùng Testcontainers PostgreSQL 17. Break & Fix: `public set` cho `Order.Status` → 1 test đỏ.

**Lab 17 — `17-read-side-queries`: "Màn hình danh sách đơn chậm vì load cả aggregate"**
- L: CQRS read side: query không đi qua repository/aggregate; projection `Select` → DTO, `AsNoTracking`, (tuỳ chọn) Dapper;
  read model riêng; pagination.
- B&F: dùng repository + mapping cho list 1000 đơn → N+1 / quá nhiều cột → đo số query.
- **Đã làm thêm (2026-12-11):** port `IOrderReadModel` (Application) + `EfOrderReadModel`/`InMemoryOrderReadModel`; `ListOrdersQuery` trả `Result<PagedResult<OrderSummaryDto>>`, offset pagination sắp theo Guid v7 (nhắc keyset ở phần so sánh), validator giới hạn pageSize ≤ 100; `GetOrderById` cũng chuyển sang read model. Không dùng Dapper (chỉ nhắc). Đo bằng `SqlRecorder` (DbCommandInterceptor): 2 SQL/trang, không đọc cột `Lines`, không tracking; convention test `Query_handlers_never_use_repositories`. Break & Fix: N+1 qua repository → 3 test đỏ.

**Lab 18 — `18-optimistic-concurrency`: "Hai nhân viên cùng duyệt hoàn tiền một đơn"**
- L: lost update, optimistic vs pessimistic concurrency, version của aggregate, `xmin` (PostgreSQL) / concurrency token
  trong EF Core, `DbUpdateConcurrencyException` → 409, retry hay báo người dùng.
- B&F: tắt concurrency token → test 2 request song song cùng thành công → tiền hoàn 2 lần.
- **Đã làm thêm (2026-12-11):** `Order.Refund` (hoàn một phần/toàn bộ, `RefundedAmount`, trạng thái `Refunded`, event `OrderRefunded` → `IPaymentGateway` giả); token = shadow `uint` `IsRowVersion()` → `xmin` (không thêm cột); `EfUnitOfWork` dịch `DbUpdateConcurrencyException` → `ConcurrencyConflictException` (Application), `ConcurrencyConflictBehavior` → 409 `concurrency.conflict`; migration `AddOrderRefunds` có bước data migration. **Break & Fix đổi:** thay vì "tắt token" (sẽ gây PendingModelChangesWarning làm hỏng mọi test) → "ép SaveChanges lại với version mới" (client wins) → 2 test đỏ, tiền hoàn 2 lần.

**Lab 19 — `19-api-layer`: "API trả về cả entity, lộ dữ liệu nội bộ"**
- L: Presentation layer mỏng (Minimal API endpoint groups), DTO request/response, map `Result` → HTTP (`ProblemDetails`,
  RFC 9457), `IExceptionHandler`, không rò rỉ domain; versioning cơ bản.
- B&F: trả `Order` trực tiếp → JSON vòng lặp/lộ field; lỗi nghiệp vụ trả 500.
- **Đã làm thêm (2026-12-12):** `Program.cs` chỉ còn composition root + middleware; `Endpoints/` (`MapOrderEndpoints`, `MapCustomerEndpoints`) dưới `MapGroup("/api/v1")`; request contract ở `Api/Contracts`; `ErrorHttpMapping.ToProblem()` (`ValidationProblem`/`Problem` + extension `code`, `type` = `https://docs.shopflow.example/errors/{code}`); `UnexpectedExceptionHandler : IExceptionHandler` (BadHttpRequest → 400, ConcurrencyConflict → 409, còn lại 500 không chi tiết + traceId); `UseStatusCodePages` cho 404 route lạ; `CreatedAtRoute` theo tên route. Project test mới `ShopFlow.Api.Tests` (`WebApplicationFactory`, môi trường `Testing` → adapter in-memory); architecture test `Endpoints_never_touch_aggregates_repositories_or_EF`. B&F đo thật: trả aggregate → 4 test đỏ (JSON có `domainEvents`, `status: 1`, `{"value": …}`). Lỗi nghiệp vụ thành 500 không còn khả thi vì đã dùng Result (Lab 13) → thay bằng "crash lộ connection string" (test `A_crash_is_a_500_problem_that_leaks_nothing`).

**Lab 20 — `20-testing-strategy`: "Không dám refactor vì không có test"**
- L: test pyramid cho DDD: unit test domain (nhanh, nhiều), test handler (fake repo), integration test API +
  Postgres thật (**Testcontainers** + `WebApplicationFactory`), architecture test; **Test Data Builder** & **Object Mother**.
- B&F: test dựa vào DB in-memory provider → pass nhưng production fail (khác hành vi concurrency/SQL).
- **Đã làm thêm (2026-12-12):** project `tests/ShopFlow.TestKit` (class library dùng chung): `OrderBuilder` (chuyển từ Domain.Tests, thêm `Refunded()`), `CustomerMother` (`Linh`, `An`, `Unique` cho DB thật), `ResultAssertions` (gộp 2 bản chép); `PostgresApi` = `WebApplicationFactory<Program>` + Testcontainers (`UseSetting("ConnectionStrings:ShopFlow")` + `MigrateAsync`) với 4 hành trình (`PostgresApiTests`, có test tự chứng minh đang dùng Npgsql); trait `Category=Integration` (assembly-level ở Infrastructure.Tests) → vòng nhanh `dotnet test -- --filter-not-trait "Category=Integration" --ignore-exit-code 8` (271 test ~2 s) vs integration (27 test ~10 s); architecture test `No_project_uses_the_EF_Core_in_memory_provider`, `Every_test_project_that_needs_Docker_is_marked_as_integration`. **B&F cụ thể hoá:** filter `o.CustomerId.Value == customer` trong `EfOrderReadModel` → vòng nhanh 271/271 xanh, integration đỏ 7 ("could not be translated") — mô phỏng đúng "fake in-memory pass, DB thật fail" mà không cần thêm package EF InMemory (bị cấm bởi convention test).

### Module 3 — Design Patterns × DDD (Lab 21–26) — README có mục ⚖️ So sánh phương án

**Lab 21 — `21-state-pattern-vs-state-machine`: "Order có 10 trạng thái, switch lồng nhau, thêm Return là vỡ"**
- Trạng thái: Draft, Placed, AwaitingPayment, Paid, Packed, Shipped, Delivered, Cancelled, ReturnRequested, Returned, Refunded.
- So sánh 4 cách: (1) enum + switch/guard trong method; (2) **State Pattern** (class mỗi trạng thái, `IOrderState`);
  (3) **State Machine bằng thư viện Stateless** (khai báo transition, guard, `PermitIf`, xuất sơ đồ DOT/Mermaid);
  (4) **bảng transition** (dictionary `(from, trigger) → to`). Lưu trạng thái xuống DB (State Pattern → lưu enum/string,
  khôi phục state object), test bảng transition, vẽ sơ đồ trạng thái.
- Kết luận dạng bảng: số trạng thái, hành vi khác nhau theo trạng thái hay chỉ là luật chuyển, cần sơ đồ cho BA, persistence.
- B&F: thêm `ReturnRequested` vào cách (1) quên một nhánh switch → test bảng transition bắt được.
- **Đã làm thêm (2026-12-12):** 10 trạng thái — **không có `Placed` riêng** (`Place()` dẫn thẳng tới `AwaitingPayment` như từ
  Lab 08): Draft, AwaitingPayment, Paid, Packed, Shipped, Delivered, ReturnRequested, Returned, Refunded, Cancelled; 11 trigger
  (`OrderTrigger`, gồm `RefundPartially` self-transition và `RefundInFull`). **Production chọn cách (4)**: `OrderLifecycle`
  (bảng thuần domain, `CanFire`/`Next`/`PermittedTriggers`/`IsFinal`/`ToMermaid`); `Order` hỏi bảng, `Move` là nơi duy nhất ghi
  `Status`; Ship giờ cần Packed (`order.not_packed`); hoàn tiền sau khi giao phải qua luồng trả hàng. Ba cách còn lại (switch,
  State Pattern 12 class, Stateless có `PermitIf` + `UmlDotGraph`) nằm trong `tests/ShopFlow.Domain.Tests/Ordering/Lifecycle/`;
  cả 4 qua cùng contract test 110 cặp với bảng BA `ApprovedLifecycle` (viết độc lập). `docs/order-lifecycle.md` (trong
  solution) sinh từ `ToMermaid()`, có test chống lệch. Chưa thêm command/endpoint cho Pack/Deliver/Return (chỉ domain). B&F thêm
  kịch bản 2: xoá một dòng bảng → 3 test đỏ.

**Lab 22 — `22-strategy-smart-enum`: "Phí ship theo hãng/vùng; hạng thành viên có quyền lợi riêng"**
- So sánh: if/else; **Strategy + Factory** (`IShippingFeeStrategy` theo carrier, chọn qua DI keyed services);
  **Smart Enum / Enumeration class** (`MembershipTier.Gold.DiscountRate`, behavior gắn với giá trị) — tự viết + Ardalis.SmartEnum;
  khi nào Strategy thuộc Domain, khi nào thuộc Infrastructure.
- B&F: thêm hãng mới phải sửa 4 chỗ switch → vi phạm Open/Closed.
- **Đã làm thêm (2026-12-12):** hãng hư cấu **EcoPost** (mọi vùng, miễn phí từ ngưỡng của hạng), **FastLane** (express, Gold+
  giảm 50%), **CityNow** (trong ngày, chỉ Urban); `ShippingZone` vẫn là enum (chỉ là nhãn). `CustomerTier` → **`MembershipTier`**
  (thêm Platinum 8%, luôn free ship tiết kiệm, điểm ×3; Gold điểm ×2) trên `Enumeration<TSelf>` **tự viết** — **không dùng
  Ardalis.SmartEnum** vì các bản sau 9.0.0 chuyển license thương mại (chỉ so sánh trong README). Strategy ở Domain, factory
  `ShippingCarriers` ở Application dùng keyed DI; `CheckoutCartCommand`/API checkout nhận `Carrier`, `Zone`. Contract test bảng giá
  14 dòng cho thiết kế switch và strategy; convention test "mọi strategy đã đăng ký". B&F: (1) switch quên nhánh `Days` → exception
  lúc chạy; (2) thêm `BulkyGoShipping` quên DI → 2 test đỏ chỉ đích danh.

**Lab 23 — `23-specification-composite`: "Điều kiện khuyến mãi: đơn > 500k VÀ (khách VIP HOẶC mua lần đầu)"**
- L: Specification pattern (Evans & Fowler): validation, selection (query), building-to-order; **Composite**
  (`And`, `Or`, `Not`); `Expression<Func<T,bool>>` để dùng chung cho in-memory và EF Core query; giới hạn khi expression
  không dịch được sang SQL.
- B&F: viết spec bằng `Func` (không phải Expression) → EF Core kéo cả bảng về RAM / lỗi translate.
- **Đã làm thêm (2026-12-12):** `Domain/Common/Specification<T>` (abstract `ToExpression()` + `Description`, `IsSatisfiedBy`
  compile & cache, `And/Or/Not` + toán tử `& | !`, `For<TOuter>(part)`, `Where(...)` cho luật tạm) — ghép bằng thay parameter,
  không `Invoke`. `Customer.PaidOrders` (migration `AddCustomerPaidOrders`; `EarnPointsFor` → `RecordPaidOrder`). Spec khách:
  `HasTier`, `IsVipMember` (composite `HasTier` Gold OR Platinum), `IsFirstTimeBuyer`. `Promotion` (Audience + Eligibility =
  `SubtotalOver AND Audience.For(c => c.Customer)`), `PromotionCatalog.WelcomeVip` 10% (static, Lab 36 đưa vào store).
  `PricingService.Quote` / `Order.Place` nhận **`Customer`** thay vì `MembershipTier` + `promotions` (best-of, chưa cộng dồn).
  Selection ở **read side**: `ICustomerReadModel.CountAsync(spec)` (architecture test cấm query handler dùng repository), use case
  `GetPromotionAudienceQuery`, `GET /api/v1/promotions/{code}/audience`. B&F: (1) `Count(spec.IsSatisfiedBy)` → số đúng nhưng
  SQL không có `WHERE` (SqlRecorder ghi cả lệnh sync); (2) thêm — `c.Tier >= Gold` → EF sinh `"Tier" >= 'Gold'` (so sánh chuỗi),
  sai âm thầm 5 thay vì 2; test nhanh đọc cây expression bắt được.

**Lab 24 — `24-chain-of-responsibility-promotions`: "Nhiều khuyến mãi chồng nhau, thứ tự & trần giảm giá"**
- So sánh: **Chain of Responsibility** (mỗi handler quyết định xử lý/chuyển tiếp) vs **Pipeline** (mọi bước đều chạy,
  có thứ tự) vs rules engine tự viết (danh sách rule + priority + stop flag); trần giảm giá 50%, không áp 2 coupon cùng loại.
- B&F: đổi thứ tự áp (giảm % trước rồi giảm tiền vs ngược lại) → tổng tiền khác → test bắt được; ghi luật thứ tự vào UL.
- **Đã làm thêm (2026-12-12):** `Coupon` có `CouponKind` (PercentOff / AmountOff, `Coupon.AmountOffCoupon`, demo `GIAM100K`).
  `DiscountChain.Standard` trong Domain (handler bất biến sau khi link, `DiscountState` record bất biến, `CappedFrom` giữ dòng gốc
  cho hoá đơn); giảm giá giờ **cộng dồn** — 5 test "best-of" cũ đổi kỳ vọng. Pipeline + rules engine (priority, `StopAfter`) chỉ ở
  `Domain.Tests` làm mô hình so sánh; contract test 10 dòng × 3 thiết kế. `CheckoutCartCommand`/API thêm `CouponCodes` (optional,
  gộp với `CouponCode`, tối đa 5). B&F: (1) đổi chỗ coupon % / trừ tiền → 330.500 thành 320.500; (2) đổi priority ở rules engine;
  (3) thêm — cột `DiscountReason` varchar(100) quá ngắn cho lý do cộng dồn → `22001` (migration `WidenDiscountReason` → 250).

**Lab 25 — `25-decorator-cross-cutting`: "Muốn cache, retry, log mà không đụng vào domain"**
- L: **Decorator** quanh repository/port (`CachedProductCatalog`, `RetryingPaymentGateway`, `LoggingCommandHandler`),
  đăng ký bằng **Scrutor** `Decorate<>()`; so với sửa thẳng code, so với pipeline behavior (Lab 15), so với middleware.
- B&F: cache ở repository của aggregate có ghi → đọc dữ liệu cũ → lỗi nghiệp vụ; chỉ cache read model/dữ liệu ít thay đổi.
- **Đã làm thêm (2026-12-13):** decorator thật là `CachedCatalogPrices`, `RetryingPaymentGateway`, `LoggingPaymentGateway` (port
  thanh toán thay cho `CachedProductCatalog`/`LoggingCommandHandler`: log use case đã có `LoggingBehavior`; decorator open generic
  quanh `ICommandHandler<,>` chỉ nằm trong test để so với pipeline). Fake gateway giả lập 503 (`BeUnavailableFor`) và timeout sau
  khi đã trả tiền. B&F: (1) `CachedCustomerRepository` → test rào chắn + test integration mới `PaidOrders should be 1 but was 0`
  (in-memory không lộ); (2) thêm — retry mọi exception → hoàn tiền 2 lần; (3) thêm — đổi thứ tự `Decorate` → mất log từng lần thử.

**Lab 26 — `26-policy-double-dispatch`: "Luật huỷ đơn khác nhau tuỳ người huỷ là khách, admin hay hệ thống"**
- L: **Policy pattern** (`ICancellationPolicy`), **Double Dispatch** (`order.Cancel(requestedBy, policy)` → policy gọi lại
  order), truyền domain service vào method aggregate vs gọi từ application service; Visitor (giới thiệu); giữ luật trong
  Domain.
- B&F: kiểm tra `if (user.IsAdmin)` ở endpoint → luật bị lặp ở job tự huỷ đơn quá hạn, lệch nhau.
- **Đã làm thêm (2026-12-13):** ba policy `CustomerCancellation` / `SupportCancellation` / `OverduePaymentCancellation`; `Order`
  có `PlacedAt` (UTC, nullable cho đơn cũ, migration `AddOrderPlacedAt`) và `Place(..., DateTimeOffset now)`; job
  `CancelOverdueOrdersCommand` + read model `AwaitingPaymentPlacedBeforeAsync`. Visitor và `switch` chỉ ở `Domain.Tests` làm mô
  hình so sánh (contract 12 dòng × 3 thiết kế). B&F: (1) luật chủ đơn lên endpoint + job dùng policy CSKH → 5 test đỏ, test API
  vẫn xanh; (2) thêm — lưu `PlacedAt` +07:00 → Npgsql "only offset 0 (UTC) is supported" (15 test đỏ).

### Module 4 — Tích hợp giữa các Bounded Context (Lab 27–31)

**Lab 27 — `27-modular-monolith`: "Module Ordering đọc thẳng bảng của Inventory"**
- L: Modular Monolith (một deployable, nhiều module = bounded context), schema/`DbContext` riêng mỗi module, public
  `Contracts`, cấm tham chiếu chéo (architecture test), giao tiếp đồng bộ qua interface module vs bất đồng bộ qua event.
- Code: tái cấu trúc thành `Ordering`, `Inventory`, `Catalog` modules + `Bootstrapper`.
- B&F: Ordering `JOIN` bảng `inventory.stock_items` → architecture test + đổi schema làm vỡ.
- **Đã làm thêm (2026-12-13):** `src/BuildingBlocks/{ShopFlow.BuildingBlocks.Domain, ShopFlow.SharedKernel,
  ShopFlow.BuildingBlocks.Application}` (dispatcher, behaviors, `IIntegrationEventBus` in-process — mỗi subscriber một scope, lỗi
  chỉ log → Lab 28). Catalog = **1 project** + Contracts (`ICatalogModule`, `CatalogModulePrices` là ACL bên Ordering). Inventory:
  aggregate `StockItem` (reservation jsonb, idempotent theo đơn, `xmin`), `IInventoryUnitOfWork` riêng, facade
  `IInventoryModule`. Ordering hỏi tồn **đồng bộ** (`order.out_of_stock` → 409, chỉ tư vấn) và publish
  `OrderPlaced`/`OrderCancelledIntegrationEvent`; Inventory reserve (all-or-nothing qua `CanReserve`) / release. Schema `ordering`
  (migration `MoveOrderingToItsOwnSchema` = `RenameTable`, history table **giữ ở public** cho DB cũ) và `inventory` (history table
  riêng, seed tồn demo, `IP16-PRO-1TB` = 2). API `/api/v1/inventory/{sku}` + `/receipts`. `ModuleBoundaryTests` (chỉ reference
  `*.Contracts`, Contracts không reference gì, BuildingBlocks không biết module, DbContext chỉ map bảng của schema mình);
  `LayerDependencyTests` thành Theory cho Ordering + Inventory. B&F đã chạy: (1) map keyless `inventory."StockItems"` →
  architecture test đỏ; (2) Inventory đổi tên cột → Inventory 15/15 xanh, Ordering `42703`; (3) `Ordering.Application` →
  `Inventory.Domain` → architecture test đỏ.

**Lab 28 — `28-outbox-integration-events`: "Đơn đã lưu nhưng Kho không nhận được event"**
- L: domain event vs integration event (contract công khai, versioned), **dual-write problem**, **Transactional Outbox**
  (lưu event cùng transaction), background publisher, **Inbox / idempotent consumer**, at-least-once delivery.
- Code: tự viết outbox table + `OutboxProcessor` (BackgroundService) + inbox; in-process bus.
- B&F: publish trước khi commit / sau commit nhưng crash giữa chừng → mất event hoặc event "ma".
- **Đã làm thêm (2026-12-16):** `OrderPlaced`/`OrderCancelled` mang thêm `Lines` (outbox ghi **trước** commit, không đọc lại đơn
  được); mapper `OrderingIntegrationEvents : IntegrationEventMapper` thay 2 handler `PublishOrderPlaced/Cancelled` của Lab 27.
  BuildingBlocks: `OutboxMessage` (Id, **Sequence** bigint identity = thứ tự gửi — sắp theo `OccurredAt`/Guid v7 bị đảo thứ tự
  trong cùng ms, test đã bắt), `OutboxProcessor<TStore>` (lưu sau từng message, lỗi → `Attempts++`/`LastError` và **dừng lượt** để
  giữ thứ tự, `MaxAttempts` 5 rồi nằm lại chờ người), `OutboxBackgroundService<TStore>` (`PeriodicTimer`, `Outbox:PollingIntervalMs`,
  mặc định 2 s, test 50 ms), `AddOutboxRelay<IOrderingOutbox>()`, `InboxMessage` (PK `EventId, Handler`). Bus in-process chạy hết
  subscriber rồi ném `IntegrationEventDeliveryException` (không nuốt lỗi nữa), `PublishAsync(object)`. Ordering: bảng
  `ordering."OutboxMessages"` (jsonb, index partial `ProcessedAt IS NULL`, migration `AddOutbox`). Inventory: `IInventoryInbox`,
  bảng `inventory."InboxMessages"` (migration `AddInbox`), commit cùng UoW; inbox in-memory scoped commit khi UoW commit. Không làm
  project `BuildingBlocks.Infrastructure` riêng: cấu hình EF của outbox/inbox nằm trong module; `ModuleBoundaryTests` cho phép kiểu
  BuildingBlocks trong DbContext nếu ở schema của module. Test: `OutboxTests` (in-memory, chạy relay tường minh),
  `OutboxPersistenceTests` (Postgres), `Eventually.Until` cho API test. B&F đã chạy: (1) publish trước commit → spy nhận event ma;
  (2) publish sau commit kiểu Lab 27 → 7 test đỏ, outbox rỗng; (3) bỏ inbox → `OrderPlaced` gửi lại sau huỷ giữ 3 hàng (4 test đỏ).

**Lab 29 — `29-messaging-rabbitmq`: "Đồng bộ Ordering ↔ Inventory qua message broker"**
- L: RabbitMQ (exchange, queue, routing), **Wolverine** (handler, durable outbox/inbox với EF Core/Postgres, retry,
  dead-letter queue), message contract versioning; so sánh với outbox tự viết.
- B&F: consumer không idempotent + redelivery → trừ kho 2 lần.
- **Đã làm thêm (2026-12-16):** WolverineFx **6.68.4** (7.x kéo Npgsql 11, lệch .NET 10/EF Core 10 — README giải thích). Building
  block `ShopFlow.BuildingBlocks.Messaging`; outbox EF Core qua `IDbContextOutbox` trong `EfUnitOfWork`; exchange fanout
  `ordering.events` → queue `inventory.ordering-events`; retry policy + dead-letter; inbox nghiệp vụ Lab 28 **giữ lại** (inbox
  Wolverine chỉ chống trùng theo envelope id). Không có RabbitMQ thì local queue (test nhanh không cần Docker). Thêm test contract
  versioning (tên kiểu trên dây, tolerant reader, xoá field → null im lặng). Vì `Reserve` idempotent theo đơn, B&F "trừ kho 2 lần"
  được thể hiện thành: `OrderPlaced` gửi lại (envelope mới) sau khi huỷ → giữ 3 hàng cho đơn đã huỷ. B&F đã chạy: (1) bỏ inbox → 4
  test đỏ; (2) flush outbox trước commit → ghost event + 4 API test 404 (5 đỏ); (3) bỏ retry policy → dead-letter sau 1 lần (2 đỏ).

**Lab 30 — `30-anti-corruption-layer`: "API của cổng thanh toán quá kỳ quặc"**
- L: ACL = Facade + Adapter + Translator; mô hình ngoài (mã `"00"`, `"24"`, chữ ký HMAC, số tiền x100) → mô hình trong
  (`PaymentResult`); không để khái niệm ngoài rò vào domain; test bằng fake gateway.
- B&F: domain dùng thẳng `responseCode == "00"` → đổi nhà cung cấp phải sửa domain.
- **Đã làm thêm (2026-12-17):** hai nhà cung cấp hư cấu **SaoPay** (IPN GET, x100, HMAC-SHA512) và **VíXanh** (webhook JSON,
  HMAC-SHA256) cùng ra một `PaymentResult`; dịch **hai chiều** (mã phản hồi cho nhà cung cấp; mã hoàn tiền → exception của ta để
  decorator retry Lab 25 dùng nguyên); use case `RecordPayment` idempotent; hoàn tiền qua typed `HttpClient`, test bằng fake server
  `HttpMessageHandler`; test kiến trúc cấm kiểu của nhà cung cấp ra khỏi thư mục ACL. B&F "domain dùng `00`" thể hiện ở endpoint (Application
  không thể tham chiếu Infrastructure — chính dependency rule đã chặn ở compile time). B&F đã chạy: (1) endpoint đọc `sp_ResponseCode`
  → 4 đỏ (kiến trúc, VíXanh không ghi nhận, IPN giả trả được đơn); (2) quên ÷100 → 7 đỏ; (3) bỏ kiểm chữ ký → 4 đỏ; (4) `91` không dịch
  sang Unavailable → 1 đỏ (không retry).

**Lab 31 — `31-saga-process-manager`: "Giữ hàng → trừ tiền → giao hàng; lỗi thì hoàn tác"**
- L: Saga (choreography vs orchestration), Process Manager, compensating action, timeout, **Reservation pattern** (giữ hàng
  có hạn), saga state = state machine (liên hệ Lab 21); Wolverine saga.
- B&F: thanh toán fail nhưng không release reservation → tồn kho "bị khoá" vĩnh viễn.
- **Đã làm thêm (2026-12-17):** đổi choreography (Inventory nghe event của Ordering) sang **orchestration**: saga `OrderFulfilment`
  gửi command `ReserveStock` / `ConfirmReservation` / `ReleaseStock` và chờ reply; Inventory không còn phụ thuộc Ordering. State
  machine `FulfilmentLifecycle` dạng bảng (như Lab 21); timeout `PaymentDeadline` 24h; bù trừ huỷ đơn (hết hàng / quá hạn), trả hàng,
  hoàn tiền khi mất hàng sau thanh toán (pivot); `NotFound` cho reply đến trễ; hạn giữ hàng (Reservation pattern, lazy expiry); state
  saga lưu JSON trong PostgreSQL. B&F đã chạy: (1) quá hạn không release → 2 đỏ (khách sau không mua được); (2) release trước khi huỷ
  → 1 đỏ; (3) bỏ `NotFound` → 1 đỏ; (4) không gỡ hold hết hạn → 2 đỏ.

### Module 5 — Nâng cao (Lab 32–37)

**Lab 32 — `32-event-sourcing`: "Kế toán hỏi: vì sao tồn kho SKU này = 7?"**
- L: Event Sourcing (state = fold các event), event store, stream per aggregate, optimistic concurrency theo version,
  snapshot, upcasting/versioning event, khi nào KHÔNG dùng ES; **Marten**.
- Code: `InventoryItem` event-sourced (`StockReceived`, `StockReserved`, `ReservationReleased`, `StockAdjusted`).
- B&F: sửa event đã lưu / thay đổi shape event không upcast → không replay được.
- **Đã làm thêm (2026-12-19):** aggregate giữ tên `StockItem` (không đổi thành `InventoryItem`), stream key = SKU; thêm
  `StockReservationConfirmed` (từ Lab 31), `ReservationReleased` mang lý do. Base `EventSourcedAggregate` tự viết (quyết định ↔
  `Apply`), repository + unit of work tự viết sau port `IStockEventStore` (Marten + in-memory), snapshot tự viết (document Marten,
  mỗi 50 event, `Shape` để vô hiệu hoá), inbox thành document Marten cùng transaction. Versioning: `StockAdjusted` v1
  `{sku, quantity}` → v2 `{sku, delta, reason}` dưới tên `stock_adjusted_v2`, upcaster JSON. API `/history` ("vì sao = 7?") và
  `/adjustments`. Inventory bỏ EF Core. B&F đã chạy: (1) bỏ upcaster → stream v1 không replay được (Docker); (2) sửa state không
  raise event → 5 đỏ; (3) `Apply` kiểm tra luật hôm nay → 1 đỏ; (4) append không expected version → bán quá hàng (Docker). "Sửa event
  đã lưu" bằng SQL nằm ở 🔭 (snapshot và replay lệch nhau).

**Lab 33 — `33-projections-eventual-consistency`: "Dashboard tồn kho phải tính từ event"**
- L: projection (inline / async), read model, rebuild projection, eventual consistency trên UI (trả 202 + polling,
  hiển thị "đang xử lý"), idempotent projection.
- B&F: projection không idempotent → rebuild ra số sai.
- **Đã làm thêm (2026-12-19):** hai projection từ cùng stream: `StockLevelView` **inline** (Ordering đọc qua `IStockReadModel`,
  thay fold Lab 32) và `StockActivityView` **async** (async daemon Marten, `DaemonMode.Solo`). Hàm `Evolve` thuần ở Application,
  idempotent bằng version per stream; daemon in-memory tự viết (checkpoint, batch, hook crash) cho test nhanh. Dashboard
  `GET /inventory/dashboard` (+ `lowStock`, + `position` = read-your-writes token), điều chỉnh trả 202 + `Location`, endpoint
  rebuild. `PrepareAsync` rebuild view inline cho DB cũ. B&F đã chạy: (1) bỏ idempotency → crash/rebuild bị ngắt đếm đôi;
  (2) projection đọc đồng hồ → rebuild ≠ live; (3) view tồn kho để async → Ordering đọc số trễ (Docker).
- **Bổ sung (2026-12-26):** push danh sách đơn qua SignalR mà không spam. `ShopFlow.Bootstrapper/Realtime`: `ReportOrderChange` (nghe mọi
  domain event của đơn) → `OrderChangeFeed` (Channel) → `OrderChangeBroadcaster` (tối đa một tin mỗi 500 ms, bỏ trùng, > 100 id thì
  `null`); trang demo `wwwroot/orders-grid.html` + `.js` (một query mỗi lúc, jitter). TODO 5, B&F (4) mỗi event một tin, (5) debounce
  không bao giờ gửi. Chỉ có ở Lab 33, không mang sang Lab 34–36.

**Lab 34 — `34-strangler-fig-legacy`: "Refactor app CRUD cũ (Lab 00) mà không dừng bán hàng"**
- L: Strangler Fig, tìm seam, characterization tests, branch by abstraction, routing dần endpoint sang code mới (YARP
  hoặc routing trong app), đồng bộ dữ liệu tạm thời, ACL giữa legacy và model mới.
- B&F: big-bang rewrite → tính năng bị sót (bảng so sánh hành vi bắt được).
- Đã làm (2026-12-19): facade **trong Bootstrapper** (YARP 2.3.0 `IHttpForwarder`, không gateway riêng); slice đầu = capability
  **tồn kho** (GET products bằng response composition, POST orders + import marketplace cùng luật, cancel đồng bộ tạm), công tắc
  `Strangler:Stock = Legacy|New` (branch by abstraction mức HTTP), `LegacyStockSync` (initial load + reconciliation, dry run),
  Inventory thêm `HoldStockCommand`/`ReleaseHoldCommand`. Bảng so sánh 16 kịch bản, 3 khác có chủ ý. Đơn hàng ở lại legacy.
  B&F thêm: (2) chuyển đọc mà không chuyển ghi; (3) quên quirk huỷ hai lần.

**Lab 35 — `35-extract-microservice-aspire`: "Black Friday: tách Inventory thành service riêng?"**
- L: khi nào nên/không tách (team, tải, deploy độc lập), modular monolith → microservice, contract versioning, distributed
  transaction → saga, **.NET Aspire** AppHost (Postgres, RabbitMQ, 2 service, dashboard/OpenTelemetry).
- B&F: gọi HTTP đồng bộ dây chuyền Ordering → Inventory → Catalog → một service chậm kéo sập cả checkout.
- Đã làm (2026-12-19): tách **chỉ Inventory** (host `ShopFlow.Inventory.Service`, database `inventory` riêng), monolith vẫn
  là cấu hình mặc định (`Inventory:BaseAddress`). Check HTTP advisory có timeout + circuit breaker, không retry, fail open;
  quyết định (reservation) đi qua RabbitMQ (saga Lab 31 không đổi). Contract HTTP trong `*.Contracts`, `/v1`, tolerant reader,
  contract test. Aspire **17.0.2** (AppHost `Microsoft.NET.Sdk` + `AddDotnetProject`, ServiceDefaults, test bằng
  `Aspire.Hosting.Testing`). B&F: (1) HttpClient trơn (SPEC); thêm (2) đổi tên field trong v1, (3) retry storm.

**Lab 36 — `36-capstone-promotions-loyalty`: Capstone**
- Làm trọn tính năng **Loyalty points + Promotions** từ Event Storming → bounded context → aggregate → patterns → events →
  test; checklist review DDD; danh sách **anti-pattern** (anemic model, god aggregate, repository generic cho mọi thứ,
  CRUD event, shared database, pattern vì pattern — over-engineering).
- **Đã làm (2026-12-20):** Event Storming + context map + Aggregate Design Canvas + 6 hot spot trong `solution/docs/`;
  checklist review (23 câu) + bảng 6 anti-pattern. **Loyalty** là context/module mới (`ShopFlow.Loyalty.*`, schema `loyalty`):
  `LoyaltyAccount` với ledger JSON (Earned/Reversed), idempotent theo đơn và theo refund (`EventId`), hoàn điểm theo hệ số
  **lúc cộng**, lên hạng chỉ đi lên (`TierUpgraded` → `MembershipTierChangedIntegrationEvent`, Ordering conform và giữ bản sao
  hạng). `Customer.LoyaltyPoints` và `MembershipTier.PointsMultiplier` bị xoá (cột giữ lại: expand/contract). **Promotions ở lại
  Ordering**: aggregate `Promotion` (Draft → Active ⇄ Paused → Ended, khung giờ, `PromotionSegment` smart enum lưu bằng tên),
  bảng `ordering."Promotions"` + seed WELCOME-VIP, endpoint task-based. Không làm (hot spot): đổi điểm, hết hạn điểm, xuống
  hạng, ngân sách promotion. Phát hiện khi chạy RabbitMQ thật: fanout → topic exchange `ordering.events.topic` + routing key;
  durable inbox cần `MessageIdentity.IdAndDestination` khi một process nhận cùng message ở hai queue. B&F: (1) bỏ guard một
  đơn một lần; (2) Ordering đọc `LoyaltyDbContext` (shared database) → 2 architecture test đỏ; (3) CRUD event
  `LoyaltyAccountUpdated`; (4) thêm — `LoyaltyPoints` quay lại `Customer` → fitness function đỏ.

**Lab 37 — `37-bulk-operations`: Bulk operations** (thêm 2026-12-26 theo câu hỏi của người học; làm sau Capstone, không bắt buộc cho Capstone)
- **Ticket SF-3701:** import file đơn từ sàn, huỷ hàng nghìn đơn quá hạn, cất đơn đã đóng quá 2 năm. "DDD có dùng được cho bulk?"
- **Ba mức:** (1) chunk aggregate — `GetManyAsync` + một `SaveChanges` mỗi 100 đơn, `CancelOverdueChunkCommand`, mỗi chunk một scope
  (`IIsolatedDispatcher`), chunk xung đột thì gửi lại từng cái (`SendInChunksAsync`); (2) một câu `UPDATE` — `ExecuteUpdate` với
  `WHERE` = specification `ArchivableOrder` (port `IOrderArchive`); (3) `COPY` vào staging `MarketplaceImportRows` rồi domain tạo đơn
  theo chunk (`Order.ImportFromMarketplace`, event `MarketplaceOrderImported`, unique index `MarketplaceReference`).
- **Phát hiện khi đo:** outbox Wolverine ghi mỗi message một `INSERT` ngoài EF Core → `MapWolverineEnvelopeStorage` (1.040 → 20 lệnh cho
  1.000 đơn). Test đếm lệnh (`RoundTrips`, tracing của Npgsql), không đo thời gian; bài đo là explicit test `BulkMeasurements`.
- **B&F:** (1) huỷ bằng `ExecuteUpdate` → hàng không được trả; (2) luật SQL lệch luật C#; (3) bỏ bước gửi lại từng cái; (4) cả job một
  scope; (5) bỏ `MapWolverineEnvelopeStorage`.

---

## 9. Quyết định đã chốt (2026-12-09)

| Chủ đề | Quyết định |
|---|---|
| Case | ShopFlow (e-commerce) |
| Số lab | 38 (00–37), 6 module (Lab 37 thêm 2026-12-26) |
| Jira | project `TECH`, Epic **"DDD"**, 1 story / lab |
| Confluence | space `TECH`, trang cha "DDD", 1 trang con / module |
| License | không dùng MediatR ≥ 13 / MassTransit v9 trong code lab (cần license key); dùng tự viết + Wolverine/Marten (MIT) |
| Git | commit + push `develop` sau mỗi phần |
