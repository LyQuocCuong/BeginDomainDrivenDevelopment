# Lab 09 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Sai lầm gốc của "Customer god aggregate" là gì?
A) Dùng sai kiểu dữ liệu
B) Vẽ ranh giới aggregate theo quan hệ dữ liệu thay vì theo invariant cần nhất quán ngay
C) Thiếu index
D) Dùng Guid làm khoá

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Nhầm "có quan hệ" với "cùng aggregate"*.
</details>

**A2.** Quy tắc nào **không** thuộc 4 quy tắc của Vernon?
A) Bảo vệ invariant thật trong consistency boundary
B) Thiết kế aggregate nhỏ
C) Tham chiếu aggregate khác bằng ID
D) Mỗi bảng database là một aggregate

<details><summary>Đáp án</summary>

**D.** Quy tắc thứ tư là dùng eventual consistency ngoài boundary. 📖 🔍 bảng *4 quy tắc*.
</details>

**A3.** Vì sao Customer "god" gây `DbUpdateConcurrencyException` giờ cao điểm?
A) Hai thao tác không liên quan (thêm giỏ, thanh toán đơn khác) cùng sửa một aggregate → cùng một version
B) Database quá tải
C) Mạng chậm
D) Thiếu khoá chính

<details><summary>Đáp án</summary>

**A.** 📖 🎫; 🔍 *Chi phí đo được*.
</details>

**A4.** Customer "god" sau 30 đơn đã thanh toán có khoảng bao nhiêu object trong graph?
A) 4
B) 12
C) 343
D) 30

<details><summary>Đáp án</summary>

**C.** Và tăng mãi theo lịch sử. 📖 🔍 bảng *Chi phí đo được*.
</details>

**A5.** Sau khi tách, Order biết khách hàng của nó qua gì?
A) Property `Customer`
B) `CustomerId`
C) Tên khách
D) Không biết gì

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 4*; test `Order_refers_to_its_customer_by_CustomerId`.
</details>

**A6.** `Order.CustomerEmail` sau Lab 09 có ý nghĩa gì?
A) Liên kết sống tới email hiện tại của Customer
B) Khoá ngoại
C) Bản sao email lúc checkout — khách đổi email sau đó không làm hoá đơn cũ đổi theo
D) Không còn dùng

<details><summary>Đáp án</summary>

**C.** 📖 🛠️ *Bước 4*.
</details>

**A7.** Vì sao `CartItem` không có giá?
A) Giá được quyết định lúc checkout (Pricing), không đóng băng trong giỏ
B) Vì giá là bí mật
C) Vì Money không serialize được
D) Quên thêm

<details><summary>Đáp án</summary>

**A.** 📖 🛠️ *Bước 3*; 🧯.
</details>

**A8.** Luật "khách tối đa 3 đơn chưa thanh toán" được xử lý thế nào trong thiết kế mới?
A) Giữ trong Customer
B) Bỏ hẳn
C) Đưa vào Order
D) Kiểm tra lúc đặt bằng domain service (Lab 10) + corrective policy (job huỷ đơn quá hạn)

<details><summary>Đáp án</summary>

**D.** 📖 🛠️ *Bước 2*; canvas *Corrective Policies*; 🎤 câu 3.
</details>

**A9.** "1 transaction chỉ sửa 1 aggregate" — muốn cập nhật nhiều aggregate thì sao?
A) Gộp tất cả vào một aggregate
B) Nhiều transaction nối với nhau bằng domain event / process (eventual consistency)
C) Tắt transaction
D) Dùng stored procedure

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *4 quy tắc*.
</details>

**A10.** Test `Aggregates_reference_each_other_only_by_identity` phát hiện điều gì?
A) Field của một aggregate root có kiểu (hoặc collection) là aggregate root khác
B) Aggregate không có Id
C) Id không phải Guid v7
D) Aggregate có public setter

<details><summary>Đáp án</summary>

**A.** 📖 🛠️ cuối; 💥.
</details>

**A11.** Trong Break & Fix, cần tên khách để in hoá đơn thì nên làm gì thay vì thêm `Order.Customer`?
A) Thêm `Order.Customer` nhưng private
B) Query riêng ở read side, hoặc chụp dữ liệu cần thiết lúc checkout
C) Lưu Customer và Order trong một `SaveChanges`
D) Bỏ tên khách khỏi hoá đơn

