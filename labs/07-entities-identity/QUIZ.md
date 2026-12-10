# Lab 07 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Hai entity bằng nhau khi nào?
A) Mọi thuộc tính giống nhau
B) Cùng kiểu và cùng Id
C) Cùng tham chiếu bộ nhớ
D) Cùng `ToString()`

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Entity là gì*; 🛠️ *Bước 1*.
</details>

**A2.** Bug "không tìm thấy đơn" trong ticket xảy ra vì sao?
A) Database bị mất dữ liệu
B) Mạng chậm
C) `orders.GetAsync(customer.Id)` — cả hai ID đều là `Guid` nên compiler không bắt được
D) Thiếu index

<details><summary>Đáp án</summary>

**C.** 📖 🎫; 🔍 *Bug 2*.
</details>

**A3.** Sau Lab 07, gọi `orders.GetAsync(customer.Id)` sẽ thế nào?
A) Lỗi biên dịch (CS1503) vì `CustomerId` không phải `OrderId`
B) Trả về null
C) Ném exception lúc chạy
D) Trả về đơn đầu tiên của khách

<details><summary>Đáp án</summary>

**A.** 📖 🔍 *Bug 2*; 🔭.
</details>

**A4.** Vì sao `GetHashCode` của entity chỉ dựa vào Id?
A) Vì Id ngắn hơn
B) Vì compiler bắt buộc
C) Vì thuộc tính không hash được
D) Vì thuộc tính thay đổi được; hash đổi thì object "lạc" khỏi `HashSet`/`Dictionary`

<details><summary>Đáp án</summary>

**D.** 📖 🔍 *Bug 1*; 🎤 câu 3.
</details>

**A5.** Bug "Loyalty cộng điểm 2 lần" bắt nguồn từ đâu?
A) Equality mặc định của class là tham chiếu → hai lần load cùng khách thành 2 phần tử trong `HashSet`
B) Lỗi làm tròn tiền
C) Khách có 2 email
D) Thiếu transaction

<details><summary>Đáp án</summary>

**A.** 📖 🎫; 💥.
</details>

**A6.** Vì sao `OrderId` là `readonly record struct`?
A) Vì struct nhanh hơn class trong mọi trường hợp
B) Không cấp phát heap, có sẵn equality theo giá trị, bất biến
C) Vì EF Core yêu cầu
D) Vì struct không có `default`

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Bug 2*.
</details>

**A7.** `default(OrderId)` có giá trị `Guid.Empty`. ShopFlow chặn nó lọt vào entity bằng cách nào?
A) Không chặn được
B) Dùng `[Required]`
C) Database từ chối
D) Constructor của `Entity<TId>` ném `DomainException` khi id là `default`

<details><summary>Đáp án</summary>

**D.** Test `An_entity_cannot_be_created_without_an_identity`. 📖 🔍 ghi chú; 🛠️ *Bước 1*.
</details>

**A8.** Ưu điểm chính của `Guid.CreateVersion7()` so với `Guid.NewGuid()` khi làm khoá chính?
A) Ngắn hơn
B) Không bao giờ trùng
C) 48 bit đầu là timestamp → gần tăng dần, index B-tree tốt hơn
D) Đọc được bằng mắt

<details><summary>Đáp án</summary>

**C.** 📖 🔍 bảng *Sinh ID ở đâu*.
</details>

**A9.** Hai `OrderId.New()` tạo trong **cùng một millisecond** có chắc được sắp đúng thứ tự không?
A) Có, luôn luôn
B) Không — Guid v7 chỉ có thứ tự theo millisecond, phần còn lại ngẫu nhiên
C) Có, nếu chạy trên Linux
D) Không bao giờ tạo được 2 ID trong 1 ms

<details><summary>Đáp án</summary>

**B.** Nên test dùng timestamp tường minh. 📖 🔍 ghi chú; 🧯.
</details>

**A10.** Lợi ích DDD của việc sinh ID trong domain (thay vì DB identity)?
A) Entity có ID ngay khi tạo → không có trạng thái "transient", raise event chứa ID trước khi lưu được
B) Không cần database
C) ID ngắn hơn
D) Tăng bảo mật mật khẩu

<details><summary>Đáp án</summary>

**A.** 📖 🔍 bảng *Sinh ID ở đâu*.
</details>

