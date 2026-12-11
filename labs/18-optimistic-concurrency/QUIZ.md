# Lab 18 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Vì sao `Order.Refund` đúng mà đơn vẫn bị hoàn gấp đôi trong ticket?
A) Code domain sai
B) Mỗi request có một instance riêng, đọc cùng phiên bản cũ; invariant chỉ đúng trong một instance
C) Money làm tròn sai
D) Thiếu validator

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Invariant đúng trong MỘT instance*.
</details>

**A2.** Hiện tượng trong ticket gọi là gì?
A) Dirty read
B) Phantom read
C) Lost update
D) Deadlock

<details><summary>Đáp án</summary>

**C.** 📖 🔍.
</details>

**A3.** `xmin` của PostgreSQL là gì?
A) Cột hệ thống chứa id transaction ghi dòng gần nhất — đổi sau mỗi lần ghi
B) Cột do EF thêm
C) Giá trị nhỏ nhất của bảng
D) Khoá chính

<details><summary>Đáp án</summary>

**A.** 📖 🔍 *Optimistic concurrency*.
</details>

**A4.** Lab map version thế nào?
A) Thêm `public uint Version` vào `Order`
B) Thêm cột mới `Version`
C) `[Timestamp]` trên domain
D) Shadow property `Property<uint>("Version").IsRowVersion()` → `xmin`; domain không biết

<details><summary>Đáp án</summary>

**D.** 📖 🔍.
</details>

**A5.** Migration `AddOrderRefunds` có tạo cột cho version không?
A) Có, cột `Version`
B) Không — Npgsql bỏ qua `xmin` vì cột hệ thống đã tồn tại
C) Có, cột `xmin` kiểu int
D) Phải viết tay

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 2*.
</details>

**A6.** Câu UPDATE có điều kiện gì thêm?
A) `AND xmin = @original` — 0 dòng bị ảnh hưởng nghĩa là có người ghi trước
B) `FOR UPDATE`
C) `LIMIT 1`
D) Không có

<details><summary>Đáp án</summary>

**A.** 📖 🔍; 🔭.
</details>

**A7.** Ai biết về `DbUpdateConcurrencyException`?
A) Domain
B) Application
C) Chỉ Infrastructure (`EfUnitOfWork`), dịch sang `ConcurrencyConflictException`
D) Api

<details><summary>Đáp án</summary>

**C.** 📖 🔍 bảng *Ai làm gì*.
</details>

**A8.** Request thua cuộc nhận gì qua API?
A) 500
B) 409 `concurrency.conflict`
C) 404
D) 204

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 4*.
</details>

**A9.** Vì sao request thua cuộc không gửi tiền?
A) Gateway tự kiểm tra
B) Event bị lưu lại
C) Ném exception ở bước commit nên không tới bước dispatch event (dispatch sau commit, Lab 16)
D) Do may mắn

<details><summary>Đáp án</summary>

**C.** 📖 🛠️ *Bước 3*.
</details>

**A10.** Hoàn lần hai **tuần tự** vượt số còn lại thì lỗi gì?
A) `order.refund_exceeds_paid` — invariant bắt được vì đọc dữ liệu mới
B) `concurrency.conflict`
C) 500
D) Thành công

<details><summary>Đáp án</summary>

**A.** 📖 🔭.
</details>

**A11.** Break & Fix "lấy version mới rồi SaveChanges lại" là chiến lược gì?
A) Store wins
B) Merge
C) Pessimistic lock
D) Client wins — ghi đè dữ liệu của người khác, lost update quay lại

<details><summary>Đáp án</summary>

**D.** 📖 💥.
</details>

**A12.** Retry tự động an toàn khi nào?
A) Khi gọi lại `SaveChanges`
B) Khi chạy lại **cả use case** trong scope mới (DbContext mới) để invariant được kiểm tra trên dữ liệu mới
C) Không bao giờ
D) Khi tắt token

<details><summary>Đáp án</summary>

