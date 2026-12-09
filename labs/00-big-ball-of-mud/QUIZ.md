# Lab 00 — Quiz (30 câu)

> Làm **sau khi** học xong lab (README + trang Confluence) và đọc các link trong 📚. Mở file này ở **Markdown preview**
> (`Ctrl+Shift+V`) để đáp án được ẩn. Ghi đáp án ra giấy trước, rồi mới mở phần đáp án.
> **Phần A** (18 câu): kiến thức của lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.
> 📖 chỉ chỗ đọc lại; 🔍 🛠️ 💥 🔭 ✅ 🎤 🧯 là các mục trong [README](README.md).

## Phần A — Kiến thức của lab

**A1.** Đặc điểm nào mô tả đúng nhất một **Anemic Domain Model**?
A) Entity chỉ chứa dữ liệu với getter/setter công khai, còn luật nghiệp vụ nằm ở service/controller
B) Entity không có thuộc tính nào, chỉ có method
C) Mọi entity đều kế thừa từ một base class chung
D) Domain model được sinh tự động từ database

<details><summary>Đáp án</summary>

**A.** "Anemic" = thiếu máu: object có hình dạng domain model nhưng không có hành vi; logic chạy ra service. Trong
ShopFlow.Legacy, `Order` toàn `public set`, luật nằm ở 4 file. 📖 🔍 *Anemic Domain Model vs Rich Domain Model*.
</details>

**A2.** Trong `ShopFlow.Legacy`, vì sao đơn đã huỷ vẫn được giao?
A) `AdminController.Ship` không đọc trạng thái đơn
B) Database không lưu cột `Status`
C) `OrdersController.Cancel` ghi `"Canceled"` còn `AdminController.Ship` so sánh với `"Cancelled"`
D) Job giao hàng chạy trước khi khách huỷ

<details><summary>Đáp án</summary>

**C.** Hai cách viết khác nhau của cùng một khái niệm → điều kiện chặn không bao giờ đúng. Đây là triệu chứng của việc
**không có ngôn ngữ chung** và trạng thái là `string` tự do. 📖 🔍 bảng *Triệu chứng*; `solution/docs/rule-inventory.md` luật 6.
</details>

**A3.** Một **characterization test** khẳng định điều gì?
A) Hành vi đúng theo đặc tả nghiệp vụ
B) Hành vi hiện tại của hệ thống, kể cả bug
C) Hiệu năng tối thiểu của API
D) Độ bao phủ code tối thiểu

<details><summary>Đáp án</summary>

**B.** Characterization test (Michael Feathers) "chụp" hành vi đang có để làm lưới an toàn khi refactor; muốn sửa bug có
chủ đích thì cập nhật test đó. 📖 🛠️ *Bước 2*.
</details>

**A4.** Bạn thêm kiểm tra tồn kho vào `OrdersController.Create`. Điều gì vẫn xảy ra?
A) Không còn cách nào bán quá tồn kho
B) Test `SF1001_bug1b` (marketplace) chuyển sang đỏ
C) App không build được
D) Đơn từ marketplace vẫn bán quá tồn kho, và hai request đồng thời vẫn có thể cùng vượt qua bước kiểm tra

<details><summary>Đáp án</summary>

**D.** Vá ở một cửa vào không chặn được các cửa khác (`ImportController`), và kiểm tra rồi mới trừ (check-then-act) vẫn
hở khi có đồng thời. Luật cần một "nhà" duy nhất. 📖 💥 *Break & Fix*.
</details>

**A5.** Tính theo luật đúng của Marketing: 1 AirPods 5.000.000đ, coupon 10%, phí ship 30.000đ. Tổng tiền đúng là?
A) 4.527.000đ
B) 4.530.000đ
C) 4.500.000đ
D) 5.030.000đ

<details><summary>Đáp án</summary>

**B.** Coupon chỉ giảm trên tiền hàng: 5.000.000 × 0,9 + 30.000 = 4.530.000. Legacy giảm cả phí ship nên ra 4.527.000.
📖 🛠️ *Bước 2*, luật 4 trong rule inventory.
</details>

**A6.** "Transaction Script" (Fowler, PoEAA) là gì?
A) Tổ chức logic thành các thủ tục, mỗi thủ tục xử lý trọn một use case trên dữ liệu
B) Một script SQL chạy trong transaction
C) Một loại stored procedure của SQL Server
D) Cách gọi tắt của Unit of Work

<details><summary>Đáp án</summary>

**A.** `OrderService.CreateOrderAsync` là ví dụ: một thủ tục làm mọi việc của use case "đặt hàng". Nó không sai; nó
hỏng khi luật được chia sẻ giữa nhiều use case và bị lặp. 📖 🔍 ghi chú *Transaction Script*.
</details>

