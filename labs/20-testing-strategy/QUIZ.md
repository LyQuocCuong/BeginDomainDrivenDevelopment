# Lab 20 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Tầng nào của ShopFlow có nhiều test nhất?
A) API + PostgreSQL
B) Infrastructure
C) Domain (181 test, chạy mili-giây)
D) Architecture

<details><summary>Đáp án</summary>

**C.** 📖 🔍 *Test pyramid*.
</details>

**A2.** Luật "hoàn tiền không vượt số đã trả" nên được test ở đâu?
A) Ở Domain (tầng thấp nhất có thể). API chỉ cần kiểm tra lỗi đi ra thành 409
B) Chỉ ở test API
C) Ở mọi tầng, lặp lại
D) Không cần test

<details><summary>Đáp án</summary>

**A.** 📖 🔍.
</details>

**A3.** Test Application thay database bằng gì?
A) EF Core in-memory provider
B) SQLite
C) Mock `DbSet`
D) Fake viết tay ở **port** (repository/read model in-memory)

<details><summary>Đáp án</summary>

**D.** 📖 🔍 *Vì sao "test xanh mà production đỏ"*.
</details>

**A4.** Vì sao EF in-memory provider để lọt lỗi "could not be translated"?
A) Nó chạy query kiểu LINQ-to-Objects, không dịch sang SQL
B) Nó chậm
C) Nó bắt buộc phải dùng Docker
D) Nó không hỗ trợ async

<details><summary>Đáp án</summary>

**A.** 📖 🔍.
</details>

**A5.** Điều gì ngăn người khác thêm EF InMemory provider vào project?
A) Code review
B) Architecture test `No_project_uses_the_EF_Core_in_memory_provider`
C) License
D) Không có gì

<details><summary>Đáp án</summary>

**B.**
</details>

**A6.** Object Mother trong lab là gì?
A) `OrderBuilder`
B) `PostgresApi`
C) `CustomerMother`: vài khách hàng mẫu có tên (Linh, An) và `Unique()` cho DB thật
D) `ResultAssertions`

<details><summary>Đáp án</summary>

**C.** 📖 🔍 *Test Data Builder vs Object Mother*.
</details>

**A7.** Vì sao `OrderBuilder` gọi method thật (`Place`, `ConfirmPayment`, `Refund`) thay vì set field?
A) Để chậm hơn
B) Để không bao giờ dựng ra một đơn mà domain từ chối
C) Vì field là public
D) Để dùng reflection

<details><summary>Đáp án</summary>

**B.** 📖 🔍.
</details>

**A8.** Vì sao test Infrastructure dùng `CustomerMother.Unique()`?
A) DB dùng chung trong collection và Email có unique index
B) Cho đẹp
C) Vì Linh là khách Gold
D) Để chạy nhanh hơn

<details><summary>Đáp án</summary>

**A.** 📖 🧯.
</details>

**A9.** `ShopFlow.TestKit` là loại project gì?
A) Project test có chứa test
B) Class library dùng chung (`IsTestProject=false`), được 4 project test tham chiếu
C) Project console
D) Một phần của src

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 3*.
</details>

**A10.** Trong `start/`, vì sao 3 test của `PostgresApiTests` đã xanh?
A) Postgres đã được cấu hình
B) Test bị Skip
C) Thiếu connection string nên API âm thầm chạy trên adapter in-memory
D) Do cache

<details><summary>Đáp án</summary>

**C.** Vì vậy cần `The_api_under_test_really_talks_to_PostgreSQL`. 📖 🛠️ *Bước 2*.
</details>

**A11.** Container Postgres mới tạo là DB rỗng. Làm sao để có bảng?
A) Program tự migrate trong mọi môi trường
B) Chạy script tay
C) EnsureCreated
D) `MigrateAsync()` trong `InitializeAsync` của fixture, dùng cùng migration với production

<details><summary>Đáp án</summary>

**D.** 📖 🛠️ *Bước 2*.
</details>

**A12.** Lệnh nào chạy vòng test nhanh không cần Docker?
A) `dotnet test -- --filter-not-trait "Category=Integration" --ignore-exit-code 8`
B) `dotnet test --fast`
C) `dotnet test --no-docker`
D) `dotnet build`

<details><summary>Đáp án</summary>

**A.** 📖 🛠️ *Bước 4*.
</details>

**A13.** Exit code 8 của Microsoft.Testing.Platform nghĩa là gì?
A) Test fail
B) Không có test nào chạy (zero tests)
C) Docker lỗi
D) Timeout

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 4*.
</details>

**A14.** Project Infrastructure.Tests được đánh dấu Integration bằng cách nào?
A) Gắn `[Trait]` trên từng method
B) Đặt tên file
C) `[assembly: Trait("Category", "Integration")]`
D) Không đánh dấu

<details><summary>Đáp án</summary>

**C.**
</details>

**A15.** Break & Fix (`o.CustomerId.Value == customer`) cho kết quả gì?
A) Vòng nhanh 271/271 xanh, vòng integration đỏ 7 test
B) Mọi test đỏ
C) Không test nào đỏ
D) Lỗi biên dịch

<details><summary>Đáp án</summary>

**A.** 📖 💥.
</details>

**A16.** Cách fix đúng cho Break & Fix là gì?
A) Thêm `AsEnumerable()` trước `Where`
B) So sánh cả value object: `o.CustomerId == new CustomerId(customer)`
C) Bỏ filter
D) Chuyển sang EF InMemory

<details><summary>Đáp án</summary>

