# Lab 21 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Vấn đề gốc của cách "enum + guard trong từng method" đến hết Lab 20 là gì?
A) Chậm
B) Cùng một luật ("trạng thái nào được hoàn tiền") lặp ở nhiều chỗ, và không có chỗ nào cho thấy toàn bộ vòng đời
C) Không lưu được xuống DB
D) Enum không dùng được trong C#

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Luật chuyển trạng thái bị rải khắp nơi*.
</details>

**A2.** Bốn trạng thái mới của Lab 21 là gì?
A) Placed, Confirmed, Closed, Archived
B) Pending, Failed, Expired, Done
C) Packed, Delivered, ReturnRequested, Returned
D) OnHold, Disputed, Lost, Found

<details><summary>Đáp án</summary>

**C.** 📖 🎫.
</details>

**A3.** "Luật chuyển" khác "hành vi theo trạng thái" ở điểm nào?
A) Luật chuyển trả lời "trigger nào được phép ở đâu, dẫn tới đâu". Hành vi theo trạng thái là cùng một lời gọi nhưng làm việc khác nhau tuỳ trạng thái
B) Hai khái niệm giống nhau
C) Luật chuyển nằm ở API
D) Hành vi theo trạng thái là event

<details><summary>Đáp án</summary>

**A.** 📖 🔍 *Ba khái niệm hay bị trộn lẫn*.
</details>

**A4.** Vì sao production chọn bảng transition thay vì State Pattern?
A) State Pattern bị cấm
B) Bảng nhanh hơn
C) Trạng thái của ShopFlow chủ yếu khác nhau ở luật chuyển. Bảng nhỏ nhất, test được từng dòng, sinh được sơ đồ, Domain không phải phụ thuộc gì
D) Không có lý do

<details><summary>Đáp án</summary>

**C.** 📖 ⚖️.
</details>

**A5.** Trong `Order`, đâu là nơi **duy nhất** gán `Status`?
A) Constructor
B) `Move(trigger)`, dùng `OrderLifecycle.Next`
C) EF Core
D) Mọi method

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 2*.
</details>

**A6.** Vì sao `Move` **ném exception** khi không có transition, thay vì trả về `Result`?
A) Vì Result chậm
B) Do quên viết
C) Để client bắt
D) Method đã kiểm tra `CanFire` trước rồi. Tới được `Move` mà không có dòng tương ứng là bug lập trình

<details><summary>Đáp án</summary>

**D.** 📖 🛠️ *Bước 2*; 💥 kịch bản 2.
</details>

**A7.** Hoàn một phần tiền được mô hình hoá thế nào trong bảng?
A) Không mô hình hoá
B) Trigger `RefundPartially` quay về chính trạng thái đó (self-transition). `RefundInFull` dẫn tới Refunded
C) Một trạng thái mới `PartiallyRefunded`
D) Bằng một cờ boolean

<details><summary>Đáp án</summary>

**B.**
</details>

**A8.** Đơn ở trạng thái Delivered muốn được hoàn tiền thì sao?
A) Hoàn ngay
B) Phải đi qua luồng trả hàng: RequestReturn → ReceiveReturn → Returned, rồi mới hoàn
C) Huỷ đơn
D) Không bao giờ được hoàn

<details><summary>Đáp án</summary>

**B.** Test `A_delivered_order_is_refunded_only_through_a_return`.
</details>

**A9.** RejectReturn đưa đơn về trạng thái nào?
A) Delivered
B) Cancelled
C) Refunded
D) Shipped

<details><summary>Đáp án</summary>

**A.**
</details>

**A10.** `LifecycleContractTests` đặt bao nhiêu câu hỏi cho mỗi cách cài đặt?
A) 18
B) 10
C) 11
D) 110 (10 trạng thái × 11 trigger), kiểm cả chiều được phép lẫn bị từ chối

<details><summary>Đáp án</summary>

**D.** 📖 🛠️ *Bước 1*.
</details>

