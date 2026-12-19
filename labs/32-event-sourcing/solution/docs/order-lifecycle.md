# Vòng đời đơn hàng (Order lifecycle)

> Sinh từ code: `OrderLifecycle.ToMermaid()` (`src/ShopFlow.Ordering.Domain/Ordering/OrderLifecycle.cs`). Test
> `The_documented_diagram_is_the_one_the_code_runs` bảo đảm sơ đồ này **luôn khớp** với code — sửa bảng transition thì phải
> cập nhật file này (test in ra nội dung mới).

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> AwaitingPayment : Place
    Draft --> Cancelled : Cancel
    AwaitingPayment --> Paid : ConfirmPayment
    AwaitingPayment --> Cancelled : Cancel
    Paid --> Packed : Pack
    Paid --> Paid : RefundPartially
    Paid --> Refunded : RefundInFull
    Packed --> Shipped : Ship
    Packed --> Packed : RefundPartially
    Packed --> Refunded : RefundInFull
    Shipped --> Delivered : Deliver
    Shipped --> Shipped : RefundPartially
    Shipped --> Refunded : RefundInFull
    Delivered --> ReturnRequested : RequestReturn
    ReturnRequested --> Returned : ReceiveReturn
    ReturnRequested --> Delivered : RejectReturn
    Returned --> Returned : RefundPartially
    Returned --> Refunded : RefundInFull
    Refunded --> [*]
    Cancelled --> [*]
```

| Trigger | Nghĩa nghiệp vụ |
|---|---|
| Place | Khách đặt đơn (giá được chốt) |
| ConfirmPayment | Cổng thanh toán xác nhận đủ tiền |
| Pack | Kho đóng gói xong |
| Ship | Giao cho hãng vận chuyển |
| Deliver | Hãng xác nhận đã giao |
| RequestReturn | Khách yêu cầu trả hàng (có lý do) |
| ReceiveReturn | Kho đã nhận lại hàng |
| RejectReturn | CSKH từ chối trả hàng (có lý do) → đơn quay về Delivered |
| RefundPartially / RefundInFull | Hoàn một phần (giữ trạng thái) / hoàn hết (→ Refunded) |
| Cancel | Huỷ trước khi thanh toán |
