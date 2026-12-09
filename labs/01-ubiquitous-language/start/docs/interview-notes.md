# SF-1002 — Ghi chép cuộc họp "Order confirmed là gì?" (2 giờ)

> Tài liệu đầu vào cho Lab 01. Đọc, gạch chân **danh từ** và **động từ** nghiệp vụ, đánh dấu chỗ **cùng từ khác nghĩa**.

**Linh (PO):** Khi khách bấm "Đặt hàng" là đơn đã **confirmed** rồi. Lúc đó mình gửi email "Đơn hàng của bạn đã được xác
nhận" và giữ giá cho khách. Trước đó, khi khách còn đang ở bước checkout chọn hàng, đơn chỉ là **nháp**.

**Chị Hoa (Kho):** Không đúng. Với kho, **confirmed** là **đã thanh toán**, kho mới được **soạn hàng**. Tháng trước có
lần màn hình kho hiện "confirmed" cho đơn chưa trả tiền, tụi chị đóng gói 40 đơn xong khách không trả, phải dỡ ra hết.

**Anh Nam (Kế toán):** Với kế toán, đơn chỉ được coi là **đã thanh toán** khi số tiền nhận được **khớp đúng** tổng tiền
đơn. Trả thiếu hay trả dư đều phải xử lý riêng, không được tự chuyển trạng thái.

**Linh:** Khách được **huỷ đơn** khi chưa thanh toán. Đã thanh toán rồi thì không phải "huỷ" nữa mà là **hoàn tiền** —
quy trình khác, có kế toán tham gia.

**Tuấn (Tech Lead):** Trong code hiện tại: `Status = 1` là "submitted", `3` là "confirmed", `9` là "deleted". Hàm
`ProcessData(data, type)` với `type = 2` là "confirm". `CheckFlag` là để màn hình kho biết đơn soạn được chưa.

**Chị Hoa:** "Deleted" là sao? Đơn bị huỷ thì kho vẫn cần xem lại lịch sử, đâu có "xoá"?

**Anh Nam:** Mà `ERR_02` là lỗi gì? Hôm trước support gửi ảnh chụp màn hình chỉ có chữ `ERR_02`, không ai biết.

**Linh:** Một đơn có nhiều **dòng hàng**, mỗi dòng là một **SKU** với **số lượng** và **đơn giá** tại lúc đặt. Đơn phải có
ít nhất một dòng mới đặt được.

## Câu hỏi cho bạn

1. Từ nào đang **cùng chữ khác nghĩa**? Đề xuất từ thay thế cho từng nghĩa.
2. Liệt kê các **trạng thái** đơn hàng bằng từ của domain expert, và các **hành động** (động từ) chuyển trạng thái.
3. Mỗi mã lỗi `ERR_xx` đang thể hiện **luật nghiệp vụ** nào? Phát biểu lại bằng một câu.
4. Thuật ngữ nào **không** thuộc phạm vi đơn hàng (để dành cho context khác)?
