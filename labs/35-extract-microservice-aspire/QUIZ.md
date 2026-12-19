# Lab 35 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** What is the FIRST question of SF-3501 before any code is written?
A) How many replicas to start
B) Whether Inventory should be a separate service at all: a split pays off for independent teams, different load or independent deploys — not because microservices are modern
C) Which cloud to deploy to
D) Which message broker is fastest

<details><summary>Answer</summary>

**B.** 📖 🎫 and 🔍 "Splitting has a price"; ⚖️ first table.
</details>

**A2.** Why was extracting Inventory cheap in this code base?
A) Because Aspire generates the service
B) Because Inventory has no database
C) Because Ordering was rewritten
D) Because of the modular monolith (Lab 27–33): Inventory already had its own contracts, its own data and its own messages; only a new HOST was needed, its code did not change

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 1; test `The_Inventory_service_does_not_know_Ordering`.
</details>

**A3.** How does the API decide whether Inventory runs in process or as a service?
A) Configuration: `Inventory:BaseAddress` set → `AddRemoteInventory` (HTTP) and no Inventory consumer in this process; not set → the module in process, as before
B) A compile-time symbol
C) Aspire decides at runtime
D) A different Git branch

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 3; `InventoryDeployment`.
</details>

**A4.** Why does a remote Inventory without RabbitMQ refuse to start?
A) RabbitMQ is faster than HTTP
B) In process, Wolverine's local queues carried the saga's ReserveStock; across processes there is no local queue to the other service, so the saga could never reach Inventory — better fail at start-up than silently at the first order
C) Marten needs RabbitMQ
D) Aspire requires it

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 3; test `A_remote_Inventory_without_a_message_broker_refuses_to_start`.
</details>

**A5.** What does 'database per service' mean concretely in this lab?
A) Each table in its own database
B) Inventory has no database
C) One PostgreSQL server, two DATABASES (shopflow, inventory): no connection string reaches both, so no service can join the other's tables
D) Each service has its own PostgreSQL server

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 2 and 4; test `Each_service_has_its_own_database`.
</details>

**A6.** What is the HTTP contract between Ordering and Inventory?
A) A gRPC stream
B) `IInventoryModule` over the wire: `POST /api/v1/inventory/availability` with `AvailabilityRequest` → `AvailabilityReply`, records of Inventory.Contracts, versioned in the URL
C) A shared DbContext
D) Ordering reads Inventory's tables

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 2; `InventoryHttpContract.cs`.
</details>

**A7.** Why does the remote client have a 2-second timeout?
A) A slow answer is no answer: the default HttpClient waits 100 s, holding a thread, a connection and the customer; on Black Friday that queue takes the whole checkout down
B) HTTP requires it
C) Aspire sets it
D) To save bandwidth

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 3; 💥 1; test `A_slow_Inventory_does_not_hold_the_checkout_hostage`.
</details>

**A8.** What does the circuit breaker add on top of the timeout?
A) It retries faster
B) When half of the recent calls failed, it stops calling for a while: the struggling service gets room to recover and the checkout stops paying the timeout on every request
C) It encrypts the calls
D) It caches the answers

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 3; test `After_repeated_failures_the_circuit_opens_and_Inventory_is_left_alone`.
</details>

**A9.** Why does the client NOT retry?
A) Retrying an overloaded service multiplies its load (a retry storm); and the check can simply be skipped because it is advisory
B) Retries are always forbidden
C) RabbitMQ already retries HTTP
D) Polly cannot retry POST

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 3; 💥 3; test `The_client_does_not_retry_a_struggling_service`.
</details>

**A10.** Why may the stock check 'fail open' (no answer → no shortage)?
A) Because it was always ADVISORY: the saga's reservation (Lab 31) is the real decision; if it is refused, the saga cancels the order — the checkout stays up while Inventory is down
B) Because the customer pays later
C) Because stock never runs out
D) Because Inventory is always right

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 3; ⚖️ "Fail open or fail closed?".
</details>

