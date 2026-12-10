# Lab 16 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** ShopFlow có bao nhiêu repository cho aggregate Order?
A) Một cho Order, một cho OrderLine
B) Một cho mỗi bảng
C) Một — cho aggregate root `Order`
D) Không có, dùng DbContext trực tiếp

<details><summary>Đáp án</summary>

**C.** 📖 🔍 *Repository ≠ Unit of Work*.
</details>

**A2.** Sau Lab 16, ai commit thay đổi xuống DB?
A) Mỗi repository
B) `IUnitOfWork.SaveChangesAsync`
C) Domain
D) Controller

<details><summary>Đáp án</summary>

**B.** 📖 🔍.
</details>

**A3.** Vì sao bỏ `SaveChangesAsync` khỏi các repository port?
A) Một use case có thể chạm nhiều aggregate; commit phải là một quyết định cho cả request, trong một transaction
B) Vì EF không hỗ trợ
C) Cho code ngắn hơn
D) Vì repository chỉ để đọc

<details><summary>Đáp án</summary>

**A.** Test `Repository_ports_have_no_save_method`. 📖 🔍.
</details>

**A4.** `OrderId` được lưu thế nào?
A) Owned entity
B) Complex type
C) JSON
D) Value converter: `id.Value` ↔ `new OrderId(value)`

<details><summary>Đáp án</summary>

**D.** 📖 🔍 bảng *Persistence ignorance*.
</details>

**A5.** Vì sao converter của `Sku` gọi `new Sku(value)` khi đọc?
A) Nhanh hơn
B) EF bắt buộc
C) Dữ liệu hỏng trong DB sẽ ném lỗi thay vì âm thầm tạo value object sai
D) Để bỏ qua validation

<details><summary>Đáp án</summary>

**C.** 📖 🔍.
</details>

**A6.** `Money` được map bằng gì trong solution?
A) Owned entity (`OwnsOne`)
B) Complex type (`ComplexProperty`)
C) Bảng riêng
D) Một cột string

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Complex type hay owned entity?*
</details>

**A7.** Vì sao map `Money` bằng owned entity bị lỗi khi đổi số lượng một dòng?
A) `OrderLine` mới (tạo bằng `with`) dùng lại cùng instance `Money`; owned entity có khoá ẩn nên EF tưởng nó chuyển sang chủ khác
B) Money âm
C) Thiếu migration
D) Currency sai

<details><summary>Đáp án</summary>

**A.** 📖 🔍.
</details>

**A8.** `Order.Lines` được lưu ở đâu?
A) Bảng `OrderLines`
B) Không lưu
C) Một cột `jsonb` `Lines` trong bảng `Orders` (complex collection)
D) Bảng `CartItems`

<details><summary>Đáp án</summary>

**C.** 📖 🔍 bảng mapping; 🔭.
</details>

**A9.** `Cart.Items` được map khác `Order.Lines` thế nào?
A) Giống hệt
B) Owned collection trong bảng riêng `CartItems`
C) Value converter
D) Không lưu

<details><summary>Đáp án</summary>

**B.** Để so sánh hai cách. 📖 🔍.
</details>

**A10.** `PriceQuote?` optional cần cấu hình gì thêm?
A) `IsRequired()`
B) Bảng riêng bắt buộc
C) `HasDiscriminator()` để phân biệt "không có báo giá" với báo giá có cột null
D) Không cần gì

<details><summary>Đáp án</summary>

**C.** 📖 🧯.
</details>

**A11.** Hai "nhượng bộ" domain cho EF trong lab là gì?
A) `public set` cho Status và Price
B) Constructor rỗng **private** cho `OrderLine` và `PriceQuote`
C) Thêm `virtual`
D) Attribute `[Key]`

<details><summary>Đáp án</summary>

**B.** 📖 🔍.
</details>

**A12.** `EfUnitOfWork` làm gì theo thứ tự?
A) Dispatch → commit
B) Commit → dispatch → pull
C) Chỉ commit
D) Commit → pull event của mọi aggregate đang track → dispatch

