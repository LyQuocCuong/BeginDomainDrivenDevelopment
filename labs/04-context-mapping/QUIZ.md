# Lab 04 — Quiz (30 câu)

> Làm **sau khi** học xong lab và đọc các link 📚. Mở ở **Markdown preview** để đáp án được ẩn.
> **Phần A** (18 câu): kiến thức lab · **Phần B** (12 câu): từ các link 📚, mỗi câu ghi nguồn.
> Thang điểm: **≥ 25/30** đạt · 20–24: đọc lại phần sai · < 20: học lại lab.

## Phần A — Kiến thức của lab

**A1.** Trong context map, "upstream" nghĩa là gì?
A) Bên gửi dữ liệu đi
B) Bên mà thay đổi của nó ảnh hưởng tới bên kia
C) Bên có nhiều developer hơn
D) Bên chạy trên server mạnh hơn

<details><summary>Đáp án</summary>

**B.** Chiều ảnh hưởng, không nhất thiết là chiều dữ liệu. 📖 🔍 *Upstream / Downstream*; 🧯.
</details>

**A2.** Nguyên nhân phần (1) của SF-1005 (không ai đặt hàng được) là gì?
A) Database của Inventory bị đầy
B) Cổng thanh toán bị sập
C) Ordering bị tấn công DDoS
D) Ordering đọc thẳng model nội bộ `StockItem` của Inventory; Inventory đổi tên field nên Ordering tính tồn sai

<details><summary>Đáp án</summary>

**D.** Phụ thuộc ngầm vào model nội bộ của upstream. 📖 🎫; 💥 kịch bản A.
</details>

**A3.** Pattern nào mô tả: "Upstream mở một giao thức chung cho mọi downstream"?
A) Open Host Service
B) Conformist
C) Separate Ways
D) Shared Kernel

<details><summary>Đáp án</summary>

**A.** Ở ShopFlow: `IStockAvailability` của Inventory. 📖 🔍 bảng *9 pattern*.
</details>

**A4.** `StockAvailabilityV1` là ví dụ của pattern nào?
A) Big Ball of Mud
B) Anticorruption Layer
C) Published Language
D) Partnership

<details><summary>Đáp án</summary>

**C.** Ngôn ngữ trao đổi có tài liệu, có version, thường đi cùng OHS. 📖 🔍 bảng *9 pattern*; 🎤 câu 3.
</details>

**A5.** Anticorruption Layer gồm hai phần nào trong solution?
A) Adapter (gọi SDK, implement port của Ordering) và Translator (dịch mã, đơn vị tiền)
B) Controller và Repository
C) Database và cache
D) Command và Query

<details><summary>Đáp án</summary>

**A.** `PayGateAdapter` + `PayGateTranslator`. 📖 🔍 *(2) PayGate → Ordering*.
</details>

**A6.** Điều gì **không** nên đặt trong ACL?
A) Ánh xạ mã lỗi của vendor
B) Đổi đơn vị tiền ×100
C) Luật nghiệp vụ và điều phối quy trình
D) Gọi SDK của vendor

<details><summary>Đáp án</summary>

**C.** ACL chỉ dịch; quyết định ở `CheckoutService` / domain. 📖 🔍 cuối mục (2); 🧯.
</details>

**A7.** Vì sao Ordering ↔ Pricing được chọn là **Partnership**?
A) Vì Pricing là generic subdomain
B) Vì hai đội không liên quan gì nhau
C) Vì Pricing là hệ thống bên ngoài
D) Vì hai core domain phụ thuộc lẫn nhau, phải lên kế hoạch và giao cùng nhau

<details><summary>Đáp án</summary>

**D.** Quan hệ đội "mutually dependent". 📖 `context-map.md`; 🔍 bảng team relationships.
</details>

**A8.** Vì sao Identity provider được chọn là **Conformist** thay vì ACL?
A) Vì identity là core domain
B) Vì model OIDC chuẩn đủ tốt, chi phí dịch không đáng
C) Vì không thể gọi identity provider
D) Vì identity không có model

<details><summary>Đáp án</summary>

**B.** 📖 `context-map.md` bảng quan hệ; 🎤 câu 4.
</details>

**A9.** Test `Stock_availability_v1_keeps_its_wire_format` bảo vệ điều gì?
A) Định dạng JSON của hợp đồng V1 mà Ordering phụ thuộc
B) Hiệu năng của Inventory
C) Kết nối database
D) Mã lỗi của cổng thanh toán

<details><summary>Đáp án</summary>

**A.** Consumer-side contract test: đổi tên field V1 là test đỏ ngay. 📖 🛠️ *Bước 4*; 💥 kịch bản B.
</details>

**A10.** Trong solution, khi đội Inventory đổi `QtyOnHand` thành `OnHandQuantity`, chỗ nào phải sửa?
A) Ordering và mọi downstream
B) Contracts project
C) Không chỗ nào
D) Chỉ mapping trong `InventoryOpenHostService`

<details><summary>Đáp án</summary>

