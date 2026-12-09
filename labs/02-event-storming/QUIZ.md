# Lab 02 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Event Storming lấy loại sticky nào làm trung tâm?
A) Command
B) Actor
C) Domain event — việc đã xảy ra, viết ở thì quá khứ
D) Bảng database

<details><summary>Đáp án</summary>

**C.** Ai cũng kể được "chuyện gì đã xảy ra" bằng ngôn ngữ của mình mà không cần biết thiết kế. 📖 🔍 *Event Storming là gì*.
</details>

**A2.** Tên nào là một **domain event** đúng quy ước?
A) *Order placed*
B) *Place order*
C) *Order*
D) *Order updated*

<details><summary>Đáp án</summary>

**A.** Thì quá khứ, mang nghĩa nghiệp vụ. Mệnh lệnh là command; danh từ là khái niệm; "updated" là kiểu CRUD. 📖 🔍 bảng sticky; 🧯.
</details>

**A3.** "Hễ *Order placed* thì giữ hàng" là loại sticky gì?
A) Command
B) Read model
C) Hotspot
D) Policy

<details><summary>Đáp án</summary>

**D.** Policy = phản ứng tự động "hễ X xảy ra thì làm Y", nối event với command tiếp theo. 📖 🔍 bảng sticky; 🎤 câu 2.
</details>

**A4.** Command khác domain event ở điểm nào?
A) Command luôn được thực hiện thành công
B) Command là yêu cầu có thể bị từ chối; event là sự thật đã xảy ra
C) Command viết ở thì quá khứ
D) Không khác nhau

<details><summary>Đáp án</summary>

**B.** *Place order* có thể thất bại (đơn rỗng); *Order placed* thì đã xảy ra rồi. 📖 🎤 câu 2.
</details>

**A5.** Trong ShopFlow, "Danh sách chờ soạn (theo giờ thanh toán)" của chị Hoa là loại sticky gì?
A) Domain event
B) Read model — thông tin người ta cần nhìn để ra quyết định
C) External system
D) Policy

<details><summary>Đáp án</summary>

**B.** Nhân viên kho nhìn danh sách để quyết định soạn đơn nào. 📖 bảng timeline dòng 9 trong `event-storming-board.md`.
</details>

**A6.** Hotspot dùng để làm gì trong workshop?
A) Đánh dấu event quan trọng nhất
B) Đánh dấu hệ thống bên ngoài
C) Ghi tên người tham gia
D) Đánh dấu mâu thuẫn và câu hỏi mở, để không bị kẹt tranh luận

<details><summary>Đáp án</summary>

**D.** Ví dụ H1 "giữ hàng 30' hay 24h?". Xử lý sau với đúng người quyết. 📖 🔍 *Quy trình workshop* bước 3.
</details>

**A7.** Pivotal event là gì?
A) Vài event quan trọng nhất, chia dòng thời gian thành các giai đoạn
B) Event đầu tiên trên board
C) Event có nhiều dữ liệu nhất
D) Event do hệ thống bên ngoài phát ra

<details><summary>Đáp án</summary>

**A.** ShopFlow: *Order placed*, *Payment confirmed*, *Order shipped*, *Order delivered*. Thường cũng là nơi ranh giới context đi qua. 📖 🔍; board Bước 4.
</details>

**A8.** Thứ tự đúng các bước workshop theo lab là?
A) Hotspots → Chaotic exploration → Enforce the timeline → Add concepts
B) Add concepts → Hotspots → Enforce the timeline → Chaotic exploration
C) Chaotic exploration → Enforce the timeline → Hotspots → Add concepts when needed
D) Enforce the timeline → Chaotic exploration → Add concepts → Hotspots

<details><summary>Đáp án</summary>

**C.** Dán tự do trước, sắp xếp sau, đánh dấu điểm nóng, rồi mới thêm command/policy/aggregate. 📖 🔍 *Quy trình workshop*.
</details>

**A9.** Cấp Event Storming nào phù hợp để mời **cả công ty** tìm bức tranh toàn cảnh và ứng viên bounded context?
A) Software Design
B) Process Modelling
C) Big Picture
D) Code review

<details><summary>Đáp án</summary>

**C.** Big Picture: 10–30+ người, toàn bộ business. Process Modelling đi sâu một quy trình; Software Design thêm aggregate để code. 📖 🔍 bảng *Ba cấp độ*.
</details>

**A10.** Vì sao `OrderUpdated(OrderId, NewStatus)` bị coi là event tồi?
A) Vì tên quá ngắn
B) Vì nó mô tả thay đổi dòng database, che mất ý định nghiệp vụ và không gắn được policy rõ ràng
C) Vì thiếu trường `OccurredAt`
D) Vì C# không cho dùng `string` trong record

<details><summary>Đáp án</summary>

**B.** "Updated thế nào?" → *Payment confirmed* / *Order cancelled* / *Unpaid order expired*, mỗi cái có policy riêng. 📖 🔍 *"OrderUpdated"*; 💥.
</details>

