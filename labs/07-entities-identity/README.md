# Lab 07 — Entities & Identity: "Truyền nhầm `CustomerId` vào chỗ `OrderId`"

> Module 1 · ~2,5 giờ · Yêu cầu: Lab 06 · Jira: `TECH-183`

## 🎫 Ticket

> **SF-1103** · Người báo: **Support** · Ưu tiên: **High**
>
> "Màn hình CSKH bấm 'Xem đơn' của chị Linh luôn báo **không tìm thấy đơn**. Dev tra ra: code gọi
> `orders.GetAsync(customer.Id)` — truyền **Id khách hàng** vào chỗ cần **Id đơn hàng**. Cả hai đều là `Guid` nên compiler im
> lặng. Ngoài ra module Loyalty cộng điểm 2 lần cho cùng một khách vì `HashSet<Customer>` coi hai lần load là hai người."

**Nhiệm vụ:** biến `Order`/`Customer` thành **Entity** có **strongly-typed ID** (`OrderId`, `CustomerId`), equality theo
danh tính. 6 test đỏ ở `start/` phải xanh.

## 🔍 Vì sao vấn đề này xảy ra

### Entity là gì

Đối tượng có **danh tính xuyên suốt vòng đời**: chị Linh đổi tên, đổi email — vẫn là chị Linh. Hai khách cùng tên "Nguyễn
An", cùng email — vẫn là hai người.

| | Entity | Value Object (Lab 06) |
|---|---|---|
| Bằng nhau khi | **Cùng Id** (và cùng kiểu) | Cùng **mọi giá trị** |
| Thay đổi | Thuộc tính đổi được, Id không đổi | Bất biến — đổi là thay object mới |
| Vòng đời | Được tạo, thay đổi, lưu, lưu trữ | Không có, dùng rồi bỏ |
| Ví dụ ShopFlow | `Order`, `Customer`, `Product` | `Money`, `Address`, `Sku` |

Câu hỏi quyết định: *"Nếu mọi thuộc tính giống hệt, đây có phải cùng một thứ không?"* — Có → VO. Không, tôi cần phân biệt
"cái này" với "cái kia" → Entity.

### Bug 1: equality mặc định của class là **tham chiếu**

```csharp
var a = await customers.GetAsync(id);   // lần load 1
var b = await customers.GetAsync(id);   // lần load 2 (request khác, cache khác, deserialize…)
a == b;                                  // false nếu không override → HashSet chứa "2 khách"
```

Sửa: base class `Entity<TId>` so sánh **kiểu + Id**, và `GetHashCode` chỉ dựa vào **Id** (thuộc tính đổi được → nếu đưa
vào hash, object "lạc" khỏi bucket của `HashSet`/`Dictionary` sau khi đổi tên).

### Bug 2: primitive obsession với ID

`Guid orderId`, `Guid customerId`, `Guid productId` — compiler không phân biệt được. **Strongly-typed ID**:

```csharp
public readonly record struct OrderId(Guid Value)
{
    public static OrderId New() => new(Guid.CreateVersion7());
}

Task<Order?> GetAsync(OrderId id);     // orders.GetAsync(customer.Id) → lỗi biên dịch CS1503
```

`readonly record struct`: không cấp phát heap, equality theo giá trị có sẵn, bất biến.

> Ở Lab 06 ta tránh struct cho `Quantity` vì `default` lách validate. Với ID, `default(OrderId)` = `Guid.Empty` — base
> `Entity<TId>` chặn ngay trong constructor (`needs an identity`), nên không entity nào mang ID rỗng.

### Sinh ID ở đâu: Guid v7 vs identity của database

| | `int IDENTITY` (DB sinh) | `Guid.NewGuid()` (v4) | `Guid.CreateVersion7()` (v7, .NET 9+) |
|---|---|---|---|
| Có ID trước khi lưu | ❌ (entity "transient") | ✅ | ✅ |
| Index B-tree | Tốt (tăng dần) | Kém (ngẫu nhiên → phân mảnh) | Tốt (48 bit đầu là timestamp) |
| Đoán được / lộ số lượng đơn | Có | Không | Không đoán được, lộ thời điểm tạo |
| Raise domain event chứa ID trước khi lưu (Lab 12) | Khó | Dễ | Dễ |

ShopFlow chọn **v7 sinh trong domain** → entity luôn có ID từ lúc tạo, không cần khái niệm "transient".