**A7.** Phát biểu nào **đúng** về DDD?
A) DDD là một framework .NET
B) Dùng Repository và Mediator là đang làm DDD
C) DDD bắt buộc phải dùng microservices
D) DDD đặt domain vào trung tâm, dev và domain expert cùng xây một mô hình + ngôn ngữ chung sống trong code

<details><summary>Đáp án</summary>

**D.** DDD là cách tiếp cận, không phải framework hay kiến trúc triển khai. Tactical pattern không kèm strategic design
chỉ là "DDD-lite". 📖 🔍 *DDD là gì — và không là gì*.
</details>

**A8.** Nhóm nào thuộc **Strategic Design**?
A) Entity, Value Object, Aggregate
B) Repository, Factory, Domain Service
C) Ubiquitous Language, Bounded Context, Context Map, Subdomain
D) Command, Query, Handler

<details><summary>Đáp án</summary>

**C.** Strategic design trả lời "chia hệ thống thế nào, ai sở hữu gì". Các khối như Entity, Aggregate, Repository thuộc
tactical design. 📖 🔍 bảng *Strategic vs Tactical*.
</details>

**A9.** Phần nào của ShopFlow **ít đáng** áp dụng DDD đầy đủ nhất?
A) Trang quản trị CRUD danh mục "Giới thiệu công ty"
B) Tính giá và khuyến mãi
C) Vòng đời đơn hàng
D) Giữ hàng trong kho khi thanh toán

<details><summary>Đáp án</summary>

**A.** CRUD đơn giản, ít luật → anemic/CRUD là đủ. Giá, khuyến mãi, trạng thái đơn là nơi luật phức tạp và là lợi thế
cạnh tranh. 📖 🔍 *Khi nào KHÔNG nên dùng DDD*.
</details>

**A10.** Trong legacy có bao nhiêu công thức tính `Order.Total` khác nhau?
A) 1
B) 2
C) 4
D) 3 (OrderService, OrdersController.ChangeAddress, ImportController)

<details><summary>Đáp án</summary>

**D.** Mỗi cửa vào tự tính lại tổng tiền theo cách riêng → `ChangeAddress` làm mất coupon. 📖 rule inventory luật 5.
</details>

**A11.** Vì sao `LegacyApp` tạo **một file SQLite riêng cho mỗi test**?
A) SQLite không hỗ trợ nhiều kết nối
B) Để test chạy nhanh hơn
C) Để mỗi test bắt đầu từ dữ liệu seed giống nhau và không ảnh hưởng nhau
D) Vì `WebApplicationFactory` bắt buộc như vậy

<details><summary>Đáp án</summary>

**C.** Test cô lập → kết quả lặp lại được (tồn kho iPhone luôn = 1 lúc bắt đầu). 📖 🛠️ *Bước 2*; 🧯 "Test lần 2 ra số khác".
</details>

**A12.** Lợi ích chính của **Rich Domain Model** so với Anemic trong ticket SF-1001 là gì?
A) Ít dòng code hơn
B) Luật nằm trong object nên mọi cửa vào (web, import, admin) đều buộc phải đi qua nó
C) Không cần database
D) Không cần viết test

<details><summary>Đáp án</summary>

**B.** Ví dụ `Order.Ship()` tự từ chối đơn đã huỷ — không cửa nào "quên" được luật. 📖 🔍 ví dụ code Rich.
</details>

**A13.** "Big Ball of Mud" được dùng để chỉ điều gì?
A) Một cơ sở dữ liệu quá lớn
B) Một microservice có quá nhiều endpoint
C) Một pattern tích hợp được khuyến nghị
D) Hệ thống không có cấu trúc rõ ràng, code mọc chồng chéo theo từng yêu cầu

<details><summary>Đáp án</summary>

**D.** Thuật ngữ của Foote & Yoder (1997). Nó còn xuất hiện như một "pattern" trong Context Mapping (Lab 04) để đánh
dấu vùng model kém chất lượng. 📖 🔍 *Big Ball of Mud*.
</details>

**A14.** Đúng hay sai: "Service Layer luôn là dấu hiệu của Anemic Domain Model."
A) Sai — service layer mỏng điều phối, gọi vào domain model giàu hành vi là hoàn toàn bình thường
B) Đúng — DDD cấm service
C) Đúng — chỉ controller được gọi domain
D) Sai — vì DDD không có khái niệm layer

<details><summary>Đáp án</summary>

**A.** Vấn đề không phải có service, mà là service **chứa luật nghiệp vụ** còn entity rỗng. Application service mỏng là
một phần của Clean Architecture (Lab 14). 📖 🔍; xem thêm link Fowler trong 📚.
</details>