**B.** `AsEnumerable()` sẽ kéo **mọi** đơn về bộ nhớ. 📖 💥.
</details>

**A17.** `PostgresApiTests` có bao nhiêu test, và vì sao lại ít như vậy?
A) 100, để phủ mọi luật
B) 0
C) 4 hành trình. Tầng cao chỉ kiểm tra các mảnh ghép khớp nhau, còn luật đã được test ở tầng thấp
D) 1

<details><summary>Đáp án</summary>

**C.** 📖 🔍; 🛠️ *Bước 3*.
</details>

**A18.** Có nên mock aggregate trong unit test?
A) Có, luôn luôn
B) Không. Aggregate là logic thuần nên test trực tiếp, chỉ fake ở ranh giới I/O
C) Chỉ mock Value Object
D) Chỉ khi có DB

<details><summary>Đáp án</summary>

**B.** 📖 🎤 câu 4.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Theo *EF Core — Choosing a testing strategy*, việc dùng in-memory provider làm database fake được đánh giá thế nào?
A) Recommended
B) Bắt buộc
C) "Highly discouraged"
D) Chỉ dùng trong production

<details><summary>Đáp án</summary>

**C.** 📖 [Choosing a testing strategy](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy) — *In-memory as a database fake*.
</details>

**B2.** Cùng trang: in-memory provider không hỗ trợ điều gì?
A) Transaction và raw SQL
B) LINQ
C) async
D) Entity

<details><summary>Đáp án</summary>

**A.** 📖 [Choosing a testing strategy](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy).
</details>

**B3.** Cùng trang: ví dụ khác biệt giữa SQL Server và SQLite được nêu là gì?
A) Kiểu ngày
B) SQL Server mặc định không phân biệt hoa thường, SQLite thì có
C) Tốc độ
D) Kích thước

<details><summary>Đáp án</summary>

**B.** 📖 [Choosing a testing strategy](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy) — *SQLite as a database fake*.
</details>

**B4.** Cùng trang: khi dùng repository pattern làm test double, repository nên trả về gì?
A) `IQueryable`
B) `DbSet`
C) `IEnumerable`, không lộ method trả về `IQueryable`
D) SQL string

<details><summary>Đáp án</summary>

**C.** 📖 [Choosing a testing strategy](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy) — *Repository pattern*.
</details>

**B5.** Theo *Integration tests in ASP.NET Core*, nếu một hành vi test được bằng cả unit test lẫn integration test thì sao?
A) Chọn integration test
B) Viết cả hai
C) Không test
D) Chọn unit test

<details><summary>Đáp án</summary>

**D.** 📖 [Integration tests](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests).
</details>

**B6.** Cùng trang: nếu không đặt environment thì SUT chạy ở môi trường nào?
A) Production
B) Development
C) Testing
D) Staging

<details><summary>Đáp án</summary>

**B.** Vì vậy ShopFlow đặt `UseEnvironment("Testing")` để không dùng connection string local. 📖 [Integration tests](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests) — *SUT environment*.
</details>

**B7.** Cùng trang: package `Microsoft.AspNetCore.Mvc.Testing` làm những gì?
A) Copy file `.deps`, đặt content root về project SUT, và cung cấp `WebApplicationFactory`
B) Chạy Docker
C) Tạo database
D) Sinh mock

<details><summary>Đáp án</summary>

**A.** 📖 [Integration tests](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests).
</details>

**B8.** Theo *The Practical Test Pyramid*, hai điều cần nhớ là gì?
A) Chỉ viết UI test; càng nhiều càng tốt
B) Viết test ở nhiều độ mịn khác nhau; càng lên cao càng ít test
C) Không viết unit test; dùng mock
D) Test chạy trên production; không dùng CI

<details><summary>Đáp án</summary>

**B.** 📖 [Practical Test Pyramid](https://martinfowler.com/articles/practical-test-pyramid.html) — *The Test Pyramid*.
</details>

**B9.** Cùng bài: anti-pattern nhiều test UI/end-to-end, ít unit test được gọi là gì?
A) Test diamond
B) Test hourglass
C) Test ice-cream cone
D) Test pyramid

<details><summary>Đáp án</summary>

**C.** 📖 [Practical Test Pyramid](https://martinfowler.com/articles/practical-test-pyramid.html).
</details>

**B10.** Cùng bài: nên viết integration test cho phần code nào?
A) Mọi chỗ có serialize hoặc deserialize dữ liệu
B) Chỉ getter
C) Chỉ UI
D) Không chỗ nào

<details><summary>Đáp án</summary>

**A.** 📖 [Practical Test Pyramid](https://martinfowler.com/articles/practical-test-pyramid.html) — *Integration Tests*.
</details>

**B11.** Theo Fowler (*Object Mother*), điểm yếu chính của Object Mother là gì?
A) Chậm
B) Không dùng chung được
C) Không tạo được đối tượng phức tạp
D) Nhiều test phụ thuộc vào dữ liệu chính xác của mother, nên đổi dữ liệu chuẩn rất khó

<details><summary>Đáp án</summary>

**D.** 📖 [Object Mother](https://martinfowler.com/bliki/ObjectMother.html).
</details>

**B12.** Theo trang *Testcontainers for .NET*, yêu cầu hệ thống của thư viện là gì?
A) SQL Server cài sẵn
B) Một container runtime tương thích Docker API
C) Kubernetes
D) Windows Server

<details><summary>Đáp án</summary>

**B.** 📖 [Testcontainers for .NET](https://dotnet.testcontainers.org/) — *System requirements*.
</details>
