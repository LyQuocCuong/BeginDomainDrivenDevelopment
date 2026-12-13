# Lab 20 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** Which ShopFlow layer has the most tests?
A) API + PostgreSQL
B) Infrastructure
C) Domain (181 tests, running in milliseconds)
D) Architecture

<details><summary>Answer</summary>

**C.** 📖 🔍 *Test pyramid*.
</details>

**A2.** Where should the rule "a refund cannot exceed what was paid" be tested?
A) In the Domain (the lowest possible level). The API only needs to check that the error comes out as a 409
B) Only in the API tests
C) At every level, repeated
D) It needs no test

<details><summary>Answer</summary>

**A.** 📖 🔍.
</details>

**A3.** What do the Application tests replace the database with?
A) The EF Core in-memory provider
B) SQLite
C) A mocked `DbSet`
D) Hand-written fakes at the **port** (in-memory repositories/read models)

<details><summary>Answer</summary>

**D.** 📖 🔍 *Why "green tests, red production"*.
</details>

**A4.** Why does the EF in-memory provider let "could not be translated" errors slip through?
A) It runs queries LINQ-to-Objects style, without translating them to SQL
B) It is slow
C) It requires Docker
D) It does not support async

<details><summary>Answer</summary>

**A.** 📖 🔍.
</details>

**A5.** What stops someone from adding the EF InMemory provider to a project?
A) Code review
B) The architecture test `No_project_uses_the_EF_Core_in_memory_provider`
C) A licence
D) Nothing

<details><summary>Answer</summary>

**B.**
</details>

**A6.** What is the Object Mother in the lab?
A) `OrderBuilder`
B) `PostgresApi`
C) `CustomerMother`: a few named sample customers (Linh, An) and `Unique()` for the real DB
D) `ResultAssertions`

<details><summary>Answer</summary>

**C.** 📖 🔍 *Test Data Builder vs Object Mother*.
</details>

**A7.** Why does `OrderBuilder` call the real methods (`Place`, `ConfirmPayment`, `Refund`) instead of setting fields?
A) To be slower
B) So it can never build an order the domain would refuse
C) The fields are public
D) To use reflection

<details><summary>Answer</summary>

**B.** 📖 🔍.
</details>

**A8.** Why do the Infrastructure tests use `CustomerMother.Unique()`?
A) The DB is shared within the collection and Email has a unique index
B) For looks
C) Linh is a Gold customer
D) To run faster

<details><summary>Answer</summary>

**A.** 📖 🧯.
</details>

**A9.** What kind of project is `ShopFlow.TestKit`?
A) A test project containing tests
B) A shared class library (`IsTestProject=false`), referenced by the 4 test projects
C) A console project
D) Part of src

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 3*.
</details>

**A10.** In `start/`, why are 3 of the `PostgresApiTests` already green?
A) Postgres is already configured
B) They are skipped
C) The connection string is missing, so the API silently runs on the in-memory adapters
D) A cache

<details><summary>Answer</summary>

**C.** That is why `The_api_under_test_really_talks_to_PostgreSQL` is needed. 📖 🛠️ *Step 2*.
</details>

**A11.** A newly created Postgres container is an empty DB. How do the tables get there?
A) Program migrates automatically in every environment
B) Running a script by hand
C) EnsureCreated
D) `MigrateAsync()` in the fixture's `InitializeAsync`, using the same migrations as production

<details><summary>Answer</summary>

**D.** 📖 🛠️ *Step 2*.
</details>

**A12.** Which command runs the fast test loop without Docker?
A) `dotnet test -- --filter-not-trait "Category=Integration" --ignore-exit-code 8`
B) `dotnet test --fast`
C) `dotnet test --no-docker`
D) `dotnet build`

<details><summary>Answer</summary>

**A.** 📖 🛠️ *Step 4*.
</details>

**A13.** What does Microsoft.Testing.Platform's exit code 8 mean?
A) Tests failed
B) No tests ran (zero tests)
C) Docker error
D) Timeout

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 4*.
</details>

**A14.** How is the Infrastructure.Tests project marked as Integration?
A) A `[Trait]` on each method
B) The file name
C) `[assembly: Trait("Category", "Integration")]`
D) It is not marked

<details><summary>Answer</summary>

**C.**
</details>

**A15.** What does the Break & Fix (`o.CustomerId.Value == customer`) produce?
A) The fast loop is 271/271 green, the integration loop has 7 red tests
B) Every test is red
C) No test is red
D) A compile error

<details><summary>Answer</summary>

**A.** 📖 💥.
</details>

**A16.** What is the right fix for the Break & Fix?
A) Add `AsEnumerable()` before `Where`
B) Compare whole value objects: `o.CustomerId == new CustomerId(customer)`
C) Remove the filter
D) Switch to EF InMemory

<details><summary>Answer</summary>