**A15.** Theo rule inventory, luật nào **không nằm ở đâu cả** trong legacy?
A) Giá trên đơn là giá tại thời điểm đặt
B) Không được bán quá tồn kho
C) Đơn phải có ít nhất một dòng hàng
D) Miễn phí ship từ 3 sản phẩm

<details><summary>Đáp án</summary>

**B.** `OrderService` trừ kho mà không kiểm tra (comment "controller đã check"), import cũng vậy. Luật "chỉ đơn đã thanh
toán mới được giao" cũng không có nhà. 📖 rule inventory luật 1 và 8.
</details>

**A16.** Vì sao `Product` dùng chung cho catalog, kho và vận chuyển là một vấn đề?
A) EF Core không map được class lớn
B) SQLite giới hạn số cột
C) Một model phải phục vụ nhiều ngữ cảnh có nhu cầu khác nhau → thay đổi cho ngữ cảnh này làm vỡ ngữ cảnh khác
D) Không có vấn đề gì

<details><summary>Đáp án</summary>

**C.** Đây là lý do cần Bounded Context (Lab 03): mỗi context có model riêng của "sản phẩm". 📖 🔍 bảng *Triệu chứng*.
</details>

**A17.** Bạn muốn sửa bug 2 có chủ đích. Bạn làm gì với test `SF1001_bug2_...`?
A) Xoá test vì nó đang assert bug
B) Đổi test thành assert hành vi đúng (4.530.000đ), rồi sửa code cho test xanh
C) Đánh dấu `Skip` vĩnh viễn
D) Giữ nguyên test, sửa code — test đỏ là bình thường

<details><summary>Đáp án</summary>

**B.** Characterization test được cập nhật khi thay đổi hành vi **có chủ đích**; đây là thay đổi có kiểm soát. 📖 🎤 câu 5.
</details>

**A18.** Câu nào là **lý do hợp lệ** để không dùng DDD cho một phần hệ thống?
A) Team chưa quen với từ "Aggregate"
B) Domain phức tạp và hay thay đổi
C) Đó là core domain của công ty
D) Phần đó là CRUD đơn giản hoặc generic, mua/thuê được

<details><summary>Đáp án</summary>

**D.** DDD tốn chi phí; dành cho nơi độ phức tạp nghiệp vụ là rủi ro chính (thường là core domain). 📖 🔍 *Khi nào
KHÔNG nên dùng DDD*; 🎤 câu 2.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Theo bài *Domain Driven Design* của Martin Fowler, DDD đặc biệt phù hợp với loại domain nào?
A) Domain chủ yếu là CRUD
B) Domain phức tạp, nơi nhiều logic rối rắm cần được tổ chức
C) Domain chỉ có báo cáo
D) Domain thời gian thực, độ trễ thấp

<details><summary>Đáp án</summary>

**B.** Fowler viết cách tiếp cận này "particularly suited to complex domains" có nhiều logic lộn xộn cần tổ chức.
📖 [Domain Driven Design](https://martinfowler.com/bliki/DomainDrivenDesign.html) — đoạn thân bài.
</details>

**B2.** Bài *Domain Driven Design* (Fowler) cho biết sách của Evans giới thiệu "Evans Classification" gồm những gì?
A) Controller, Service, Repository
B) Model, View, Controller
C) Entities, Value Objects, Service Objects
D) Command, Query, Event

<details><summary>Đáp án</summary>

**C.** Cùng với Aggregates. Đây là các building block của tactical design. 📖
[Domain Driven Design](https://martinfowler.com/bliki/DomainDrivenDesign.html); xem thêm [Evans Classification](https://martinfowler.com/bliki/EvansClassification.html).
</details>

**B3.** Fowler gợi ý đọc gì **sau** sách của Evans, với trọng tâm strategic design?
A) Sách năm 2013 của Vaughn Vernon
B) *Clean Code*
C) *Refactoring*
D) *Design Patterns* (GoF)

<details><summary>Đáp án</summary>

**A.** Fowler coi sách Evans là thiết yếu, và sách 2013 của Vernon (*Implementing DDD*) là bước tiếp theo.
📖 [Domain Driven Design](https://martinfowler.com/bliki/DomainDrivenDesign.html) — mục *Further Reading*.
</details>

**B4.** Trong *Anemic Domain Model*, Fowler nói anemic model gây ra điều gì?
A) Chỉ tốn thêm RAM
B) Không ảnh hưởng gì nếu có unit test
C) Làm chậm database
D) Gánh mọi chi phí của domain model mà không nhận được lợi ích nào

<details><summary>Đáp án</summary>

