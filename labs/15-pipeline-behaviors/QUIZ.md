# Lab 15 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** Which pattern is a pipeline behavior, really?
A) Singleton
B) Decorator — it wraps the handler, works before/after, then calls `next`
C) Factory
D) Observer

<details><summary>Answer</summary>

**B.** 📖 🔍 *Cross-cutting concern → Decorator*.
</details>

**A2.** Where in the chain is the behavior registered **first**?
A) Outermost
B) Innermost
C) Random
D) It does not run

<details><summary>Answer</summary>

**A.** 📖 🔍; test `Behaviors_run_in_registration_order_outermost_first`.
</details>

**A3.** Why does `Pipeline.Run` walk the behaviors with `Reverse()`?
A) For speed
B) DI requires it
C) It wraps from the inside out: the last behavior wraps the handler first, so the first behavior becomes the outermost layer
D) To skip behaviors

<details><summary>Answer</summary>

**C.** 📖 🛠️ *Step 1*.
</details>

**A4.** Why is Logging placed **outside** Validation?
A) To log more slowly
B) It does not matter
C) So validation does not run
D) So a request rejected for being malformed is still logged

<details><summary>Answer</summary>

**D.** 📖 🔍; 🎤 question 3.
</details>

**A5.** Which one is **input validation** (not an invariant)?
A) Quantity in the request must be between 1 and 999
B) A paid order cannot be cancelled
C) A customer has at most 3 unpaid orders
D) The coupon has expired

<details><summary>Answer</summary>

**A.** It checks the request's shape and needs no state. 📖 🔍 the *Input validation ≠ invariant* table.
</details>

**A6.** What does ValidationBehavior return when the request is invalid and `TResult` is `Result<Guid>`?
A) An exception
B) A failed `Result` with code `validation.failed`, `ErrorType.Validation` and per-field `Details`
C) null
D) It calls the handler anyway

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 2*.
</details>

**A7.** What happens when a query returning `OrderDto?` receives an invalid request?
A) It returns null
B) It returns a Result
C) It throws `ValidationException` — the return type cannot express "invalid"
D) Validation is skipped

<details><summary>Answer</summary>

**C.** 📖 🔍 *Fail fast and the return type*.
</details>

**A8.** Why does the validator call `Sku.IsValid` instead of its own regex?
A) The format rule exists in one place only (the VO); the validator and the constructor share it
B) Regexes do not work in FluentValidation
C) It is faster
D) It is mandatory

<details><summary>Answer</summary>

**A.** 📖 🔍; 🎤 question 4.
</details>

**A9.** After Lab 15, does the `Quantity` constructor still throw?
A) No, it was removed
B) Only in tests
C) Only in the API
D) Yes — the last line of defence if some code bypasses the pipeline

<details><summary>Answer</summary>

**D.** 📖 🔍; 💥 step 4.
</details>

**A10.** A request has 4 field errors. How many errors does the client get?
A) 1 — the first one
B) 4 — all errors at once in `details`
C) 0
D) It depends on the order

<details><summary>Answer</summary>

**B.** Test `Every_field_error_is_reported_at_once`. 📖 🔭.
</details>

**A11.** A well-formed request refers to a customer who does not exist. Which error?
A) `validation.failed`
B) 500
C) `customer.not_found` — decided by the handler/domain, not the validator
D) No error

<details><summary>Answer</summary>

**C.** Test `Validation_checks_the_shape_of_the_request_not_business_rules_that_need_state`. 📖 🔍.
</details>

**A12.** At what level does LoggingBehavior log an expected business error (a failed `Result`)?
A) Critical
B) Error
C) It does not log it
D) Information — an expected error is not an incident

<details><summary>Answer</summary>

**D.** 📖 🛠️ *Step 4*.
</details>

**A13.** What does LoggingBehavior do with an exception?
A) Logs it at Error level, then `throw;` again
B) Swallows it and returns a default
C) Turns it into a `Result`
D) Ignores it

<details><summary>Answer</summary>

**A.** Test `A_crash_is_logged_as_an_error_and_rethrown`. 📖 🛠️ *Step 4*.
</details>

**A14.** In Break & Fix, what does removing ValidationBehavior lead to in the API?
A) 400 as before
B) `quantity: 0` → `DomainException` from the VO → 500
C) 404
D) No effect

<details><summary>Answer</summary>

**B.** 📖 💥.
</details>

**A15.** Which test ensures a new command does not forget its validator?
A) `Every_use_case_has_exactly_one_handler`
B) `Use_cases_never_return_domain_objects`
C) `Every_command_has_an_input_validator`
D) `Domain_does_not_depend_on_frameworks`

<details><summary>Answer</summary>

**C.** 📖 🛠️ *Step 3*.
</details>

**A16.** How are behaviors registered in DI?
A) As open generics: `AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>))`
B) One line per command
C) As concrete singletons
D) No registration needed

<details><summary>Answer</summary>

**A.** 📖 🛠️ *Step 5*.
</details>

