# Lab 23 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Tuấn lo điều gì khi luật WELCOME-VIP được viết một lần bằng `if` lúc checkout và một lần bằng LINQ cho màn đếm khách?
A) Chạy chậm
B) Hai bản sẽ lệch nhau, nên Marketing thông báo cho một nhóm khách còn checkout lại giảm giá cho nhóm khác
C) Không test được
D) Vi phạm dependency rule

<details><summary>Đáp án</summary>

**B.** 📖 🎫 và 🔍 "Luật nghiệp vụ bị rải và bị nhân bản".
</details>

**A2.** Ý tưởng cốt lõi của Specification là gì?
A) Mỗi entity tự validate chính nó
B) Tách mô tả "khớp thế nào" ra khỏi đối tượng được đem ra kiểm tra
C) Thay repository
D) Lưu luật vào database

<details><summary>Đáp án</summary>

**B.** 📖 🔍.
</details>

**A3.** Trong lab, `PricingService` gọi `promotion.AppliesTo(candidate)` lúc checkout. Đó là công dụng nào của Specification?
A) Selection
B) Validation
C) Building to order
D) Subsumption

<details><summary>Đáp án</summary>

**B.** Kiểm tra **một** đối tượng trong RAM. 📖 🔍 bảng 3 công dụng.
</details>

**A4.** `GET /api/v1/promotions/welcome-vip/audience` đếm khách bằng spec. Đó là công dụng nào?
A) Validation
B) Selection
C) Building to order
D) Composite

<details><summary>Đáp án</summary>

**B.** 📖 🔍 và 🛠️ Bước 5.
</details>

**A5.** Vì sao `Specification<T>` khai báo `ToExpression()` là trừu tượng, còn `IsSatisfiedBy` chỉ compile expression đó?
A) Expression nhanh hơn Func
B) Chỉ một Expression mới được EF Core dịch sang SQL, và nó vẫn compile được để dùng trong RAM. Một luật chạy được ở cả hai nơi
C) Func không dùng được trong C# 14
D) Để có `Description`

<details><summary>Đáp án</summary>

**B.** 📖 🔍 bảng `Expression` hay `Func`.
</details>

**A6.** Ghép `And` bằng `Expression.AndAlso(left.Body, right.Body)` mà không làm gì thêm thì sao?
A) Chạy đúng
B) Cây có hai parameter khác nhau, `Compile()` ném "variable … referenced from scope '', but it is not defined", còn EF không dịch được
C) Lỗi compile C#
D) Chỉ sai khi `Or`

<details><summary>Đáp án</summary>

**B.** Phải dùng `ReplaceParameter`. 📖 🛠️ Bước 1, 🧯.
</details>

**A7.** `SpecificationTests` kiểm tra điều gì về **hình dạng** cây của một composite?
A) Có đúng 3 node
B) Chỉ có một parameter và không có `InvocationExpression`
C) Không có hằng số
D) Có `Description`

<details><summary>Đáp án</summary>

**B.** 📖 🔭.
</details>

**A8.** Trong cây luật của SF-2301, vai trò của `HasTier`, `IsFirstTimeBuyer`, `SubtotalOver` là gì?
A) Composite
B) Leaf (lá): luật nhỏ có tên, test riêng được
C) Client
D) Decorator

<details><summary>Đáp án</summary>

**B.** 📖 🔍 "Composite: luật lớn = cây của luật nhỏ".
</details>

**A9.** `IsVipMember` được dựng thế nào trong solution?
A) `c => c.Tier >= MembershipTier.Gold`
B) Lọc `MembershipTier.All` bằng `>=` **ở C#**, biến mỗi hạng thành `HasTier`, rồi ghép bằng `Or`
C) Một câu SQL viết tay
D) `c => c.Tier.Value >= 2`

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ Bước 2.
</details>

**A10.** Break & Fix 2: `c => c.Tier >= LowestVipTier` chạy trên PostgreSQL thì sao?
A) EF ném "could not be translated"
B) EF sinh `WHERE "Tier" >= 'Gold'`. PostgreSQL so sánh tên theo chữ cái nên Regular và Silver cũng lọt vào: kết quả sai, không có exception
C) Đúng như trong RAM
D) Trả về 0

<details><summary>Đáp án</summary>

**B.** Test integration báo `should be 2 but was 5`. 📖 💥 kịch bản 2.
</details>

**A11.** Break & Fix 1: `db.Customers.AsNoTracking().Count(specification.IsSatisfiedBy)` có kết quả gì?
A) Lỗi compile
B) EF ném lỗi translate
C) Số đếm **đúng**, nhưng `Enumerable.Count` chạy và EF tải toàn bộ bảng `Customers` về RAM. Chỉ test kiểm SQL mới bắt được
D) Đếm sai