**A11.** Application layer của ShopFlow xử lý ID thế nào?
A) Dùng `OrderId` trong JSON
B) Không dùng ID
C) Dùng `int`
D) Command/DTO giữ `Guid`; handler chuyển `new OrderId(guid)` khi vào và `order.Id.Value` khi ra

<details><summary>Đáp án</summary>

**D.** 📖 🛠️ *Bước 3*.
</details>

**A12.** Test `The_domain_does_not_expose_raw_guids` kiểm tra gì?
A) Không có kiểu public nào trong Domain (trừ kiểu `*Id`) có property/parameter/return là `Guid`
B) Mọi Guid đều là v7
C) Không có Guid nào trong database
D) Order không có Id

<details><summary>Đáp án</summary>

**A.** 📖 🛠️ *Bước 3*.
</details>

**A13.** Vì sao không dùng `record` cho entity `Order`?
A) Record không có constructor
B) Record so sánh theo mọi giá trị — hai đơn khác nhau cùng nội dung sẽ bị coi là một
C) Record không có method
D) Record không kế thừa được

<details><summary>Đáp án</summary>

**B.** Test `Two_orders_are_never_equal_just_because_their_content_is_equal`. 📖 🧯.
</details>

**A14.** Câu hỏi giúp quyết định Entity hay VO là gì?
A) "Nó có nhiều thuộc tính không?"
B) "Nó có lưu vào database không?"
C) "Nếu mọi thuộc tính giống hệt, có phải cùng một thứ không?"
D) "Nó có method không?"

<details><summary>Đáp án</summary>

**C.** 📖 🔍 *Entity là gì*.
</details>

**A15.** Vì sao ShopFlow vẫn dùng `Entity<TId>` generic dù có lời cảnh báo "premature generalization"?
A) Vì mỗi aggregate có kiểu ID riêng (`OrderId`, `CustomerId`) — generic có lý do tồn tại thật
B) Vì generic luôn tốt hơn
C) Vì C# bắt buộc
D) Vì EF Core yêu cầu

<details><summary>Đáp án</summary>

**A.** 📖 🔍 *Base class Entity<TId>: nên hay không?*.
</details>

**A16.** Khi dùng lazy-loading proxy của EF Core, `GetType()` trong `Equals` có vấn đề gì?
A) Không có vấn đề
B) Chạy chậm
C) Trả về kiểu proxy (`Castle.Proxies.OrderProxy`) → cần "unproxy" trước khi so
D) Luôn trả về `object`

<details><summary>Đáp án</summary>

**C.** 📖 🛠️ *Bước 1* ghi chú.
</details>

**A17.** Thứ gì **không** nên đặt vào base class `Entity`?
A) Id
B) Equals/GetHashCode
C) Toán tử `==`
D) Audit (CreatedAt, UpdatedBy), soft delete, domain events dồn hết vào

<details><summary>Đáp án</summary>

**D.** Tránh God base class. 📖 🧯; 🎤 câu 5.
</details>

**A18.** Trong Break & Fix, xoá equality của `Entity<TId>` làm test nào đỏ?
A) `New_ids_are_guid_version_7`
B) `The_same_customer_loaded_twice_counts_once_in_a_set`
C) `Domain_does_not_depend_on_frameworks`
D) `Money_cannot_be_negative`

<details><summary>Đáp án</summary>

**B.** (cùng với `A_customer_who_changes_name_and_email_is_still_the_same_customer`). 📖 💥.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Theo Khorikov, vì sao dùng interface `IEntity` làm "base entity" thường là ý tồi?
A) Interface chạy chậm
B) Interface không chứa được logic (gây lặp code) và diễn tả quan hệ "can do" chứ không phải "is a"
C) C# không cho phép
D) EF Core không hỗ trợ interface

<details><summary>Đáp án</summary>

**B.** 📖 [Entity Base Class](https://enterprisecraftsmanship.com/posts/entity-base-class/) — *Interface as a base entity*.
</details>

**B2.** Khorikov nêu ba loại equality nào?
A) Reference, identifier, structural
B) Shallow, deep, partial
C) Strong, weak, soft
D) Static, dynamic, lazy

<details><summary>Đáp án</summary>

**A.** Entity dùng reference + identifier; structural thuộc về value object. 📖 [Entity Base Class](https://enterprisecraftsmanship.com/posts/entity-base-class/).
</details>

**B3.** Trong base class của Khorikov, hai entity **transient** (Id còn mặc định) có bằng nhau không?
A) Có, luôn luôn
B) Có, nếu cùng kiểu
C) Không — `Equals` trả false khi Id là mặc định
D) Ném exception

