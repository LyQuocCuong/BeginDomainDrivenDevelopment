# Lab 05 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Dependency Rule của Clean Architecture nói gì?
A) Phụ thuộc trong source code chỉ được hướng vào trong; vòng trong không biết gì về vòng ngoài
B) Mỗi layer chỉ được gọi layer ngay dưới nó
C) Database là trung tâm của hệ thống
D) UI phải được viết trước

<details><summary>Đáp án</summary>

**A.** 📖 🔍 *Clean Architecture (Robert C. Martin, 2012)*.
</details>

**A2.** Trong ShopFlow, project nào **không được tham chiếu** bất kỳ project hay package nào?
A) ShopFlow.Api
B) ShopFlow.Infrastructure
C) ShopFlow.Domain
D) ShopFlow.Application

<details><summary>Đáp án</summary>

**C.** Domain là lõi thuần C#. Test `Domain_project_references_no_other_ShopFlow_project`. 📖 🔍 bảng các vòng; 🔭.
</details>

**A3.** Vì sao `IOrderRepository` được đặt ở Domain chứ không ở Infrastructure?
A) Vì Infrastructure không được chứa interface
B) Vì bên cần nó là lõi; đặt ở Infrastructure thì lõi phải tham chiếu ra ngoài, phá Dependency Rule
C) Vì interface chạy nhanh hơn trong Domain
D) Vì EF Core yêu cầu

<details><summary>Đáp án</summary>

**B.** Dependency Inversion: lõi định nghĩa port, ngoài implement adapter. 📖 🔍 *Port & Adapter*; 🎤 câu 2.
</details>

**A4.** "Composition root" của ShopFlow nằm ở đâu?
A) `Order.cs`
B) `PlaceOrderHandler`
C) `InMemoryOrderRepository`
D) `Program.cs` của ShopFlow.Api

<details><summary>Đáp án</summary>

**D.** Nơi duy nhất nối port với adapter qua DI. 📖 🔍 *Composition root*.
</details>

**A5.** Application layer (`PlaceOrderHandler`) nên làm gì?
A) Chứa mọi luật nghiệp vụ của đơn hàng
B) Gọi thẳng `DbContext`
C) Trả entity `Order` ra JSON
D) Điều phối use case: tạo/lấy aggregate, gọi method nghiệp vụ, lưu qua port — không chứa luật

<details><summary>Đáp án</summary>

**D.** Luật nằm trong `Order`; handler mỏng. 📖 🛠️ *Bước 3*; 🧯 "Handler chứa if nghiệp vụ".
</details>

**A6.** Trong Break & Fix, thêm EF Core và `[Index]` vào `Order` làm test nào đỏ?
A) `Domain_does_not_depend_on_frameworks`
B) `Infrastructure_does_not_depend_on_api`
C) Không test nào
D) Test của Application

<details><summary>Đáp án</summary>

**A.** Fix: cấu hình index ở Infrastructure (Lab 16). 📖 💥.
</details>

**A7.** Vì sao chỉ thêm `using Microsoft.EntityFrameworkCore;` (không dùng kiểu nào) thì test kiến trúc không bắt được?
A) Vì NetArchTest bị lỗi
B) Vì `using` luôn bị cấm bởi compiler
C) Vì NetArchTest đọc IL đã biên dịch, và `using` thừa không để lại dấu vết trong IL
D) Vì Domain không có file nào

<details><summary>Đáp án</summary>

**C.** 📖 💥 ghi chú cuối.
</details>

**A8.** Api tham chiếu Infrastructure có vi phạm Clean Architecture không?
A) Có, luôn luôn
B) Không, nếu chỉ để đăng ký DI ở composition root và endpoint không dùng trực tiếp kiểu của Infrastructure
C) Có, Api chỉ được tham chiếu Domain
D) Không, Api được phép gọi thẳng repository implementation

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Composition root*; 🎤 câu 4.
</details>

**A9.** So với N-Layer truyền thống (UI → BLL → DAL), Clean Architecture khác ở điểm cốt lõi nào?
A) Mọi phụ thuộc hướng vào Domain; data access là adapter cắm vào port
B) Có nhiều project hơn
C) Không dùng database
D) BLL phụ thuộc DAL

<details><summary>Đáp án</summary>

**A.** Ở N-Layer, BLL phụ thuộc DAL. 📖 🔍 bảng *Clean Architecture vs N-Layer*.
</details>

