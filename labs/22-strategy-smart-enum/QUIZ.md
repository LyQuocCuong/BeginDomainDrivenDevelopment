# Lab 22 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** Why is a `switch` on `enum CustomerTier` dangerous when Platinum is added?
A) It does not compile
B) The `_ =>` branch silently swallows the new value, so Platinum is treated as Regular without the compiler saying a word
C) It is slow
D) Enums cannot be stored

<details><summary>Answer</summary>

**B.** 📖 🔍.
</details>

**A2.** Which principle is violated when every new carrier means editing 4 `switch` statements?
A) Liskov
B) Interface Segregation
C) Open/Closed
D) DRY in tests

<details><summary>Answer</summary>

**C.** 📖 🔍.
</details>

**A3.** Why are membership tiers a smart enum, while carriers are a Strategy?
A) Chance
B) Smart enums are faster
C) Strategies cannot be stored
D) A tier is a closed set of values that carries data and is stored by name. A carrier is an algorithm that may grow,
needs DI registration, and must stay open to new kinds

<details><summary>Answer</summary>

**D.** 📖 🔍 the *Two tools* table.
</details>

**A4.** What does `MembershipTier.FromName("gold")` return?
A) A new object equal to Gold
B) The `MembershipTier.Gold` instance itself (each value has only one instance)
C) null
D) An exception because of the casing

<details><summary>Answer</summary>

**B.** Test `A_name_from_storage_or_a_request_becomes_the_same_value`.
</details>

**A5.** How does `Enumeration<TSelf>.All` find the values?
A) It reads the DB
B) Reflection over the `public static` fields of type `TSelf`, sorted by `Value`
C) A configuration file
D) They must be registered by hand

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 1*.
</details>

**A6.** Which smart-enum feature does `FastLaneShipping` use to give 50% off for Gold and above?
A) Rank comparison: `request.Tier >= MembershipTier.Gold`
B) A `switch`
C) The string `"Gold"`
D) An attribute

<details><summary>Answer</summary>

**A.** 📖 🛠️ *Step 4*.
</details>

**A7.** What happens when CityNow gets an order for the Remote zone?
A) It throws an exception
B) It charges 70,000 VND
C) It returns a failed `Result` `shipping.zone_not_served`, and the order stays in Draft
D) It switches to EcoPost automatically

<details><summary>Answer</summary>

**C.** Test `An_order_cannot_be_placed_with_a_carrier_that_does_not_serve_the_zone`.
</details>

**A8.** Why do the shipping-fee strategies live in the Domain?
A) The Domain holds everything
B) The price list agreed with the carrier is a pure business rule, with no I/O
C) DI cannot be used in Infrastructure
D) NetArchTest requires it

<details><summary>Answer</summary>

**B.** 📖 🔍 *Does a Strategy belong in the Domain or Infrastructure?*
</details>

**A9.** What should you do if the fee had to come from the carrier's quote API?
A) Call `HttpClient` in the Domain
B) Drop the Strategy
C) Move the whole PricingService up to the API
D) Declare a port (for example `ICarrierRates`) and implement it with an adapter in Infrastructure

<details><summary>Answer</summary>

**D.**
</details>

**A10.** Which layer does `ShippingCarriers` (the factory) live in, and why?
A) Domain, because it is a rule
B) Application, because it uses the DI container (`GetKeyedService`) to find a strategy by code
C) Api
D) Infrastructure

<details><summary>Answer</summary>

**B.** 📖 🔍 and 🛠️ *Step 5*.
</details>

**A11.** What happens when a customer sends `carrier = "pigeon"`?
A) 500
B) EcoPost is used
C) A 400 problem with `code` = `shipping.unknown_carrier` (from a `Result`, no exception)
D) 404

<details><summary>Answer</summary>

**C.** Test `An_unknown_carrier_is_a_400_problem`.
</details>

**A12.** Which test catches "a new strategy class was added but not registered in DI"?
A) `Every_shipping_strategy_of_the_domain_is_registered_under_its_code`
B) No test
C) An integration test
D) A NetArchTest architecture test

<details><summary>Answer</summary>

**A.** 📖 💥 scenario 2.
</details>

**A13.** Why does switching from an enum to a smart enum need **no** migration?
A) EF migrates by itself
B) The old column is already text holding the name, and `HasConversion(t => t.Name, s => FromName(s))` still stores that
same name
C) The tier is not stored
D) PostgreSQL understands it

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 6*.
</details>

**A14.** Why doesn't `MembershipTier tier = MembershipTier.Regular` compile as a default parameter value?
A) A default value must be a compile-time constant. Use `MembershipTier? tier = null`, then `?? Regular`
B) A missing `using`
C) The smart enum has no Regular
D) An xUnit bug

<details><summary>Answer</summary>

**A.** 📖 🧯.
</details>

**A15.** In the tests, why does `[InlineData]` pass `"Gold"` instead of `MembershipTier.Gold`?
A) It is shorter
B) Attributes only accept constants, so the name is passed and turned back with `FromName`
C) Gold is private
D) No reason

<details><summary>Answer</summary>

**B.**
</details>

**A16.** When does Break & Fix scenario 1 (a switch missing CityNow's `Days` branch) show up?
A) At compile time
B) Never
C) When building the Docker image
D) At runtime, when someone picks CityNow (`ArgumentOutOfRangeException`). The contract test catches it before
production

