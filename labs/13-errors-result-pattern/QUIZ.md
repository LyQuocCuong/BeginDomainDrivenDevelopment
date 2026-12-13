# Lab 13 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** Which error is an **expected business error** and should return a `Result`?
A) The database cannot be reached
B) A customer pays a second time for an order already paid
C) A `NullReferenceException` in a handler
D) Out of memory

<details><summary>Answer</summary>

**B.** 📖 🔍 *Three kinds of error*.
</details>

**A2.** Why is a `void Ship()` that throws a problem for the caller?
A) It is slow
B) It does not compile
C) The signature does not say the method can refuse → the caller easily forgets to handle it → 500
D) It cannot be tested

<details><summary>Answer</summary>

**C.** 📖 🔍 *Three kinds of error*.
</details>

**A3.** What does an `Error` contain in ShopFlow?
A) A stable Code, a human-readable Message, a Type (Validation/NotFound/Conflict)
B) Only a message
C) A stack trace
D) An HTTP status code

<details><summary>Answer</summary>

**A.** 📖 🔍 *Result pattern*.
</details>

**A4.** When are two `Error`s equal?
A) Same message
B) Same code — the message may carry different details
C) Same instance
D) Never

<details><summary>Answer</summary>

**B.** Test `Errors_are_equal_when_their_codes_are_equal_whatever_the_details`. 📖 🔍.
</details>

**A5.** Why does `return OrderErrors.NotPaid;` compile in a method returning `Result`?
A) `Error` inherits from `Result`
B) Reflection
C) The compiler ignores it
D) `Result` has an implicit conversion from `Error` to a failure

<details><summary>Answer</summary>

**D.** 📖 🛠️ *Step 1*.
</details>

**A6.** What happens when you read `Value` on a failed `Result<T>`?
A) Returns `default`
B) Returns null
C) Throws `InvalidOperationException` — it is the caller's bug
D) Returns the Error

<details><summary>Answer</summary>

**C.** 📖 🔍 *Result pattern*; test `Reading_the_value_of_a_failure_is_a_programming_error`.
</details>

**A7.** How is malformed input (a quantity of 0) handled in Lab 13?
A) The VO still throws `DomainException`; Lab 15 will validate before entering the domain
B) It returns a Result
C) It is ignored
D) 500

<details><summary>Answer</summary>

**A.** 📖 🔍 the *Three kinds of error* table; test `Malformed_input_is_still_an_exception_from_the_value_objects`.
</details>

**A8.** How are infrastructure errors (the DB is down) handled?
A) Return a `Result` with code `db.down`
B) An exception, not caught unless you know how to handle it; the top level logs it and returns 500
C) Return 404
D) Retry forever inside the domain

<details><summary>Answer</summary>

**B.** 📖 🔍; 🧯.
</details>

**A9.** Which HTTP status does `ErrorType.Conflict` map to?
A) 400
B) 404
C) 409
D) 500

<details><summary>Answer</summary>

**C.** 📖 🔍 *`ErrorType` → HTTP*.
</details>

**A10.** Where does the error-to-HTTP mapping live?
A) In `Order`
B) In the repository
C) In `OrderErrors`
D) In one single place in the API layer (`ErrorHttpMapping`)

<details><summary>Answer</summary>

**D.** 📖 🔍; 🎤 question 5.
</details>

**A11.** When the handler hits the first error, what does **not** happen?
A) It returns the Error
B) The order is saved and the domain events are dispatched
C) Processing stops
D) The data stays unchanged

<details><summary>Answer</summary>

**B.** Test `A_refused_command_is_neither_saved_nor_announced`. 📖 🛠️ *Step 3*.
</details>

**A12.** In Break & Fix, why does a `throw` in `PriceOf` (which returns `Result<Money>`) still compile?
A) A throw expression fits any type → the compiler cannot save you
B) `DomainException` inherits from `Result`
C) There is a `#pragma`
D) It does not compile

<details><summary>Answer</summary>

**A.** 📖 💥 step 2.
</details>

**A13.** What is the consequence of the Break & Fix in the API?
A) 404
B) 409
C) No effect
D) 500, because `CheckoutCartHandler` does not catch the exception, and the log fills with exceptions for something that
happens every day

<details><summary>Answer</summary>

**D.** 📖 💥 step 3.
</details>

**A14.** What is the error code `order.not_awaiting_payment` to a client?
A) An internal detail that can change freely
B) A contract — changing the code is a breaking change
C) Only for logs
D) A translation

<details><summary>Answer</summary>

**B.** 📖 🎤 question 3; 🧯.
</details>

**A15.** Which convention test ensures that commands which can be refused return a Result?
A) `Every_error_code_is_unique`
B) `Domain_does_not_depend_on_frameworks`
C) `Commands_that_can_be_refused_return_a_result_instead_of_throwing` (no `void` command methods on `Order`/`Cart`)
D) `A_success_has_no_error`

<details><summary>Answer</summary>

**C.** 📖 🔭.
</details>

**A16.** What does `OrderBuilder` do when the domain refuses a step?
A) Throws — in test setup, a refusal is a bug in the test
B) Skips it
C) Returns a `Result`
D) Retries

<details><summary>Answer</summary>

**A.** 📖 🔭.
</details>