**D.** Chi phí chính là O/R mapping; nó chỉ đáng khi dùng kỹ thuật OO mạnh để tổ chức logic phức tạp.
📖 [Anemic Domain Model](https://martinfowler.com/bliki/AnemicDomainModel.html).
</details>

**B5.** Theo đoạn Evans được trích trong bài *Anemic Domain Model*, Application Layer nên thế nào?
A) Chứa toàn bộ luật nghiệp vụ
B) Mỏng, không chứa luật nghiệp vụ hay tri thức domain
C) Truy cập trực tiếp database, bỏ qua domain
D) Giữ trạng thái của các đối tượng nghiệp vụ

<details><summary>Đáp án</summary>

**B.** Application layer "is kept thin", điều phối và uỷ thác cho domain objects. 📖
[Anemic Domain Model](https://martinfowler.com/bliki/AnemicDomainModel.html) — đoạn trích Evans.
</details>

**B6.** Đúng hay sai theo Fowler: "Có Service Layer tức là có Anemic Domain Model."
A) Đúng — service layer là anti-pattern
B) Sai — người ủng hộ Service Layer dùng nó cùng một domain model giàu hành vi
C) Đúng — chỉ khi dùng ORM
D) Sai — vì Service Layer chỉ dùng cho microservice

<details><summary>Đáp án</summary>

**B.** Anti-pattern là khi **mọi hành vi** bị kéo ra service, không phải bản thân service layer.
📖 [Anemic Domain Model](https://martinfowler.com/bliki/AnemicDomainModel.html).
</details>

**B7.** Theo Microsoft *Designing a DDD-oriented microservice*, nên áp DDD khi nào?
A) Cho mọi microservice
B) Chỉ khi dùng SQL Server
C) Chỉ khi microservice phức tạp với nhiều luật nghiệp vụ đáng kể; service CRUD có thể dùng cách đơn giản hơn
D) Chỉ khi có trên 10 developer

<details><summary>Đáp án</summary>

**C.** Phần mở đầu bài viết. 📖
[Designing a DDD-oriented microservice](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/ddd-oriented-microservice) — phần giới thiệu.
</details>

**B8.** Trong bài trên, hướng phụ thuộc giữa các layer của service Ordering (eShop) là?
A) Domain phụ thuộc Infrastructure
B) Domain phụ thuộc Application
C) Không layer nào phụ thuộc layer nào
D) Application phụ thuộc Domain và Infrastructure; Infrastructure phụ thuộc Domain; Domain không phụ thuộc layer nào

<details><summary>Đáp án</summary>

**D.** Domain là lõi, chỉ gồm POCO. (Lab 05 sẽ siết thêm theo Clean Architecture: Application không phụ thuộc
Infrastructure.) 📖 bài trên — mục *Layers in DDD microservices*.
</details>

**B9.** Cũng bài đó nói gì về Application layer?
A) Không được chứa luật nghiệp vụ hay tri thức domain, không giữ trạng thái domain
B) Là nơi chứa entity
C) Phải deploy tách riêng
D) Được phép gọi thẳng SQL

<details><summary>Đáp án</summary>

**A.** Application layer điều phối; luật ở domain layer. Layer là khái niệm logic, không liên quan cách deploy. 📖 bài
trên — mục *The application layer*.
</details>

**B10.** Theo *Design a microservice domain model* (Microsoft), với microservice CRUD rất đơn giản thì?
A) Vẫn bắt buộc dùng Aggregate
B) Anemic domain model có thể là đủ tốt, không đáng dùng các pattern DDD phức tạp hơn
C) Phải dùng Event Sourcing
D) Không được dùng ORM

<details><summary>Đáp án</summary>

**B.** Bài viết: "It really depends on what you are implementing"; Catalog của eShop là CRUD nên không dùng pattern DDD,
còn Ordering thì có. 📖 [Design a microservice domain model](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-domain-model) — mục *Rich domain model versus anemic domain model*.
</details>

**B11.** Cũng bài đó: điểm vào duy nhất để cập nhật một aggregate là?
A) Repository
B) Database trigger
C) Aggregate root
D) Controller

<details><summary>Đáp án</summary>

**C.** Aggregate root "should be the only entry point for updates to the aggregate" — đúng thứ ShopFlow.Legacy thiếu
(Lab 08). 📖 bài trên — mục *The Aggregate Root or Root Entity pattern*.
</details>

**B12.** Trang *DDD Reference* của Domain Language mô tả tài liệu này là gì?
A) Bản đầy đủ thay thế sách của Evans
B) Một khoá học video
C) Tài liệu chỉ dành cho .NET
D) Bản tóm tắt ngắn mọi định nghĩa và pattern trong sách Evans (cộng thêm 3 pattern mới), không chứa giải thích đầy đủ

<details><summary>Đáp án</summary>

**D.** Trang nói rõ nó bổ trợ cho sách, không chứa giải thích đầy đủ; các tóm tắt được đưa vào Creative Commons năm 2006.
📖 [DDD Reference](https://www.domainlanguage.com/ddd/reference/).
</details>
