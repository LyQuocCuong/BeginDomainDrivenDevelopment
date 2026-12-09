# Lab 01 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Nguyên nhân gốc của sự cố "kho đóng gói 40 đơn chưa trả tiền" trong SF-1002 là gì?
A) Database bị mất dữ liệu
B) Từ "confirmed" mang hai nghĩa khác nhau giữa Sales và Kho, và code chọn một nghĩa
C) Kho thiếu nhân lực
D) Cổng thanh toán trả về sai mã

<details><summary>Đáp án</summary>

**B.** Lỗi ngôn ngữ chứ không phải lỗi cú pháp: Sales hiểu "confirmed" = đã đặt, Kho hiểu = đã trả tiền. 📖 🔍 bảng *Mỗi nhóm có phương ngữ riêng*.
</details>

**A2.** Ubiquitous Language được dùng ở đâu?
A) Chỉ trong tài liệu yêu cầu
B) Chỉ trong code
C) Chỉ trong các cuộc họp với khách hàng
D) Ở mọi nơi: hội thoại, ticket, tài liệu, tên class/method/test, message lỗi

<details><summary>Đáp án</summary>

**D.** "Ubiquitous" = có mặt khắp nơi. Nếu họp nói "đặt hàng" mà code viết `Submit`, ngôn ngữ đã gãy. 📖 🔍 *Ubiquitous Language*.
</details>

**A3.** Vì sao solution **không** có trạng thái `OrderStatus.Confirmed`?
A) Vì "confirmed" là từ mơ hồ — được thay bằng các từ chính xác `AwaitingPayment` và `Paid`
B) Vì C# không cho đặt tên enum là `Confirmed`
C) Vì đơn hàng không bao giờ được xác nhận
D) Vì `Confirmed` quá dài

<details><summary>Đáp án</summary>

**A.** Glossary cấm từ có hai nghĩa; mỗi nghĩa có một từ riêng. 📖 `solution/docs/glossary-ordering.md` mục *Từ bị cấm*.
</details>

**A4.** Method thay đổi trạng thái của đơn nên được đặt tên theo gì?
A) Tên bảng trong database
B) Tên HTTP verb (Post, Put)
C) Động từ nghiệp vụ mà domain expert dùng (`Place`, `ConfirmPayment`, `Cancel`)
D) Mẫu chung `Process<Entity>`

<details><summary>Đáp án</summary>

**C.** Danh từ → class, động từ nghiệp vụ → method. 📖 🔍 bảng *Quy tắc đặt tên*.
</details>

**A5.** Trong glossary Ordering, "Cancel" và "Refund" khác nhau thế nào?
A) Cancel áp dụng cho đơn **chưa** thanh toán; đơn **đã** thanh toán phải Refund (quy trình khác)
B) Hai từ đồng nghĩa
C) Refund là xoá đơn khỏi hệ thống
D) Cancel chỉ dành cho nhân viên kho

<details><summary>Đáp án</summary>

**A.** Linh: "Đã thanh toán rồi thì không phải huỷ nữa mà là hoàn tiền". Code: `Cancel()` ném lỗi khi `Paid`. 📖 🛠️ *Bước 2*; glossary.
</details>

**A6.** Vì sao chị Hoa phản đối trạng thái "Deleted"?
A) Vì từ đó quá dài
B) Vì đơn bị huỷ vẫn phải giữ để xem lịch sử, không bao giờ bị xoá
C) Vì kho không dùng máy tính
D) Vì "Deleted" là từ tiếng Anh

<details><summary>Đáp án</summary>

**B.** Từ "deleted" là ngôn ngữ của database, không phải của domain; nghiệp vụ nói "huỷ" (Cancelled). 📖 `start/docs/interview-notes.md`; glossary mục *Từ bị cấm*.
</details>

**A7.** Message lỗi nào thể hiện đúng Ubiquitous Language?
A) `ERR_02`
B) `InvalidOperationException`
C) `Status mismatch: 1 != 3`
D) "The amount received must match the order total."

<details><summary>Đáp án</summary>