**A10.** `GetOrderHandler` trả về `OrderDto` thay vì `Order` vì sao?
A) Vì `Order` không serialize được
B) Để không lộ model domain ra ngoài và không khoá cấu trúc nội bộ của nó
C) Vì DTO nhanh hơn
D) Vì Minimal API không hỗ trợ class

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 3*; 🧯 "Trả entity Order thẳng ra JSON".
</details>

**A11.** Lợi ích rõ nhất của Domain thuần khi viết test là gì?
A) Không cần viết test
B) Test chạy được trên mọi hệ điều hành
C) Có thể bỏ qua Application
D) Test luật nghiệp vụ không cần web server, database hay DI — chạy cực nhanh

<details><summary>Đáp án</summary>

**D.** 📖 🔭; `OrderTests`.
</details>

**A12.** Lab 16 đổi từ in-memory sang EF Core + PostgreSQL. Layer nào phải sửa?
A) Domain và Application
B) Mọi layer
C) Infrastructure (và đăng ký DI)
D) Chỉ Domain

<details><summary>Đáp án</summary>

**C.** Đó là giá trị của port & adapter. 📖 🔍 *Port & Adapter*; 🔭.
</details>

**A13.** Lỗi `NU1008` khi thêm project mới nghĩa là gì?
A) Thiếu .NET SDK
B) Sai tên namespace
C) csproj khai báo `Version` trong khi repo quản lý version tập trung (`Directory.Packages.props`)
D) Thiếu file `global.json`

<details><summary>Đáp án</summary>

**C.** 📖 🧯.
</details>

**A14.** Phát biểu nào **đúng**?
A) Có 4 project Clean Architecture nghĩa là đang làm DDD
B) DDD bắt buộc đúng 4 layer
C) Clean Architecture thay thế Ubiquitous Language
D) Clean Architecture là cái khung; DDD là cách thiết kế model bên trong Domain

<details><summary>Đáp án</summary>

**D.** 📖 🧯 hàng cuối.
</details>

**A15.** `DbContext` thuộc layer nào?
A) Infrastructure
B) Domain
C) Application
D) Api

<details><summary>Đáp án</summary>

**A.** 📖 🔍 bảng các vòng; 🧯.
</details>

**A16.** Vì sao test `ArchitectureTests` dùng `Assembly.Load("ShopFlow.Domain")` thay vì `typeof(...)`?
A) Vì nhanh hơn
B) Để file test biên dịch được ngay cả khi các layer chưa tồn tại (start của Lab 05)
C) Vì NetArchTest bắt buộc
D) Vì `typeof` không dùng được trong xUnit

<details><summary>Đáp án</summary>

**B.** Ở start test đỏ vì không load được assembly; khi đã tham chiếu thì xanh. 📖 `LayerDependencyTests.cs`; 🧯 dòng đầu.
</details>

**A17.** Vấn đề nào của prototype `start/` **không** được giải quyết bằng việc tách layer?
A) Không test được luật nếu không có DB
B) Luật bị copy giữa các endpoint
C) Model bị database "nặn"
D) Bán quá tồn kho khi hai request đồng thời

<details><summary>Đáp án</summary>

**D.** Concurrency cần giải pháp riêng (Lab 18). Ba vấn đề còn lại đều do trộn layer. 📖 🔍 *Mọi thứ trong một chỗ*.
</details>

**A18.** Hexagonal Architecture còn được gọi là gì?
A) Ports and Adapters
B) N-Tier
C) MVC
D) Microservices

<details><summary>Đáp án</summary>

**A.** Của Alistair Cockburn; Clean Architecture gom các ý tưởng này. 📖 🔍 *Clean Architecture*.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Theo Uncle Bob, các kiến trúc nào được ông coi là tiền thân của Clean Architecture?
A) MVC, MVVM, MVP
B) Hexagonal, Onion, Screaming Architecture, DCI, BCE
C) SOA, ESB, Microservices
D) Layered, Pipe-and-filter, Blackboard

<details><summary>Đáp án</summary>

**B.** 📖 [The Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html) — phần mở đầu.
</details>

**B2.** Theo Uncle Bob, vòng **Entities** chứa gì?
A) Controller và Presenter
B) Database và Web framework
C) Luật nghiệp vụ riêng của ứng dụng
D) Luật nghiệp vụ toàn doanh nghiệp, ít thay đổi nhất khi bên ngoài đổi

<details><summary>Đáp án</summary>

**D.** Luật riêng của ứng dụng nằm ở vòng Use Cases. 📖 [The Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html) — mục *Entities*.
</details>

**B3.** Uncle Bob nói gì về Web và Database?
A) Chúng là "detail" (chi tiết)
B) Chúng là trung tâm của kiến trúc
C) Phải chọn trước khi thiết kế
D) Phải nằm trong vòng Entities

