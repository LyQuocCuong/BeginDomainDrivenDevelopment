# Lab 07 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** When are two entities equal?
A) All their properties are the same
B) Same type and same Id
C) Same memory reference
D) Same `ToString()`

<details><summary>Answer</summary>

**B.** 📖 🔍 *What is an Entity*; 🛠️ *Step 1*.
</details>

**A2.** Why did the "order not found" bug in the ticket happen?
A) The database lost data
B) The network was slow
C) `orders.GetAsync(customer.Id)` — both IDs are `Guid`, so the compiler could not catch it
D) A missing index

<details><summary>Answer</summary>

**C.** 📖 🎫; 🔍 *Bug 2*.
</details>

**A3.** After Lab 07, what happens when you call `orders.GetAsync(customer.Id)`?
A) A compile error (CS1503) because `CustomerId` is not an `OrderId`
B) It returns null
C) It throws at runtime
D) It returns the customer's first order

<details><summary>Answer</summary>

**A.** 📖 🔍 *Bug 2*; 🔭.
</details>

**A4.** Why is an entity's `GetHashCode` based only on its Id?
A) The Id is shorter
B) The compiler requires it
C) Properties cannot be hashed
D) Properties can change; if the hash changes, the object gets "lost" in a `HashSet`/`Dictionary`

<details><summary>Answer</summary>

**D.** 📖 🔍 *Bug 1*; 🎤 question 3.
</details>

**A5.** Where did the "Loyalty adds points twice" bug come from?
A) A class's default equality is by reference → loading the same customer twice gives 2 elements in a `HashSet`
B) A money rounding error
C) The customer has 2 e-mail addresses
D) A missing transaction

<details><summary>Answer</summary>

**A.** 📖 🎫; 💥.
</details>

**A6.** Why is `OrderId` a `readonly record struct`?
A) Structs are always faster than classes
B) No heap allocation, built-in value equality, immutable
C) EF Core requires it
D) Structs have no `default`

<details><summary>Answer</summary>

**B.** 📖 🔍 *Bug 2*.
</details>

**A7.** `default(OrderId)` holds `Guid.Empty`. How does ShopFlow stop it from getting into an entity?
A) It cannot
B) With `[Required]`
C) The database rejects it
D) The `Entity<TId>` constructor throws `DomainException` when the id is `default`

<details><summary>Answer</summary>

**D.** Test `An_entity_cannot_be_created_without_an_identity`. 📖 🔍 note; 🛠️ *Step 1*.
</details>

**A8.** What is the main advantage of `Guid.CreateVersion7()` over `Guid.NewGuid()` as a primary key?
A) It is shorter
B) It never collides
C) The first 48 bits are a timestamp → nearly increasing, better for a B-tree index
D) It is human-readable

<details><summary>Answer</summary>

**C.** 📖 🔍 the *Where to generate IDs* table.
</details>

**A9.** Are two `OrderId.New()` values created in **the same millisecond** guaranteed to sort in creation order?
A) Yes, always
B) No — a v7 Guid is only ordered to the millisecond; the rest is random
C) Yes, on Linux
D) Two IDs can never be created in 1 ms

<details><summary>Answer</summary>

**B.** So tests use an explicit timestamp. 📖 🔍 note; 🧯.
</details>

**A10.** What is the DDD benefit of generating IDs in the domain (instead of a DB identity)?
A) The entity has its ID as soon as it is created → no "transient" state, and events carrying the ID can be raised before
saving
B) No database is needed
C) Shorter IDs
D) Better password security

<details><summary>Answer</summary>

**A.** 📖 🔍 the *Where to generate IDs* table.
</details>

**A11.** How does ShopFlow's Application layer handle IDs?
A) Uses `OrderId` in the JSON
B) Uses no IDs
C) Uses `int`
D) Commands/DTOs hold a `Guid`; the handler converts with `new OrderId(guid)` on the way in and `order.Id.Value` on the way
out

<details><summary>Answer</summary>

**D.** 📖 🛠️ *Step 3*.
</details>

**A12.** What does the test `The_domain_does_not_expose_raw_guids` check?
A) No public Domain type (other than the `*Id` types) has a property/parameter/return of type `Guid`
B) Every Guid is v7
C) There are no Guids in the database
D) Order has no Id

<details><summary>Answer</summary>

**A.** 📖 🛠️ *Step 3*.
</details>

**A13.** Why not use a `record` for the `Order` entity?
A) Records have no constructors
B) Records compare all values — two different orders with the same content would be treated as one
C) Records have no methods
D) Records cannot inherit

<details><summary>Answer</summary>

**B.** Test `Two_orders_are_never_equal_just_because_their_content_is_equal`. 📖 🧯.
</details>

**A14.** Which question helps decide between Entity and VO?
A) "Does it have many properties?"
B) "Is it stored in the database?"
C) "If every property were identical, would it be the same thing?"
D) "Does it have methods?"

<details><summary>Answer</summary>

**C.** 📖 🔍 *What is an Entity*.
</details>

**A15.** Why does ShopFlow still use a generic `Entity<TId>` despite the "premature generalization" warning?
A) Each aggregate has its own ID type (`OrderId`, `CustomerId`) — the generic has a real reason to exist
B) Generics are always better
C) C# requires it
D) EF Core requires it

<details><summary>Answer</summary>

**A.** 📖 🔍 *An Entity<TId> base class: yes or no?*.
</details>

**A16.** With EF Core lazy-loading proxies, what is the problem with `GetType()` inside `Equals`?
A) No problem
B) It is slow
C) It returns the proxy type (`Castle.Proxies.OrderProxy`) → you must "unproxy" before comparing
D) It always returns `object`

<details><summary>Answer</summary>