**A11.** Hotspot H2 (COD) của ShopFlow chỉ ra mâu thuẫn nào?
A) Coupon giảm cả phí ship
B) Mã giảm giá bị dùng vượt lượt
C) Support không tra được trạng thái đơn
D) Đơn COD phải giao trước khi có tiền, mâu thuẫn luật "chỉ soạn đơn đã thanh toán"

<details><summary>Đáp án</summary>

**D.** Luật thật hoá ra là "chỉ soạn đơn **được phép giao**" — sẽ mô hình hoá bằng state machine ở Lab 21. 📖 board Bước 3, H2.
</details>

**A12.** Cổng thanh toán và hãng vận chuyển được biểu diễn bằng sticky gì?
A) External system
B) Actor
C) Policy
D) Aggregate

<details><summary>Đáp án</summary>

**A.** Hệ thống bên ngoài, gửi callback/webhook tạo ra event (*Payment confirmed*, *Order delivered*). 📖 🔍 bảng sticky.
</details>

**A13.** Từ board, làm sao tìm ứng viên aggregate?
A) Nhóm command/event quanh thứ ra quyết định và giữ luật (constraint)
B) Mỗi bảng database là một aggregate
C) Mỗi actor là một aggregate
D) Mỗi màn hình UI là một aggregate

<details><summary>Đáp án</summary>

**A.** Ví dụ `StockItem` quyết định có giữ được hàng không. 📖 🎤 câu 5; board Bước 5.
</details>

**A14.** Dấu hiệu nào trên board gợi ý một **ranh giới bounded context**?
A) Chỗ có nhiều sticky nhất
B) Chỗ có màu cam
C) Chỗ có actor là khách hàng
D) Chỗ ngôn ngữ thay đổi và chỗ có pivotal event

<details><summary>Đáp án</summary>

**D.** Kho nói "soạn, đóng gói, xuất kho", kế toán nói "đối soát, hoàn tiền" — ngôn ngữ đổi ≈ context đổi. 📖 🔭; board Bước 5 *Nhận xét*.
</details>

**A15.** Câu nào trong transcript là dấu hiệu của một **hotspot**?
A) "Khách thêm sản phẩm vào giỏ"
B) "Nhân viên đóng gói, in vận đơn"
C) "Chuyện này chưa chốt" / "Ai quyết?" / "Hiện tại không ai làm việc này"
D) "Khách bấm Đặt hàng"

<details><summary>Đáp án</summary>

**C.** Câu hỏi mở và trách nhiệm không ai nhận là điểm nóng. 📖 🛠️ *Bước 1* mẹo đọc transcript.
</details>

**A16.** `EventNamingTests` trong lab kiểm tra những gì?
A) Hiệu năng phát event
B) Event ở thì quá khứ, không dùng từ CRUD, đúng 4 pivotal event, chia theo ≥ 4 khu vực
C) Event được lưu vào database
D) Event có đủ 5 thuộc tính

<details><summary>Đáp án</summary>

**B.** Quy ước của workshop được biến thành test chạy trong build. 📖 🛠️ *Bước 2*.
</details>

**A17.** Ai **bắt buộc** phải có mặt trong một buổi Event Storming hiệu quả?
A) Chỉ developer
B) Chỉ quản lý dự án
C) Domain expert cùng developer
D) Chỉ khách hàng

<details><summary>Đáp án</summary>

**C.** Thiếu domain expert thì board chỉ là đoán mò của dev. 📖 🧯 "Chỉ có dev tham gia".
</details>

**A18.** Event catalog của lab này khác domain event thật ở Lab 12 thế nào?
A) Không khác gì
B) Lab này dùng class, Lab 12 dùng struct
C) Lab này phát event qua RabbitMQ
D) Lab này chỉ ghi lại kết quả workshop; Lab 12 mới cho aggregate phát event và có dispatcher xử lý

<details><summary>Đáp án</summary>

**D.** 📖 🛠️ ghi chú cuối *Bước 2*.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Trang chính thức eventstorming.com mô tả EventStorming là gì?
A) Một công cụ vẽ sơ đồ trực tuyến
B) Một framework lập trình hướng sự kiện
C) Một chuẩn đặt tên event
D) Một hình thức workshop linh hoạt để cùng khám phá các domain nghiệp vụ phức tạp

<details><summary>Đáp án</summary>

**D.** 📖 [EventStorming](https://www.eventstorming.com/) — đoạn giới thiệu.
</details>

**B2.** Trang eventstorming.com liệt kê các "style" workshop nào?
A) Big, Medium, Small, Tiny
B) Improve, Envision, Explore, Design
C) Plan, Do, Check, Act
D) Discover, Decompose, Define, Deliver

<details><summary>Đáp án</summary>

**B.** Cải thiện tổ chức, hình dung mô hình startup, khám phá dịch vụ mới, thiết kế phần mềm quan trọng. 📖 [EventStorming](https://www.eventstorming.com/) — mục *Styles*.
</details>

**B3.** Theo cheat sheet của DDD Crew, domain event dùng màu gì và viết thế nào?
A) Màu cam, động từ thì quá khứ
B) Màu xanh dương, động từ mệnh lệnh
C) Màu vàng, danh từ
D) Màu hồng, câu hỏi

