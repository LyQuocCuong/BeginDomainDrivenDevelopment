# Lab 10 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** Why is the pricing rule put in a domain service rather than in `Order`?
A) Order already has too much code
B) The rule depends on Order, Customer (tier) and Coupon — no single object should own a rule about the other two
C) Domain services are faster
D) EF Core requires it

<details><summary>Answer</summary>

**B.** 📖 🔍 *A rule that belongs to no single entity*.
</details>

**A2.** Where did the bug "cart shows 4,250,000 VND, checkout charges 4,500,000 VND" come from?
A) Two use cases computed the price in two different ways; one of them stacked the discounts
B) A rounding error
C) A slow database
D) An expired coupon

<details><summary>Answer</summary>

**A.** 📖 🎫; 💥 A.
</details>

**A3.** A Gold customer uses a 10% coupon on a 5,000,000 VND order. How much is the discount?
A) 750,000 VND (15%)
B) 250,000 VND (5%)
C) 500,000 VND (10%) — no stacking, the better offer wins
D) 0 VND

<details><summary>Answer</summary>

**C.** 📖 🎫; test `Discounts_do_not_stack...`.
</details>

**A4.** Is a Gold customer's 520,000 VND order charged for shipping?
A) No, because the subtotal is ≥ 500,000 VND
B) No, Gold customers always ship free
C) Undefined
D) Yes — after the 5% discount it is 494,000 VND, below the free-shipping threshold

<details><summary>Answer</summary>

**D.** Free shipping is judged **after** the discount. 📖 🎫; test `Free_shipping_is_judged_after_the_discount`.
</details>

**A5.** Which job should the application service (`PlaceOrderHandler`) **not** do?
A) Load the customer and coupon from repositories
B) Decide how much a Gold customer gets off
C) Call `order.Place(...)`
D) Save the order

<details><summary>Answer</summary>

**B.** That is a business decision → a domain service. 📖 🔍 the three kinds of service table.
</details>

**A6.** Why does `UnpaidOrdersPolicy.EnsureCustomerMayPlaceAnother` take an `int` instead of an `IOrderRepository`?
A) An int is faster
B) The interface could not be written
C) To keep the domain pure: the application fetches the count (I/O at the edge), the domain only decides
D) The repository did not exist yet

<details><summary>Answer</summary>

**C.** 📖 🔍 *Domain model trilemma*.
</details>

**A7.** What are the three properties of the DDD trilemma?
A) Completeness, purity, performance
B) Speed, cost, quality
C) Consistency, availability, partition tolerance
D) Encapsulation, inheritance, polymorphism

<details><summary>Answer</summary>

**A.** 📖 🔍 *Domain model trilemma*.
</details>

**A8.** Why does `Order.Place` take a `PricingService` (double dispatch) instead of a `PriceQuote` computed outside?
A) PriceQuote cannot be serialised
B) The Order asks for a quote for itself, at the moment it is placed → it cannot receive another order's quote or a stale
one
C) C# does not allow passing a record
D) It runs faster

<details><summary>Answer</summary>

**B.** 📖 🔍 *Passing a domain service into the aggregate*.
</details>

**A9.** Why does `PricingService` take a `today` parameter instead of calling `DateTime.Now`?
A) `DateTime.Now` does not exist in .NET 10
B) Today is always fixed
C) To save memory
D) The clock is hidden I/O; passing it in keeps the service pure and testable for any date

<details><summary>Answer</summary>

**D.** 📖 💥 B; 🧯.
</details>

**A10.** After an order is placed with a shipping fee, what amount must the customer pay in `ConfirmPayment`?
A) `AmountDue` (the quote's total)
B) `TotalAmount` (the subtotal)
C) Any amount above the subtotal
D) Only the shipping fee

<details><summary>Answer</summary>

**A.** Test `The_customer_must_pay_the_amount_due_not_the_subtotal`. 📖 🛠️ *Step 1*.
</details>

**A11.** With which DI lifetime are ShopFlow's domain services registered, and why?
A) Scoped, because they hold per-request state
B) Singleton, because they are stateless
C) Transient, because it is mandatory
D) They are not registered

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 4*.
</details>

**A12.** Which two things does `DomainServiceConventionTests` check?
A) They have an interface and are async
B) Their names end in Service
C) No instance fields (stateless) and a parameterless constructor (cannot reach a repository)
D) They are registered as singletons

<details><summary>Answer</summary>

**C.** 📖 💥 B.
</details>

**A13.** What is a sign of overusing domain services?
A) Having few domain services
B) Stateless domain services
C) Domain services named after the UL
D) An entity's rules are pulled out into services, leaving the entity with only getters/setters (anemic)

<details><summary>Answer</summary>

**D.** 📖 🔍 note; 🎤 question 2.
</details>

**A14.** Coupon `WELCOME10` expires on 2027-12-31. What happens when it is used on 2027-12-31 itself?
A) Rejected
B) Still valid
C) Half the discount
D) Undefined

<details><summary>Answer</summary>

**B.** `IsExpiredOn(day) => day > ValidUntil`. 📖 test `A_coupon_is_valid_on_its_last_day`.
</details>

**A15.** In ShopFlow, what kind of service is `InMemoryCouponRepository`?
A) Domain service
B) Application service
C) Infrastructure (an adapter for the `ICouponRepository` port)
D) Value object

<details><summary>Answer</summary>

**C.** 📖 🔍 the three kinds of service table.
</details>

**A16.** Two simultaneous checkouts could leave a customer with 4 unpaid orders. How does the design handle that?
A) Accept it and use a corrective policy: cancel orders unpaid after 24 hours
B) Lock the whole database
C) Put every order into the Customer aggregate
D) It does not handle it

<details><summary>Answer</summary>