<details><summary>Đáp án</summary>

**C.** 📖 💥 kịch bản 1.
</details>

**A12.** Vì sao `Promotion` tách `Audience` (về khách) khỏi `Eligibility` (đầy đủ)?
A) Cho đẹp
B) Tổng tiền đơn chỉ có lúc checkout, nên không đếm được bằng SQL. Phần về khách thì chạy được trên bảng `Customers`, và cùng object đó nằm trong `Eligibility`
C) Vì EF không hỗ trợ `And`
D) Để Lab 24 dùng

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ Bước 3.
</details>

**A13.** `Specification<T>.For<TOuter>(part)` dùng để làm gì?
A) Lặp qua danh sách
B) Tái sử dụng spec của một **phần** của candidate, ví dụ `Specification<Customer>` thành `Specification<PromotionCandidate>` qua `c => c.Customer`
C) Dịch sang SQL
D) Đổi tên spec

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ Bước 1.
</details>

**A14.** Đơn đúng **500.000 đ** của một khách Gold có được WELCOME-VIP không?
A) Có
B) Không: ticket nói "trên 500k", nên `SubtotalOver` dùng `>` và bảng quyết định có dòng biên này
C) Tuỳ coupon
D) Có nếu mua lần đầu

<details><summary>Đáp án</summary>

**B.** 📖 🔭 và `WelcomeVipPromotionTests`.
</details>

**A15.** Khách Gold có 3 đơn đã thanh toán, đơn 1.000.000 đ, không coupon. Discount và lý do là gì?
A) 50.000 đ, "Gold member 5%"
B) 100.000 đ, "Promotion WELCOME-VIP" (giảm giá không cộng dồn, lấy mức tốt nhất)
C) 150.000 đ, cả hai
D) 0

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ Bước 4.
</details>

**A16.** Vì sao `Quote` / `Order.Place` giờ nhận `Customer` thay vì `MembershipTier`?
A) Để Order sửa Customer
B) Luật khuyến mãi cần **lịch sử mua** (`PaidOrders`), không chỉ hạng. Order chỉ đọc Customer qua domain service, hai aggregate vẫn được lưu riêng
C) Vì EF yêu cầu
D) Vì smart enum không truyền được

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ Bước 4.
</details>

**A17.** Vì sao audience được đếm qua `ICustomerReadModel` chứ không qua `ICustomerRepository`?
A) Repository không có async
B) Quy ước từ Lab 17 (có architecture test): query handler không dùng repository. Spec dùng được ở read side
C) Read model nhanh hơn
D) Không có lý do

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ Bước 5.
</details>

**A18.** Khi nào **không nên** dựng một Specification?
A) Khi luật có AND/OR
B) Khi luật chỉ dùng một chỗ, ít đổi, không cần chạy bằng SQL. Một `if` là đủ
C) Khi có EF Core
D) Khi có Marketing

<details><summary>Đáp án</summary>

**B.** 📖 ⚖️ "Khi nào chọn cách nào".
</details>

## Phần B — Từ các link 📚

**B1.** Theo *Evans & Fowler — Specifications*, ba công dụng của Specification là gì?
A) Create, Read, Update
B) Selection, Validation, Building (construction) to order
C) Query, Command, Event
D) Filter, Sort, Page

<details><summary>Đáp án</summary>

**B.** 📖 [Specifications (PDF)](https://martinfowler.com/apsupp/spec.pdf).
</details>

**B2.** Bài báo mô tả **Hard Coded Specification** về bản chất giống pattern nào của Gang of Four?
A) Observer
B) Strategy
C) Singleton
D) Adapter

<details><summary>Đáp án</summary>

**B.** Mỗi luật là một đoạn code (một subclass). 📖 [Specifications (PDF)](https://martinfowler.com/apsupp/spec.pdf).
</details>

**B3.** Theo bài báo, Composite Specification dùng pattern nào để "đi con đường giữa" hard coded và parameterized?
A) Interpreter: lập trình viên cung cấp phần tử cơ bản và cách ghép, người dùng tự lắp
B) Visitor
C) Proxy
D) Builder

<details><summary>Đáp án</summary>

**A.** 📖 [Specifications (PDF)](https://martinfowler.com/apsupp/spec.pdf).
</details>

**B4.** **Subsumption** trong bài báo là gì?
A) Gộp hai bảng
B) So sánh hai specification để biết thoả spec này có kéo theo thoả spec kia không (`isGeneralizationOf`)
C) Xoá spec trùng
D) Cache kết quả

