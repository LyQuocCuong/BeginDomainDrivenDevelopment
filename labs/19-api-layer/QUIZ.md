# Lab 19 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** What may an endpoint in ShopFlow do?
A) Load an aggregate and change it
B) Translate HTTP ⇄ use case: build the command/query, call the dispatcher, translate Result → HTTP
C) Check business rules
D) Open a DbContext

<details><summary>Answer</summary>

**B.** 📖 🔍 *Presentation layer*.
</details>

**A2.** Which test ensures endpoints never touch aggregates/repositories/EF?
A) `Endpoints_never_touch_aggregates_repositories_or_EF`
B) `Query_handlers_never_use_repositories`
C) `Domain_does_not_depend_on_frameworks`
D) `An_order_is_exposed_as_its_DTO_and_nothing_else`

<details><summary>Answer</summary>

**A.** 📖 🔍.
</details>

**A3.** Why is the request contract (`PlaceOrderRequest`) separate from `PlaceOrderCommand`?
A) To have more files
B) ASP.NET requires it
C) The API is a public contract: changing the command does not break clients, and clients cannot set what the server
decides
D) Commands cannot be serialised

<details><summary>Answer</summary>

**C.** 📖 🔍 table.
</details>

**A4.** What does returning `Order` straight as JSON expose (as measured in the lab)?
A) Nothing
B) Only an extra `id`
C) A 500 error
D) `domainEvents`, `status` as a number, value objects as `{"value": …}`, computed properties

<details><summary>Answer</summary>

**D.** 📖 🔍; 💥.
</details>

**A5.** What is the media type of Problem Details?
A) `application/problem+json`
B) `application/json+error`
C) `text/problem`
D) `application/error`

<details><summary>Answer</summary>

**A.** 📖 🔍.
</details>

**A6.** Which member should a ShopFlow client `switch` on to handle errors?
A) `title`
B) `detail`
C) The `code` extension (stable, for example `order.not_refundable`)
D) `traceId`

<details><summary>Answer</summary>

**C.** 📖 🔍 the members table.
</details>

**A7.** Which member does a validation error add?
A) `stack`
B) `errors` — per-field errors (`Lines[0].Quantity`)
C) `sql`
D) `fields`

<details><summary>Answer</summary>

**B.** Test `Invalid_input_is_a_400_validation_problem_with_every_field_error`.
</details>

**A8.** Three sources of errors and where they are handled — which pair is **wrong**?
A) Result → `ToProblem()`
B) Exception → `IExceptionHandler`
C) 404 unknown route → `UseStatusCodePages`
D) Business error → throw an exception and let `IExceptionHandler` guess

<details><summary>Answer</summary>

**D.** Business errors are Results (Lab 13). 📖 🔍 *Three sources of errors*.
</details>

**A9.** What does the 500 response from `UnexpectedExceptionHandler` contain?
A) The message and stack trace
B) The connection string, for debugging
C) The exception's name
D) A generic title, `code = internal`, a `traceId` — no internal details

<details><summary>Answer</summary>

**D.** Test `A_crash_is_a_500_problem_that_leaks_nothing`.
</details>

**A10.** What is the `traceId` for?
A) The customer gives it to support to find the right log line on the server
B) Pagination
C) Concurrency
D) Authentication

<details><summary>Answer</summary>

**A.** 📖 🛠️ *Step 3*.
</details>

**A11.** What does broken JSON (`{ "customerId": `) return?
A) 500
B) A 400 problem
C) 200
D) 404

<details><summary>Answer</summary>

**B.** Test `Malformed_json_is_a_400_problem`; the handler receives a `BadHttpRequestException`.
</details>

**A12.** How is the `Location` header of a 201 generated?
A) A hand-written string
B) There is none
C) `CreatedAtRoute` with the route name `GetOrder`
D) From the request

<details><summary>Answer</summary>

**C.** 📖 🛠️ *Step 1*.
</details>

**A13.** Which versioning approach does the lab use?
A) A header
B) A URL segment: `MapGroup("/api/v1")`
C) A query string
D) No versioning

<details><summary>Answer</summary>

**B.** 📖 🔍 *Versioning*.
</details>

**A14.** When do you need to move to `/api/v2`?
A) On every deployment
B) When adding a new field
C) When fixing a bug
D) When there is a breaking change (renaming a field or changing its type)

<details><summary>Answer</summary>

**D.** 📖 🔍.
</details>

**A15.** Which adapters do the API tests run with, and why?
A) In-memory — the `Testing` environment has no connection string
B) A local PostgreSQL
C) SQLite
D) The EF InMemory provider

<details><summary>Answer</summary>

**A.** 📖 🛠️ *Step 4*. Lab 20 moves them to PostgreSQL.
</details>

**A16.** How do you replace a service for one API test only?
A) Edit `Program.cs`
B) A global variable
C) `factory.WithWebHostBuilder(b => b.ConfigureServices(…))`
D) It cannot be done

