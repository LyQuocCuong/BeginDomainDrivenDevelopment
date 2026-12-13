# Lab 26 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Vì sao đặt `if (!user.IsAdmin && order.CustomerId != user.Id)` ở endpoint là sai?
A) Vì chậm
B) Chỉ chặn được cửa đó. App mobile, chatbot, job gửi command thẳng sẽ lọt, và mỗi cửa tự chép luật rồi lệch nhau
C) Vì ASP.NET Core cấm
D) Không sai

<details><summary>Đáp án</summary>

**B.** 📖 🔍, 💥 kịch bản 1.
</details>

**A2.** Trong lab, "double dispatch" diễn ra thế nào?
A) Handler gọi policy hai lần
B) Caller gọi `order.Cancel(policy)`, rồi order gọi lại `policy.Allows(this)`. Kết quả phụ thuộc cả order lẫn loại policy
C) Order gọi chính nó hai lần
D) Dispatcher gửi command hai lần

<details><summary>Đáp án</summary>

**B.** 📖 🔍 sơ đồ.
</details>

**A3.** Vì sao lab **xoá** `Cancel()` không tham số?
A) Cho gọn
B) Để mọi cửa vào bắt buộc phải nói "ai đang huỷ". Không ai quên được luật
C) Vì EF yêu cầu
D) Vì không dùng nữa

<details><summary>Đáp án</summary>

**B.** 📖 🔍 "Double dispatch".
</details>

**A4.** Trong `Order.Cancel(policy)`, cái gì được kiểm tra **trước**?
A) Policy
B) Lifecycle của chính order (đã huỷ? đã thanh toán?). Chỉ khi lifecycle cho phép mới hỏi policy
C) Lý do
D) Thứ tự ngẫu nhiên

<details><summary>Đáp án</summary>

**B.** 📖 `The_order_checks_its_lifecycle_first_and_only_then_asks_the_policy`.
</details>

**A5.** Khách A cố huỷ đơn của khách B. Kết quả là gì?
A) 403 Forbidden
B) `order.not_found` (404): trả lời y hệt đơn không tồn tại, để không lộ là mã đơn có thật
C) 200
D) `order.already_paid`

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ Bước 1, `Another_customers_order_is_a_404_not_a_403`.
</details>

**A6.** CSKH huỷ đơn nhưng lý do chỉ có dấu cách. Kết quả là gì?
A) Thành công
B) `order.reason_required`
C) `order.not_found`
D) Exception

<details><summary>Đáp án</summary>

**B.** 📖 dòng "agent without a reason".
</details>

**A7.** Đơn đặt lúc 09:00. Job chạy lúc 09:00 ngày hôm sau (đúng 24 giờ). Kết quả là gì?
A) Từ chối, phải hơn 24 giờ
B) Huỷ: điều kiện là `now - placed >= 24h`
C) Lỗi
D) Tuỳ múi giờ

<details><summary>Đáp án</summary>

**B.** 📖 dòng "system, exactly 24 hours".
</details>

**A8.** Vì sao `OverduePaymentCancellation` nhận `now` qua constructor thay vì đọc `DateTimeOffset.UtcNow`?
A) Cho nhanh
B) Domain giữ tính thuần: không đọc đồng hồ, test truyền thời điểm bất kỳ
C) Vì `UtcNow` sai
D) Vì EF

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ Bước 1.
</details>

**A9.** Vì sao cột `PlacedAt` **nullable**?
A) Quên đặt NOT NULL
B) Đơn đặt trước Lab 26 không có giờ đặt, và migration không được bịa giờ. Policy coi `null` là "không tự huỷ"
C) Vì Postgres không hỗ trợ
D) Vì Draft

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ Bước 2, dòng "system, no placement time".
</details>

**A10.** Vì sao `PlacedAt` được lưu ở **UTC**?
A) Cho đẹp
B) Npgsql chỉ ghi `DateTimeOffset` offset 0 vào `timestamptz`. Lưu +07:00 thì mọi lần checkout lỗi
C) Vì Việt Nam dùng UTC
D) Không quan trọng

<details><summary>Đáp án</summary>

**B.** 📖 💥 kịch bản 2.
</details>

**A11.** Trong job `CancelOverdueOrdersHandler`, vai trò của query SQL và của policy là gì?
A) Query quyết định, policy bỏ qua
B) Query chỉ **tìm ứng viên** nhanh. Policy **quyết định** từng đơn và có lời cuối
C) Cả hai đều quyết định
D) Không có query

<details><summary>Đáp án</summary>