<details><summary>Đáp án</summary>

**B.** 📖 💥 bước 4.
</details>

**A12.** Vì sao Cart nên là aggregate riêng?
A) Vì Cart có nhiều method
B) Vì Cart dùng Guid
C) Vì nó thay đổi liên tục khi khách duyệt hàng — không nên chung boundary/version với hồ sơ khách hay đơn hàng
D) Vì Cart không có invariant

<details><summary>Đáp án</summary>

**C.** 📖 comment trong `Cart.cs`; canvas *Throughput*.
</details>

**A13.** Hai ô nào của Aggregate Design Canvas thường lộ ra aggregate quá lớn?
A) Throughput và Size
B) Name và Description
C) Handled Commands và Created Events
D) State Transitions và Name

<details><summary>Đáp án</summary>

**A.** 📖 🔍 *Aggregate Design Canvas*.
</details>

**A14.** Quy tắc "aggregate nhỏ" áp dụng máy móc có rủi ro gì?
A) Chạy chậm hơn
B) Tách đôi một invariant thật → không còn bảo vệ được nó trong một transaction
C) Không có rủi ro
D) Không test được

<details><summary>Đáp án</summary>

**B.** Quy tắc 1 (bảo vệ invariant thật) đứng đầu. 📖 🧯 hàng cuối.
</details>

**A15.** Câu hỏi giúp thuyết phục business chấp nhận eventual consistency là gì?
A) "Có cần database không?"
B) "Có bao nhiêu người dùng?"
C) "Dùng cloud nào?"
D) "Nếu hai việc này lệch nhau vài giây thì sao?"

<details><summary>Đáp án</summary>

**D.** 📖 🎤 câu 4.
</details>

**A16.** Vì sao ShopFlow chọn tham chiếu bằng ID (Vernon) thay vì object reference?
A) Boundary rõ, không vô tình sửa aggregate khác, load nhỏ, hợp hướng tách service, kết hợp strongly-typed ID
B) Vì ID nhanh hơn trong mọi trường hợp
C) Vì EF Core không hỗ trợ navigation
D) Vì Khorikov khuyên vậy

<details><summary>Đáp án</summary>

**A.** 📖 🔍 bảng *Tham chiếu bằng ID hay bằng object?*.
</details>

**A17.** Concurrency theo aggregate: mỗi aggregate có gì để phát hiện xung đột (Lab 18)?
A) Một khoá toàn cục
B) Một bảng log
C) Một version
D) Một thread riêng

<details><summary>Đáp án</summary>

**C.** 📖 🔍 *Chi phí đo được*.
</details>

**A18.** Trong solution, file nào trong `Domain/Ordering` dùng namespace `ShopFlow.Domain.Carts`?
A) `Order.cs`
B) `OrderLine.cs`
C) `IOrderRepository.cs`
D) Không file nào — Order và Cart không biết nhau

<details><summary>Đáp án</summary>

**D.** 📖 🔭.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Aggregate Design Canvas định nghĩa aggregate là gì?
A) Một bảng database
B) Một graph object là consistency boundary cho các policy của domain
C) Một microservice
D) Một DTO

<details><summary>Đáp án</summary>

**B.** 📖 [Aggregate Design Canvas](https://github.com/ddd-crew/aggregate-design-canvas) — phần giới thiệu.
</details>

**B2.** Ô nào **không** có trong Aggregate Design Canvas?
A) Corrective Policies
B) Throughput
C) Database Schema
D) Enforced Invariants

<details><summary>Đáp án</summary>

**C.** Các ô: Name, Description, State Transitions, Enforced Invariants, Corrective Policies, Handled Commands, Created Events, Throughput, Size. 📖 [Aggregate Design Canvas](https://github.com/ddd-crew/aggregate-design-canvas).
</details>

**B3.** Theo canvas, có **nhiều** corrective policy có thể là dấu hiệu gì?
A) Nhiều logic nghiệp vụ đã bị đẩy ra ngoài aggregate
B) Aggregate hoàn hảo
C) Cần thêm database
D) Cần thêm UI

<details><summary>Đáp án</summary>