**B.** `AsEnumerable()` would pull **every** order into memory. 📖 💥.
</details>

**A17.** How many tests does `PostgresApiTests` have, and why so few?
A) 100, to cover every rule
B) 0
C) 4 journeys. The top level only checks that the pieces fit together; the rules are already tested lower down
D) 1

<details><summary>Answer</summary>

**C.** 📖 🔍; 🛠️ *Step 3*.
</details>

**A18.** Should you mock aggregates in unit tests?
A) Yes, always
B) No. Aggregates are pure logic, so test them directly and only fake the I/O boundaries
C) Only mock Value Objects
D) Only when there is a DB

<details><summary>Answer</summary>

**B.** 📖 🎤 question 4.
</details>

## Part B — From the 📚 links

**B1.** According to *EF Core — Choosing a testing strategy*, how is using the in-memory provider as a database fake rated?
A) Recommended
B) Mandatory
C) "Highly discouraged"
D) Only for production

<details><summary>Answer</summary>

**C.** 📖 [Choosing a testing strategy](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy) — *In-memory as a database fake*.
</details>

**B2.** Same page: what does the in-memory provider not support?
A) Transactions and raw SQL
B) LINQ
C) async
D) Entities

<details><summary>Answer</summary>

**A.** 📖 [Choosing a testing strategy](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy).
</details>

**B3.** Same page: which example of a difference between SQL Server and SQLite is given?
A) Date types
B) SQL Server is case-insensitive by default, SQLite is case-sensitive
C) Speed
D) Size

<details><summary>Answer</summary>

**B.** 📖 [Choosing a testing strategy](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy) — *SQLite as a database fake*.
</details>

**B4.** Same page: when the repository pattern is used as a test double, what should the repository return?
A) `IQueryable`
B) `DbSet`
C) `IEnumerable`, exposing no method that returns `IQueryable`
D) A SQL string

<details><summary>Answer</summary>

**C.** 📖 [Choosing a testing strategy](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy) — *Repository pattern*.
</details>

**B5.** According to *Integration tests in ASP.NET Core*, if a behaviour can be tested with either a unit test or an
integration test, which should you choose?
A) The integration test
B) Write both
C) Do not test it
D) The unit test

<details><summary>Answer</summary>

**D.** 📖 [Integration tests](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests).
</details>

**B6.** Same page: if no environment is set, which environment does the SUT run in?
A) Production
B) Development
C) Testing
D) Staging

<details><summary>Answer</summary>

**B.** That is why ShopFlow sets `UseEnvironment("Testing")`, so the local connection string is not used. 📖 [Integration tests](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests) — *SUT environment*.
</details>

**B7.** Same page: what does the `Microsoft.AspNetCore.Mvc.Testing` package do?
A) Copies the `.deps` files, sets the content root to the SUT project, and provides `WebApplicationFactory`
B) Runs Docker
C) Creates the database
D) Generates mocks

<details><summary>Answer</summary>

**A.** 📖 [Integration tests](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests).
</details>

**B8.** According to *The Practical Test Pyramid*, what are the two things to remember?
A) Only write UI tests; the more the better
B) Write tests at different granularities; the higher the level, the fewer tests
C) Write no unit tests; use mocks
D) Run tests in production; do not use CI

<details><summary>Answer</summary>

**B.** 📖 [Practical Test Pyramid](https://martinfowler.com/articles/practical-test-pyramid.html) — *The Test Pyramid*.
</details>

**B9.** Same article: what is the anti-pattern with many UI/end-to-end tests and few unit tests called?
A) Test diamond
B) Test hourglass
C) Test ice-cream cone
D) Test pyramid

<details><summary>Answer</summary>

**C.** 📖 [Practical Test Pyramid](https://martinfowler.com/articles/practical-test-pyramid.html).
</details>

**B10.** Same article: which code should get integration tests?
A) Every place that serialises or deserialises data
B) Only getters
C) Only the UI
D) None

<details><summary>Answer</summary>

**A.** 📖 [Practical Test Pyramid](https://martinfowler.com/articles/practical-test-pyramid.html) — *Integration Tests*.
</details>

**B11.** According to Fowler (*Object Mother*), what is the main weakness of an Object Mother?
A) It is slow
B) It cannot be shared
C) It cannot build complex objects
D) Many tests depend on the mother's exact data, so changing the standard data is very hard

<details><summary>Answer</summary>

**D.** 📖 [Object Mother](https://martinfowler.com/bliki/ObjectMother.html).
</details>

**B12.** According to the *Testcontainers for .NET* page, what are the library's system requirements?
A) A pre-installed SQL Server
B) A container runtime compatible with the Docker API
C) Kubernetes
D) Windows Server

<details><summary>Answer</summary>

**B.** 📖 [Testcontainers for .NET](https://dotnet.testcontainers.org/) — *System requirements*.
</details>
