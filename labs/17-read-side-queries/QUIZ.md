# Lab 17 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Vì sao query không nên đi qua repository/aggregate?
A) Repository chậm
B) Aggregate để bảo vệ invariant khi thay đổi; đọc chỉ cần projection đúng hình dạng màn hình
C) EF không cho phép
D) Repository không có hàm đọc

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Ghi và đọc có nhu cầu khác nhau*.
</details>

**A2.** `IOrderReadModel` nằm ở tầng nào?
A) Domain
B) Api
C) Application — nói bằng DTO, Infrastructure cài đặt
D) Test

<details><summary>Đáp án</summary>

**C.** 📖 🔍 *Read model là một port*.
</details>

**A3.** Một trang danh sách trong solution tốn bao nhiêu câu SQL?
A) 1
B) 2 — `COUNT` + một `SELECT … LIMIT`
C) 1 + số dòng
D) Tuỳ pageSize

<details><summary>Đáp án</summary>

**B.** Test `A_page_costs_two_SQL_commands_whatever_its_size`.
</details>

**A4.** Cách "tái sử dụng repository" trong Break & Fix gây ra vấn đề gì?
A) N+1: 1 câu lấy id + N câu load từng đơn, đọc cả jsonb Lines, track mọi aggregate
B) Sai kết quả
C) Không có vấn đề
D) Lỗi biên dịch

<details><summary>Đáp án</summary>

**A.** 📖 💥 — 3 test đỏ.
</details>

**A5.** Test nào bắt được việc đọc cột thừa?
A) `Reading_tracks_nothing`
B) `Newer_orders_come_first`
C) `The_list_reads_only_the_columns_it_shows`
D) `Query_handlers_never_use_repositories`

<details><summary>Đáp án</summary>

**C.** Kiểm SQL không chứa `"Lines"`.
</details>

**A6.** Làm sao test đếm được số câu SQL?
A) Đọc log bằng regex
B) `SqlRecorder` — một `DbCommandInterceptor` ghi lại mọi CommandText
C) Hỏi PostgreSQL
D) Stopwatch

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 3*.
</details>

**A7.** Vì sao không viết `o.Id.Value` trong `Select` trước `ToListAsync`?
A) Chậm
B) Sai kiểu
C) EF không dịch được thành viên của property có value converter sang SQL
D) Không có lý do

<details><summary>Đáp án</summary>

**C.** Chọn `o.Id`, unwrap trong bộ nhớ. 📖 🔍 *Value object và LINQ*.
</details>

**A8.** `o.Price!.Subtotal.Amount` có dịch được sang SQL không?
A) Có — thành viên complex type là cột thật (`SubtotalAmount`)
B) Không
C) Chỉ với JSON
D) Chỉ khi tracking

<details><summary>Đáp án</summary>

**A.** 📖 🔍.
</details>

**A9.** Vì sao ép `(decimal?)` cho các phần giá trong projection?
A) Cho đẹp
B) Đơn nháp không có báo giá → cột NULL
C) PostgreSQL bắt buộc
D) Để làm tròn

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 2*; 🧯.
</details>

**A10.** Danh sách được sắp theo gì?
A) Email
B) Không sắp
C) Ngẫu nhiên
D) `Id` giảm dần (Guid v7, tăng theo thời gian)

<details><summary>Đáp án</summary>

**D.** 📖 🔍 *Phân trang an toàn*.
</details>

**A11.** Hai đơn tạo trong cùng mili-giây thì sao?
A) Lỗi trùng khoá
B) Thứ tự giữa chúng bất kỳ nhưng ổn định — phân trang vẫn không trùng, không sót
C) Bị mất một đơn
D) Luôn đúng thứ tạo

<details><summary>Đáp án</summary>

**B.** Test `Walking_the_pages_returns_every_order_exactly_once`.
</details>

**A12.** `pageSize=100000` được xử lý ở đâu?
A) Database
B) Controller
C) `ListOrdersQueryValidator` → 400 `validation.failed` trước khi chạm DB
D) Không xử lý