> Guid v7 chỉ được sắp xếp theo **millisecond**; hai ID trong cùng ms không đảm bảo thứ tự (phần còn lại ngẫu nhiên).

### Base class `Entity<TId>`: nên hay không?

Khorikov cảnh báo `Entity<T>` generic là "premature generalization" khi cả project dùng một kiểu Id. ShopFlow vẫn dùng
generic vì **mỗi aggregate có kiểu ID riêng** (`OrderId`, `CustomerId`) — đó chính là lý do tồn tại của generic ở đây. Giữ
base class **nhỏ**: Id + equality (Lab 12 thêm domain events vào `AggregateRoot`, không vào `Entity`).

## 🛠️ Giải quyết

```powershell
cd labs/07-entities-identity/start
dotnet test   # 6 đỏ
```

### Bước 1 — `Entity<TId>` (TODO trong `Domain/Common/Entity.cs`)

```csharp
public abstract class Entity<TId> : IEquatable<Entity<TId>> where TId : struct, IEquatable<TId>
{
    protected Entity(TId id)
    {
        if (id.Equals(default)) throw new DomainException($"{GetType().Name} needs an identity.");
        Id = id;
    }

    public TId Id { get; }

    public bool Equals(Entity<TId>? other) =>
        other is not null &&
        (ReferenceEquals(this, other) || (other.GetType() == GetType() && Id.Equals(other.Id)));

    public override bool Equals(object? obj) => obj is Entity<TId> other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(GetType(), Id);
    public static bool operator ==(Entity<TId>? l, Entity<TId>? r) => Equals(l, r);
    public static bool operator !=(Entity<TId>? l, Entity<TId>? r) => !Equals(l, r);
}
```

> `GetType()` so sánh **kiểu runtime**. Nếu sau này dùng lazy-loading proxy của EF Core (`Castle.Proxies.OrderProxy`), cần
> "unproxy" kiểu trước khi so — ShopFlow không bật lazy loading nên chưa cần.

### Bước 2 — `Order : Entity<OrderId>` rồi "theo compiler"

Đổi class `Order`, xoá `Guid Id`, gọi `base(OrderId.New())`. Build → compiler chỉ ra từng chỗ cần sửa:
`IOrderRepository.GetAsync(OrderId)`, `InMemoryOrderRepository` (`ConcurrentDictionary<OrderId, Order>`), và các handler.

### Bước 3 — Biên giới Application

Command/DTO vẫn là `Guid` (JSON). Handler chuyển đổi: `new OrderId(command.OrderId)` khi vào, `order.Id.Value` khi ra.
Test `The_domain_does_not_expose_raw_guids` quét mọi kiểu public của Domain: không property/parameter/return `Guid` (trừ
chính các kiểu `*Id`).

### Bước 4 — `Customer` (đã có sẵn, đọc để hiểu)

`Rename`, `ChangeEmail` đổi thuộc tính, Id giữ nguyên. Lab 09 tách `Customer` thành aggregate riêng, `Order` tham chiếu
bằng `CustomerId`.

```powershell
dotnet test   # solution: 80 test xanh
```

## 💥 Break & Fix

1. Ai đó "dọn code" và xoá phần equality trong `Entity<TId>` (bỏ `IEquatable`, `Equals`, `GetHashCode`, `==`, `!=`).
2. `dotnet test` → **2 test đỏ**: `The_same_customer_loaded_twice_counts_once_in_a_set` (HashSet chứa 2 "chị Linh") và
   `A_customer_who_changes_name_and_email_is_still_the_same_customer`.
3. Đó chính là bug cộng điểm 2 lần của Loyalty. **Fix:** khôi phục equality theo Id.
4. Thử thêm: đổi `GetHashCode` thành `HashCode.Combine(Id, Name)` cho `Customer` → `The_hash_code_does_not_change...` đỏ.

## 🔭 Quan sát

- Trong `OrderTests`, thử `orders.GetAsync(customer.Id)` → lỗi **CS1503** ngay trong IDE — bug của ticket không thể viết ra.
- `OrderId.New()` trong debugger: các ký tự đầu gần như giống nhau giữa các lần tạo liên tiếp (timestamp), ký tự ngay sau dấu
  `-` thứ hai luôn là `7` (version).
- `new OrderId(g).Equals(new CustomerId(g))` qua `object` → `false`: khác kiểu dù cùng Guid.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ.
- [ ] Domain không còn `Guid` lộ ra ngoài (trừ trong các kiểu `*Id`).
- [ ] Giải thích được: vì sao `GetHashCode` chỉ dùng Id; vì sao chọn Guid v7.
- [ ] Phân loại được 5 khái niệm ShopFlow thành Entity/VO và giải thích.