**B.** 📖 `The_policy_has_the_last_word_even_when_the_query_returns_too_much`.
</details>

**A12.** Vì sao job lưu **từng đơn** một lần thay vì lưu cả lô một lần?
A) Cho chậm
B) Mỗi aggregate một transaction (Lab 09): lỗi ở đơn này không làm hỏng các đơn khác
C) Vì EF không lưu được nhiều
D) Vì Postgres

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ Bước 3.
</details>

**A13.** `CancelOrderCommand` gửi cả `CustomerId` lẫn `AgentId`. Kết quả là gì?
A) Ưu tiên khách
B) `validation.failed`: phải nói đúng **một** người huỷ
C) Ưu tiên CSKH
D) Huỷ hai lần

<details><summary>Đáp án</summary>

**B.** 📖 `A_cancellation_says_who_asks_exactly_once`.
</details>

**A14.** Break & Fix 1 đưa kiểm tra chủ đơn lên endpoint. Vì sao test API vẫn xanh?
A) Test API sai
B) Endpoint vẫn chặn **cửa của nó**. Lỗ hổng chỉ lộ khi gửi command qua cửa khác (test Application)
C) Vì API không gọi domain
D) Vì cache

<details><summary>Đáp án</summary>

**B.** 📖 💥 kịch bản 1.
</details>

**A15.** `OrderCancelled` mang thêm gì ở Lab 26? Để làm gì?
A) Không đổi
B) `CancelledBy` và `Reason`: e-mail cho khách, báo cáo và CSKH đọc từ một nguồn
C) Số tiền
D) Danh sách dòng hàng

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ Bước 2.
</details>

**A16.** Trong thiết kế `switch` và Visitor của bảng so sánh, Order cần gì để huỷ được?
A) Không cần gì
B) Một policy "cho phép tất cả" (`Unchecked`). Luật nằm ngoài aggregate nên aggregate phải tin người gọi
C) Một repository
D) Một visitor

<details><summary>Đáp án</summary>

**B.** 📖 🔭.
</details>

**A17.** Shipper báo "khách bom hàng" thành một kiểu người huỷ mới. Thiết kế nào thêm được mà **không sửa** Order hay code cũ?
A) `switch`
B) Policy: thêm một class `ICancellationPolicy`
C) Visitor: thêm `Visit` vào interface và mọi visitor
D) Endpoint

<details><summary>Đáp án</summary>

**B.** 📖 ⚖️.
</details>

**A18.** Theo quy ước của lab, Policy khác Strategy ở điểm nào?
A) Policy là thư viện
B) Cấu trúc giống nhau (Evans: Strategy a.k.a. Policy). Lab gọi "Policy" khi luật quyết định **được phép không** (có thể từ chối), "Strategy" khi chỉ **tính**
C) Strategy nằm ở Infrastructure
D) Policy không có interface

<details><summary>Đáp án</summary>

**B.** 📖 ⚖️.
</details>

## Phần B — Từ các link 📚

**B1.** Theo *Refactoring.Guru — Visitor and Double Dispatch*, method **overload** được chọn khi nào?
A) Lúc runtime, theo kiểu thật của object
B) Lúc **compile**, theo kiểu tĩnh của tham số (early binding)
C) Ngẫu nhiên
D) Khi gọi lần đầu

<details><summary>Đáp án</summary>

**B.** 📖 [Visitor and Double Dispatch](https://refactoring.guru/design-patterns/visitor-double-dispatch).
</details>

**B2.** Trong ví dụ đó, `export(Shape)` được gọi với một `Circle` qua tham số kiểu `Shape`. In ra gì?
A) "Exporting circle"
B) "Exporting shape": overload được chọn theo kiểu tĩnh
C) Lỗi compile
D) Không in gì

<details><summary>Đáp án</summary>

**B.** 📖 [Visitor and Double Dispatch](https://refactoring.guru/design-patterns/visitor-double-dispatch).
</details>

**B3.** Visitor dùng double dispatch thế nào?
A) Visitor kiểm tra `instanceof`
B) Mỗi element override `accept(v)` và gọi `v.visit(this)`. Runtime chọn `accept`, compiler chọn đúng overload `visit` theo kiểu của `this`
C) Dùng reflection
D) Dùng generic

<details><summary>Đáp án</summary>

**B.** 📖 [Visitor and Double Dispatch](https://refactoring.guru/design-patterns/visitor-double-dispatch).
</details>

**B4.** Theo trang đó, mục đích **chính** của Visitor có phải là double dispatch không?
A) Có
B) Không. Mục đích chính là thêm thao tác cho một hierarchy mà không sửa các class đó
C) Là tăng tốc
D) Là thay kế thừa