**B.** Test `After_a_conflict_running_the_use_case_again_on_fresh_data_re_checks_the_invariant`.
</details>

**A13.** `ConcurrencyConflictBehavior` đứng ở đâu trong pipeline?
A) Ngoài cùng
B) Trước Logging
C) Trong cùng: `Logging(Validation(Concurrency(handler)))`
D) Không trong pipeline

<details><summary>Đáp án</summary>

**C.** 📖 🛠️ *Bước 4*.
</details>

**A14.** Vì sao lab chọn optimistic thay vì pessimistic?
A) Xung đột hiếm nhưng phải phát hiện; không muốn khoá/chờ/deadlock trong ứng dụng web
B) PostgreSQL không có lock
C) EF không hỗ trợ lock
D) Optimistic không cần test

<details><summary>Đáp án</summary>

**A.** 📖 ⚖️.
</details>

**A15.** Vì sao migration có bước `UPDATE "Orders" SET "RefundedCurrency" = "Currency"`?
A) Cho đẹp
B) Bắt buộc bởi Npgsql
C) Để tạo index
D) Đơn cũ sẽ có currency `""` và `Currency.FromCode("")` ném lỗi khi load

<details><summary>Đáp án</summary>

**D.** 📖 🛠️ *Bước 2*; 🧯.
</details>

**A16.** Test mô phỏng hai nhân viên chồng nhau thế nào cho xác định (không phụ thuộc may rủi)?
A) Chạy `Task.WhenAll` nhiều lần
B) Scope A load đơn trước; scope B hoàn tiền và commit; rồi A hoàn tiền trên phiên bản đã load
C) Sleep ngẫu nhiên
D) Dùng hai database

<details><summary>Đáp án</summary>

**B.** Test `Two_agents_refunding_at_once_send_the_money_back_only_once`.
</details>

**A17.** Lưu hai lần liên tiếp từ **cùng** DbContext có xung đột không?
A) Có
B) Không — sau mỗi lần lưu EF đọc lại `xmin` mới (`RETURNING xmin`)
C) Tuỳ may
D) Chỉ lần đầu

<details><summary>Đáp án</summary>

**B.** Test `Saving_twice_in_a_row_from_the_same_context_is_not_a_conflict`.
</details>

**A18.** Đơn được hoàn toàn bộ có trạng thái gì, và có hủy được không?
A) `Cancelled`; hủy được
B) `Paid`; hủy được
C) `Refunded`; không hủy được (`order.already_paid`)
D) `Shipped`

<details><summary>Đáp án</summary>

**C.** Test `A_refunded_order_cannot_be_cancelled`.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Theo *EF Core — Handling concurrency conflicts*, optimistic concurrency của EF Core giả định gì?
A) Xung đột tương đối hiếm; không khoá, save thất bại nếu dữ liệu đã đổi sau khi đọc
B) Xung đột thường xuyên
C) Phải khoá trước khi đọc
D) Không bao giờ có xung đột

<details><summary>Đáp án</summary>

**A.** 📖 [Handling concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency).
</details>

**B2.** Cùng trang: khi UPDATE ảnh hưởng 0 dòng thì sao?
A) EF bỏ qua
B) EF thử lại
C) `SaveChanges` ném `DbUpdateConcurrencyException`
D) EF tạo dòng mới

<details><summary>Đáp án</summary>

**C.** 📖 [Handling concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency).
</details>

**B3.** Cùng trang: concurrency token do **ứng dụng** quản lý (`IsConcurrencyToken`) đòi hỏi gì?
A) Không gì cả
B) Ứng dụng phải gán giá trị mới mỗi lần lưu (ví dụ `Version = Guid.NewGuid()`)
C) DB tự tăng
D) Chỉ dùng cho SQLite

<details><summary>Đáp án</summary>

**B.** 📖 [Handling concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency) — *Application-managed concurrency tokens*.
</details>

