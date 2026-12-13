# Lab 25 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** What characterises a Decorator in the lab?
A) It inherits from the real adapter class
B) It implements **the same interface** as the object it wraps, holds that object, adds work before/after, then calls on
C) It edits the handler's code
D) It changes the port's interface

<details><summary>Answer</summary>

**B.** 📖 🔍 "A port gives us a place to wrap".
</details>

**A2.** The ticket says "do not touch the domain or the handlers". Why can a Decorator meet that?
A) It uses reflection
B) The handler only knows the port's interface. DI hands it the wrapped version, so not one line of the handler changes
C) Scrutor rewrites the IL
D) It cannot

<details><summary>Answer</summary>

**B.** 📖 🔭 `Every_attempt_is_logged…` runs through Lab 16's refund handler.
</details>

**A3.** With `services.Decorate<IPaymentGateway, LoggingPaymentGateway>()` followed by
`services.Decorate<IPaymentGateway, RetryingPaymentGateway>()`, what structure does resolving `IPaymentGateway` give?
A) `Logging(Retrying(provider))`
B) `Retrying(Logging(provider))`: the last `Decorate` call is the outermost layer
C) Only `Retrying`
D) An error for registering twice

<details><summary>Answer</summary>

**B.** 📖 🛠️ Step 3.
</details>

**A4.** Why does the lab want `Retrying(Logging(provider))` and not the other way round?
A) Speed
B) So **every attempt** is logged. Operations can see the provider flapping even when the last attempt succeeds
C) To log less
D) No reason

<details><summary>Answer</summary>

**B.** 📖 🎫 requirement 3, 💥 scenario 3.
</details>

**A5.** Which errors does `RetryingPaymentGateway` retry?
A) Every exception
B) Only `PaymentGatewayUnavailableException`: the provider refused **before doing anything**
C) Only `TimeoutException`
D) None

<details><summary>Answer</summary>

**B.** 📖 🛠️ Step 2.
</details>

**A6.** Why is a `TimeoutException` **not** retried for a refund?
A) Timeouts never happen
B) The money may already have moved and only the reply was lost. Calling again could refund twice
C) .NET forbids it
D) A timeout is a business error

<details><summary>Answer</summary>

**B.** 📖 💥 scenario 2: `Refunds.Count should be 1 but was 2`.
</details>

**A7.** What would you need to retry timeouts safely as well?
A) More retries
B) An **idempotency key** the provider understands (for example `refund:{orderId}`). That is a change to the port's
contract
C) A logging decorator
D) A cache

<details><summary>Answer</summary>

**B.** 📖 💥 scenario 2 (Fix).
</details>

**A8.** Why is caching Catalog prices acceptable?
A) Prices never change
B) Prices are reference data from another context and rarely change. An order keeps the price **at placement**, and
Pricing agreed to a delay of at most 1 minute
C) Caches are always right
D) Catalog is slow

<details><summary>Answer</summary>

**B.** 📖 🔍 the "Where can we cache?" table.
</details>

**A9.** How does `CachedCatalogPrices` handle a SKU that is **not for sale** (no price)?
A) It caches "not for sale" for 60 seconds
B) It does not cache it: a newly listed product can be sold straight away
C) It throws an exception
D) It returns a price of 0

<details><summary>Answer</summary>

**B.** 📖 `A_product_not_sold_is_not_cached_so_a_new_listing_sells_at_once`.
</details>

**A10.** The cart has `[APP-PRO2, CASE-01]` and the cache holds `APP-PRO2`. How does the decorator ask Catalog?
A) It asks for both
B) It asks **once**, only for `CASE-01`
C) It asks SKU by SKU
D) It does not ask

<details><summary>Answer</summary>

**B.** 📖 `Only_the_skus_not_cached_are_asked_for_in_one_call`.
</details>