**D.** Lỗi nên là câu phát biểu luật nghiệp vụ bị vi phạm — support và domain expert đọc hiểu được. 📖 🔍 ví dụ code ✅; 🔭.
</details>

**A8.** `UbiquitousLanguageTests` trong lab kiểm tra điều gì?
A) Hiệu năng của `Order`
B) Độ bao phủ code
C) Tên public của assembly không chứa từ kỹ thuật bị cấm, và model có đủ khái niệm/động từ trong glossary
D) Chính tả tiếng Anh trong comment

<details><summary>Đáp án</summary>

**C.** Đó là "language lint" bằng reflection — biến glossary thành thứ máy kiểm tra được. 📖 🛠️ *Bước 4*.
</details>

**A9.** Tên test nào thể hiện tốt nhất Ubiquitous Language?
A) `Test_Order_3`
B) `Place_ShouldWork`
C) `A_paid_order_cannot_be_cancelled_it_must_be_refunded`
D) `ProcessData_type2_returns_status_3`

<details><summary>Đáp án</summary>

**C.** Tên test là câu nghiệp vụ có điều kiện và kết quả, domain expert đọc được. 📖 🔍 bảng quy tắc; 🛠️ *Bước 3*.
</details>

**A10.** Theo glossary, đơn hàng được coi là **Paid** khi nào?
A) Khi số tiền nhận được khớp đúng tổng tiền đơn
B) Khi khách bấm "Đặt hàng"
C) Khi kho soạn xong hàng
D) Khi khách nhận được email xác nhận

<details><summary>Đáp án</summary>

**A.** Luật của anh Nam (kế toán); trả thiếu/dư phải xử lý riêng. Code: `ConfirmPayment` kiểm tra `amountReceived == TotalAmount`. 📖 interview-notes; `Order.cs`.
</details>

**A11.** Trong Break & Fix, đổi `Place()` thành `ProcessOrder()` dẫn tới điều gì?
A) Code không biên dịch được
B) Không có gì xảy ra
C) Database bị lỗi
D) Test ngôn ngữ đỏ, và domain expert không còn đọc được ý nghĩa của method

<details><summary>Đáp án</summary>

**D.** `Process` nằm trong danh sách từ kỹ thuật bị cấm; quan trọng hơn: "process" không nói lên hành động nghiệp vụ nào. 📖 💥.
</details>

**A12.** Muốn thêm khái niệm mới "hoàn tiền một phần" vào code, thứ tự đúng là?
A) Viết code trước, cập nhật glossary khi rảnh
B) Thống nhất với domain expert và thêm vào glossary trước, rồi mới đưa vào code
C) Không cần glossary vì code là tài liệu
D) Đặt tên tạm `HandlePartial` rồi đổi sau

<details><summary>Đáp án</summary>

**B.** Code đi theo ngôn ngữ, không phải ngược lại. 📖 💥 bước 4 (Fix).
</details>

**A13.** Kỹ thuật phỏng vấn domain expert nào được khuyên trong lab?
A) Hỏi định nghĩa trừu tượng của từng từ
B) Hỏi ví dụ cụ thể ("kể lần gần nhất…") và hỏi "rồi sao nữa?" để lần ra trạng thái tiếp theo và ngoại lệ
C) Gửi form khảo sát qua email
D) Đọc code legacy cho domain expert nghe

<details><summary>Đáp án</summary>

**B.** Ví dụ cụ thể lộ ra nghĩa thật và các ca ngoại lệ (trả thiếu tiền, huỷ sau khi đóng gói). 📖 🔍 *Phỏng vấn domain expert thế nào*.
</details>

**A14.** Glossary của lab ghi "Phạm vi: Ordering context". Vì sao?
A) Vì chỉ có team Ordering đọc glossary
B) Vì glossary bị giới hạn số dòng
C) Vì một từ chỉ có nghĩa chặt chẽ trong một context; "đơn hàng" của Kho có thể là một khái niệm khác
D) Vì các context khác không cần ngôn ngữ

<details><summary>Đáp án</summary>