**A17.** How do you propagate an error from `PriceOf` up to `Cart.Checkout`?
A) `try { … } catch { }`
B) `var price = prices.PriceOf(sku); if (price.IsFailure) return price.Error;`
C) `price.Value!`
D) `throw price.Error;`

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 2*.
</details>

**A18.** What is the main drawback of the Result pattern in C#?
A) It cannot be tested
B) It is slower than exceptions
C) It does not work with async
D) Longer code (`if (IsFailure) return …` everywhere), and the return value can be ignored

<details><summary>Answer</summary>

**D.** 📖 🎤 question 2.
</details>

## Part B — From the 📚 links

**B1.** What does Khorikov compare overusing exceptions to?
A) Global variables
B) `goto` statements
C) Singletons
D) Infinite loops

<details><summary>Answer</summary>

**B.** 📖 [Error handling: Exception or Result?](https://enterprisecraftsmanship.com/posts/error-handling-exception-or-result/).
</details>

**B2.** According to Khorikov, how should **expected** errors be represented?
A) An explicit `Result`
B) Exceptions
C) Logs
D) Integer return codes

<details><summary>Answer</summary>

**A.** 📖 [Error handling: Exception or Result?](https://enterprisecraftsmanship.com/posts/error-handling-exception-or-result/).
</details>

**B3.** What does Khorikov advise about catching exceptions?
A) Catch every exception at every layer
B) Catch `Exception` and return 400
C) Do not catch exceptions you do not know how to handle
D) Never throw

<details><summary>Answer</summary>

**C.** 📖 [Error handling: Exception or Result?](https://enterprisecraftsmanship.com/posts/error-handling-exception-or-result/).
</details>

**B4.** According to Khorikov, should you deliberately return 500 for an error you anticipated?
A) Yes, always
B) Yes, if the error is severe
C) Only in development
D) Never — 500 is for unexpected errors, returned by the top-level handler

<details><summary>Answer</summary>

**D.** 📖 [Error handling: Exception or Result?](https://enterprisecraftsmanship.com/posts/error-handling-exception-or-result/).
</details>

**B5.** According to Khorikov, where should expected errors be caught (and turned into a Result)?
A) At the lowest possible level
B) In the UI
C) In global middleware
D) Not at all

<details><summary>Answer</summary>

**A.** 📖 [Error handling: Exception or Result?](https://enterprisecraftsmanship.com/posts/error-handling-exception-or-result/).
</details>

**B6.** According to *Always-Valid Domain Model*, how are invariant violations and invalid input handled differently?
A) Both throw
B) Both return a Result
C) An invariant violation → exception; invalid input → Result
D) Both are ignored

<details><summary>Answer</summary>

**C.** The difference is the point of view: the same rule is validation at the boundary and an invariant inside the
domain. 📖 [Always-Valid Domain Model](https://enterprisecraftsmanship.com/posts/always-valid-domain-model/).
</details>

**B7.** Which sentence sums up the principle of *Always-Valid Domain Model*?
A) Domain classes may be temporarily invalid
B) Domain classes must always guard themselves so they never enter an invalid state
C) Validation belongs only in the UI
D) Call `IsValid()` before saving

<details><summary>Answer</summary>

**B.** 📖 [Always-Valid Domain Model](https://enterprisecraftsmanship.com/posts/always-valid-domain-model/).
</details>

**B8.** According to *Always-Valid Domain Model*, how do "data validation" and "business validation" differ?
A) There is no real difference between them
B) Data validation in the DB, business validation in the UI
C) Business validation is not needed
D) Data validation uses exceptions, business validation uses Results

<details><summary>Answer</summary>

**A.** 📖 [Always-Valid Domain Model](https://enterprisecraftsmanship.com/posts/always-valid-domain-model/).
</details>

**B9.** In *Validation and DDD*, why is an `IsValid()` method on the entity considered unacceptable?
A) It is slow
B) It does not work with EF
C) The entity is allowed to be in an invalid state — invariants are only loosely kept
D) It cannot be tested

<details><summary>Answer</summary>

**C.** 📖 [Validation and DDD](https://enterprisecraftsmanship.com/posts/validation-and-ddd/).
</details>

**B10.** Which .NET API does the **TryExecute** approach in *Validation and DDD* resemble?
A) `int.TryParse` — returns success/failure with a list of errors instead of throwing
B) `Task.Run`
C) `Console.WriteLine`
D) `Dictionary.Add`

<details><summary>Answer</summary>

**A.** 📖 [Validation and DDD](https://enterprisecraftsmanship.com/posts/validation-and-ddd/).
</details>

**B11.** Which principle is the **Execute/CanExecute** approach (for example `CanDeliver` + `Deliver`) based on?
A) DRY
B) Command-Query Separation: a query asks whether it is allowed, the command throws if called wrongly
C) Open/Closed
D) YAGNI

<details><summary>Answer</summary>

**B.** It suits task-based UIs. 📖 [Validation and DDD](https://enterprisecraftsmanship.com/posts/validation-and-ddd/).
</details>

**B12.** According to *Validation and DDD*, the choice between validation approaches is really a trade-off between what?
A) Speed and memory
B) Security and convenience
C) Tests and production
D) Purity and ease of implementation

<details><summary>Answer</summary>

**D.** 📖 [Validation and DDD](https://enterprisecraftsmanship.com/posts/validation-and-ddd/).
</details>