<details><summary>Đáp án</summary>

**A.** 📖 [The Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html) — mục *Frameworks and Drivers*.
</details>

**B4.** Theo Uncle Bob, khi luồng điều khiển phải đi từ vòng trong ra vòng ngoài thì xử lý thế nào?
A) Cho vòng trong tham chiếu thẳng vòng ngoài
B) Dùng biến toàn cục
C) Dùng Dependency Inversion: vòng trong định nghĩa interface (output port), vòng ngoài implement
D) Gộp hai vòng làm một

<details><summary>Đáp án</summary>

**C.** 📖 [The Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html) — mục *Crossing boundaries*.
</details>

**B5.** Theo Uncle Bob, dữ liệu đi qua ranh giới giữa các vòng nên là gì?
A) Entity
B) Dòng database (row structure)
C) Cấu trúc dữ liệu đơn giản, độc lập
D) Đối tượng HTTP request

<details><summary>Đáp án</summary>

**C.** Không truyền Entity hay row database qua ranh giới. 📖 [The Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html) — mục *What data crosses the boundaries*.
</details>

**B6.** Theo Microsoft (*Common web application architectures*), "layer" khác "tier" thế nào?
A) Layer là phân tách logic; tier là phân tách triển khai vật lý
B) Hai từ đồng nghĩa
C) Layer là vật lý; tier là logic
D) Tier chỉ dùng cho database

<details><summary>Đáp án</summary>

**A.** Một ứng dụng N-layer vẫn có thể chạy trên một tier. 📖 [Common web application architectures](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) — mục *What are layers?*.
</details>

**B7.** Theo Microsoft, thứ nào thuộc **Application Core** trong Clean Architecture?
A) DbContext và Migration
B) Controller và Middleware
C) FileLogger và SmtpNotifier
D) Entities, Aggregates, Interfaces, Domain Services, Specifications, Domain Events

<details><summary>Đáp án</summary>

**D.** EF Core, logger, SMTP thuộc Infrastructure; controller/middleware thuộc UI. 📖 [Common web application architectures](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) — *Application Core types*.
</details>

**B8.** Microsoft nói gì về việc UI layer tham chiếu Infrastructure?
A) Bị cấm hoàn toàn
B) Có thể tham chiếu để nối DI, nhưng nên giới hạn tham chiếu thực sự trong composition root
C) Bắt buộc mọi controller dùng trực tiếp repository implementation
D) UI phải chứa DbContext

<details><summary>Đáp án</summary>

**B.** 📖 [Common web application architectures](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) — *UI Layer*.
</details>

**B9.** Theo README của NetArchTest, thư viện lấy cảm hứng từ đâu?
A) ArchUnit của Java
B) JUnit
C) SonarQube
D) Roslyn Analyzers

<details><summary>Đáp án</summary>

**A.** NetArchTest là fluent API để kiểm tra luật kiến trúc trong unit test. 📖 [NetArchTest](https://github.com/BenMorris/NetArchTest) — phần giới thiệu.
</details>

**B10.** Trong NetArchTest, `Should()` / `ShouldNot()` thuộc nhóm nào của API?
A) Predicates
B) Executors
C) Policies
D) Conditions

<details><summary>Đáp án</summary>

**D.** Predicates là `That/And/Or`; executors là `GetTypes/GetResult`. 📖 [NetArchTest](https://github.com/BenMorris/NetArchTest) — mục *Writing rules*.
</details>

**B11.** NetArchTest cho phép gom nhiều luật thành gì?
A) Một Pipeline
B) Một Policy (`Policy.Define(...).For(...).Add(...).Evaluate()`)
C) Một Specification
D) Một Saga

<details><summary>Đáp án</summary>

**B.** 📖 [NetArchTest](https://github.com/BenMorris/NetArchTest) — mục *Grouping rules into Policies*.
</details>

**B12.** Template `min-clean` của ardalis/CleanArchitecture dành cho trường hợp nào?
A) Hệ thống lớn, sống lâu, nhiều project
B) Chỉ dùng cho microservices
C) MVP và ứng dụng nhỏ: một project tổ chức theo vertical slice, ranh giới được canh bằng NsDepCop
D) Ứng dụng desktop

<details><summary>Đáp án</summary>

**C.** Bản đầy đủ `clean-arch` gồm Core, UseCases, Infrastructure, Web. 📖 [ardalis/CleanArchitecture](https://github.com/ardalis/CleanArchitecture) — mục *Getting Started*.
</details>