<details><summary>Đáp án</summary>

**C.** 📖 🛠️ *Bước 1*.
</details>

**A13.** Vì sao `ListOrdersQuery` trả `Result<PagedResult<…>>` thay vì `PagedResult` trần?
A) Để `ValidationBehavior` trả được lỗi thay vì ném exception
B) Bắt buộc bởi EF
C) Cho JSON đẹp hơn
D) Không có lý do

<details><summary>Đáp án</summary>

**A.** Xem Lab 15. 📖 🛠️ *Bước 1*.
</details>

**A14.** Test convention mới của Lab 17 là gì?
A) `Repository_ports_have_no_save_method`
B) `Query_handlers_never_use_repositories`
C) `Every_command_has_an_input_validator`
D) `Domain_does_not_depend_on_frameworks`

<details><summary>Đáp án</summary>

**B.** 📖 🔍.
</details>

**A15.** Màn chi tiết đơn (`GetByIdAsync`) đọc thế nào?
A) Qua repository, có tracking
B) Projection không có lines
C) Không đọc
D) Đọc cả dòng (cần mọi thông tin) nhưng `AsNoTracking`, qua read model

<details><summary>Đáp án</summary>

**D.** 📖 🛠️ *Bước 3*.
</details>

**A16.** `PagedResult.TotalPages` với 25 đơn, pageSize 10?
A) 2
B) 3
C) 25
D) 10

<details><summary>Đáp án</summary>

**B.** Test `Walking_the_pages_returns_every_order_exactly_once`.
</details>

**A17.** "Tái sử dụng write model để đọc cho DRY" — lab kết luận gì?
A) Luôn tốt
B) Bắt buộc trong DDD
C) DRY sai chỗ: đọc và ghi có nhu cầu khác nhau
D) Chỉ sai với PostgreSQL

<details><summary>Đáp án</summary>

**C.** 📖 💥 bước 4.
</details>

**A18.** Vì sao ShopFlow back-office chọn offset pagination thay vì keyset?
A) Màn hình cần nhảy tới số trang; keyset chỉ next/previous
B) Keyset không chạy trên PostgreSQL
C) Offset luôn nhanh hơn
D) EF không hỗ trợ keyset

<details><summary>Đáp án</summary>

**A.** 📖 🔍 *Phân trang an toàn*.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Theo bài *CQRS reads* của Microsoft, vì sao query trong eShop được tách khỏi mô hình DDD?
A) Nhu cầu của query và transaction "khác nhau rất nhiều"; query idempotent nên tách khỏi luật domain được
B) Để dùng NoSQL
C) Do giới hạn EF
D) Để bảo mật

<details><summary>Đáp án</summary>

**A.** 📖 [CQRS reads](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/cqrs-microservice-reads).
</details>

**B2.** Cùng bài: ViewModel của query có được bỏ qua ranh giới aggregate?
A) Không bao giờ
B) Chỉ với Dapper
C) Có — có thể join dữ liệu từ nhiều bảng, nhiều aggregate
D) Chỉ với một aggregate

<details><summary>Đáp án</summary>

**C.** 📖 [CQRS reads](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/cqrs-microservice-reads) — *Use ViewModels specifically made for client apps*.
</details>

**B3.** Cùng bài: kết luận về dynamic ViewModel và DTO định nghĩa sẵn?
A) Dynamic tốt hơn cho API public
B) DTO định nghĩa sẵn tốt hơn cho API public và lâu dài; team eShop bắt đầu bằng dynamic rồi refactor sang DTO
C) Như nhau
D) Chỉ dùng dynamic

<details><summary>Đáp án</summary>

**B.** 📖 [CQRS reads](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/cqrs-microservice-reads) — *Dynamic versus static ViewModels*.
</details>

**B4.** Cùng bài: công cụ nào được dùng cho query trong eShop?
A) Chỉ stored procedure
B) GraphQL
C) OData
D) Dapper (micro ORM); bài cũng nói có thể dùng EF Core hay ADO.NET

