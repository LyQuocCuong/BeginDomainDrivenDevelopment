# Lab 13 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Lỗi nào là **lỗi nghiệp vụ dự kiến**, nên trả về `Result`?
A) Database không kết nối được
B) Khách trả tiền lần hai cho một đơn đã thanh toán
C) `NullReferenceException` trong handler
D) Hết bộ nhớ

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Ba loại lỗi*.
</details>

**A2.** Vì sao `void Ship()` throw exception là vấn đề với caller?
A) Chạy chậm
B) Không compile
C) Chữ ký không cho biết method có thể từ chối → caller dễ quên xử lý → 500
D) Không test được

<details><summary>Đáp án</summary>

**C.** 📖 🔍 *Ba loại lỗi*.
</details>

**A3.** `Error` trong ShopFlow gồm những gì?
A) Code ổn định, Message cho người đọc, Type (Validation/NotFound/Conflict)
B) Chỉ message
C) Stack trace
D) HTTP status code

<details><summary>Đáp án</summary>

**A.** 📖 🔍 *Result pattern*.
</details>

**A4.** Hai `Error` bằng nhau khi nào?
A) Cùng message
B) Cùng code — message có thể chứa chi tiết khác nhau
C) Cùng instance
D) Không bao giờ

<details><summary>Đáp án</summary>

**B.** Test `Errors_are_equal_when_their_codes_are_equal_whatever_the_details`. 📖 🔍.
</details>

**A5.** `return OrderErrors.NotPaid;` trong method trả `Result` compile được vì sao?
A) `Error` kế thừa `Result`
B) Dùng reflection
C) Compiler bỏ qua
D) `Result` có implicit conversion từ `Error` thành failure

<details><summary>Đáp án</summary>

**D.** 📖 🛠️ *Bước 1*.
</details>

**A6.** Đọc `Value` của một `Result<T>` thất bại thì sao?
A) Trả `default`
B) Trả null
C) Throw `InvalidOperationException` — đó là bug của caller
D) Trả về Error

<details><summary>Đáp án</summary>

**C.** 📖 🔍 *Result pattern*; test `Reading_the_value_of_a_failure_is_a_programming_error`.
</details>

**A7.** Input sai định dạng (số lượng 0) được xử lý thế nào ở Lab 13?
A) VO vẫn throw `DomainException`; Lab 15 sẽ validate trước khi vào domain
B) Trả Result
C) Bỏ qua
D) 500

<details><summary>Đáp án</summary>

**A.** 📖 🔍 bảng *Ba loại lỗi*; test `Malformed_input_is_still_an_exception_from_the_value_objects`.
</details>

**A8.** Lỗi hạ tầng (DB sập) xử lý thế nào?
A) Trả `Result` với code `db.down`
B) Exception, không bắt nếu không biết xử lý; cấp cao nhất log + 500
C) Trả 404
D) Retry vô hạn trong domain

<details><summary>Đáp án</summary>

**B.** 📖 🔍; 🧯.
</details>

**A9.** `ErrorType.Conflict` ánh xạ sang HTTP nào?
A) 400
B) 404
C) 409
D) 500

<details><summary>Đáp án</summary>

**C.** 📖 🔍 *`ErrorType` → HTTP*.
</details>

**A10.** Ánh xạ lỗi sang HTTP nằm ở đâu?
A) Trong `Order`
B) Trong repository
C) Trong `OrderErrors`
D) Một chỗ duy nhất ở layer API (`ErrorHttpMapping`)

<details><summary>Đáp án</summary>

**D.** 📖 🔍; 🎤 câu 5.
</details>

**A11.** Khi handler gặp lỗi đầu tiên, điều gì **không** xảy ra?
A) Trả về Error
B) Không lưu đơn và không phát domain event
C) Dừng xử lý
D) Giữ nguyên dữ liệu

<details><summary>Đáp án</summary>

**B.** Test `A_refused_command_is_neither_saved_nor_announced`. 📖 🛠️ *Bước 3*.
</details>