<details><summary>Answer</summary>

**C.** 📖 🛠️ *Step 4*.
</details>

**A17.** How is a `ConcurrencyConflictException` escaping from a query returned?
A) 500
B) A 409 problem `concurrency.conflict`
C) 400
D) It is swallowed

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 3*.
</details>

**A18.** How many tests does the Break & Fix (returning the aggregate) turn red?
A) 0
B) 1
C) 4 — contract, 404 problem, architecture, crash
D) All of them

<details><summary>Answer</summary>

**C.** 📖 💥.
</details>

## Part B — From the 📚 links

**B1.** According to *Handle errors in ASP.NET Core*, when is the Developer Exception Page enabled by default?
A) Always
B) When the app runs in the Development environment and was created with `WebApplication.CreateBuilder`
C) Only in Production
D) When `UseStatusCodePages` is present

<details><summary>Answer</summary>

**B.** 📖 [Handle errors](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling) — *Developer exception page*.
</details>

**B2.** Same page: which method does `IExceptionHandler` have, and with which lifetime?
A) `HandleAsync`, scoped
B) `OnException`, transient
C) `TryHandleAsync(HttpContext, Exception, CancellationToken)`, singleton
D) `Catch`, singleton

<details><summary>Answer</summary>

**C.** 📖 [Handle errors](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling) — *IExceptionHandler*.
</details>

**B3.** Same page: what does `TryHandleAsync` returning `true` mean?
A) The remaining handlers are skipped, and this handler must write the whole response itself
B) The exception is rethrown
C) It passes to the next handler
D) It enables the Developer page

<details><summary>Answer</summary>

**A.** 📖 [Handle errors](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling).
</details>

**B4.** Same page: what happens if you register an `IExceptionHandler` without calling `app.UseExceptionHandler()`?
A) It still runs
B) The handler does nothing
C) A compile error
D) It only runs in Development

<details><summary>Answer</summary>

**B.** 📖 [Handle errors](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling).
</details>

**B5.** Same page: calling `app.UseExceptionHandler()` with no arguments fails at startup unless…
A) There is a Developer page
B) There is `UseStatusCodePages`
C) It runs in Production
D) A path/handler is set, or `AddProblemDetails` has been called

<details><summary>Answer</summary>

**D.** 📖 [Handle errors](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling).
</details>

**B6.** Same page: does `UseStatusCodePages` catch exceptions?
A) No — it only handles status codes without a body
B) Yes
C) Only HTTP exceptions
D) Only in Development

<details><summary>Answer</summary>

**A.** 📖 [Handle errors](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling) — *UseStatusCodePages*.
</details>

**B7.** Which RFC does RFC 9457 obsolete?
A) RFC 2616
B) RFC 7231
C) RFC 7807
D) RFC 9110

<details><summary>Answer</summary>

**C.** 📖 [RFC 9457](https://datatracker.ietf.org/doc/html/rfc9457).
</details>

**B8.** According to RFC 9457, what value is assumed when `type` is missing?
A) `null`
B) `"about:blank"`
C) The request URL
D) `"error"`

<details><summary>Answer</summary>

**B.** 📖 [RFC 9457](https://datatracker.ietf.org/doc/html/rfc9457) — §3.1.1.
</details>

**B9.** According to RFC 9457, what should `title` be like?
A) Different on each occurrence
B) It contains the stack trace
C) Short, human-readable, unchanged from occurrence to occurrence (except for localisation)
D) Equal to `detail`

<details><summary>Answer</summary>

**C.** 📖 [RFC 9457](https://datatracker.ietf.org/doc/html/rfc9457) — §3.1.3.
</details>

**B10.** According to RFC 9457, what should `detail` focus on?
A) Helping the client correct the problem, not debugging information
B) The stack trace
C) The server name
D) The SQL statement

<details><summary>Answer</summary>

**A.** 📖 [RFC 9457](https://datatracker.ietf.org/doc/html/rfc9457) — §3.1.4; *Security Considerations*.
</details>

**B11.** According to RFC 9457, what must a client do with an extension member it does not recognise?
A) Report an error
B) Ignore it
C) Stop processing
D) Resend the request

<details><summary>Answer</summary>

**B.** That is why adding `code` and `errors` does not break standard clients. 📖 [RFC 9457](https://datatracker.ietf.org/doc/html/rfc9457) — §3.2.
</details>

**B12.** According to *Minimal API route handlers*, what are the properties of an endpoint name (`WithName`)?
A) Case-insensitive, may be duplicated
B) Only used for logging
C) Arbitrary, with no effect
D) Case-sensitive, must be globally unique, and is the OpenAPI operation ID

<details><summary>Answer</summary>

**D.** 📖 [Route handlers](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/route-handlers) — *Named endpoints and link generation*.
</details>
