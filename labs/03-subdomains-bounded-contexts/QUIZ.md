# Lab 03 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Nguyên nhân gốc của SF-1004 (giá TV tự tăng 50.000đ) là gì?
A) Marketing nhập sai giá
B) Cổng thanh toán cộng phí
C) Database bị lỗi làm tròn
D) Pricing và Shipping dùng chung thuộc tính `WeightKg` của một class `Product`; Shipping đổi nghĩa của nó

<details><summary>Đáp án</summary>

**D.** Một model cho nhiều context → thay đổi của đội này làm vỡ đội kia. 📖 🎫; 🔍 *"Sản phẩm" là bốn khái niệm*.
</details>

**A2.** Subdomain thuộc về đâu?
A) Solution space — cách chia code
B) Problem space — cách business chia các mảng nghiệp vụ
C) Tầng Infrastructure
D) Database schema

<details><summary>Đáp án</summary>

**B.** Bounded Context mới thuộc solution space. 📖 🔍 bảng *Problem space vs Solution space*.
</details>

**A3.** Bounded Context là gì?
A) Ranh giới trong đó một model và một ngôn ngữ nhất quán, mỗi thuật ngữ có đúng một nghĩa
B) Một bảng trong database
C) Một tầng trong Clean Architecture
D) Một microservice bắt buộc

<details><summary>Đáp án</summary>

**A.** Có thể là namespace, module hay service — điều cốt lõi là ranh giới model/ngôn ngữ. 📖 🔍 *Bounded Context*; 🎤 câu 5.
</details>

**A4.** Subdomain nào của ShopFlow được xếp là **Core**?
A) Payment và Identity
B) Catalog và Shipping
C) Pricing & Promotions và Ordering
D) Inventory và Loyalty

<details><summary>Đáp án</summary>

**C.** Nơi ShopFlow cạnh tranh (khuyến mãi, COD, đổi trả). 📖 `solution/docs/subdomains.md`.
</details>

**A5.** Chiến lược hợp lý cho một **generic** subdomain như Payment là?
A) Giao cho đội giỏi nhất, tự xây với DDD đầy đủ
B) Bỏ qua hoàn toàn
C) Mua/thuê giải pháp sẵn có và cô lập bằng Anti-Corruption Layer
D) Gộp vào Ordering

<details><summary>Đáp án</summary>

**C.** Generic = ai cũng cần, giống nhau ở mọi công ty. 📖 🔍 bảng *Core / Supporting / Generic*; 🎤 câu 2.
</details>

**A6.** Trong solution, các context **được** chia sẻ thứ gì?
A) Chỉ định danh SKU (Shared Kernel rất nhỏ)
B) Toàn bộ class `Product`
C) Một `DbContext` chung
D) Không chia sẻ gì, kể cả SKU

<details><summary>Đáp án</summary>

**A.** `ShopFlow.SharedKernel.Sku`; mỗi context giữ dữ liệu riêng và khớp nhau qua SKU. 📖 🛠️ *Bước 2*.
</details>

**A7.** Trang sản phẩm cần tên, giá và tình trạng còn hàng. Solution xử lý thế nào?
A) Catalog gọi thẳng Pricing và Inventory
B) Thêm giá và tồn kho vào `Catalog.Product`
C) Tạo lại class `Product` chung
D) Ghép dữ liệu ở `Storefront.ProductPage`, bên ngoài các context

<details><summary>Đáp án</summary>

**D.** Composition ngoài context giữ cho các context độc lập. 📖 🛠️ *Bước 2* ý 3; 🧯.
</details>

**A8.** Trong solution, ai quyết định phụ phí hàng cồng kềnh?
A) Đội Shipping, dựa trên cân nặng thùng
B) Marketing, đặt tường minh qua `PriceListEntry.ChargeBulkySurcharge`
C) Kho, dựa trên vị trí kệ
D) Được tính tự động từ kích thước

<details><summary>Đáp án</summary>

**B.** Luật thuộc về người sở hữu nó (Pricing), không suy ra từ dữ liệu của context khác. 📖 🔍 ví dụ code ✅; test `Marketing_decides_the_bulky_surcharge_explicitly`.
</details>

**A9.** Test `A_context_does_not_depend_on_another_context` dùng gì để kiểm tra?
A) Đọc file `.cs` bằng regex
B) NetArchTest đọc IL của assembly để xem type nào phụ thuộc type nào
C) Chạy app và gọi HTTP
D) Đếm số dòng code

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 3*.
</details>

**A10.** Heuristic nào **không** nằm trong danh sách tìm ranh giới của lab?
A) Ngôn ngữ đổi nghĩa
B) Người sở hữu luật khác nhau
C) Tốc độ thay đổi khác nhau
D) Mỗi bảng database là một context

<details><summary>Đáp án</summary>

**D.** Đó là một lỗi thường gặp — context gom theo luật và ngôn ngữ, chứa nhiều entity. 📖 🔍 *Heuristic tìm ranh giới*; 🧯.
</details>

