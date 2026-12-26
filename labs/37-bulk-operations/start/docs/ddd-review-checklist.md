# Checklist review DDD + danh sách anti-pattern (Lab 36)

Dùng khi review một tính năng mới (PR, design doc). Mỗi dòng có **câu hỏi**, **dấu hiệu xấu** và **ShopFlow làm gì**.
Không phải mọi dòng đều phải "đạt": dòng nào bỏ qua thì ghi **vì sao** (một quyết định có lý do tốt hơn một quy tắc mù).

## A. Strategic design

| # | Câu hỏi | Dấu hiệu xấu | ShopFlow (Lab 36) |
|---|---|---|---|
| A1 | Có Event Storming / mô tả nghiệp vụ bằng ngôn ngữ của domain expert không? | spec viết bằng tên bảng, tên cột | [`event-storming-loyalty-promotions.md`](event-storming-loyalty-promotions.md) |
| A2 | Tính năng thuộc **bounded context** nào? Tại sao không phải context khác? | "để tạm vào Customer, sau tính" | Loyalty: context mới (expert, nhịp đổi, ngôn ngữ riêng). Promotions: ở lại Ordering (cần đồng bộ lúc tính giá) |
| A3 | Thuật ngữ mới đã vào **Ubiquitous Language** chưa? Cùng một từ có nghĩa khác ở context khác không? | "point" vừa là điểm thưởng vừa là điểm đánh giá | `docs/glossary.md`: Loyalty Account, Points Entry, Tier (Loyalty) vs `MembershipTier` (bản sao ở Ordering) |
| A4 | Quan hệ giữa các context (context map) là gì? Ai upstream? | không ai trả lời được "nếu Loyalty đổi tên hạng thì sao" | Ordering → Loyalty: Customer/Supplier qua published language; Loyalty → Ordering: Conformist |
| A5 | Core, supporting hay generic? Có đáng đầu tư mô hình giàu không? | CRUD cho core domain, mô hình phức tạp cho generic | Loyalty là supporting nhưng có luật tiền bạc (đối soát) → aggregate thật; Promotion lifecycle đơn giản → aggregate nhỏ |

## B. Tactical design

| # | Câu hỏi | Dấu hiệu xấu | ShopFlow (Lab 36) |
|---|---|---|---|
| B1 | Luật nằm trong **aggregate** hay rơi vào handler/service? | handler có `if`, aggregate chỉ có setter | `LoyaltyAccount.Earn/Reverse`; handler chỉ dịch message + load/save |
| B2 | Aggregate có **nhỏ** và bảo vệ **một** ranh giới nhất quán không? | một aggregate mọi team cùng ghi | điểm rời `Customer`; `LoyaltyAccount` chỉ giữ điểm của một người |
| B3 | Giữa các aggregate tham chiếu bằng **id**? | navigation property sang aggregate khác | `LoyaltyAccount` giữ `OrderId` (Guid), không giữ `Order` |
| B4 | Có **Value Object** cho khái niệm có luật? | `decimal`, `string` khắp nơi | `Money` (chỉ VND được tính điểm), `LoyaltyTier`, `PromotionSegment` (smart enum) |
| B5 | Event là **sự kiện nghiệp vụ** (thì quá khứ, có ý nghĩa) hay CRUD? | `AccountUpdated`, `CustomerChanged` | `PointsEarned`, `TierUpgraded`; chỉ `MembershipTierChanged` đi ra ngoài |
| B6 | Message đến **ít nhất một lần**: xử lý lặp có an toàn? | cộng điểm hai lần khi broker giao lại | idempotent trong domain: một đơn một lần, một refund một lần (theo `EventId`) |
| B7 | Repository **theo aggregate** hay generic `IRepository<T>`? | `Repository<T>.Update(entity)` cho mọi bảng | `ILoyaltyAccountRepository`, `IPromotionRepository` — chỉ các thao tác use case cần |
| B8 | Read side tách khỏi write side khi cần? | query handler load aggregate để đếm | `IPromotionReadModel`, `ILoyaltyReadModel` (DTO), audience đếm bằng SQL |

## C. Tích hợp & dữ liệu