**A.** 📖 [Aggregate Design Canvas](https://github.com/ddd-crew/aggregate-design-canvas) — *Enforced Invariants & Corrective Policies*.
</details>

**B4.** Theo canvas, ô *Size* đo bằng gì?
A) Số cột trong bảng
B) Số byte của class
C) Số method
D) Số event trên một instance aggregate (snapshot có thể giúp khi lớn)

<details><summary>Đáp án</summary>

**D.** 📖 [Aggregate Design Canvas](https://github.com/ddd-crew/aggregate-design-canvas) — *9. Size*.
</details>

**B5.** Theo canvas, quá nhiều state transition có thể nghĩa là gì?
A) Ranh giới process bị mô hình hoá sai
B) Aggregate tốt
C) Cần thêm enum
D) Cần event sourcing

<details><summary>Đáp án</summary>

**A.** Ngược lại, chuyển tiếp quá đơn giản có thể là aggregate anaemic. 📖 [Aggregate Design Canvas](https://github.com/ddd-crew/aggregate-design-canvas) — *3. State Transitions*.
</details>

**B6.** Khorikov (*reference or Id?*) khuyên mặc định nên làm gì?
A) Luôn dùng Id
B) Ưu tiên tham chiếu trực tiếp tới aggregate, dựa trên phép thử Persistence Ignorance
C) Dùng tên làm khoá
D) Dùng string

<details><summary>Đáp án</summary>

**B.** 📖 [Link to an aggregate: reference or Id?](https://enterprisecraftsmanship.com/posts/link-to-an-aggregate-reference-or-id/).
</details>

**B7.** Khorikov gọi Id là gì trong bài viết?
A) Một Value Object hoàn hảo
B) Một khái niệm nghiệp vụ
C) Một leaking abstraction
D) Một Entity

<details><summary>Đáp án</summary>

**C.** Ông khuyên so sánh entity bằng `Equals`/`==` thay vì so `Id`. 📖 [Link to an aggregate: reference or Id?](https://enterprisecraftsmanship.com/posts/link-to-an-aggregate-reference-or-id/).
</details>

**B8.** Theo phần Update của Khorikov, ở đâu thì Id là lựa chọn duy nhất?
A) Trong value object
B) Trong UI
C) Trong unit test
D) Trong repository và application service

<details><summary>Đáp án</summary>

**D.** 📖 [Link to an aggregate: reference or Id?](https://enterprisecraftsmanship.com/posts/link-to-an-aggregate-reference-or-id/) — Update.
</details>

**B9.** Khorikov dẫn cách tiếp cận nào của Vernon như một lựa chọn tốt khi dùng Id?
A) Strongly-typed Id như `CustomerId`
B) Dùng `int`
C) Dùng string
D) Dùng tên khách

<details><summary>Đáp án</summary>

**A.** 📖 [Link to an aggregate: reference or Id?](https://enterprisecraftsmanship.com/posts/link-to-an-aggregate-reference-or-id/) — *A relationship between aggregates*.
</details>

**B10.** Theo trang giới thiệu, các quy tắc trong *Effective Aggregate Design* được mô tả là gì?
A) Luật bắt buộc của ngôn ngữ C#
B) "Rules of thumb" thể hiện quan điểm đồng thuận của các chuyên gia DDD
C) Tiêu chuẩn ISO
D) Quy định của Microsoft

<details><summary>Đáp án</summary>

**B.** 📖 [Effective Aggregate Design — Vernon](https://www.dddcommunity.org/library/vernon_2011/).
</details>

**B11.** Theo Azure *Tactical DDD*, các aggregate nên tham chiếu nhau thế nào?
A) Chỉ bằng identity
B) Bằng object reference
C) Bằng khoá ngoại có cascade delete
D) Bằng tên

<details><summary>Đáp án</summary>

**A.** 📖 [Using tactical DDD to design microservices](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/tactical-ddd) — *Aggregates*.
</details>

**B12.** Theo Azure *Tactical DDD*, nhất quán giữa các aggregate đạt được bằng gì?
A) Distributed transaction
B) Gộp aggregate
C) Eventual consistency thông qua domain event
D) Khoá bảng

<details><summary>Đáp án</summary>

**C.** 📖 [Using tactical DDD to design microservices](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/tactical-ddd) — *Aggregates*.
</details>