**C.** Ngôn ngữ thống nhất **trong** ranh giới — dẫn tới Bounded Context ở Lab 03. 📖 🔍 *Một ngôn ngữ chỉ đúng trong một context*.
</details>

**A15.** `IsReadyForFulfillment` thay thế cho thứ gì trong code legacy?
A) `CheckFlag(data)` — kiểm tra `Status == 3`
B) `ProcessData(data, 1)`
C) `ERR_03`
D) `OrderData.Amt`

<details><summary>Đáp án</summary>

**A.** Câu hỏi của chị Hoa "đơn soạn được chưa?" trở thành một property có tên nghiệp vụ. 📖 🔍 ví dụ code ✅.
</details>

**A16.** Phát biểu nào **sai** về Ubiquitous Language?
A) Nó tiến hoá khi hiểu biết về domain tăng lên
B) Đổi tên trong code theo ngôn ngữ mới là việc bình thường
C) Nó giúp kiểm tra model khi nói chuyện với domain expert
D) Một khi chốt thì không bao giờ được thay đổi

<details><summary>Đáp án</summary>

**D.** UL sống và tiến hoá cùng model; refactor tên là chuyện thường. 📖 🔍 *Ubiquitous Language* (gạch đầu dòng "Tiến hoá").
</details>

**A17.** Thuật ngữ nào được glossary đánh dấu là **ngoài phạm vi** Ordering?
A) Soạn hàng / đóng gói (pick, pack)
B) Order Line
C) Place
D) Awaiting Payment

<details><summary>Đáp án</summary>

**A.** Pick/pack thuộc Fulfillment/Inventory — để dành cho context khác. 📖 glossary mục *Ngoài phạm vi Ordering*.
</details>

**A18.** Với team Việt Nam, cách tiếp cận nào hợp lý cho tên trong code?
A) Bắt buộc dịch mọi tên class sang tiếng Việt không dấu
B) Mỗi dev tự chọn tiếng Anh hoặc tiếng Việt
C) Code tiếng Anh, glossary ghi ánh xạ 1–1 với từ tiếng Việt nghiệp vụ dùng hằng ngày
D) Dùng tên viết tắt cho ngắn

<details><summary>Đáp án</summary>

**C.** Điều quan trọng là nhất quán và ánh xạ được ghi lại, không dịch tuỳ hứng. 📖 🎤 câu 4.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Theo Fowler (*Ubiquitous Language*), Evans dùng thuật ngữ này để chỉ việc gì?
A) Dịch tài liệu sang nhiều thứ tiếng
B) Chuẩn hoá tên bảng database
C) Xây dựng một ngôn ngữ chung, chặt chẽ giữa developer và người dùng
D) Viết comment cho code

<details><summary>Đáp án</summary>

**C.** 📖 [Ubiquitous Language](https://martinfowler.com/bliki/UbiquitousLanguage.html) — câu mở đầu.
</details>

**B2.** Cũng bài đó: ngôn ngữ này nên dựa trên cái gì?
A) Domain Model được dùng trong phần mềm
B) Từ điển tiếng Anh
C) Tên các màn hình UI
D) Schema database

<details><summary>Đáp án</summary>

**A.** Ngôn ngữ và model gắn chặt: đổi ngôn ngữ là đổi model. 📖 [Ubiquitous Language](https://martinfowler.com/bliki/UbiquitousLanguage.html).
</details>

**B3.** Vì sao ngôn ngữ phải **chặt chẽ** (rigorous) theo bài của Fowler?
A) Vì domain expert thích từ chuyên môn
B) Vì tiếng Anh có nhiều từ đồng nghĩa
C) Vì luật pháp yêu cầu
D) Vì phần mềm không xử lý tốt sự mơ hồ

<details><summary>Đáp án</summary>

**D.** 📖 [Ubiquitous Language](https://martinfowler.com/bliki/UbiquitousLanguage.html).
</details>

**B4.** Fowler nêu một cách quan trọng để **kiểm tra** model là gì?
A) Chạy load test
B) Dùng chính ngôn ngữ đó trong hội thoại với domain expert
C) Vẽ class diagram
D) Đếm số dòng code

