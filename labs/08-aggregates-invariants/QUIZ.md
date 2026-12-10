# Lab 08 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Invariant là gì?
A) Một biến không đổi trong code
B) Điều kiện nghiệp vụ luôn đúng trước và sau mọi thao tác trên aggregate
C) Một hằng số cấu hình
D) Kiểm tra định dạng email

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Invariant là gì*.
</details>

**A2.** Aggregate Root có vai trò gì?
A) Là cửa ngõ duy nhất: bên ngoài chỉ tham chiếu và thay đổi aggregate qua root
B) Là bảng chính trong database
C) Là class cha của mọi entity
D) Là service điều phối

<details><summary>Đáp án</summary>

**A.** 📖 🔍 *Aggregate & Aggregate Root*.
</details>

**A3.** Bug của ticket SF-1104 xảy ra thế nào?
A) Database lỗi
B) Người dùng sửa HTML
C) Job đồng bộ gọi `order.Lines.Add(...)` thẳng vào danh sách, bỏ qua mọi luật
D) Mạng chập chờn

<details><summary>Đáp án</summary>

**C.** 📖 🎫.
</details>

**A4.** Vì sao `public IReadOnlyList<OrderLine> Lines => _lines;` vẫn chưa an toàn?
A) Vì `IReadOnlyList` chậm
B) Vì không có `Count`
C) Vì nó không serialize được
D) Vì object bên dưới vẫn là `List` — cast ngược về `List`/`ICollection` là sửa được

<details><summary>Đáp án</summary>

**D.** 📖 🔍 *Rò rỉ đóng gói*; 💥 bước 3.
</details>

**A5.** `_lines.AsReadOnly()` trả về gì và chặn sửa thế nào?
A) `ReadOnlyCollection<T>`: cast về `ICollection` có `IsReadOnly == true`, `Add` ném `NotSupportedException`
B) Một bản copy mới mỗi lần
C) `ImmutableList<T>`
D) `null`

<details><summary>Đáp án</summary>

**A.** 📖 🛠️ *Bước 1*; test `Lines_cannot_be_added_from_outside_the_aggregate`.
</details>

**A6.** Trong ShopFlow, aggregate `Order` gồm những gì?
A) Order, Customer, Product
B) Order và các OrderLine
C) Order và Payment
D) Mọi thứ có khoá ngoại tới Order

<details><summary>Đáp án</summary>

**B.** 📖 🔍 sơ đồ *Aggregate*.
</details>

**A7.** "Tell, Don't Ask" nghĩa là gì trong lab này?
A) Hỏi trạng thái trước khi gọi method
B) Không dùng exception
C) Gọi method nghiệp vụ của aggregate và để nó tự kiểm tra luật, thay vì caller hỏi trạng thái rồi tự quyết
D) Không được đọc property

<details><summary>Đáp án</summary>

**C.** 📖 🔍 *Tell, Don't Ask*.
</details>

**A8.** Thêm dòng thứ 21 bị từ chối. Trạng thái đơn sau đó thế nào?
A) Có 21 dòng
B) Bị xoá hết dòng
C) Chuyển sang Cancelled
D) Vẫn 20 dòng — thao tác bị từ chối không để lại gì

<details><summary>Đáp án</summary>

**D.** Always-valid. 📖 🔍 *Always-valid*; test `An_order_has_at_most_20_lines_and_a_rejected_line_changes_nothing`.
</details>

**A9.** Vì sao guard `MaxLines` đặt **sau** nhánh cộng dồn SKU đã có?
A) Để cộng thêm số lượng cho SKU cũ không bị từ chối oan khi đơn đã có 20 dòng
B) Để chạy nhanh hơn
C) Vì compiler bắt buộc
D) Không quan trọng

<details><summary>Đáp án</summary>

**A.** Test `Topping_up_an_existing_sku_does_not_count_as_a_new_line`. 📖 🛠️ *Bước 3*; 🧯.
</details>

**A10.** `EnsureDraft()` giúp gì?
A) Lưu đơn vào DB
B) Một guard dùng chung cho mọi thao tác trên dòng — luật "chỉ sửa khi Draft" nằm ở một chỗ
C) Tạo đơn nháp
D) Gửi email

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 2*; 🔭.
</details>

**A11.** Đơn nào **không** được đặt (Place)?
A) Đơn có 1 dòng 5.000.000 đ
B) Đơn có 20 dòng
C) Đơn có tổng 0 đồng
D) Đơn có 2 dòng khác SKU