**A11.** Why do the cache and retry tests need no `Thread.Sleep`?
A) The tests do not check time
B) The decorators read the clock and wait through `TimeProvider`. Tests use `FakeTimeProvider` to move the clock (or
`PaymentRetryOptions.Immediate`)
C) They use `Task.Yield`
D) They run in parallel

<details><summary>Answer</summary>

**B.** 📖 🔭.
</details>

**A12.** Break & Fix 1 caches `ICustomerRepository`. What happens on PostgreSQL?
A) It is faster, with no error
B) The payment request gets an object from the cache that its DbContext does not track. `RecordPaidOrder` is not saved,
the customer is still a "first-time buyer", and points are lost
C) A compile error
D) A deadlock

<details><summary>Answer</summary>

**B.** 📖 💥 scenario 1: `stored.PaidOrders should be 1 but was 0`.
</details>

**A13.** Why does the bug in A12 **not** show up in the in-memory tests?
A) The in-memory tests are disabled
B) The cache and the in-memory repository return **the same object**, so the change is still "saved". Only a real
PostgreSQL exposes it
C) In-memory has no Customer
D) Scrutor does not run in-memory

<details><summary>Answer</summary>

**B.** 📖 💥 scenario 1.
</details>

**A14.** Which guard catches caching an aggregate in the fast test loop?
A) A namespace architecture test
B) `Repositories_of_aggregates_are_never_behind_a_cache`: it resolves 3 repositories in both modes and requires the
original adapter
C) None
D) An API test

<details><summary>Answer</summary>

**B.** 📖 🛠️ Step 4.
</details>

**A15.** The logging decorator gets an error from the inner layer. What must it do?
A) Swallow it and return normally
B) Log it, then `throw;`. A decorator adds behaviour; it does not change the outcome
C) Retry
D) Turn it into another error

<details><summary>Answer</summary>

**B.** 📖 `The_logging_decorator_records_the_failure_but_never_changes_the_outcome`.
</details>

**A16.** An invalid command (`CancelOrderCommand(Guid.Empty)`) is sent through the dispatcher. Does the open-generic
decorator `AuditingCommandHandler` see it?
A) Yes, the decorator runs before validation
B) No. `ValidationBehavior` (the pipeline) sits **outside** the wrapped handler and stops it first
C) Yes, because Scrutor runs before the dispatcher
D) It depends

<details><summary>Answer</summary>

**B.** 📖 🛠️ Step 5, `HandlerDecorationTests`.
</details>

**A17.** Which job should use a **decorator around a port** rather than a pipeline behavior?
A) Validating a command
B) Retrying a call to the payment gateway made **inside** the handler, where the pipeline cannot see it
C) Opening a transaction for the use case
D) Logging the use case's name

<details><summary>Answer</summary>

**B.** 📖 ⚖️ "When to choose which".
</details>

**A18.** Which project references Scrutor, and why?
A) Domain, so entities can wrap themselves
B) Only Infrastructure, where adapters are composed. Domain and Application know nothing about decorators
C) Api
D) Every project

<details><summary>Answer</summary>

**B.** 📖 🛠️ Step 3.
</details>

## Part B — From the 📚 links

**B1.** According to *Refactoring.Guru — Decorator*, what is another name for this pattern?
A) Proxy
B) Wrapper
C) Handler
D) Facade

<details><summary>Answer</summary>

**B.** 📖 [Decorator](https://refactoring.guru/design-patterns/decorator).
</details>

**B2.** According to Refactoring.Guru, what does the **Base Decorator** role do?
A) Holds the business rules
B) Holds a reference to the wrapped component and delegates all work to it. Concrete Decorators add behaviour before or
after
C) Creates the component
D) Is the client

<details><summary>Answer</summary>

**B.** 📖 [Decorator](https://refactoring.guru/design-patterns/decorator).
</details>

**B3.** Which drawback does Refactoring.Guru list for Decorator?
A) It violates Single Responsibility
B) It is hard to remove a specific wrapper from the stack, and hard to make behaviour independent of the order of the
layers
C) Behaviour cannot be added at runtime
D) It requires inheritance