<details><summary>Đáp án</summary>

**C.** ShopFlow tránh hẳn tình huống này bằng cách sinh Guid v7 ngay khi tạo. 📖 [Entity Base Class](https://enterprisecraftsmanship.com/posts/entity-base-class/) — *Entity base class: the code*.
</details>

**B4.** Khorikov nhận xét gì về `Entity<T>` generic với `T Id`?
A) Bắt buộc phải dùng
B) Là premature generalization nếu project chỉ dùng một kiểu Id; chỉ thêm khi cần nhiều kiểu
C) Không biên dịch được
D) Chỉ dùng được với NHibernate

<details><summary>Đáp án</summary>

**B.** 📖 [Entity Base Class](https://enterprisecraftsmanship.com/posts/entity-base-class/) — *How you shouldn't implement base classes*.
</details>

**B5.** Khorikov cảnh báo base class entity có nguy cơ trở thành gì?
A) God Object
B) Singleton
C) Value Object
D) Anemic model

<details><summary>Đáp án</summary>

**A.** 📖 [Entity Base Class](https://enterprisecraftsmanship.com/posts/entity-base-class/) — *Summary*.
</details>

**B6.** Theo Microsoft, thuật ngữ "Seedwork" do ai đưa ra?
A) Eric Evans
B) Uncle Bob
C) Vaughn Vernon
D) Michael Feathers (Martin Fowler phổ biến)

<details><summary>Đáp án</summary>

**D.** Seedwork là tập nhỏ class tái sử dụng, chưa đến mức framework. 📖 [Seedwork](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/seedwork-domain-model-base-classes-interfaces).
</details>

**B7.** Thư mục SeedWork của eShopOnContainers **không** chứa thứ nào sau đây?
A) `Entity`
B) `ValueObject`
C) `OrderController`
D) `IUnitOfWork`

<details><summary>Đáp án</summary>

**C.** SeedWork gồm `Entity`, `ValueObject`, `Enumeration`, `IRepository`, `IUnitOfWork`. 📖 [Seedwork](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/seedwork-domain-model-base-classes-interfaces).
</details>

**B8.** `Entity` của eShop dùng method nào để biết entity chưa được lưu?
A) `IsNew()`
B) `IsTransient()` — kiểm tra Id bằng giá trị mặc định
C) `IsDirty()`
D) `IsAttached()`

<details><summary>Đáp án</summary>

**B.** 📖 [Seedwork](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/seedwork-domain-model-base-classes-interfaces) — *The custom Entity base class*.
</details>

**B9.** Theo Microsoft (Seedwork), interface repository được đặt ở đâu và theo pattern nào?
A) Ở domain model layer, implement ở infrastructure — pattern Separated Interface
B) Ở API layer
C) Ở infrastructure, implement ở domain
D) Ở test project

<details><summary>Đáp án</summary>

**A.** 📖 [Seedwork](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/seedwork-domain-model-base-classes-interfaces) — *Repository contracts*.
</details>

**B10.** Theo *Evans Classification*, entity là gì?
A) Đối tượng chỉ có ý nghĩa qua tổ hợp thuộc tính
B) Đối tượng không trạng thái
C) Đối tượng có danh tính riêng xuyên suốt thời gian và các cách biểu diễn khác nhau
D) Một bảng database

<details><summary>Đáp án</summary>

**C.** Fowler gọi chúng là reference objects; ví dụ Customer, Ship, Rental Agreement. 📖 [Evans Classification](https://martinfowler.com/bliki/EvansClassification.html).
</details>

**B11.** Theo tài liệu C# về `record`, vì sao record **không** phù hợp làm entity type của EF Core?
A) Record không có property
B) EF Core dựa vào equality tham chiếu, còn record so sánh theo giá trị
C) Record không serialize được
D) Record không có constructor

<details><summary>Đáp án</summary>

**B.** 📖 [Records — C# reference](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/record) — *Value equality*.
</details>

**B12.** Theo tài liệu C#, positional property của `record struct` (không `readonly`) thế nào?
A) Init-only
B) Chỉ đọc
C) Private
D) Mutable (đọc ghi được)

<details><summary>Đáp án</summary>

**D.** Vì vậy ID dùng `readonly record struct` (init-only). 📖 [Records — C# reference](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/record) — *Immutability*.
</details>