**C.** 📖 🛠️ *Step 1* note.
</details>

**A17.** What should **not** go into the `Entity` base class?
A) Id
B) Equals/GetHashCode
C) The `==` operator
D) Audit fields (CreatedAt, UpdatedBy), soft delete, domain events, all piled in

<details><summary>Answer</summary>

**D.** Avoid a God base class. 📖 🧯; 🎤 question 5.
</details>

**A18.** In Break & Fix, removing the equality from `Entity<TId>` turns which test red?
A) `New_ids_are_guid_version_7`
B) `The_same_customer_loaded_twice_counts_once_in_a_set`
C) `Domain_does_not_depend_on_frameworks`
D) `Money_cannot_be_negative`

<details><summary>Answer</summary>

**B.** (together with `A_customer_who_changes_name_and_email_is_still_the_same_customer`). 📖 💥.
</details>

## Part B — From the 📚 links

**B1.** According to Khorikov, why is using an `IEntity` interface as the "base entity" usually a bad idea?
A) Interfaces are slow
B) An interface cannot hold logic (so code gets duplicated) and it expresses "can do" rather than "is a"
C) C# does not allow it
D) EF Core does not support interfaces

<details><summary>Answer</summary>

**B.** 📖 [Entity Base Class](https://enterprisecraftsmanship.com/posts/entity-base-class/) — *Interface as a base entity*.
</details>

**B2.** Which three kinds of equality does Khorikov name?
A) Reference, identifier, structural
B) Shallow, deep, partial
C) Strong, weak, soft
D) Static, dynamic, lazy

<details><summary>Answer</summary>

**A.** Entities use reference + identifier equality; structural equality belongs to value objects. 📖 [Entity Base Class](https://enterprisecraftsmanship.com/posts/entity-base-class/).
</details>

**B3.** In Khorikov's base class, are two **transient** entities (Id still default) equal?
A) Yes, always
B) Yes, if they have the same type
C) No — `Equals` returns false when the Id is the default
D) It throws

<details><summary>Answer</summary>

**C.** ShopFlow avoids this case entirely by generating a v7 Guid on creation. 📖 [Entity Base Class](https://enterprisecraftsmanship.com/posts/entity-base-class/) — *Entity base class: the code*.
</details>

**B4.** What does Khorikov say about a generic `Entity<T>` with `T Id`?
A) It is mandatory
B) It is premature generalization if the project uses only one Id type; add it only when you need several types
C) It does not compile
D) It only works with NHibernate

<details><summary>Answer</summary>

**B.** 📖 [Entity Base Class](https://enterprisecraftsmanship.com/posts/entity-base-class/) — *How you shouldn't implement base classes*.
</details>

**B5.** Khorikov warns that an entity base class risks becoming what?
A) A God Object
B) A Singleton
C) A Value Object
D) An anemic model

<details><summary>Answer</summary>

**A.** 📖 [Entity Base Class](https://enterprisecraftsmanship.com/posts/entity-base-class/) — *Summary*.
</details>

**B6.** According to Microsoft, who coined the term "Seedwork"?
A) Eric Evans
B) Uncle Bob
C) Vaughn Vernon
D) Michael Feathers (popularised by Martin Fowler)

<details><summary>Answer</summary>

**D.** Seedwork is a small set of reusable classes, short of a framework. 📖 [Seedwork](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/seedwork-domain-model-base-classes-interfaces).
</details>

**B7.** Which of these is **not** in eShopOnContainers' SeedWork folder?
A) `Entity`
B) `ValueObject`
C) `OrderController`
D) `IUnitOfWork`

<details><summary>Answer</summary>

**C.** SeedWork has `Entity`, `ValueObject`, `Enumeration`, `IRepository`, `IUnitOfWork`. 📖 [Seedwork](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/seedwork-domain-model-base-classes-interfaces).
</details>

**B8.** Which method does eShop's `Entity` use to tell that an entity has not been saved yet?
A) `IsNew()`
B) `IsTransient()` — checks whether the Id equals the default value
C) `IsDirty()`
D) `IsAttached()`

<details><summary>Answer</summary>

**B.** 📖 [Seedwork](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/seedwork-domain-model-base-classes-interfaces) — *The custom Entity base class*.
</details>

**B9.** According to Microsoft (Seedwork), where are repository interfaces placed, and following which pattern?
A) In the domain model layer, implemented in infrastructure — the Separated Interface pattern
B) In the API layer
C) In infrastructure, implemented in the domain
D) In the test project

<details><summary>Answer</summary>

**A.** 📖 [Seedwork](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/seedwork-domain-model-base-classes-interfaces) — *Repository contracts*.
</details>

**B10.** According to *Evans Classification*, what is an entity?
A) An object that only matters through its combination of attributes
B) A stateless object
C) An object with its own identity, which stays the same over time and across different representations
D) A database table

<details><summary>Answer</summary>

**C.** Fowler calls them reference objects; examples: Customer, Ship, Rental Agreement. 📖 [Evans Classification](https://martinfowler.com/bliki/EvansClassification.html).
</details>

**B11.** According to the C# documentation on `record`, why are records **not** suited to be EF Core entity types?
A) Records have no properties
B) EF Core relies on reference equality, while records compare by value
C) Records cannot be serialised
D) Records have no constructors

<details><summary>Answer</summary>

**B.** 📖 [Records — C# reference](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/record) — *Value equality*.
</details>

**B12.** According to the C# documentation, what are the positional properties of a (non-`readonly`) `record struct`?
A) Init-only
B) Read-only
C) Private
D) Mutable (read-write)

<details><summary>Answer</summary>

**D.** That is why IDs use `readonly record struct` (init-only). 📖 [Records — C# reference](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/record) — *Immutability*.
</details>