**D.** Model nội bộ đổi tự do phía sau Open Host Service. 📖 💥 kịch bản B.
</details>

**A11.** Mã `42` không có trong tài liệu của vendor được ACL xử lý thế nào?
A) Ném exception làm sập luồng đặt hàng
B) Dịch thành `PaymentOutcome.Failed` — an toàn
C) Coi như thanh toán thành công
D) Bỏ qua và trả `null`

<details><summary>Đáp án</summary>

**B.** ACL là nơi quyết định cách xử lý điều bất ngờ từ bên ngoài. 📖 🔭; `PayGateTranslatorTests`.
</details>

**A12.** Quan hệ Catalog ↔ Loyalty được đánh dấu là gì?
A) Shared Kernel
B) Customer–Supplier
C) Separate Ways — không tích hợp, mỗi bên tự làm
D) Conformist

<details><summary>Đáp án</summary>

**C.** Chi phí tích hợp lớn hơn lợi ích. 📖 `context-map.md`.
</details>

**A13.** `ShopFlow.Legacy` (Lab 00) được thể hiện trên bản đồ thế nào?
A) Partnership với Ordering
B) Shared Kernel với mọi context
C) Big Ball of Mud, có ACL bao quanh để "bùn" không lan sang model mới
D) Không xuất hiện

<details><summary>Đáp án</summary>

**C.** Sẽ được "strangle" dần ở Lab 34. 📖 `context-map.md`; 🔍 bảng *9 pattern*.
</details>

**A14.** Quy ước nào đúng cho đội Inventory khi cần thay đổi lớn trong hợp đồng?
A) Giữ nguyên V1, thêm V2 song song và báo trước cho downstream
B) Đổi thẳng V1, downstream tự sửa
C) Xoá V1 ngay khi có V2
D) Không bao giờ được thay đổi gì

<details><summary>Đáp án</summary>

**A.** 📖 `context-map.md` *Quyết định cho SF-1005*; 🎤 câu 5.
</details>

**A15.** Test `Only_the_anti_corruption_layer_knows_the_payment_vendor` kiểm tra điều gì?
A) Mọi class trong Ordering đều dùng `PayGate.Sdk`
B) Vendor SDK không có bug
C) Ordering không tham chiếu Inventory
D) Ngoài namespace `ShopFlow.Ordering.AntiCorruption`, không type nào của Ordering phụ thuộc `PayGate.Sdk`

<details><summary>Đáp án</summary>

**D.** 📖 `ContextMapTests`; 💥 kịch bản C.
</details>

**A16.** Ở đâu các context được "ghép" lại với nhau (wiring)?
A) Bên trong Ordering
B) Bên ngoài các context — ở test, sau này ở API host (composition root)
C) Trong Contracts project
D) Trong ACL

<details><summary>Đáp án</summary>

**B.** `CheckoutTests` tự tạo `InventoryOpenHostService` và `PayGateAdapter` rồi truyền vào `CheckoutService`. 📖 🛠️ *Bước 4*.
</details>

**A17.** Shared Kernel của ShopFlow gồm gì?
A) Chỉ `Sku`
B) Toàn bộ `Product`
C) `Order` và `OrderLine`
D) Toàn bộ project Contracts

<details><summary>Đáp án</summary>

**A.** Đổi `Sku` phải cả 4 đội đồng ý — vì thế giữ thật nhỏ. 📖 `context-map.md`; 🧯 hàng cuối.
</details>

**A18.** Vì sao start khiến khách "chủ động huỷ" bị báo "thanh toán thất bại"?
A) Vì cổng thanh toán trả sai mã
B) Vì khách nhập sai thẻ
C) Vì Ordering chỉ hiểu mã `"00"`, mọi mã khác (kể cả `24` = khách huỷ) đều thành thất bại
D) Vì mạng chậm

<details><summary>Đáp án</summary>

**C.** Ordering nói ngôn ngữ của vendor mà không dịch. 📖 🎫 phần (2); `CheckoutService` của start.
</details>

## Phần B — Từ các link Đọc thêm

**B1.** Theo README Context Mapping (DDD Crew), có bao nhiêu pattern context map và bao nhiêu kiểu quan hệ đội?
A) 9 pattern và 3 quan hệ đội
B) 5 pattern và 2 quan hệ đội
C) 12 pattern và 4 quan hệ đội
D) 3 pattern và 9 quan hệ đội

<details><summary>Đáp án</summary>

**A.** 📖 [Context Mapping](https://github.com/ddd-crew/context-mapping) — phần giới thiệu.
</details>

**B2.** Theo DDD Crew, quan hệ "Mutually Dependent" nghĩa là gì?
A) Hai hệ thống không liên quan
B) Một bên quyết định mọi thứ
C) Hai hệ thống phải được giao cùng nhau và cần giao tiếp chặt chẽ
D) Hai hệ thống dùng chung database

<details><summary>Đáp án</summary>