<details><summary>Đáp án</summary>

**B.** Nếu câu nói nghe kỳ với domain expert, model có vấn đề. 📖 [Ubiquitous Language](https://martinfowler.com/bliki/UbiquitousLanguage.html).
</details>

**B5.** Trong đoạn trích Evans ở bài *Ubiquitous Language*, domain expert có trách nhiệm gì?
A) Viết code
B) Phản đối những thuật ngữ hay cấu trúc vụng về, không đủ diễn đạt hiểu biết của domain
C) Duyệt pull request
D) Thiết kế database

<details><summary>Đáp án</summary>

**B.** Còn developer phải để ý sự mơ hồ, mâu thuẫn sẽ làm hỏng thiết kế. 📖 [Ubiquitous Language](https://martinfowler.com/bliki/UbiquitousLanguage.html) — đoạn trích Evans.
</details>

**B6.** Theo Fowler (*Bounded Context*), Bounded Context là gì trong DDD?
A) Một pattern về database
B) Một loại microservice
C) Một khái niệm của Clean Architecture
D) Một pattern trung tâm, trọng tâm của phần strategic design

<details><summary>Đáp án</summary>

**D.** 📖 [Bounded Context](https://martinfowler.com/bliki/BoundedContext.html) — đoạn đầu.
</details>

**B7.** Ví dụ trong bài *Bounded Context*: ở công ty điện lực, từ nào mang nhiều nghĩa?
A) "Meter"
B) "Invoice"
C) "Grid"
D) "Account"

<details><summary>Đáp án</summary>

**A.** "Meter" có thể là kết nối lưới–địa điểm, lưới–khách hàng, hoặc cái đồng hồ vật lý. 📖 [Bounded Context](https://martinfowler.com/bliki/BoundedContext.html).
</details>

**B8.** Theo bài *Bounded Context*, hai polyseme (một từ nhiều nghĩa) hay gặp là gì?
A) "Order" và "Invoice"
B) "User" và "Role"
C) "Customer" và "Product"
D) "Price" và "Discount"

<details><summary>Đáp án</summary>

**C.** Đó cũng là lý do Lab 03 tách `Product` của ShopFlow. 📖 [Bounded Context](https://martinfowler.com/bliki/BoundedContext.html).
</details>

**B9.** Bài *Bounded Context* nói gì về việc thống nhất **một** model cho toàn bộ domain lớn?
A) Không khả thi và không đáng chi phí; mỗi Bounded Context có model thống nhất riêng
B) Là mục tiêu bắt buộc của DDD
C) Chỉ làm được khi dùng microservices
D) Nên làm ngay từ đầu dự án

<details><summary>Đáp án</summary>

**A.** 📖 [Bounded Context](https://martinfowler.com/bliki/BoundedContext.html).
</details>

**B10.** Theo Fowler, yếu tố thường chi phối việc vẽ ranh giới Bounded Context là gì?
A) Cấu trúc thư mục code
B) Ngôn ngữ lập trình
C) Văn hoá con người — ngôn ngữ khác thì cần model khác
D) Số lượng bảng database

<details><summary>Đáp án</summary>

**C.** 📖 [Bounded Context](https://martinfowler.com/bliki/BoundedContext.html).
</details>

**B11.** Theo bài *Bounded Context*, một model phải "unified" nghĩa là gì?
A) Dùng chung cho mọi team
B) Được lưu trong một database
C) Viết bằng một ngôn ngữ lập trình
D) Nhất quán bên trong, không có mâu thuẫn

<details><summary>Đáp án</summary>

**D.** 📖 [Bounded Context](https://martinfowler.com/bliki/BoundedContext.html).
</details>

**B12.** Theo Fowler, quan hệ giữa các Bounded Context thường được thể hiện bằng gì?
A) Sequence diagram
B) Context map
C) ER diagram
D) Gantt chart

<details><summary>Đáp án</summary>

**B.** Chủ đề của Lab 04. 📖 [Bounded Context](https://martinfowler.com/bliki/BoundedContext.html).
</details>