| # | Câu hỏi | Dấu hiệu xấu | ShopFlow (Lab 36) |
|---|---|---|---|
| C1 | Mỗi context sở hữu dữ liệu của mình? | `JOIN` qua schema của context khác | schema `loyalty`; Ordering không reference `Loyalty.Infrastructure` (architecture test) |
| C2 | Contract tích hợp có version, có field tùy chọn cho message cũ? | thêm field bắt buộc → message cũ trong queue vỡ | `OrderPaidIntegrationEvent` thêm `CustomerId`, `AmountPaid` có default; handler bỏ qua message cũ |
| C3 | Thay đổi schema theo **expand/contract**? | đổi tên/xoá cột cùng lúc deploy code | cột `LoyaltyPoints` giữ lại (shadow property), xoá ở bản sau |
| C4 | Ghi DB và publish event trong **một transaction** (outbox)? | `SaveChanges()` rồi `Publish()` | Wolverine outbox ở cả hai context |
| C5 | Hai handler cho một message có độc lập không? | saga lỗi kéo theo Loyalty lỗi, retry cả hai | sticky handler: mỗi handler một queue |
| C6 | Mỗi subscriber chỉ nhận event nó xử lý? Bản sao cùng id ở hai queue có bị coi là trùng? | exchange fanout; inbox khử trùng chỉ theo id | topic exchange + routing key; `MessageIdentity.IdAndDestination` |

## D. Test & fitness function

| # | Câu hỏi | ShopFlow (Lab 36) |
|---|---|---|
| D1 | Luật có unit test ở domain (nhanh, không DB)? | `LoyaltyAccountTests`, `PromotionLifecycleTests` |
| D2 | Ranh giới có **architecture test** giữ không? | `Ordering_and_Loyalty_know_each_other_only_through_their_contracts`, `Loyalty_points_live_only_in_the_Loyalty_context` |
| D3 | Có test đầu-cuối qua broker và DB thật? | `PostgresApiTests` (RabbitMQ + Postgres), `LoyaltyApiTests` |
| D4 | Có test "message đến hai lần"? | `A_redelivered_payment_earns_once`, `A_redelivered_refund_takes_points_back_once` |

## E. Anti-pattern

| Anti-pattern | Nhận ra thế nào | Vì sao hại | Thay bằng | Ở ShopFlow |
|---|---|---|---|---|
| **Anemic Domain Model** | entity chỉ có getter/setter; mọi luật ở `*Service` | luật lặp ở nhiều service, không ai giữ invariant; mất lợi ích mà vẫn trả chi phí mapping (Fowler) | method có ý nghĩa nghiệp vụ trên aggregate | Lab 00 legacy; B&F 1 của Lab 36 |
| **God aggregate** | một class mọi team đều sửa (`Customer` có địa chỉ, hạng, điểm, giỏ…) | xung đột concurrency, mỗi đổi nhỏ chạm cả hệ thống | tách theo invariant/context; tham chiếu bằng id | Lab 09; `Customer.LoyaltyPoints` → `LoyaltyAccount`; B&F 4 |
| **Generic repository cho mọi thứ** | `IRepository<T>` với `Update`, `GetAll`, `IQueryable` lộ ra | aggregate thành bảng; ai cũng query mọi thứ; mất ranh giới | repository theo aggregate + read model riêng | Lab 16, 17 |
| **CRUD event** | `XxxCreated/Updated/Deleted` mang cả trạng thái | consumer phải đoán chuyện gì đã xảy ra; mọi field thành contract | event mang **ý định** nghiệp vụ, chỉ publish cái bên ngoài cần | B&F 3 (`LoyaltyAccountUpdated`) |
| **Shared database / Integration Database** | context A đọc/ghi bảng của B | schema thành contract ngầm, không ai đổi được (Fowler: nên tránh) | API/contract + event; database per context | B&F 2; Lab 27, 35 |
| **Pattern vì pattern (over-engineering)** | CQRS + event sourcing + microservice cho một form CRUD | chi phí phức tạp lớn hơn lợi ích; team chậm | chọn pattern theo áp lực thật; ghi lý do | Promotions **không** event-sourced, **không** tách service, **không** rules engine |

### Over-engineering: những gì Lab 36 cố ý **không** làm

- Không tạo **Promotions context**/microservice: pricing cần promotion đồng bộ, cùng transaction với `Order`.
- Không **event-source** `LoyaltyAccount`: ledger trong JSON là đủ để đối soát; Marten (Lab 32) chỉ dùng khi lịch sử **là** model.
- Không viết **rules engine** cho segment: 4 segment có tên, Marketing chọn từ danh sách; thêm segment = thêm code + test.
- Không dùng **saga** cho cộng điểm: một policy một bước, không có bước bù trừ.