<details><summary>Đáp án</summary>

**D.** 📖 [CQRS reads](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/cqrs-microservice-reads) — *Use Dapper as a micro ORM*.
</details>

**B5.** Theo *Tracking vs. No-Tracking*, query trả entity type mặc định có bị track không?
A) Có — mặc định là tracking
B) Không
C) Chỉ khi có Include
D) Chỉ trên SQL Server

<details><summary>Đáp án</summary>

**A.** 📖 [Tracking](https://learn.microsoft.com/en-us/ef/core/querying/tracking).
</details>

**B6.** Cùng trang: projection `new { Id = b.BlogId, b.Url }` có bị track?
A) Có
B) Không — kết quả không chứa entity type nên không có gì bị track
C) Chỉ Url
D) Tuỳ provider

<details><summary>Đáp án</summary>

**B.** 📖 [Tracking](https://learn.microsoft.com/en-us/ef/core/querying/tracking) — *Tracking and custom projections*.
</details>

**B7.** Cùng trang: `AsNoTrackingWithIdentityResolution()` khác `AsNoTracking()` thế nào?
A) Không khác
B) Có track vào context
C) Vẫn không track, nhưng trả cùng instance cho cùng entity (dùng change tracker độc lập)
D) Chỉ cho keyless entity

<details><summary>Đáp án</summary>

**C.** 📖 [Tracking](https://learn.microsoft.com/en-us/ef/core/querying/tracking) — *Identity resolution*.
</details>

**B8.** Theo *EF Core — Pagination*, cảnh báo quan trọng nhất về thứ tự là gì?
A) Luôn sắp theo tên
B) Không cần sắp
C) Chỉ sắp khi dùng keyset
D) Dù phân trang kiểu gì, thứ tự phải duy nhất hoàn toàn — DB không tự sắp, kể cả theo khoá chính

<details><summary>Đáp án</summary>

**D.** 📖 [Pagination](https://learn.microsoft.com/en-us/ef/core/querying/pagination).
</details>

**B9.** Cùng trang: nhược điểm của offset pagination?
A) DB vẫn phải xử lý các dòng bị bỏ qua (tải tăng theo số dòng skip), và thay đổi đồng thời có thể gây trùng/sót
B) Không nhảy trang được
C) Không hỗ trợ trên EF
D) Cần index đặc biệt

<details><summary>Đáp án</summary>

**A.** 📖 [Pagination](https://learn.microsoft.com/en-us/ef/core/querying/pagination) — *Offset pagination*.
</details>

**B10.** Cùng trang: hạn chế của keyset pagination?
A) Chậm
B) Không hỗ trợ truy cập ngẫu nhiên (nhảy tới trang bất kỳ)
C) Không dùng được index
D) Bị ảnh hưởng mạnh bởi thay đổi đồng thời

<details><summary>Đáp án</summary>

**B.** 📖 [Pagination](https://learn.microsoft.com/en-us/ef/core/querying/pagination) — *Keyset pagination*.
</details>

**B11.** Theo *Efficient querying*, lazy loading gây ra vấn đề gì và nên làm gì?
A) Không có vấn đề
B) Tốn bộ nhớ; nên tắt tracking
C) N+1 — nên tránh, dùng eager loading (`Include`) hoặc projection
D) Sai dữ liệu; nên dùng raw SQL

<details><summary>Đáp án</summary>

**C.** 📖 [Efficient querying](https://learn.microsoft.com/en-us/ef/core/performance/efficient-querying) — *Beware of lazy loading*.
</details>

**B12.** Cùng trang: vì sao vấn đề hiệu năng thường chỉ lộ ra ở production?
A) Production dùng DB khác
B) Database test thường có rất ít dữ liệu
C) Log bị tắt
D) Do Docker

<details><summary>Đáp án</summary>

**B.** Vì vậy lab đếm số SQL thay vì đo thời gian. 📖 [Efficient querying](https://learn.microsoft.com/en-us/ef/core/performance/efficient-querying) — *Limit the resultset size*.
</details>