**A12.** Trong Break & Fix, vì sao `throw` trong `PriceOf` (trả `Result<Money>`) vẫn compile?
A) Throw expression hợp kiểu với mọi kiểu → compiler không cứu được
B) Vì `DomainException` kế thừa `Result`
C) Vì có `#pragma`
D) Không compile

<details><summary>Đáp án</summary>

**A.** 📖 💥 bước 2.
</details>

**A13.** Hậu quả của Break & Fix trong API là gì?
A) 404
B) 409
C) Không ảnh hưởng
D) 500 vì `CheckoutCartHandler` không bắt exception, và log đầy exception cho việc xảy ra hằng ngày

<details><summary>Đáp án</summary>

**D.** 📖 💥 bước 3.
</details>

**A14.** Mã lỗi `order.not_awaiting_payment` là gì đối với client?
A) Chi tiết nội bộ có thể đổi tự do
B) Hợp đồng — đổi mã là breaking change
C) Chỉ để log
D) Bản dịch

<details><summary>Đáp án</summary>

**B.** 📖 🎤 câu 3; 🧯.
</details>

**A15.** Test convention nào bảo đảm command có thể bị từ chối thì trả Result?
A) `Every_error_code_is_unique`
B) `Domain_does_not_depend_on_frameworks`
C) `Commands_that_can_be_refused_return_a_result_instead_of_throwing` (không method command `void` trên `Order`/`Cart`)
D) `A_success_has_no_error`

<details><summary>Đáp án</summary>

**C.** 📖 🔭.
</details>

**A16.** `OrderBuilder` làm gì khi domain từ chối một bước?
A) Throw — trong test setup, bị từ chối là bug của test
B) Bỏ qua
C) Trả `Result`
D) Thử lại

<details><summary>Đáp án</summary>

**A.** 📖 🔭.
</details>

**A17.** Lan truyền lỗi từ `PriceOf` lên `Cart.Checkout` viết thế nào?
A) `try { … } catch { }`
B) `var price = prices.PriceOf(sku); if (price.IsFailure) return price.Error;`
C) `price.Value!`
D) `throw price.Error;`

<details><summary>Đáp án</summary>

**B.** 📖 🛠️ *Bước 2*.
</details>

**A18.** Nhược điểm chính của Result pattern trong C#?
A) Không test được
B) Chậm hơn exception
C) Không dùng được với async
D) Code dài hơn (`if (IsFailure) return …` khắp nơi) và có thể bị bỏ qua giá trị trả về

<details><summary>Đáp án</summary>

**D.** 📖 🎤 câu 2.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Khorikov so sánh việc lạm dụng exception với điều gì?
A) Biến toàn cục
B) Câu lệnh `goto`
C) Singleton
D) Vòng lặp vô hạn

<details><summary>Đáp án</summary>

**B.** 📖 [Error handling: Exception or Result?](https://enterprisecraftsmanship.com/posts/error-handling-exception-or-result/).
</details>

**B2.** Theo Khorikov, lỗi **dự kiến** nên được biểu diễn thế nào?
A) Một `Result` tường minh
B) Exception
C) Log
D) Mã trả về số nguyên

<details><summary>Đáp án</summary>

**A.** 📖 [Error handling: Exception or Result?](https://enterprisecraftsmanship.com/posts/error-handling-exception-or-result/).
</details>

**B3.** Khorikov khuyên gì về việc bắt exception?
A) Bắt mọi exception ở mọi tầng
B) Bắt `Exception` rồi trả 400
C) Không bắt exception mà bạn không biết cách xử lý
D) Không bao giờ throw

<details><summary>Đáp án</summary>

**C.** 📖 [Error handling: Exception or Result?](https://enterprisecraftsmanship.com/posts/error-handling-exception-or-result/).
</details>

**B4.** Theo Khorikov, có nên chủ động trả 500 cho một lỗi đã lường trước?
A) Có, luôn luôn
B) Có, nếu lỗi nghiêm trọng
C) Chỉ trong môi trường dev
D) Không bao giờ — 500 dành cho lỗi không mong đợi, do handler cấp cao nhất trả

<details><summary>Đáp án</summary>

