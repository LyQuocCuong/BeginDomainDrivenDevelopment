# SF-1003 — Phỏng vấn domain expert trước workshop Event Storming

> Tài liệu đầu vào Lab 02. Mỗi đoạn là lời của một người. Nhiệm vụ: tìm **domain event** (việc đã xảy ra, thì quá khứ),
> **command** (ai yêu cầu làm gì), **actor**, **policy** ("hễ… thì…"), **external system**, **read model** (người ta cần
> nhìn thấy gì để quyết định) và **hotspot** (mâu thuẫn, câu hỏi chưa ai trả lời).

## 1. Linh — Product Owner (hành trình của khách)

"Khách vào web, **thêm sản phẩm vào giỏ**, có thể bỏ bớt. Ở bước checkout khách nhập địa chỉ, chọn cách thanh toán:
**thẻ/ví qua cổng VNPay-like**, **chuyển khoản ngân hàng**, hoặc **COD** (trả tiền mặt khi nhận hàng). Khách có thể
**nhập mã giảm giá**. Khi khách bấm **Đặt hàng** thì đơn được ghi nhận, giá bị khoá, mình gửi email cho khách.

Thanh toán qua cổng thì vài giây là biết kết quả. Chuyển khoản thì có khi **cả ngày** mới thấy tiền — mình muốn **giữ
hàng 24 giờ** cho khách chuyển khoản. Nếu hết thời gian mà chưa trả thì đơn tự huỷ.

Khi giao thành công, khách được **cộng điểm thưởng**. Khách được **yêu cầu trả hàng** trong 7 ngày."

## 2. Chị Hoa — Trưởng kho

"Kho chị cần biết **ngay khi khách đặt**, để **giữ hàng** lại, không thì kênh marketplace bán mất. Nhưng giữ lâu quá thì
hàng nằm chết: chị chỉ muốn **giữ 30 phút** cho đơn chưa trả tiền. Linh đòi 24 giờ — chuyện này chưa chốt.

Khi đơn **đã thanh toán**, màn hình của chị hiện đơn trong **danh sách chờ soạn** (sắp theo giờ thanh toán). Nhân viên
**soạn hàng** (lấy hàng từ kệ), **đóng gói**, in vận đơn, rồi **bàn giao cho hãng vận chuyển** (GHN-like). Lúc bàn giao
là lúc chị coi như **đã xuất kho**.

Đơn COD thì sao? Khách chưa trả tiền nhưng vẫn phải giao. Hiện tại tụi chị soạn luôn khi khách đặt — nhưng luật 'chỉ soạn
đơn đã thanh toán' của bên Ordering thì lại cấm. Ai quyết?

Nếu một món trong đơn **hết hàng thật** lúc soạn (kiểm kê lệch), chị không biết nên giao thiếu hay huỷ cả đơn.

Hàng khách trả về thì chị **nhận lại**, kiểm tra, rồi **nhập lại kho** nếu còn bán được. Hàng mới từ nhà cung cấp về thì
**nhập kho**. Cuối tháng có **kiểm kê**, lệch thì **điều chỉnh tồn**."

## 3. Anh Nam — Kế toán

"Cổng thanh toán gọi về cho mình một thông báo: **thanh toán thành công** hoặc **thất bại**. Thành công mà số tiền không
khớp tổng đơn thì không được coi là đã thanh toán. Chuyển khoản thì mỗi sáng anh **đối soát sao kê ngân hàng**, thấy tiền
khớp nội dung thì **xác nhận thanh toán** bằng tay.

COD: hãng vận chuyển **thu tiền hộ**, mỗi tuần chuyển về một lần kèm bảng kê. Lúc đó anh mới ghi nhận tiền thật sự.

Khi khách trả hàng và kho đã nhận lại, anh **hoàn tiền**. Hoàn tiền xong thì **điểm thưởng** đã cộng cho đơn đó phải
**thu hồi** — hiện tại không ai làm việc này."

## 4. Mai — Marketing

"Tụi em **tạo chương trình khuyến mãi** (giảm %, giảm tiền, mua 2 tặng 1…) và **phát hành mã giảm giá**. Mã có hạn dùng
và giới hạn số lượt. Khi khách **dùng mã** lúc đặt hàng thì phải trừ lượt ngay, không thì 1.000 lượt bị dùng 1.300 lần
như đợt Black Friday năm ngoái.

Khách thân thiết có **hạng thành viên** (Silver, Gold). Điểm thưởng **được cộng khi đơn giao thành công**, khách dùng điểm
để giảm giá đơn sau. Em muốn biết khách nào sắp **lên hạng** để gửi ưu đãi."

## 5. Support (ghi chú thêm)

- "Khách gọi hỏi: đơn của tôi đang ở đâu?" → cần màn hình **tra cứu trạng thái đơn**.
- "Giao thất bại 3 lần thì hãng trả hàng về kho" — đơn khi đó ở trạng thái gì?