**A17.** What must change to add a new cross-cutting concern (measuring an SLA)?
A) Every handler
B) The Domain
C) The controllers
D) One behavior class + one registration line

<details><summary>Answer</summary>

**D.** 📖 🔭.
</details>

**A18.** What does fail fast mean in this lab?
A) Crash immediately
B) An invalid request loads no aggregate and touches no DB — the error is returned before the handler
C) Skip logging
D) Retry immediately

<details><summary>Answer</summary>

**B.** 📖 🔍 *Fail fast*.
</details>

## Part B — From the 📚 links

**B1.** Which runtimes does FluentValidation 12 support?
A) .NET Framework 4.8
B) Only .NET 6
C) .NET 8 and later (including .NET 10)
D) Every version

<details><summary>Answer</summary>

**C.** Older runtimes use FluentValidation 11. 📖 [FluentValidation docs](https://docs.fluentvalidation.net/en/latest/).
</details>

**B2.** According to the FluentValidation docs (*Collections*), what does `RuleForEach` do?
A) Runs the rule for each element of the collection
B) Runs once for the whole collection
C) Sorts the collection
D) Only counts the elements

<details><summary>Answer</summary>

**A.** 📖 [Collections](https://docs.fluentvalidation.net/en/latest/collections.html).
</details>

**B3.** What is `ChildRules` (since 8.5) for?
A) DI registration
B) Writing rules for child elements in-line, without a separate validator class
C) Skipping child elements
D) Running asynchronously

<details><summary>Answer</summary>

**B.** The alternative: `SetValidator(new OrderValidator())`. 📖 [Collections](https://docs.fluentvalidation.net/en/latest/collections.html).
</details>

**B4.** Which placeholder shows the element's position in the message?
A) `{PropertyName}`
B) `{Index}`
C) `{Position}`
D) `{CollectionIndex}`

<details><summary>Answer</summary>

**D.** 📖 [Collections](https://docs.fluentvalidation.net/en/latest/collections.html).
</details>

**B5.** According to the FluentValidation docs (*ASP.NET Core*), why is auto-validation through the ASP.NET pipeline limited?
A) That pipeline is not asynchronous (async rules cause exceptions) and it is MVC-only, not usable with Minimal APIs
B) It is too fast
C) It does not support classes
D) It needs a licence

<details><summary>Answer</summary>

**A.** 📖 [ASP.NET Core](https://docs.fluentvalidation.net/en/latest/aspnet.html).
</details>

**B6.** What does FluentValidation's author advise about that auto-validation for new projects?
A) It is mandatory
B) Only with Blazor
C) No longer recommended for new projects; still available for legacy projects
D) It has been removed completely

<details><summary>Answer</summary>

**C.** 📖 [ASP.NET Core](https://docs.fluentvalidation.net/en/latest/aspnet.html).
</details>

**B7.** With which lifetime does `AddValidatorsFromAssembly...` register validators by default?
A) Singleton
B) Scoped
C) Transient
D) It does not register them

<details><summary>Answer</summary>

**B.** 📖 [Dependency Injection](https://docs.fluentvalidation.net/en/latest/di.html).
</details>

**B8.** According to FluentValidation's DI docs, which lifetime is "the simplest and safest"?
A) Singleton
B) Scoped
C) Static
D) Transient

<details><summary>Answer</summary>

**D.** Singleton is not recommended unless you are experienced. 📖 [Dependency Injection](https://docs.fluentvalidation.net/en/latest/di.html).
</details>

**B9.** What other name does Refactoring.Guru give Decorator?
A) Wrapper
B) Adapter
C) Facade
D) Builder

<details><summary>Answer</summary>

**A.** 📖 [Decorator](https://refactoring.guru/design-patterns/decorator).
</details>

**B10.** According to Refactoring.Guru, what characterises the wrapper in Decorator?
A) Its interface is completely different from the target's
B) It inherits from the target
C) It has the same set of methods as the target and delegates every request to it
D) It replaces the target entirely

<details><summary>Answer</summary>

**C.** 📖 [Decorator](https://refactoring.guru/design-patterns/decorator).
</details>

**B11.** Which drawback of Decorator does Refactoring.Guru list?
A) Behaviour cannot be extended
B) It is hard to implement a decorator whose behaviour does not depend on its position in the stack
C) Inheritance is mandatory
D) Behaviour cannot be added/removed at runtime

<details><summary>Answer</summary>

**B.** That is why ShopFlow tests the behavior order. 📖 [Decorator](https://refactoring.guru/design-patterns/decorator) — *Pros and Cons*.
</details>

**B12.** Which behaviors in eShop's pipeline does Microsoft's *application layer* article use as examples?
A) CacheBehavior and RetryBehavior
B) AuthBehavior and RateLimitBehavior
C) OutboxBehavior
D) LogBehavior and ValidatorBehavior

<details><summary>Answer</summary>

**D.** 📖 [Implement the application layer using the Web API](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-application-layer-implementation-web-api) — *Use the Mediator pattern*.
</details>