**C.** 📖 [Context Mapping](https://github.com/ddd-crew/context-mapping) — mục *Team Relationships*.
</details>

**B3.** Theo DDD Crew, quan hệ "Free" nghĩa là gì?
A) Dùng phần mềm miễn phí
B) Không cần tài liệu
C) Upstream không thu phí downstream
D) Thay đổi ở các context khác không ảnh hưởng tới thành công hay thất bại của context này

<details><summary>Đáp án</summary>

**D.** 📖 [Context Mapping](https://github.com/ddd-crew/context-mapping) — mục *Team Relationships*.
</details>

**B4.** DDD Crew mô tả pattern "Big Ball of Mud" trên context map dùng để làm gì?
A) Một kiến trúc nên hướng tới
B) Đánh dấu vùng model chất lượng kém, và sự lộn xộn đó không nên lan sang context khác
C) Một cách tích hợp nhanh
D) Một loại Shared Kernel

<details><summary>Đáp án</summary>

**B.** 📖 [Context Mapping](https://github.com/ddd-crew/context-mapping) — mục *Context Map Patterns*.
</details>

**B5.** Theo DDD Crew, Published Language thường được kết hợp với pattern nào?
A) Separate Ways
B) Open-host Service
C) Big Ball of Mud
D) Conformist

<details><summary>Đáp án</summary>

**B.** 📖 [Context Mapping](https://github.com/ddd-crew/context-mapping) — mục *Context Map Patterns*.
</details>

**B6.** Theo Microsoft (*Anti-corruption Layer pattern*), ai mô tả pattern này đầu tiên?
A) Martin Fowler trong *Refactoring*
B) Gang of Four
C) Microsoft trong eShop
D) Eric Evans trong sách Domain-Driven Design

<details><summary>Đáp án</summary>

**D.** 📖 [Anti-corruption Layer pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/anti-corruption-layer) — phần giới thiệu.
</details>

**B7.** Theo Microsoft, ACL có thể được hiện thực thế nào?
A) Như một thành phần trong ứng dụng hoặc một service độc lập, đóng vai trò facade/adapter dịch giữa các hệ thống
B) Chỉ như stored procedure
C) Chỉ trong frontend
D) Chỉ bằng message queue

<details><summary>Đáp án</summary>

**A.** 📖 [Anti-corruption Layer pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/anti-corruption-layer) — mục *Solution*.
</details>

**B8.** Theo Microsoft, cần cân nhắc gì khi dùng ACL?
A) ACL làm giảm độ trễ
B) ACL luôn phải tồn tại vĩnh viễn
C) ACL thêm độ trễ và thêm một service phải quản lý/scale; có thể giữ lâu dài hoặc bỏ sau khi migration xong
D) ACL không cần kiểm tra dữ liệu đầu vào

<details><summary>Đáp án</summary>

**C.** Bài còn khuyên kiểm tra dữ liệu vào ở biên vì mức tin cậy khác nhau. 📖 [ACL pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/anti-corruption-layer) — mục *Problems and considerations*.
</details>

**B9.** Theo Microsoft, khi nào **không** nên dùng ACL?
A) Khi tích hợp hệ thống legacy
B) Khi migration nhiều giai đoạn
C) Khi hai hệ thống có ngữ nghĩa khác nhau
D) Khi giữa hai hệ thống không có khác biệt ngữ nghĩa đáng kể

<details><summary>Đáp án</summary>

**D.** 📖 [ACL pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/anti-corruption-layer) — mục *When to use this pattern*.
</details>

**B10.** Bài Vaadin mô tả pattern **Conformist** thế nào?
A) Đội downstream chấp nhận model của upstream vì upstream không có động lực chiều theo họ
B) Hai đội cùng sở hữu một phần model
C) Upstream phải ưu tiên nhu cầu của downstream
D) Downstream tự viết lại các service cần dùng

<details><summary>Đáp án</summary>

**A.** 📖 [DDD Part 1: Strategic DDD](https://vaadin.com/blog/ddd-part-1-strategic-domain-driven-design) — mục *Context Maps and Integration Patterns*.
</details>

**B11.** Theo bài Vaadin, với Open Host Service nên giữ giao thức thế nào?
A) Thay đổi thường xuyên theo từng downstream
B) Càng nhiều tuỳ chọn càng tốt
C) Đơn giản và ổn định; các trường hợp đặc biệt dùng điểm tích hợp riêng
D) Bí mật, chỉ một downstream được dùng

<details><summary>Đáp án</summary>

**C.** 📖 [Vaadin](https://vaadin.com/blog/ddd-part-1-strategic-domain-driven-design) — *Context Maps and Integration Patterns › Open Host Service*.
</details>

**B12.** Theo bài Vaadin, nếu rất nhiều code model nằm trong Shared Kernel thì đó là dấu hiệu gì?
A) Shared Kernel đang hoạt động tốt
B) Có thể hai context nên được gộp lại
C) Nên chuyển sang microservices
D) Nên bỏ Ubiquitous Language

<details><summary>Đáp án</summary>

**B.** 📖 [Vaadin](https://vaadin.com/blog/ddd-part-1-strategic-domain-driven-design) — *Context Maps and Integration Patterns › Shared Kernel*.
</details>