**A11.** "Polyseme" trong bối cảnh DDD là gì?
A) Một từ có nhiều nghĩa ở các phần khác nhau của business (như "Product", "Customer")
B) Một class có nhiều constructor
C) Một context có nhiều database
D) Một pattern tích hợp

<details><summary>Đáp án</summary>

**A.** 📖 🔍 đoạn sau bảng *"Sản phẩm" là bốn khái niệm*.
</details>

**A12.** Subdomain và bounded context có bắt buộc khớp 1–1 không?
A) Có, luôn luôn
B) Có, nếu dùng microservices
C) Không; thường khớp nhưng một subdomain có thể thành nhiều context và ngược lại
D) Không, chúng không liên quan gì nhau

<details><summary>Đáp án</summary>

**C.** Ví dụ Pricing & Promotions có thể tách thành 2 context khi lớn lên. 📖 🔍 *Problem space vs Solution space*; `subdomains.md` *Nhận xét*.
</details>

**A13.** Hai trục của Core Domain Chart là gì?
A) Mức độ khác biệt kinh doanh và độ phức tạp của model
B) Chi phí và thời gian
C) Số dev và số dòng code
D) Hiệu năng và bảo mật

<details><summary>Đáp án</summary>

**A.** 📖 🔍 đoạn *Core Domain Chart*; chart trong `subdomains.md`.
</details>

**A14.** `ShippableItem.ChargeableWeightKg` của gối (0,8 kg, thùng 60×40×30 cm) bằng bao nhiêu?
A) 0,8
B) 72
C) 1
D) 12

<details><summary>Đáp án</summary>

**D.** max(0,8; 60×40×30/6000 = 12) — luật của Shipping mà Catalog hay Pricing không cần biết. 📖 🔭; `ShippableItem.cs`.
</details>

**A15.** Trong Break & Fix, thêm `ShippableItem? Shipping` vào `Catalog.Product` gây ra gì?
A) Không có gì, vì cùng project
B) Test kiến trúc của context Catalog đỏ
C) Lỗi biên dịch
D) Giá sản phẩm thay đổi

<details><summary>Đáp án</summary>

**B.** Ranh giới xói mòn "cho tiện" bị hàng rào tự động chặn. 📖 💥.
</details>

**A16.** Canvas Ordering xếp Ordering vào nhóm business model nào?
A) Compliance enforcer
B) Engagement creator
C) Revenue generator
D) Commodity

<details><summary>Đáp án</summary>

**C.** Ordering trực tiếp tạo doanh thu; Inventory là compliance enforcer. "Commodity" thuộc trục evolution chứ không phải business model. 📖 `canvas-ordering.md`, `canvas-inventory.md`.
</details>

**A17.** Vì sao Shared Kernel nên càng nhỏ càng tốt?
A) Vì C# giới hạn số class dùng chung
B) Vì nó chạy chậm
C) Vì không ai được sửa nó
D) Vì mọi thứ trong đó buộc các context phải phối hợp khi thay đổi — chung nhiều là quay lại god model

<details><summary>Đáp án</summary>

**D.** 📖 🧯 "Tạo SharedKernel to dần"; Lab 04 nói thêm về Shared Kernel.
</details>

**A18.** Catalog được xếp là supporting và gợi ý làm theo cách nào?
A) CRUD / headless CMS, không cần DDD tactical
B) Event Sourcing
C) DDD đầy đủ với nhiều aggregate
D) Mua cổng thanh toán

<details><summary>Đáp án</summary>

**A.** Ít luật → anemic/CRUD là đủ (như Lab 00 đã nói). 📖 `subdomains.md` bảng và *Nhận xét*.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Theo README Core Domain Charts, chart dùng để trực quan hoá điều gì?
A) Hiệu năng hệ thống
B) Cấu trúc database
C) Tầm quan trọng chiến lược của từng (sub)domain hoặc năng lực kinh doanh
D) Lịch phát hành

<details><summary>Đáp án</summary>

**C.** 📖 [Core Domain Charts](https://github.com/ddd-crew/core-domain-charts) — phần giới thiệu.
</details>

**B2.** Theo Core Domain Charts, ai thường đánh giá **độ phức tạp** và ai đánh giá **khác biệt kinh doanh**?
A) Kỹ sư đánh giá độ phức tạp; product manager / stakeholder kinh doanh đánh giá khác biệt
B) Khách hàng đánh giá cả hai
C) Kiểm toán viên đánh giá cả hai
D) Product manager đánh giá độ phức tạp; kỹ sư đánh giá khác biệt

<details><summary>Đáp án</summary>

**A.** 📖 [Core Domain Charts](https://github.com/ddd-crew/core-domain-charts) — phần giới thiệu.
</details>

**B3.** Theo README, Core Domain Chart có thể dùng để lên kế hoạch gì khi đổi nhãn trục y?
A) Tuyển dụng
B) Thứ tự di chuyển (migration) kiến trúc
C) Ngân sách marketing
D) Lịch họp