**A11.** Why does `GetStockLevelAsync` NOT fail open?
A) Whoever asks for a level wants the number: inventing one (0? the last known?) would be a lie; the failure goes to the caller
B) It uses gRPC
C) It is faster
D) It is never called

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 3; test `A_stock_level_is_not_advisory_its_failure_reaches_the_caller`.
</details>

**A12.** What happens to an order placed while the Inventory service is down?
A) It returns 503
B) It is lost
C) It is created (the check fails open); its ReserveStock waits, durable, in the RabbitMQ queue; when Inventory comes back it consumes the queue and reserves
D) The API crashes

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 4; test `While_Inventory_is_down_the_checkout_still_takes_orders_and_the_reservation_waits_in_the_queue`.
</details>

**A13.** What is a TOLERANT READER, and where is it in this lab?
A) A consumer that reads only the fields it needs and ignores the rest, so the provider can ADD fields without a new version; the remote client reads `shortages` only
B) A JSON schema validator
C) A reader that ignores errors
D) A reader that retries

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 2; test `A_field_the_service_adds_later_does_not_break_the_client`.
</details>

**A14.** Why is renaming `shortages` to `missing` in v1 dangerous with a tolerant reader?
A) It is not dangerous
B) The service crashes
C) The JSON becomes invalid
D) The client does not fail — it reads an empty list, i.e. 'everything is available': a breaking change that looks like success; only a contract test against the real service catches it

<details><summary>Answer</summary>

**D.** 📖 💥 2; ⚖️ "Contract versioning".
</details>

**A15.** What does the AppHost (`ShopFlow.AppHost`) describe?
A) The production Kubernetes cluster
B) Only the dashboard
C) The application's resources and who needs whom: PostgreSQL with two databases, RabbitMQ, the API, the Inventory service, the legacy app; WithReference injects connection strings and service addresses, WaitFor orders the start
D) The CI pipeline

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 5.
</details>

**A16.** How does the API find the Inventory service under Aspire?
A) DNS on the internet
B) Service discovery: `Inventory__BaseAddress = http://inventory`, resolved from `services__inventory__http__0` that WithReference(inventory) sets
C) A hard-coded localhost:5091
D) A shared config file in the database

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 5; ServiceDefaults `AddServiceDiscovery`.
</details>

**A17.** Why does `AddServiceDefaults` here NOT add a standard resilience handler to every HttpClient?
A) Each client needs its own policy: the Inventory check wants timeout + breaker and no retry; the strangler proxy must not retry a forwarded POST (a duplicate legacy order); one handler per client
B) It is not available on .NET 10
C) Resilience slows down tests
D) Aspire forbids it

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 5; ⚖️ "Resilience: standard handler or your own?".
</details>

**A18.** Why is the Inventory service's health endpoint mapped only in Development?
A) It needs Docker
B) A health endpoint tells a stranger a lot about the system; in production expose it on an internal port or behind authentication
C) Aspire does not support it in production
D) It is too slow

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 5; `MapDefaultEndpoints`.
</details>

## Part B — From the 📚 links

**B1.** How does the 'What is Aspire?' page describe Aspire?
A) A code-first orchestration and observability layer for distributed applications (MIT licensed)
B) A replacement for Kubernetes
C) A cloud hosting service
D) A database engine

<details><summary>Answer</summary>

**A.** 📚 What is Aspire? (https://aspire.dev/get-started/what-is-aspire/).
</details>

**B2.** In Aspire 17, which call replaces the deprecated `AddProject<Projects.X>`?
A) AddCSharpApp<X>()
B) AddService<X>()
C) AddDotnetProject(name, path) from Aspire.Hosting.Dotnet
D) AddContainer(name, image)

<details><summary>Answer</summary>

**C.** 📚 What's new in Aspire 17.0 (https://aspire.dev/whats-new/aspire-17/); AppHost page (https://aspire.dev/get-started/app-host/).
</details>

**B3.** What is the minimum .NET version for Aspire 17?
A) .NET 9
B) .NET 8
C) .NET 10
D) .NET 11