**B4.** Cùng trang: ba tập giá trị khi giải quyết xung đột là gì?
A) Old, new, merged
B) Client, server, cache
C) Current (app muốn ghi), original (lúc đọc), database (đang lưu)
D) Insert, update, delete

<details><summary>Đáp án</summary>

**C.** 📖 [Handling concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency) — *Resolving concurrency conflicts*.
</details>

**B5.** Cùng trang: thao tác nào **thường không** gây concurrency exception?
A) Insert
B) Update
C) Delete
D) Cả ba đều gây

<details><summary>Đáp án</summary>

**A.** 📖 [Handling concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency).
</details>

**B6.** Cùng trang: các lựa chọn khi gặp xung đột được nêu là gì?
A) Chỉ retry
B) Báo người dùng, retry tự động, hoặc merge
C) Chỉ ghi đè
D) Xoá dữ liệu

<details><summary>Đáp án</summary>

**B.** 📖 [Handling concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency).
</details>

**B7.** Cùng trang: dùng isolation level (repeatable read/serializable) thay token có nhược điểm gì?
A) Transaction phải bao trùm cả thao tác nên cần giữ ngắn
B) Không chạy trên PostgreSQL
C) Không phát hiện được xung đột
D) Cần thêm cột

<details><summary>Đáp án</summary>

**A.** 📖 [Handling concurrency conflicts](https://learn.microsoft.com/en-us/ef/core/saving/concurrency) — *Using isolation levels*.
</details>

**B8.** Theo tài liệu Npgsql, vì sao dùng `xmin` làm concurrency token?
A) Là khoá chính
B) PostgreSQL không có cột "last modified" tự cập nhật; `xmin` giữ id transaction cập nhật gần nhất
C) Bắt buộc bởi EF
D) Nhanh hơn Guid

<details><summary>Đáp án</summary>

**B.** 📖 [Npgsql — Concurrency tokens](https://www.npgsql.org/efcore/modeling/concurrency.html).
</details>

**B9.** Cùng trang: map `xmin` thế nào?
A) Property `string` với `HasColumnName("xmin")`
B) Bắt buộc `IsConcurrencyToken` trên Guid
C) Property `uint` với `[Timestamp]` hoặc `.IsRowVersion()`
D) Không map được

<details><summary>Đáp án</summary>

**C.** 📖 [Npgsql — Concurrency tokens](https://www.npgsql.org/efcore/modeling/concurrency.html).
</details>

**B10.** Cùng trang: từ Npgsql 11.0, lỗi serialization (40001) và deadlock (40P01) khi SaveChanges được báo thế nào?
A) `PostgresException` trực tiếp
B) `TimeoutException`
C) Bị nuốt
D) `DbUpdateConcurrencyException` (PostgresException gốc là inner exception)

<details><summary>Đáp án</summary>

**D.** 📖 [Npgsql — Concurrency tokens](https://www.npgsql.org/efcore/modeling/concurrency.html) — *Database concurrency failures*.
</details>

**B11.** Theo Fowler, Optimistic Offline Lock phát hiện xung đột khi nào?
A) Lúc người dùng bắt đầu sửa
B) Lúc kiểm tra trước khi commit (pre-commit validation)
C) Mỗi giây
D) Sau khi commit

<details><summary>Đáp án</summary>

**B.** 📖 [Optimistic Offline Lock](https://martinfowler.com/eaaCatalog/optimisticOfflineLock.html).
</details>

**B12.** Cùng trang: so với Pessimistic Offline Lock, optimistic phù hợp khi nào?
A) Khả năng xung đột thấp — cho phép nhiều người làm việc cùng dữ liệu một lúc
B) Xung đột rất cao
C) Chỉ một người dùng
D) Không bao giờ

<details><summary>Đáp án</summary>

**A.** 📖 [Optimistic Offline Lock](https://martinfowler.com/eaaCatalog/optimisticOfflineLock.html).
</details>
