# Lab 12 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Tên nào phù hợp cho một domain event?
A) `PlaceOrder`
B) `OrderUpdate`
C) `OrderPlaced`
D) `OrderManagerEvent`

<details><summary>Đáp án</summary>

**C.** Thì quá khứ, nghĩa nghiệp vụ. 📖 🔍 *Chữ "khi"*; 🧯.
</details>

**A2.** Bug của ticket SF-1108 là gì?
A) Mail gửi từ trong `Order.Place()` trước khi biết lưu thành công → DB lỗi khách vẫn nhận mail
B) Mail gửi hai lần
C) Không gửi được mail
D) Mail sai ngôn ngữ

<details><summary>Đáp án</summary>

**A.** 📖 🎫; 💥.
</details>

**A3.** Trong ShopFlow, aggregate làm gì với domain event?
A) Gửi ngay tới handler
B) Ghi lại vào danh sách của chính nó (raise); application phát sau
C) Lưu vào database
D) Bỏ qua

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Raise vs Dispatch*.
</details>

**A4.** Vì sao `Raise` đặt **sau** khi state đã đổi và mọi guard đã qua?
A) Để chạy nhanh hơn
B) Vì compiler bắt buộc
C) Vì handler cần đọc state
D) Command bị từ chối thì không được có event cho điều chưa xảy ra

<details><summary>Đáp án</summary>

**D.** Test `A_rejected_command_records_no_event`. 📖 🛠️ *Bước 2*.
</details>

**A5.** `PullDomainEvents()` làm gì?
A) Trả bản sao các event và xoá danh sách — mỗi event chỉ phát một lần
B) Chỉ đọc danh sách
C) Phát event
D) Lưu event vào DB

<details><summary>Đáp án</summary>

**A.** 📖 🛠️ *Bước 1*.
</details>

**A6.** ShopFlow phát domain event lúc nào?
A) Ngay khi raise
B) Trước `SaveChangesAsync`
C) Sau `SaveChangesAsync` thành công
D) Mỗi giờ một lần

<details><summary>Đáp án</summary>

**C.** 📖 🔍 *Phát trước hay sau khi commit?*.
</details>

**A7.** Rủi ro còn lại của "phát sau commit" là gì và lab nào xử lý?
A) Mail gửi hai lần — Lab 13
B) Process chết giữa lưu và phát → mất event — Outbox ở Lab 28
C) Không có rủi ro
D) Chậm — Lab 16

<details><summary>Đáp án</summary>

**B.** 📖 🔍 bảng trước/sau commit.
</details>

**A8.** Điểm thưởng được cộng khi nào theo yêu cầu Marketing?
A) Khi đặt (`OrderPlaced`)
B) Khi giao (`OrderShipped`)
C) Khi đăng ký
D) Khi thanh toán (`OrderPaid`)

<details><summary>Đáp án</summary>

**D.** 📖 🎫; test `Loyalty_points_are_earned_when_the_order_is_paid_not_when_it_is_placed`.
</details>

**A9.** Handler của domain event đặt ở layer nào trong ShopFlow?
A) Application
B) Domain
C) Api
D) Database

<details><summary>Đáp án</summary>

**A.** 📖 🛠️ *Bước 4*; 🎤 câu 5.
</details>

**A10.** Domain event nên chứa gì?
A) Cả aggregate `Order`
B) DbContext
C) ID và value cần thiết, bất biến
D) HTTP request

<details><summary>Đáp án</summary>

**C.** Test `A_domain_event_carries_ids_and_values_never_an_aggregate`. 📖 🔍; 🧯.
</details>

**A11.** Một `OrderPlaced` kích hoạt bao nhiêu handler trong ShopFlow?
A) Một
B) Hai — gửi mail xác nhận và xoá giỏ hàng
C) Ba
D) Không có

<details><summary>Đáp án</summary>

**B.** 📖 🔭.
</details>

**A12.** Vì sao xoá giỏ hàng là handler riêng thay vì làm trong `Cart.Checkout`?
A) Vì Cart không có method Clear
B) Vì xoá chậm
C) Mỗi transaction một aggregate (Lab 09); xoá giỏ là transaction riêng khi có `OrderPlaced`
D) Vì Marketing yêu cầu