**A11.** Vì sao bảng của BA (`ApprovedLifecycle`) được viết **độc lập** với `OrderLifecycle`?
A) Cho dài hơn
B) Nếu test lấy mong đợi từ chính code production thì nó luôn xanh và không kiểm được gì
C) Vì khác ngôn ngữ
D) Bắt buộc bởi xUnit

<details><summary>Đáp án</summary>

**B.**
</details>

**A12.** Test `The_documented_diagram_is_the_one_the_code_runs` bảo vệ điều gì?
A) Tốc độ
B) Hiệu năng SQL
C) Sơ đồ BA đọc trong `docs/order-lifecycle.md` luôn khớp với bảng mà code đang chạy
D) Mermaid cài đúng

<details><summary>Đáp án</summary>

**C.** 📖 🛠️ *Bước 3*.
</details>

**A13.** Trong cách làm bằng Stateless, trạng thái được lưu ở đâu?
A) Bên ngoài machine (accessor/mutator), nên aggregate vẫn là chủ của `Status`
B) Trong machine
C) Trong DB riêng
D) Trong static field

<details><summary>Đáp án</summary>

**A.** 📖 🛠️ *Bước 4*.
</details>

**A14.** `PermitIf(RequestReturn, ReturnRequested, _returnWindowOpen, "within 7 days")` minh hoạ tính năng gì?
A) Hierarchical state
B) Guard clause: transition chỉ được phép khi điều kiện đúng
C) Entry action
D) Parameterised trigger

<details><summary>Đáp án</summary>

**B.** Test `Stateless_guards_a_transition_with_PermitIf`.
</details>

**A15.** Trong State Pattern của lab, `RefundableState` dùng để làm gì?
A) Lưu số tiền
B) Gọi DB
C) Gom luật hoàn tiền chung cho Paid, Packed, Shipped, Returned thay vì chép 4 lần
D) Kết thúc vòng đời

<details><summary>Đáp án</summary>

**C.**
</details>

**A16.** Break & Fix kịch bản 1 (switch quên nhánh `RejectReturn`) cho kết quả gì?
A) Không test nào đỏ
B) 1 test đỏ, chỉ đúng `ReturnRequested --RejectReturn--> expected Delivered, got refused`
C) Lỗi biên dịch
D) Mọi test đỏ

<details><summary>Đáp án</summary>

**B.** 📖 💥.
</details>

**A17.** Vì sao thêm trạng thái mới không cần migration DB?
A) Không lưu trạng thái
B) EF tự sinh
C) Do PostgreSQL
D) Status được lưu dạng text (`HasConversion<string>()`), nên thêm hoặc đổi thứ tự member không đổi schema (miễn tên ≤ 20 ký tự)

<details><summary>Đáp án</summary>

**D.** 📖 🔭.
</details>

**A18.** `order.PermittedTriggers` dùng để làm gì?
A) Cho biết lúc này được làm gì, ví dụ để quyết định nút nào hiện trên màn back-office
B) Ghi log
C) Đếm số đơn
D) Kiểm concurrency

<details><summary>Đáp án</summary>

**A.** 📖 🛠️ *Bước 2*.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Theo *Refactoring.Guru — State*, ý định (intent) của State pattern là gì?
A) Tạo object phức tạp từng bước
B) Thông báo cho nhiều object
C) Cho phép một object đổi hành vi khi trạng thái nội bộ của nó thay đổi, như thể nó đổi class
D) Bọc thêm hành vi

<details><summary>Đáp án</summary>

**C.** 📖 [Refactoring.Guru — State](https://refactoring.guru/design-patterns/state).
</details>

**B2.** Cùng trang: State pattern liên quan mật thiết tới khái niệm nào?
A) Finite-State Machine
B) Dependency Injection
C) Event Sourcing
D) Observer

<details><summary>Đáp án</summary>

**A.** 📖 [Refactoring.Guru — State](https://refactoring.guru/design-patterns/state) — *Problem*.
</details>

**B3.** Cùng trang: nhược điểm lớn nhất của state machine cài bằng `if`/`switch` là gì?
A) Không chạy được
B) Các câu điều kiện khổng lồ, phình ra theo mỗi trạng thái mới
C) Tốn RAM
D) Không test được