<details><summary>Đáp án</summary>

**D.** 📖 🔍 *Dispatch event sau khi commit*.
</details>

**A13.** Vì sao pull event **trước** khi dispatch?
A) Handler có thể gọi `SaveChangesAsync` lần nữa; event đã pull không thể bị dispatch hai lần
B) Nhanh hơn
C) EF bắt buộc
D) Để lưu event

<details><summary>Đáp án</summary>

**A.** 📖 🔍; test `Events_of_every_saved_aggregate_are_dispatched_after_the_commit`.
</details>

**A14.** Commit thất bại do trùng e-mail (unique index) thì sao?
A) Order vẫn được lưu
B) Không event nào được dispatch, và cả order cùng transaction cũng không được lưu
C) E-mail vẫn gửi
D) Chỉ customer bị bỏ

<details><summary>Đáp án</summary>

**B.** Test `When_the_commit_fails_nothing_is_dispatched_and_nothing_is_stored`.
</details>

**A15.** Đổi từ in-memory sang PostgreSQL cần sửa gì ở Domain/Application?
A) Mọi handler
B) Mọi aggregate
C) Không sửa — chỉ `AddInfrastructure(connectionString)` chọn adapter khác
D) Controller

<details><summary>Đáp án</summary>

**C.** 📖 🛠️ *Bước 4*.
</details>

**A16.** Vì sao test persistence load bằng **một DbContext khác** với DbContext đã lưu?
A) Cho nhanh
B) DbContext đầu đang track object, sẽ trả lại chính object đó; chỉ context mới chứng minh dữ liệu đi qua DB và quay về
C) EF bắt buộc
D) Không có lý do

<details><summary>Đáp án</summary>

**B.** Comment trong `OrderPersistenceTests`.
</details>

**A17.** Break & Fix: thêm `public set` cho `Order.Status` làm đỏ test nào?
A) `Order_state_can_only_change_through_its_methods`
B) Test migration
C) Test pipeline
D) Không test nào

<details><summary>Đáp án</summary>

**A.** 📖 💥.
</details>

**A18.** Vì sao test Lab 16 chạy PostgreSQL thật thay vì in-memory?
A) Bắt buộc bởi xUnit
B) In-memory nhanh hơn
C) Lỗi mapping, constraint, dịch LINQ→SQL, transaction chỉ lộ ra trên DB thật
D) Không có lý do

<details><summary>Đáp án</summary>

**C.** Comment `PostgresFixture`; `InMemoryUnitOfWork` không có transaction.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Theo Microsoft (*Design the infrastructure persistence layer*), EF `DbContext` cài đặt pattern nào?
A) Chỉ Repository
B) Chỉ Unit of Work
C) Cả Repository và Unit of Work
D) Không pattern nào

<details><summary>Đáp án</summary>

**C.** 📖 [Design the infrastructure persistence layer](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-design).
</details>

**B2.** Cùng bài: điều gì **không** nên làm?
A) Một repository cho mỗi aggregate
B) Tạo repository cho mỗi bảng trong DB
C) Đặt interface repository ở domain
D) Dùng Unit of Work

<details><summary>Đáp án</summary>

**B.** 📖 [Design the infrastructure persistence layer](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-design) — *Define one repository per aggregate*.
</details>

**B3.** Cùng bài: query (không đổi state) có bắt buộc đi qua repository?
A) Có, luôn luôn
B) Không — có thể đi kênh khác, ví dụ query CQRS bằng Dapper
C) Chỉ qua DbContext
D) Chỉ qua stored procedure

<details><summary>Đáp án</summary>

**B.** Lab 17 làm đúng điều này. 📖 [Design the infrastructure persistence layer](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-design).
</details>

**B4.** Theo bài *EF Core persistence layer*, vì sao dùng `IReadOnlyCollection<T>` + field `List<T>` private?
A) Nhanh hơn
B) EF chỉ hỗ trợ kiểu này
C) `ICollection<T>` public cho phép ngoài aggregate thêm/xoá phần tử — trái với khuyến nghị DDD
D) Để serialize JSON