<details><summary>Đáp án</summary>

**C.** 📖 🔍 bảng invariant; 🛠️ *Bước 3*.
</details>

**A12.** Gọi `Ship()` cho đơn đang AwaitingPayment thì sao?
A) Thành Shipped
B) Thành Paid
C) Không có gì xảy ra
D) Ném `DomainException` — chỉ đơn Paid mới được giao

<details><summary>Đáp án</summary>

**D.** 📖 🛠️ *Bước 4*; test `Only_a_paid_order_can_be_shipped`.
</details>

**A13.** `ChangeQuantity` cập nhật dòng thế nào?
A) Thay dòng bằng bản mới `line with { Quantity = ... }` vì OrderLine là VO
B) Sửa property `Quantity` của dòng
C) Xoá đơn tạo lại
D) Gọi database

<details><summary>Đáp án</summary>

**A.** 📖 🛠️ *Bước 2*.
</details>

**A14.** Khi nào nên dùng OrderLine là entity con (có `OrderLineId`) thay vì VO?
A) Không bao giờ
B) Khi cần tham chiếu từng dòng (đổi/trả từng dòng) hoặc một SKU có thể có nhiều dòng
C) Khi đơn có nhiều hơn 20 dòng
D) Khi dùng PostgreSQL

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *OrderLine: Value Object hay Entity con?*.
</details>

**A15.** Hệ quả "đơn vị load/lưu" của aggregate là gì?
A) Load cả aggregate, sửa, lưu cả aggregate trong một transaction
B) Load từng dòng riêng lẻ
C) Mỗi bảng một repository
D) Không cần transaction

<details><summary>Đáp án</summary>

**A.** 📖 🔍 *Aggregate & Aggregate Root*.
</details>

**A16.** Ranh giới aggregate nên được xác định theo tiêu chí nào?
A) Theo khoá ngoại trong database
B) Theo số lượng class
C) Theo invariant cần bảo vệ cùng nhau
D) Theo màn hình UI

<details><summary>Đáp án</summary>

**C.** 📖 🧯 hàng cuối (Lab 09 đi sâu).
</details>

**A17.** Test `Order_state_can_only_change_through_its_methods` kiểm tra điều gì?
A) Order không có public setter nào
B) Order có constructor public
C) Order có đúng 5 trạng thái
D) Order lưu được

<details><summary>Đáp án</summary>

**A.** 📖 test trong `OrderInvariantTests`.
</details>

**A18.** Khi số trạng thái và luật chuyển tăng lên, lab gợi ý hướng nào?
A) Thêm nhiều `if` hơn
B) Lưu trạng thái dạng string
C) Bỏ kiểm tra trạng thái
D) Cân nhắc State pattern hoặc state machine (Lab 21)

<details><summary>Đáp án</summary>

**D.** 📖 🛠️ *Bước 4*; 🎤 câu 5.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Fowler định nghĩa aggregate là gì?
A) Một bảng có nhiều cột
B) Một cụm domain object có thể được coi như một đơn vị duy nhất
C) Một collection generic như list hay map
D) Một microservice

<details><summary>Đáp án</summary>

**B.** Ví dụ: đơn hàng và các line item. 📖 [DDD_Aggregate — Fowler](https://martinfowler.com/bliki/DDD_Aggregate.html).
</details>

**B2.** Theo Fowler, tham chiếu từ bên ngoài aggregate nên trỏ tới đâu?
A) Chỉ tới aggregate root
B) Tới bất kỳ object nào
C) Tới database
D) Tới object con nhỏ nhất

<details><summary>Đáp án</summary>

**A.** Nhờ đó root đảm bảo được tính toàn vẹn. 📖 [DDD_Aggregate — Fowler](https://martinfowler.com/bliki/DDD_Aggregate.html).
</details>

**B3.** Fowler nói gì về transaction và aggregate?
A) Một transaction phải bao nhiều aggregate
B) Aggregate không liên quan transaction
C) Transaction không nên vượt qua ranh giới aggregate
D) Mỗi object con một transaction

<details><summary>Đáp án</summary>

**C.** Aggregate cũng là đơn vị cơ bản để load và save. 📖 [DDD_Aggregate — Fowler](https://martinfowler.com/bliki/DDD_Aggregate.html).
</details>

**B4.** Theo Fowler, list hay map có phải aggregate theo nghĩa DDD không?
A) Có, mọi collection đều là aggregate
B) Chỉ map là aggregate
C) Chỉ list là aggregate
D) Không — aggregate là khái niệm domain (đơn hàng, lượt khám, playlist), không phải collection chung chung