## 🎤 Góc phỏng vấn

<details><summary>1. Entity khác Value Object thế nào? Làm sao quyết định?</summary>

Entity có danh tính, thay đổi theo thời gian, so sánh theo Id; VO so sánh theo giá trị, bất biến. Hỏi: "hai cái giống hệt
thuộc tính có phải là một không?" và "có cần theo dõi nó qua thời gian không?". Câu trả lời phụ thuộc Bounded Context.
</details>

<details><summary>2. Strongly-typed ID giải quyết gì? Chi phí?</summary>

Chặn nhầm lẫn ID ở compile-time, làm code tự mô tả (`OrderId` thay vì `Guid`). Chi phí: cần chuyển đổi ở biên
(JSON, EF Core value converter — Lab 16, route binding), thêm vài kiểu nhỏ.
</details>

<details><summary>3. Vì sao không đưa thuộc tính có thể thay đổi vào GetHashCode của entity?</summary>

Hash đổi sau khi object đã nằm trong `HashSet`/`Dictionary` → không tìm lại được, `Contains` trả false, có thể thêm trùng.
Entity chỉ hash theo Id (bất biến).
</details>

<details><summary>4. Guid v4, Guid v7 hay int identity làm khoá chính?</summary>

Int identity: gọn, index tốt nhưng chỉ có sau khi insert, lộ số lượng. Guid v4: sinh ở app nhưng ngẫu nhiên → phân mảnh
index. Guid v7: sinh ở app, có timestamp → gần tăng dần, index tốt. Với DDD (ID có từ lúc tạo aggregate, raise event trước
khi lưu) v7 là lựa chọn tốt.
</details>

<details><summary>5. Có nên có base class Entity không?</summary>

Có, nếu nhỏ: Id + equality để không lặp lại. Tránh biến nó thành God Object (audit, soft delete, events… dồn hết vào).
Interface `IEntity` không chứa được logic equality nên ít hữu ích.
</details>

**Mẫu STAR:**
> **S:** CSKH không xem được đơn vì code truyền Id khách vào chỗ Id đơn; Loyalty cộng điểm trùng. **T:** Ngăn cả loại bug
> chứ không vá một chỗ. **A:** Strongly-typed ID (`readonly record struct` bọc Guid v7), base `Entity<TId>` so sánh theo
> Id, convention test cấm `Guid` lộ ra khỏi Domain. **R:** Bug nhầm ID thành lỗi biên dịch; HashSet đếm đúng khách.

## 📚 Đọc thêm

- ⭐ [Entity Base Class — Vladimir Khorikov](https://enterprisecraftsmanship.com/posts/entity-base-class/) — 3 loại equality, vì sao không dùng interface, transient entity.
- [Seedwork (base classes & interfaces) — Microsoft](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/seedwork-domain-model-base-classes-interfaces) — `Entity` của eShop.
- [Design a microservice domain model — Microsoft](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-domain-model) — entity trong domain model của eShop.
- [Evans Classification — Martin Fowler](https://martinfowler.com/bliki/EvansClassification.html) — Entity / Value Object / Service.
- [Records — C# reference](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/record) — `record struct`, và vì sao record không hợp làm entity.

## 🧯 Lỗi thường gặp

| Lỗi / hiểu lầm | Nguyên nhân | Cách sửa |
|---|---|---|
| Dùng `record` cho entity | Record so sánh theo **mọi** giá trị | Entity là `class` kế thừa `Entity<TId>` |
| `GetHashCode` dùng cả Name/Email | Hash đổi khi thuộc tính đổi | Chỉ Id |
| So sánh `order.Id == other.Id` khắp nơi | Không tin equality của entity | Dùng `order == other` |
| Hai ID trong cùng ms "không đúng thứ tự" | Guid v7 chỉ có thứ tự theo ms | Không dựa vào ID để sắp thứ tự chính xác; dùng thời điểm nghiệp vụ |
| `default(OrderId)` lọt vào entity | Struct có `default` | `Entity` constructor chặn `default` |
| `Entity` base chứa CreatedAt, UpdatedBy, IsDeleted, Events… | God base class | Tách: audit là hạ tầng (Lab 16), events ở `AggregateRoot` (Lab 12) |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) — 30 câu, đạt **≥ 25/30**.