**A.** 📖 🔍 *Domain model trilemma*; the Lab 09 canvas.
</details>

**A17.** Why do the Application tests use `FakeTimeProvider`?
A) `TimeProvider.System` does not run on Windows
B) To run faster
C) xUnit requires it
D) To fix "today", so coupon expiry tests do not depend on the day they run

<details><summary>Answer</summary>

**D.** 📖 🛠️ *Step 4*.
</details>

**A18.** Which name best suits a domain service according to the UL?
A) `OrderManager`
B) `PricingService.Quote`
C) `PriceHelper.Calc`
D) `Utils.Compute`

<details><summary>Answer</summary>

**B.** 📖 🧯 first row.
</details>

## Part B — From the 📚 links

**B1.** According to Khorikov, what is the main difference between a domain service and an application service?
A) A domain service contains domain logic; an application service does not
B) Domain services are async, application services sync
C) Domain services hold state
D) Application services live in the Domain

<details><summary>Answer</summary>

**A.** Both are stateless and work with entities and value objects. 📖 [Domain services vs Application services](https://enterprisecraftsmanship.com/posts/domain-vs-application-services/).
</details>

**B2.** According to Khorikov, what is an application service's relationship to business decisions?
A) It makes all of them
B) It orchestrates the decisions; domain services (with entities/VOs) take part in making them
C) It has nothing to do with them
D) It caches them

<details><summary>Answer</summary>

**B.** 📖 [Domain services vs Application services](https://enterprisecraftsmanship.com/posts/domain-vs-application-services/).
</details>

**B3.** According to Khorikov, when should you **definitely** extract a domain service?
A) When there is an `if` statement
B) When the code is longer than 10 lines
C) When DRY is violated or the application service becomes too complex
D) When using async

<details><summary>Answer</summary>

**C.** The number of lines or the presence of an `if` says nothing on its own. 📖 [Domain services vs Application services](https://enterprisecraftsmanship.com/posts/domain-vs-application-services/) — *When to extract a domain service?*.
</details>

**B4.** What does Khorikov say about injecting a domain service into an entity?
A) A pure (isolated) domain service can be used from entities/VOs; an impure one should not be
B) Always forbidden
C) Always encouraged
D) Only works with NHibernate

<details><summary>Answer</summary>

**A.** 📖 [Domain services vs Application services](https://enterprisecraftsmanship.com/posts/domain-vs-application-services/) — *Injecting a domain service into an entity*.
</details>

**B5.** According to Khorikov (trilemma), what does a "pure" domain model mean?
A) It has no bugs
B) It uses no inheritance
C) It has only value objects
D) It does not reach out-of-process dependencies; it depends only on primitive types or other domain classes

<details><summary>Answer</summary>

**D.** 📖 [Domain model purity vs. completeness](https://enterprisecraftsmanship.com/posts/domain-model-purity-completeness/) — *Domain model purity*.
</details>

**B6.** According to Khorikov, does replacing a repository with an interface (or a delegate) keep the model pure?
A) Yes, an interface makes the domain pure
B) No — the domain class still reaches the database through it
C) Only with a delegate
D) Only with DI

<details><summary>Answer</summary>

**B.** 📖 [Domain model purity vs. completeness](https://enterprisecraftsmanship.com/posts/domain-model-purity-completeness/) — *Domain model purity*.
</details>

**B7.** Which two properties does "inject out-of-process dependencies into the domain model" keep?
A) Purity and performance
B) Purity and completeness
C) Performance and completeness
D) All three

<details><summary>Answer</summary>

**C.** It gives up purity. 📖 [Domain model purity vs. completeness](https://enterprisecraftsmanship.com/posts/domain-model-purity-completeness/) — *The trilemma*.
</details>

**B8.** Which trade-off does Khorikov recommend?
A) Choose domain model purity over completeness
B) Choose completeness over purity
C) Always sacrifice performance
D) No recommendation

<details><summary>Answer</summary>

**A.** Unless you can push all reads/writes to the edges without much harm to performance. 📖 [Domain model purity vs. completeness](https://enterprisecraftsmanship.com/posts/domain-model-purity-completeness/) — *Which one is better?* / *Summary*.
</details>

**B9.** According to Azure *Tactical DDD*, what kind of rules does a domain service usually encapsulate?
A) UI display rules
B) Business rules that span several entities or aggregates
C) Database connection rules
D) Authorisation rules

<details><summary>Answer</summary>

**B.** For example the `Scheduler` in the delivery context. 📖 [Using tactical DDD to design microservices](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/tactical-ddd) — *Domain and application services*.
</details>

**B10.** According to Azure *Tactical DDD*, what does an application service do?
A) Holds the pricing rules
B) Stores session state
C) Orchestrates the use case: coordinates domain services, repositories, transactions, authentication — no business logic
D) Renders the UI

<details><summary>Answer</summary>

**C.** 📖 [Using tactical DDD to design microservices](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/tactical-ddd) — *Domain and application services*.
</details>

**B11.** According to Azure *Tactical DDD*, how is a "service" defined in DDD?
A) A stateful object
B) A microservice
C) A REST endpoint
D) A stateless object implementing logic that does not naturally belong to an entity or value object

<details><summary>Answer</summary>

**D.** 📖 [Using tactical DDD to design microservices](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/tactical-ddd) — *Domain and application services*.
</details>

**B12.** In *Evans Classification*, what does Fowler say about services having to be stateless?
A) It is always mandatory
B) He no longer thinks it is necessary
C) Services must hold state
D) Services are entities

<details><summary>Answer</summary>

**B.** ShopFlow still keeps domain services stateless because they are easy to test and safe to share. 📖 [Evans Classification](https://martinfowler.com/bliki/EvansClassification.html).
</details>