<details><summary>Đáp án</summary>

**D.** 📖 [DDD_Aggregate — Fowler](https://martinfowler.com/bliki/DDD_Aggregate.html).
</details>

**B5.** Loạt bài *Effective Aggregate Design* của Vernon gồm mấy phần và Part I bàn về gì?
A) 3 phần; Part I bàn về việc mô hình hoá một aggregate
B) 2 phần; Part I bàn về event sourcing
C) 5 phần; Part I bàn về database
D) 1 phần duy nhất

<details><summary>Đáp án</summary>

**A.** Part II: các aggregate liên hệ nhau thế nào; Part III: quá trình khám phá. 📖 [Effective Aggregate Design — Vernon](https://www.dddcommunity.org/library/vernon_2011/).
</details>

**B6.** Theo trang giới thiệu, loạt bài của Vernon giảm nhấn mạnh điều gì và tập trung vào điều gì?
A) Giảm nhấn mạnh performance, tập trung vào UI
B) Giảm nhấn mạnh test, tập trung vào code
C) Giảm nhấn mạnh việc điều hướng object graph, tập trung vào ràng buộc nhất quán thật của nghiệp vụ
D) Giảm nhấn mạnh nghiệp vụ, tập trung vào framework

<details><summary>Đáp án</summary>

**C.** 📖 [Effective Aggregate Design — Vernon](https://www.dddcommunity.org/library/vernon_2011/).
</details>

**B7.** Theo Khorikov (*Always-Valid Domain Model*), validation input và invariant khác nhau thế nào?
A) Hoàn toàn khác nhau về bản chất
B) Thực chất giống nhau; khác ở góc nhìn
C) Invariant chỉ có ở database
D) Validation chỉ có ở UI

<details><summary>Đáp án</summary>

**B.** 📖 [Always-Valid Domain Model](https://enterprisecraftsmanship.com/posts/always-valid-domain-model/) — *Validations vs invariants*.
</details>

**B8.** Theo Khorikov, vi phạm invariant nên xử lý thế nào, còn input không hợp lệ thì sao?
A) Cả hai đều trả `Result`
B) Cả hai đều bỏ qua
C) Vi phạm invariant trả `null`, input sai ném exception
D) Vi phạm invariant là tình huống ngoại lệ → ném exception; input sai → trả `Result`

<details><summary>Đáp án</summary>

**D.** Lab 13 dùng lại ý này. 📖 [Always-Valid Domain Model](https://enterprisecraftsmanship.com/posts/always-valid-domain-model/) — *Validations vs invariants*.
</details>

**B9.** Khorikov có phân biệt "data validation" và "business rules validation" không?
A) Không — mọi validation đều xuất phát từ yêu cầu nghiệp vụ
B) Có — data validation thuộc database
C) Có — business validation thuộc UI
D) Chỉ phân biệt trong microservices

<details><summary>Đáp án</summary>

**A.** 📖 [Always-Valid Domain Model](https://enterprisecraftsmanship.com/posts/always-valid-domain-model/) — *Simple vs complex validations*.
</details>

**B10.** Với form UI rất lớn (nhập nhiều bước), Khorikov gợi ý gì thay vì nới lỏng invariant của entity?
A) Bỏ validation
B) Cho entity public setter
C) Tạo một entity riêng cho giai đoạn nhập liệu (ví dụ `StudentApplication`)
D) Lưu thẳng vào database

<details><summary>Đáp án</summary>

**C.** 📖 [Always-Valid Domain Model](https://enterprisecraftsmanship.com/posts/always-valid-domain-model/) — *Dealing with huge UI forms*.
</details>

**B11.** Theo Azure *Tactical DDD*, một aggregate có bao nhiêu root entity?
A) Không có
B) Đúng một
C) Ít nhất hai
D) Tuỳ số bảng

<details><summary>Đáp án</summary>

**B.** 📖 [Using tactical DDD to design microservices](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/tactical-ddd) — *Aggregates*.
</details>

**B12.** Theo Azure *Tactical DDD*, đặt logic nghiệp vụ trong service class thay vì trong entity dẫn tới gì?
A) Anemic domain model — một antipattern
B) Rich domain model
C) Event sourcing
D) CQRS

<details><summary>Đáp án</summary>

**A.** 📖 [Using tactical DDD to design microservices](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/tactical-ddd) — *Entities*.
</details>