<details><summary>Đáp án</summary>

**C.** 📖 code `ClearCartWhenOrderPlaced`; Lab 11.
</details>

**A13.** `Customer.Reconstitute` có raise `CustomerRegistered` không?
A) Không — khách đã đăng ký từ trước; chỉ `Register` raise
B) Có
C) Chỉ khi tier Gold
D) Chỉ trong test

<details><summary>Đáp án</summary>

**A.** 📖 🛠️ *Bước 2*.
</details>

**A14.** Chữ nào trong yêu cầu nghiệp vụ thường báo hiệu domain event?
A) "nếu"
B) "luôn luôn"
C) "không được"
D) "khi"

<details><summary>Đáp án</summary>

**D.** 📖 🔍 *Chữ "khi"*.
</details>

**A15.** Domain event khác integration event ở điểm nào?
A) Không khác
B) Domain event in-process trong một context; integration event vượt ranh giới service qua broker, là hợp đồng có version
C) Integration event chỉ dùng trong test
D) Domain event luôn bất đồng bộ

<details><summary>Đáp án</summary>

**B.** 📖 🔍 *Domain event vs Integration event*.
</details>

**A16.** Trong Break & Fix, gọi `SmtpClient` trong `Order.Place` làm test kiến trúc nào đỏ?
A) `Infrastructure_does_not_depend_on_api`
B) `An_aggregate_has_no_public_constructor`
C) `Domain_does_not_depend_on_frameworks` (`System.Net.Mail`)
D) Không test nào

<details><summary>Đáp án</summary>

**C.** 📖 💥.
</details>

**A17.** `DomainEventDispatcher` tìm handler bằng cách nào?
A) Dựng `IDomainEventHandler<KiểuRuntimeCủaEvent>` và lấy mọi handler đăng ký trong DI
B) Đọc file cấu hình
C) Gọi tất cả class trong assembly
D) Hard-code từng event

<details><summary>Đáp án</summary>

**A.** 📖 🛠️ *Bước 3*.
</details>

**A18.** Lợi ích của domain event khi thêm phản ứng mới (ví dụ gửi SMS)?
A) Phải sửa `Order`
B) Phải sửa mọi handler
C) Không làm được
D) Chỉ cần thêm handler mới; `Order` không đổi

<details><summary>Đáp án</summary>

**D.** 📖 🔍 bảng *Vì sao không gọi thẳng*; 🔭.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Trong bài của Udi Dahan, domain event được biểu diễn thế nào?
A) Một class kế thừa `Exception`
B) Một POCO đơn giản đánh dấu bằng marker interface `IDomainEvent`
C) Một bảng database
D) Một message của broker

<details><summary>Đáp án</summary>

**B.** 📖 [Domain Events – Salvation](https://udidahan.com/2009/06/14/domain-events-salvation/) — *Make Roles Explicit*.
</details>

**B2.** Theo Udi Dahan, entity raise event bằng cách nào?
A) Gọi static class `DomainEvents.Raise(...)`
B) Trả event về từ method
C) Ghi vào log
D) Gửi qua HTTP

<details><summary>Đáp án</summary>

**A.** Ông lập luận static không làm hại khả năng test (dùng `Register` callback). 📖 [Domain Events – Salvation](https://udidahan.com/2009/06/14/domain-events-salvation/) — *How to raise domain events*.
</details>

**B3.** Udi Dahan khuyên handler tránh điều gì?
A) Đọc database
B) Dùng interface
C) Các hoạt động blocking (ví dụ gọi SMTP), ưu tiên messaging một chiều
D) Dùng async

<details><summary>Đáp án</summary>

**C.** Handler chạy cùng thread, cùng transaction với phần domain. 📖 [Domain Events – Salvation](https://udidahan.com/2009/06/14/domain-events-salvation/) — *Who handles domain events*.
</details>

**B4.** Jimmy Bogard chỉ ra vấn đề gì của static events class?
A) Không có vấn đề
B) Chạy quá chậm
C) Không hỗ trợ generic
D) Dispatch ngay lập tức → side effect chạy tại chỗ raise, khó test domain model