<details><summary>Đáp án</summary>

**B.** Bài báo nói nó đặc biệt hợp với Composite Specification. 📖 [Specifications (PDF)](https://martinfowler.com/apsupp/spec.pdf).
</details>

**B5.** Theo bài báo, nhược điểm chính của **Parameterized Specification** là gì?
A) Không chạy lúc runtime
B) Chỉ đổi được những tham số đã có. Tham số mới cần code mới, và nhiều tham số thì khó code, khó dùng
C) Không test được
D) Chậm

<details><summary>Đáp án</summary>

**B.** 📖 [Specifications (PDF)](https://martinfowler.com/apsupp/spec.pdf).
</details>

**B6.** Theo *Khorikov — Specification pattern: C# implementation*, vì sao `GenericSpecification<T>` (bọc một expression tuỳ ý) là "bad practice"?
A) Chậm
B) Nó chỉ là cái hộp chứa thông tin client truyền vào, tự nó không chứa tri thức domain nào
C) Không compile
D) EF không hỗ trợ generic

<details><summary>Đáp án</summary>

**B.** 📖 [Khorikov](https://enterprisecraftsmanship.com/posts/specification-pattern-c-implementation/).
</details>

**B7.** Khorikov khuyên kiểu trả về nào cho repository?
A) `IQueryable<T>`, cho linh hoạt
B) Không trả `IQueryable<T>` (lộ khái niệm DB, vi phạm DRY), mà dùng `IReadOnlyList` / `IReadOnlyCollection`
C) `dynamic`
D) `DataTable`

<details><summary>Đáp án</summary>

**B.** 📖 [Khorikov](https://enterprisecraftsmanship.com/posts/specification-pattern-c-implementation/).
</details>

**B8.** Trong cài đặt khuyên dùng của Khorikov, `IsSatisfiedBy` được viết thế nào?
A) Abstract, mỗi spec tự viết
B) Không virtual: compile `ToExpression()` rồi gọi delegate với entity
C) Gọi database
D) Dùng reflection

<details><summary>Đáp án</summary>

**B.** Giống lab, nhưng lab cache delegate đã compile. 📖 [Khorikov](https://enterprisecraftsmanship.com/posts/specification-pattern-c-implementation/).
</details>

**B9.** Theo *Refactoring.Guru — Composite*, ba vai trò chính (ngoài Client) là gì?
A) Subject, Observer, Event
B) Component, Leaf, Container (còn gọi là composite)
C) Context, Strategy, Factory
D) Handler, Chain, Request

<details><summary>Đáp án</summary>

**B.** 📖 [Composite](https://refactoring.guru/design-patterns/composite).
</details>

**B10.** Theo Refactoring.Guru, nhược điểm của Composite là gì?
A) Không đệ quy được
B) Khó đưa ra một interface chung cho các class có chức năng khác nhau quá nhiều
C) Vi phạm Open/Closed
D) Chỉ dùng được với UI

<details><summary>Đáp án</summary>

**B.** 📖 [Composite](https://refactoring.guru/design-patterns/composite).
</details>

**B11.** Theo *EF Core — Client vs. Server Evaluation*, EF làm gì khi một biểu thức trong `Where` không dịch được sang SQL?
A) Âm thầm tải hết dữ liệu và lọc ở client
B) Ném exception lúc chạy, vì đánh giá ở client chỗ đó có thể kéo toàn bộ dữ liệu về RAM
C) Bỏ qua điều kiện
D) Ghi warning rồi tiếp tục

<details><summary>Đáp án</summary>

**B.** Chỉ **projection cuối cùng** (`Select` trên cùng) mới được đánh giá ở client. 📖 [Client vs. Server Evaluation](https://learn.microsoft.com/en-us/ef/core/querying/client-eval).
</details>

**B12.** Theo cùng trang, muốn **cố ý** đánh giá ở client (dữ liệu nhỏ, operator không dịch được) thì làm gì?
A) Bật `ClientEvaluation = true`
B) Gọi `AsEnumerable` / `ToList` (hoặc `AsAsyncEnumerable` / `ToListAsync`) trước phần không dịch được
C) Dùng `FromSql`
D) Không thể

<details><summary>Đáp án</summary>

**B.** Cũng chính vì vậy mà `Func` (kịch bản 1) không ném lỗi: nó đã rơi sang LINQ to Objects. 📖 [Client vs. Server Evaluation](https://learn.microsoft.com/en-us/ef/core/querying/client-eval).
</details>