<details><summary>Đáp án</summary>

**A.** 📖 [EventStorming Glossary & Cheat Sheet](https://github.com/ddd-crew/eventstorming-glossary-cheat-sheet) — mục *Glossary*.
</details>

**B4.** Cheat sheet dùng sticky gì cho **Policy**?
A) Post-it vàng nhỏ
B) Post-it hồng rộng
C) Post-it lớn màu tím nhạt (lilac)
D) Sticker đỏ nhỏ

<details><summary>Đáp án</summary>

**C.** Policy: "whenever X happens, we do Y". 📖 [cheat sheet](https://github.com/ddd-crew/eventstorming-glossary-cheat-sheet) — mục *Glossary*.
</details>

**B5.** Theo cheat sheet, sticky "Constraint" (vàng nhạt lớn) trước đây được gọi là gì?
A) Policy
B) Read model
C) Aggregate — nay coi là từ cũ (legacy)
D) Hotspot

<details><summary>Đáp án</summary>

**C.** 📖 [cheat sheet](https://github.com/ddd-crew/eventstorming-glossary-cheat-sheet) — mục *Glossary*.
</details>

**B6.** Theo cheat sheet, Big Picture EventStorming thường có bao nhiêu người và nhằm mục tiêu gì?
A) Khoảng 10–30+ người; đánh giá sức khoẻ một mảng kinh doanh hiện có hoặc khám phá mô hình startup mới
B) 2–3 developer; thiết kế class
C) 1 người; viết tài liệu
D) 100+ người; bỏ phiếu chọn công nghệ

<details><summary>Đáp án</summary>

**A.** 📖 [cheat sheet](https://github.com/ddd-crew/eventstorming-glossary-cheat-sheet) — mục *Big Picture EventStorming*.
</details>

**B7.** Theo cheat sheet, thứ tự các bước của workshop EventStorming là?
A) Hotspots → Timeline → Exploration → Concepts
B) Concepts → Exploration → Timeline → Hotspots
C) Timeline → Concepts → Hotspots → Exploration
D) Chaotic exploration → Enforce the timeline → Hotspots → Add concepts when needed

<details><summary>Đáp án</summary>

**D.** 📖 [cheat sheet](https://github.com/ddd-crew/eventstorming-glossary-cheat-sheet) — *Cheat Sheet › Workshop process*.
</details>

**B8.** Cheat sheet mô tả vai trò facilitator thế nào?
A) Người ra quyết định cuối cùng về thiết kế
B) Vai trò trung lập, luôn là người đến phòng đầu tiên và rời đi cuối cùng
C) Domain expert quan trọng nhất
D) Người viết code sau workshop

<details><summary>Đáp án</summary>

**B.** 📖 [cheat sheet](https://github.com/ddd-crew/eventstorming-glossary-cheat-sheet) — *Cheat Sheet › Preparations / Workshop process*.
</details>

**B9.** Trên cuộn giấy EventStorming, thời gian và các luồng song song được thể hiện thế nào?
A) Thời gian từ trái sang phải; luồng song song xếp từ trên xuống dưới
B) Thời gian từ trên xuống; luồng song song từ trái sang phải
C) Theo vòng tròn
D) Không có quy ước

<details><summary>Đáp án</summary>

**A.** 📖 [cheat sheet](https://github.com/ddd-crew/eventstorming-glossary-cheat-sheet) — mục *Core Concepts* (Timeline).
</details>

**B10.** 8 bước của DDD Starter Modelling Process, theo thứ tự, là?
A) Discover, Understand, Code, Define, Connect, Organise, Strategize, Decompose
B) Define, Discover, Decompose, Design, Develop, Deploy, Deliver, Done
C) Understand, Discover, Define, Decompose, Connect, Code, Strategize, Organise
D) Understand, Discover, Decompose, Strategize, Connect, Organise, Define, Code

<details><summary>Đáp án</summary>

**D.** 📖 [DDD Starter Modelling Process](https://github.com/ddd-crew/ddd-starter-modelling-process) — mục *The Process*.
</details>

**B11.** Trong DDD Starter Modelling Process, EventStorming là kỹ thuật gợi ý cho bước nào?
A) Code
B) Discover — và README nhấn mạnh không thể bỏ qua bước khám phá
C) Organise
D) Connect

<details><summary>Đáp án</summary>

**B.** 📖 [DDD Starter Modelling Process](https://github.com/ddd-crew/ddd-starter-modelling-process) — bước *Discover*.
</details>

**B12.** README của DDD Starter Modelling Process nói gì về thứ tự các bước?
A) Phải làm tuần tự, không được quay lại
B) Chỉ cần làm bước 1 và 8
C) Không phải chuỗi tuyến tính; nên lặp các bước 2 (Discover) tới 6 (Organise) trước khi sang 7 (Define)
D) Bước 8 (Code) phải làm trước tiên

<details><summary>Đáp án</summary>

**C.** 📖 [DDD Starter Modelling Process](https://github.com/ddd-crew/ddd-starter-modelling-process) — mục *How to Adapt the Process?*.
</details>