<details><summary>Answer</summary>

**C.** 📚 What's new in Aspire 17.0 (https://aspire.dev/whats-new/aspire-17/).
</details>

**B4.** According to the AppHost page, what does `.WaitFor(postgres)` do?
A) It delays starting the dependent resource until the database is healthy
B) It retries failed queries
C) It runs the migration
D) It waits for a manual approval

<details><summary>Answer</summary>

**A.** 📚 What is the AppHost? (https://aspire.dev/get-started/app-host/).
</details>

**B5.** Per the service defaults page, when are `/health` and `/alive` mapped?
A) Only with Kubernetes
B) Always
C) Only in production
D) Only when the environment is Development

<details><summary>Answer</summary>

**D.** 📚 C# Service Defaults (https://aspire.dev/get-started/csharp-service-defaults/).
</details>

**B6.** Per the service defaults page, when is the OTLP exporter added?
A) Only when OTEL_EXPORTER_OTLP_ENDPOINT is set
B) Never: Aspire reads logs from files
C) Only in Release builds
D) Always

<details><summary>Answer</summary>

**A.** 📚 C# Service Defaults (https://aspire.dev/get-started/csharp-service-defaults/).
</details>

**B7.** Which call creates an AppHost under test in Aspire's testing docs?
A) DistributedApplicationTestingBuilder.CreateAsync<Projects.X>()
B) AspireTest.Run()
C) DistributedApplication.CreateBuilder(args)
D) new WebApplicationFactory<AppHost>()

<details><summary>Answer</summary>

**A.** 📚 Aspire, Write your first test (https://aspire.dev/testing/write-your-first-test/).
</details>

**B8.** Why do Aspire's testing docs warn against mocking DI services of the apps under test?
A) Aspire forbids Moq
B) The apps run in separate processes, so the test cannot replace their services
C) DI is disabled in tests
D) Mocks are slow

<details><summary>Answer</summary>

**B.** 📚 Aspire, Write your first test (https://aspire.dev/testing/write-your-first-test/).
</details>

**B9.** What are the defaults of `AddStandardResilienceHandler` for total timeout, retries and attempt timeout?
A) 5 s, 5 retries, 1 s
B) 30 s total, 3 retries (exponential, jitter), 10 s per attempt
C) 100 s, none, 100 s
D) 10 s, 1 retry, 2 s

<details><summary>Answer</summary>

**B.** 📚 Microsoft Learn, Build resilient HTTP apps (https://learn.microsoft.com/en-us/dotnet/core/resilience/http-resilience).
</details>

**B10.** What are the circuit breaker defaults of the standard resilience handler?
A) Ratio 50 %, throughput 5, 10 s, 1 min
B) There is no circuit breaker
C) Ratio 100 %, throughput 1, 1 s, 1 s
D) Failure ratio 10 %, minimum throughput 100, sampling duration 30 s, break duration 5 s

<details><summary>Answer</summary>

**D.** 📚 Microsoft Learn, Build resilient HTTP apps (https://learn.microsoft.com/en-us/dotnet/core/resilience/http-resilience).
</details>

**B11.** What do Lewis and Fowler mean by 'smart endpoints and dumb pipes'?
A) The network should run business rules
B) Services own their domain logic; the messaging infrastructure only routes messages
C) Endpoints should be thin proxies
D) Pipes should transform the messages

<details><summary>Answer</summary>

**B.** 📚 Lewis & Fowler, Microservices (https://martinfowler.com/articles/microservices.html).
</details>

**B12.** What is the main argument of Fowler's 'Monolith First'?
A) Monoliths cannot be refactored
B) Almost all successful microservice systems started as a monolith that grew too big; boundaries are hard to get right up front and the microservice premium slows small teams — start with a monolith
C) Start with microservices so you never need to split
D) Never use microservices

<details><summary>Answer</summary>

**B.** 📚 Fowler, MonolithFirst (https://martinfowler.com/bliki/MonolithFirst.html).
</details>