<details><summary>Answer</summary>

**D.** 📖 💥.
</details>

**A17.** If no carrier is chosen at checkout, how is shipping charged?
A) An error
B) `Delivery.Standard`: EcoPost within the city, as before Lab 22, so the old tests stay green
C) FastLane
D) Free

<details><summary>Answer</summary>

**B.**
</details>

**A18.** Why does the lab write its own `Enumeration` instead of using Ardalis.SmartEnum?
A) Ardalis does not support .NET 10
B) Ardalis is slow
C) It is only ~60 lines, adds no dependency to the Domain, and Ardalis.SmartEnum releases after 9.0.0 moved to a
commercial licence
D) Ardalis is deprecated

<details><summary>Answer</summary>

**C.** 📖 ⚖️.
</details>

## Part B — From the 📚 links

**B1.** According to *Refactoring.Guru — Strategy*, what is Strategy's intent?
A) Define a family of algorithms, put each one in its own class, and make their objects interchangeable
B) Create a single object
C) Notify about changes
D) Wrap extra behaviour

<details><summary>Answer</summary>

**A.** 📖 [Refactoring.Guru — Strategy](https://refactoring.guru/design-patterns/strategy).
</details>

**B2.** Same page: is the context responsible for choosing the algorithm?
A) Yes, always
B) No: the client creates a concrete strategy and passes it to the context
C) The strategy chooses itself
D) The framework chooses

<details><summary>Answer</summary>

**B.** 📖 [Refactoring.Guru — Strategy](https://refactoring.guru/design-patterns/strategy) — *Structure*.
</details>

**B3.** Same page: which drawback relates to modern languages?
A) Generics cannot be used
B) Strategy does not run on .NET
C) Many languages have anonymous functions (lambdas), so strategy classes and interfaces can be replaced by functions
D) It cannot be tested

<details><summary>Answer</summary>

**C.** 📖 [Refactoring.Guru — Strategy](https://refactoring.guru/design-patterns/strategy) — *Pros and Cons*.
</details>

**B4.** Same page: how does Strategy differ from Template Method?
A) They are the same
B) Template Method uses composition
C) Strategy can only be used once
D) Template Method relies on inheritance and is static at the class level. Strategy relies on composition and can be
switched per object at runtime

<details><summary>Answer</summary>

**D.** 📖 [Refactoring.Guru — Strategy](https://refactoring.guru/design-patterns/strategy) — *Relations*.
</details>

**B5.** Same page: when is Strategy "overcomplicating"?
A) When there are only a few algorithms and they rarely change
B) When there are many algorithms
C) When it must be switched at runtime
D) Never

<details><summary>Answer</summary>

**A.** 📖 [Refactoring.Guru — Strategy](https://refactoring.guru/design-patterns/strategy).
</details>

**B6.** According to *Microsoft Learn — Enumeration classes*, what is an enum?
A) A full class
B) A thin language wrapper around an integral type
C) A struct with behaviour
D) An interface

<details><summary>Answer</summary>

**B.** 📖 [Enumeration classes](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/enumeration-classes-over-enum-types).
</details>

**B7.** Same page: what is using enums for control flow called?
A) Best practice
B) Mandatory in DDD
C) A code smell, leading to fragile code with many control-flow statements
D) A performance optimisation

<details><summary>Answer</summary>

**C.** 📖 [Enumeration classes](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/enumeration-classes-over-enum-types).
</details>

**B8.** Same page: which members does the sample `Enumeration` base class have?
A) Only `Name`
B) `Name`, `Id`, `GetAll<T>()`, `Equals` (comparing type and `Id`), `CompareTo`
C) Only `Parse`
D) A `switch`

<details><summary>Answer</summary>

**B.** 📖 [Enumeration classes](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/enumeration-classes-over-enum-types).
</details>

**B9.** Same page: does Microsoft say enums must always be dropped?
A) Yes
B) Yes, because enums are deprecated
C) Only in microservices
D) No: it is not a critical topic, and enums are often fine when simplicity is what you need

<details><summary>Answer</summary>

**D.** 📖 [Enumeration classes](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/enumeration-classes-over-enum-types).
</details>

**B10.** According to the Ardalis.SmartEnum README, what does `FromName` do when the name is not found?
A) Throws `SmartEnumNotFoundException` (while `TryFromName` returns false)
B) Returns null
C) Returns the first value
D) Creates a new value

<details><summary>Answer</summary>

**A.** 📖 [Ardalis.SmartEnum](https://github.com/ardalis/SmartEnum).
</details>

**B11.** According to the Ardalis.SmartEnum README, what are two smart enums compared on for equality?
A) Name
B) Reference
C) Value
D) The hash of the Name

<details><summary>Answer</summary>

**C.** 📖 [Ardalis.SmartEnum](https://github.com/ardalis/SmartEnum).
</details>

**B12.** According to *Microsoft Learn — Keyed services*, must the key be a string?
A) Yes, it is mandatory
B) No: the key can be any object, as long as its type implements `Equals` correctly
C) Only enums
D) Only ints

<details><summary>Answer</summary>

**B.** 📖 [Dependency injection — Keyed services](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/overview).
</details>