**D.** 📖 [Error handling: Exception or Result?](https://enterprisecraftsmanship.com/posts/error-handling-exception-or-result/).
</details>

**B5.** Theo Khorikov, lỗi dự kiến nên được bắt (chuyển thành Result) ở đâu?
A) Ở tầng thấp nhất có thể
B) Ở UI
C) Ở middleware toàn cục
D) Không bắt

<details><summary>Đáp án</summary>

**A.** 📖 [Error handling: Exception or Result?](https://enterprisecraftsmanship.com/posts/error-handling-exception-or-result/).
</details>

**B6.** Theo *Always-Valid Domain Model*, vi phạm invariant và input không hợp lệ được xử lý khác nhau thế nào?
A) Cả hai throw
B) Cả hai trả Result
C) Vi phạm invariant → exception; input không hợp lệ → Result
D) Bỏ qua cả hai

<details><summary>Đáp án</summary>

**C.** Khác biệt nằm ở góc nhìn: cùng một quy tắc, ở biên là validation, bên trong domain là invariant. 📖 [Always-Valid Domain Model](https://enterprisecraftsmanship.com/posts/always-valid-domain-model/).
</details>

**B7.** Câu nào tóm tắt nguyên tắc của *Always-Valid Domain Model*?
A) Domain class có thể tạm thời không hợp lệ
B) Domain class phải luôn tự bảo vệ để không bao giờ rơi vào trạng thái không hợp lệ
C) Validation chỉ đặt ở UI
D) Dùng `IsValid()` trước khi lưu

<details><summary>Đáp án</summary>

**B.** 📖 [Always-Valid Domain Model](https://enterprisecraftsmanship.com/posts/always-valid-domain-model/).
</details>

**B8.** Theo *Always-Valid Domain Model*, "data validation" và "business validation" khác nhau thế nào?
A) Không có khác biệt thật sự giữa hai loại
B) Data validation ở DB, business ở UI
C) Business validation không cần
D) Data validation dùng exception, business dùng Result

<details><summary>Đáp án</summary>

**A.** 📖 [Always-Valid Domain Model](https://enterprisecraftsmanship.com/posts/always-valid-domain-model/).
</details>

**B9.** Trong *Validation and DDD*, vì sao cách dùng `IsValid()` trên entity bị coi là không chấp nhận được?
A) Chậm
B) Không dùng được với EF
C) Entity được phép ở trạng thái không hợp lệ — invariant chỉ được giữ lỏng lẻo
D) Không test được

<details><summary>Đáp án</summary>

**C.** 📖 [Validation and DDD](https://enterprisecraftsmanship.com/posts/validation-and-ddd/).
</details>

**B10.** Cách **TryExecute** trong *Validation and DDD* giống API nào của .NET?
A) `int.TryParse` — trả về thành công/thất bại kèm danh sách lỗi thay vì throw
B) `Task.Run`
C) `Console.WriteLine`
D) `Dictionary.Add`

<details><summary>Đáp án</summary>

**A.** 📖 [Validation and DDD](https://enterprisecraftsmanship.com/posts/validation-and-ddd/).
</details>

**B11.** Cách **Execute/CanExecute** (ví dụ `CanDeliver` + `Deliver`) dựa trên nguyên tắc nào?
A) DRY
B) Command-Query Separation: một query hỏi được không, command throw nếu bị gọi sai
C) Open/Closed
D) YAGNI

<details><summary>Đáp án</summary>

**B.** Hợp nhất với giao diện task-based. 📖 [Validation and DDD](https://enterprisecraftsmanship.com/posts/validation-and-ddd/).
</details>

**B12.** Theo *Validation and DDD*, lựa chọn giữa các cách validate thực chất là đánh đổi giữa gì?
A) Tốc độ và bộ nhớ
B) Bảo mật và tiện dụng
C) Test và production
D) Sự thuần khiết (purity) và sự dễ triển khai

<details><summary>Đáp án</summary>

**D.** 📖 [Validation and DDD](https://enterprisecraftsmanship.com/posts/validation-and-ddd/).
</details>