<details><summary>Đáp án</summary>

**D.** 📖 [A better domain events pattern](https://lostechies.com/jimmybogard/2014/05/13/a-better-domain-events-pattern/).
</details>

**B5.** Phương án thay thế của Bogard là gì?
A) Ghi event vào một collection trên entity và dispatch ngay trước khi commit transaction (hook vào `SaveChanges` với EF)
B) Không dùng event
C) Dùng static nhưng async
D) Gửi event qua email

<details><summary>Đáp án</summary>

**A.** 📖 [A better domain events pattern](https://lostechies.com/jimmybogard/2014/05/13/a-better-domain-events-pattern/).
</details>

**B6.** Bogard nói gì về side effect cần thay đổi entity khác **ngay lập tức**?
A) Dùng static event
B) Truyền entity đó vào như tham số
C) Dùng thread mới
D) Không bao giờ làm

<details><summary>Đáp án</summary>

**B.** 📖 [A better domain events pattern](https://lostechies.com/jimmybogard/2014/05/13/a-better-domain-events-pattern/).
</details>

**B7.** Theo Microsoft, tên class domain event nên thế nào?
A) Động từ nguyên mẫu (`StartOrder`)
B) Kết thúc bằng `Command`
C) Thì quá khứ, ví dụ `OrderStartedDomainEvent`, và class nên bất biến
D) Danh từ chung (`OrderEvent`)

<details><summary>Đáp án</summary>

**C.** 📖 [Domain events: design and implementation](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/domain-events-design-implementation) — *Implement domain events*.
</details>

**B8.** Theo Microsoft, integration event nên phát khi nào?
A) Trước khi lưu entity
B) Chỉ khi entity đã được lưu thành công, và luôn bất đồng bộ
C) Ngay trong constructor
D) Không bao giờ

<details><summary>Đáp án</summary>

**B.** Domain event thì dispatch in-process. 📖 [Domain events: design and implementation](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/domain-events-design-implementation) — *Domain events versus integration events*.
</details>

**B9.** Theo Microsoft (deferred approach), dispatch ngay **sau** `SaveChanges` dẫn tới điều gì?
A) Một transaction duy nhất
B) Không cần handler
C) Mất dữ liệu chắc chắn
D) Nhiều transaction, cần eventual consistency và hành động bù trừ

<details><summary>Đáp án</summary>

**D.** Dispatch **trước** `SaveChanges` cho một transaction. 📖 [Domain events: design and implementation](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/domain-events-design-implementation) — *The deferred approach*.
</details>

**B10.** Theo Microsoft, handler của domain event thuộc về đâu?
A) Application layer — domain model layer không nên chứa handler
B) Domain model layer
C) Database
D) UI

<details><summary>Đáp án</summary>

**A.** 📖 [Domain events: design and implementation](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/domain-events-design-implementation).
</details>

**B11.** Theo Khorikov, cách "dispatch trước khi commit" có vấn đề gì?
A) Không có vấn đề
B) Quá nhanh
C) Hụt khi side effect trải trên nhiều transaction — ví dụ mail đi trước khi đơn được lưu
D) Không hỗ trợ NHibernate

<details><summary>Đáp án</summary>

**C.** Tóm tắt của ông: nên tránh dispatch trước commit. 📖 [Domain events: simple and reliable solution](https://enterprisecraftsmanship.com/posts/domain-events-simple-reliable-solution/).
</details>

**B12.** Khorikov mô tả giải pháp "lưu event cùng domain object vào bảng events + background worker" thế nào?
A) Phức tạp và không đáng tin
B) Đơn giản và đáng tin cậy, nhưng không dễ làm
C) Chỉ dùng cho test
D) Không khả thi

<details><summary>Đáp án</summary>

**B.** Đây là ý tưởng của Outbox (Lab 28). 📖 [Domain events: simple and reliable solution](https://enterprisecraftsmanship.com/posts/domain-events-simple-reliable-solution/).
</details>