<details><summary>Đáp án</summary>

**B.** 📖 [Visitor and Double Dispatch](https://refactoring.guru/design-patterns/visitor-double-dispatch).
</details>

**B5.** Theo *Refactoring.Guru — Visitor*, nhược điểm nào được nêu?
A) Vi phạm Open/Closed
B) Phải sửa **mọi visitor** mỗi khi thêm hoặc bớt một class trong hierarchy; visitor có thể không truy cập được thành viên private
C) Không tích luỹ state được
D) Chỉ dùng cho cây

<details><summary>Đáp án</summary>

**B.** 📖 [Visitor](https://refactoring.guru/design-patterns/visitor).
</details>

**B6.** Theo Refactoring.Guru, ưu điểm nào của Visitor?
A) Thêm element mới dễ dàng
B) Open/Closed với **hành vi** mới; gom nhiều phiên bản của một hành vi vào một class; visitor tích luỹ được thông tin khi duyệt cấu trúc
C) Không cần interface
D) Truy cập private

<details><summary>Đáp án</summary>

**B.** 📖 [Visitor](https://refactoring.guru/design-patterns/visitor).
</details>

**B7.** Trong bài của Jimmy Bogard, domain service nào được truyền vào method của aggregate `Fee`?
A) `IFeeRepository`
B) `IBalanceCalculator`, trong `RecordPayment(amount, balanceCalculator)`, gọi `balanceCalculator.Calculate(this)`
C) `IPaymentGateway`
D) `ILogger`

<details><summary>Đáp án</summary>

**B.** Giống `order.Cancel(policy)` → `policy.Allows(this)`. 📖 [Bogard — double dispatch](https://lostechies.com/jimmybogard/2010/03/30/strengthening-your-domain-the-double-dispatch-pattern/).
</details>

**B8.** Bogard từ chối cách "cập nhật balance bên ngoài `RecordPayment`" vì sao?
A) Chậm
B) Phải dựa vào người gọi "nhớ" làm, nên model có thể ở trạng thái lửng lơ, không đúng
C) Không test được
D) Vi phạm SQL

<details><summary>Đáp án</summary>

**B.** 📖 [Bogard — double dispatch](https://lostechies.com/jimmybogard/2010/03/30/strengthening-your-domain-the-double-dispatch-pattern/).
</details>

**B9.** Phương án khác Bogard cũng không chọn là gì?
A) Dùng static method
B) Inject service vào aggregate root qua DI container: theo ông gây ra nhiều vấn đề
C) Dùng event
D) Dùng stored procedure

<details><summary>Đáp án</summary>

**B.** 📖 [Bogard — double dispatch](https://lostechies.com/jimmybogard/2010/03/30/strengthening-your-domain-the-double-dispatch-pattern/).
</details>

**B10.** Theo Khorikov, ba thuộc tính của "DDD trilemma" là gì?
A) Speed, safety, simplicity
B) Domain model **completeness**, domain model **purity**, **performance**: thường chỉ có được hai
C) Consistency, availability, partition tolerance
D) Cohesion, coupling, complexity

<details><summary>Đáp án</summary>

**B.** 📖 [Purity vs completeness](https://enterprisecraftsmanship.com/posts/domain-model-purity-completeness/).
</details>

**B11.** Truyền `IUserRepository` (hoặc một delegate gọi DB) vào `User.ChangeEmail` có giữ được *purity* không?
A) Có, vì là interface
B) Không: domain class vẫn chạm tới DB (phụ thuộc ngoài tiến trình)
C) Có, nếu dùng async
D) Tuỳ ORM

<details><summary>Đáp án</summary>

**B.** Vì vậy các policy của lab chỉ nhận dữ liệu (`now`), không nhận repository. 📖 [Purity vs completeness](https://enterprisecraftsmanship.com/posts/domain-model-purity-completeness/).
</details>

**B12.** Khi buộc phải chọn, Khorikov khuyên ưu tiên gì?
A) Completeness hơn purity
B) **Purity hơn completeness**: để một phần quyết định ở controller/application (phân mảnh logic là "cái ác nhỏ hơn")
C) Performance hơn tất cả
D) Không chọn

<details><summary>Đáp án</summary>

**B.** Lab 09 (`UnpaidOrdersPolicy`) và Lab 26 đều theo hướng này. 📖 [Purity vs completeness](https://enterprisecraftsmanship.com/posts/domain-model-purity-completeness/).
</details>