<details><summary>Đáp án</summary>

**B.** 📖 [Refactoring.Guru — State](https://refactoring.guru/design-patterns/state).
</details>

**B4.** Cùng trang: ai được phép kích hoạt chuyển trạng thái?
A) Chỉ context
B) Chỉ client
C) Không ai
D) Cả context lẫn các concrete state

<details><summary>Đáp án</summary>

**D.** 📖 [Refactoring.Guru — State](https://refactoring.guru/design-patterns/state) — *Structure*.
</details>

**B5.** Cùng trang: nhược điểm (con) của State pattern được nêu là gì?
A) Vi phạm Open/Closed
B) Có thể là overkill nếu state machine chỉ có vài trạng thái hoặc hiếm khi thay đổi
C) Không dùng được với C#
D) Chậm

<details><summary>Đáp án</summary>

**B.** 📖 [Refactoring.Guru — State](https://refactoring.guru/design-patterns/state) — *Pros and Cons*.
</details>

**B6.** Cùng trang: State khác Strategy ở điểm nào?
A) Không khác
B) Strategy có trạng thái
C) Các strategy độc lập, không biết nhau. Các state có thể biết nhau (một state chuyển sang state khác)
D) State không có interface

<details><summary>Đáp án</summary>

**C.** 📖 [Refactoring.Guru — State](https://refactoring.guru/design-patterns/state) — *Relations with Other Patterns*.
</details>

**B7.** Theo README của Stateless, external state storage được cấu hình thế nào?
A) Constructor của `StateMachine` nhận hai hàm: một hàm đọc và một hàm ghi trạng thái
B) Qua file config
C) Qua database
D) Không hỗ trợ

<details><summary>Đáp án</summary>

**A.** 📖 [Stateless](https://github.com/dotnet-state-machine/stateless).
</details>

**B8.** Theo README của Stateless, mặc định khi fire một trigger không được phép thì sao?
A) Bỏ qua
B) Trả false
C) Ném exception. Có thể dùng `Ignore(trigger)` hoặc `OnUnhandledTrigger` để đổi
D) Chuyển về trạng thái đầu

<details><summary>Đáp án</summary>

**C.** 📖 [Stateless](https://github.com/dotnet-state-machine/stateless).
</details>

**B9.** Theo README của Stateless, `PermitReentry` khác `InternalTransition` ở điểm nào?
A) Giống nhau
B) `PermitReentry` chạy lại exit và entry action của trạng thái. `InternalTransition` xử lý trigger mà không đổi trạng thái
C) `InternalTransition` đổi trạng thái
D) `PermitReentry` không tồn tại

<details><summary>Đáp án</summary>

**B.** 📖 [Stateless](https://github.com/dotnet-state-machine/stateless).
</details>

**B10.** Theo README của Stateless, guard (`PermitIf`) nên có tính chất gì?
A) Gọi DB
B) Có side effect
C) Chạy một lần
D) Các guard trong một trạng thái phải loại trừ lẫn nhau và không có side effect, vì chúng chạy ở mỗi lần fire

<details><summary>Đáp án</summary>

**D.** 📖 [Stateless](https://github.com/dotnet-state-machine/stateless).
</details>

**B11.** Theo README của Stateless, thư viện xuất sơ đồ ra những định dạng nào?
A) DOT, Mermaid và PlantUML
B) Chỉ PNG
C) Chỉ SVG
D) Không xuất được

<details><summary>Đáp án</summary>

**A.** 📖 [Stateless](https://github.com/dotnet-state-machine/stateless).
</details>

**B12.** Theo tài liệu *Mermaid — State diagrams*, `[*]` nghĩa là gì?
A) Trạng thái lỗi
B) Mọi trạng thái
C) Trạng thái bắt đầu hoặc kết thúc, tuỳ theo chiều mũi tên (`[*] --> s1` là bắt đầu, `s1 --> [*]` là kết thúc)
D) Comment

<details><summary>Đáp án</summary>

**C.** 📖 [Mermaid — State diagrams](https://mermaid.js.org/syntax/stateDiagram.html).
</details>