<details><summary>Đáp án</summary>

**C.** 📖 [Implement the persistence layer with EF Core](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-implementation-entity-framework-core).
</details>

**B5.** Cùng bài: vì sao ưu tiên Fluent API hơn Data Annotations?
A) Annotation phải đặt trên class entity — xâm phạm domain model hơn; Fluent API giữ entity sạch
B) Annotation chậm
C) Annotation không còn hỗ trợ
D) Fluent API ngắn hơn

<details><summary>Đáp án</summary>

**A.** 📖 [Implement the persistence layer with EF Core](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-implementation-entity-framework-core) — *Data Annotations versus Fluent API*.
</details>

**B6.** Cùng bài: lifetime khuyến nghị cho DbContext?
A) Singleton
B) Transient
C) Scoped — mặc định của `AddDbContext`; không nên Transient hay Singleton
D) Tuỳ ý

<details><summary>Đáp án</summary>

**C.** 📖 [Implement the persistence layer with EF Core](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-implementation-entity-framework-core) — *DbContext and IUnitOfWork instance lifetime*.
</details>

**B7.** Theo *EF Core — Complex types*, điểm khác biệt chính giữa complex type và owned type?
A) Complex type có khoá ẩn
B) Owned type không lưu được
C) Giống nhau hoàn toàn
D) Complex type có ngữ nghĩa giá trị, không identity; owned type có khoá ẩn và ngữ nghĩa tham chiếu

<details><summary>Đáp án</summary>

**D.** 📖 [Complex types](https://learn.microsoft.com/en-us/ef/core/modeling/complex-types) — *Complex types vs. owned entity types*.
</details>

**B8.** Cùng trang: có được gán **cùng một instance** cho nhiều property không?
A) Được với complex type; không với owned type
B) Được với owned type
C) Không bao giờ
D) Chỉ với JSON

<details><summary>Đáp án</summary>

**A.** Chính là lỗi lab gặp với `OrderLine`. 📖 [Complex types](https://learn.microsoft.com/en-us/ef/core/modeling/complex-types).
</details>

**B9.** Cùng trang: collection complex type trên DB quan hệ (EF Core 10) được lưu thế nào?
A) Bảng riêng
B) Một cột JSON (`ToJson`)
C) Không hỗ trợ
D) Nhiều cột phẳng

<details><summary>Đáp án</summary>

**B.** 📖 [Complex types](https://learn.microsoft.com/en-us/ef/core/modeling/complex-types) — *Collections of complex types*.
</details>

**B10.** Cùng trang khuyến nghị complex type nên như thế nào?
A) Mutable, có setter public
B) Bất biến (ví dụ `record` thay bằng `with`)
C) Có khoá
D) Là struct bắt buộc

<details><summary>Đáp án</summary>

**B.** 📖 [Complex types](https://learn.microsoft.com/en-us/ef/core/modeling/complex-types) — *Mutability*.
</details>

**B11.** Theo *EF Core — Backing fields*, mặc định EF đọc/ghi qua đâu khi có backing field?
A) Luôn qua property
B) Qua constructor
C) Luôn qua backing field, không qua property
D) Qua reflection setter public

<details><summary>Đáp án</summary>

**C.** 📖 [Backing fields](https://learn.microsoft.com/en-us/ef/core/modeling/backing-field) — *Field and property access*.
</details>

**B12.** Theo *EF Core — Value conversions*, đâu là một giới hạn của value converter?
A) Không dùng được với enum
B) Một conversion không thể trải ra nhiều cột
C) Không dùng với string
D) Phải viết class riêng

<details><summary>Đáp án</summary>

**B.** Vì vậy `Money` (2 giá trị) dùng complex type, không dùng converter. 📖 [Value conversions](https://learn.microsoft.com/en-us/ef/core/modeling/value-conversions) — *Limitations*.
</details>