<details><summary>Đáp án</summary>

**B.** 📖 [Core Domain Charts](https://github.com/ddd-crew/core-domain-charts) — mục *How to Use › Architecture Migration*.
</details>

**B4.** Core Domain Charts gợi ý những manh mối nào về độ phức tạp?
A) Số dòng code và số commit
B) Số bảng và số cột
C) Số người dùng và số request
D) Độ phức tạp nghiệp vụ cốt lõi, độ phức tạp kỹ thuật ngẫu nhiên, độ phức tạp vận hành

<details><summary>Đáp án</summary>

**D.** 📖 [Core Domain Charts](https://github.com/ddd-crew/core-domain-charts) — mục *Suggestions for Measuring Complexity and Differentiation*.
</details>

**B5.** Bounded Context Canvas khuyên bắt đầu điền từ mục nào?
A) Name và Purpose, rồi các mục khác theo thứ tự tuỳ ý
B) Open Questions
C) Verification Metrics
D) Outbound Communication

<details><summary>Đáp án</summary>

**A.** 📖 [Bounded Context Canvas](https://github.com/ddd-crew/bounded-context-canvas) — mục *How to Use*.
</details>

**B6.** Trong mục Strategic Classification của canvas, câu hỏi về **business model** có các lựa chọn nào?
A) Core, supporting, generic
B) Genesis, custom built, product, commodity
C) Revenue generator, engagement creator, compliance enforcer
D) Upstream, downstream, partnership

<details><summary>Đáp án</summary>

**C.** Hai câu hỏi còn lại là loại domain và mức tiến hoá (Wardley). 📖 [Bounded Context Canvas](https://github.com/ddd-crew/bounded-context-canvas) — *Section Definitions › Strategic Classification*.
</details>

**B7.** Theo canvas, ba loại message trong Inbound/Outbound Communication là gì?
A) Request, response, error
B) Insert, update, delete
C) Sync, async, batch
D) Command, query, event

<details><summary>Đáp án</summary>

**D.** Design tips còn hỏi ngược: "nên chăng command này là một event?". 📖 [Bounded Context Canvas](https://github.com/ddd-crew/bounded-context-canvas) — *Inbound Communication › Messages*.
</details>

**B8.** Mục "Domain Roles" của canvas trước đây được gọi là gì?
A) Strategic types
B) Model traits
C) Context roles
D) Team types

<details><summary>Đáp án</summary>

**B.** Ví dụ vai trò: analysis context, execution context. 📖 [Bounded Context Canvas](https://github.com/ddd-crew/bounded-context-canvas) — *Section Definitions › Domain Roles*.
</details>

**B9.** Theo bài Vaadin *Strategic DDD*, quan hệ giữa subdomain và bounded context là?
A) Luôn 1–1
B) Bounded context nằm trong problem space
C) Subdomain là một loại bounded context
D) Không nhất thiết 1–1; subdomain thuộc problem space, bounded context thuộc solution space

<details><summary>Đáp án</summary>

**D.** 📖 [DDD Part 1: Strategic DDD](https://vaadin.com/blog/ddd-part-1-strategic-domain-driven-design) — mục *Introducing Bounded Contexts*.
</details>

**B10.** Bài Vaadin đưa ví dụ nào cho **generic** subdomain?
A) Lưu trữ file (file archive) và quản lý định danh (identity management)
B) Tính giá và khuyến mãi
C) Quản lý đơn hàng
D) Đề xuất sản phẩm

<details><summary>Đáp án</summary>

**A.** Bài cũng lưu ý cách phân loại có thể khác nhau tuỳ tổ chức. 📖 [Vaadin](https://vaadin.com/blog/ddd-part-1-strategic-domain-driven-design) — mục *Subdomains*.
</details>

**B11.** Trong ví dụ drone delivery của Microsoft (*Domain analysis*), subdomain nào là **core**?
A) User accounts và call center
B) Invoicing
C) Shipping và drone management
D) Accounting và HR

<details><summary>Đáp án</summary>

**C.** Invoicing là supporting; user accounts và call center là generic. 📖 [Use domain analysis to model microservices](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/domain-analysis) — mục *Example: Drone delivery application*.
</details>

**B12.** Theo bài *Domain analysis* của Microsoft, vì sao lập lịch (scheduling) và sửa chữa drone cần hai model khác nhau của cùng một drone?
A) Vì hai đội dùng ngôn ngữ lập trình khác nhau
B) Vì một model chung cho cả hai nhu cầu làm tăng độ phức tạp
C) Vì database không hỗ trợ
D) Vì luật pháp yêu cầu

<details><summary>Đáp án</summary>

**B.** Giống `Product` của ShopFlow: mỗi context một model. 📖 [Domain analysis](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/domain-analysis) — mục *Define bounded contexts*.
</details>