<details><summary>Answer</summary>

**B.** Exactly the lesson about `Decorate` order in the lab. 📖 [Decorator](https://refactoring.guru/design-patterns/decorator).
</details>

**B4.** According to Refactoring.Guru, how does Decorator differ from Adapter?
A) They are identical
B) Adapter **changes** the interface. Decorator keeps (or extends) the interface and supports recursive composition
C) Decorator changes the interface
D) Adapter is only for UI

<details><summary>Answer</summary>

**B.** 📖 [Decorator](https://refactoring.guru/design-patterns/decorator).
</details>

**B5.** According to Refactoring.Guru, how does Decorator differ from Strategy?
A) No difference
B) Decorator changes an object's "skin", while Strategy changes its "guts" (how it works inside)
C) Strategy wraps the object
D) Decorator picks the algorithm

<details><summary>Answer</summary>

**B.** 📖 [Decorator](https://refactoring.guru/design-patterns/decorator).
</details>

**B6.** According to the *Scrutor* README, which two extension methods does the library add to `IServiceCollection`?
A) `AddDecorator` and `AddProxy`
B) `Scan` (assembly scanning) and `Decorate` (wrapping an already registered service)
C) `Register` and `Resolve`
D) `Wrap` and `Unwrap`

<details><summary>Answer</summary>

**B.** 📖 [Scrutor](https://github.com/khellang/Scrutor).
</details>

**B7.** In the Scrutor README example, `Decorated` is registered, then `Decorate`d with `Decorator`, then with
`OtherDecorator`. What is resolved?
A) `Decorator → OtherDecorator → Decorated`
B) `OtherDecorator → Decorator → Decorated`: the last wrap is the outermost layer
C) Only `Decorated`
D) An error

<details><summary>Answer</summary>

**B.** 📖 [Scrutor](https://github.com/khellang/Scrutor).
</details>

**B8.** According to the *Retry pattern* (Azure Architecture Center), what are the three strategies for handling a
failure?
A) Log, ignore, crash
B) **Cancel** (non-transient faults), **retry immediately** (rare faults such as a corrupted packet), **retry after a
delay** (connectivity or busy faults)
C) Cache, retry, fallback
D) Only retry after a delay

<details><summary>Answer</summary>

**B.** 📖 [Retry pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/retry).
</details>

**B9.** According to the Retry pattern, at what level should the early failures be logged?
A) Error, every time
B) **Informational**. Only the final failure is logged as an Error, to avoid false alarms
C) Not at all
D) Critical

<details><summary>Answer</summary>

**B.** The lab logs a Warning: a possible improvement (🔭). 📖 [Retry pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/retry).
</details>

**B10.** What does the Retry pattern advise when an operation with retries calls another operation that **also** has
retries?
A) Retry at every layer to be safe
B) Avoid nesting: stacked retry layers add up to very long waits. The lower layer should fail fast and let the upper one
handle it
C) Increase the retry count
D) It does not mention it

<details><summary>Answer</summary>

**B.** 📖 [Retry pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/retry).
</details>

**B11.** According to the *Cache-Aside pattern*, what are the steps for a read?
A) Read the DB, write the cache, then read the cache
B) Read the cache. On a miss, read the data store, add it to the cache, then return it
C) Only read the cache
D) Write the cache before reading

<details><summary>Answer</summary>

**B.** That is exactly `CachedCatalogPrices`. 📖 [Cache-Aside](https://learn.microsoft.com/en-us/azure/architecture/patterns/cache-aside).
</details>

**B12.** What does Cache-Aside say about a **local** (in-memory) cache when several application instances run?
A) It is always consistent
B) Each instance has its own copy, so they drift apart easily. Expire entries sooner, or use a shared/distributed cache
C) It must not be used
D) It synchronises itself

<details><summary>Answer</summary>

**B.** 📖 [Cache-Aside](https://learn.microsoft.com/en-us/azure/architecture/patterns/cache-aside).
</details>
