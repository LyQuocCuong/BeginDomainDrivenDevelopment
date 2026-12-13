# Lab 06 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** Which characteristic is **not** one of a Value Object?
A) Immutable
B) Compared by value
C) Has an identity throughout its lifecycle
D) Validates itself on creation

<details><summary>Answer</summary>

**C.** Identity is a characteristic of an Entity (Lab 07). 📖 🔍 *What is a Value Object*.
</details>

**A2.** Which bug did "primitive obsession" cause in the ticket?
A) A USD price was added to a VND order and nothing stopped it
B) The API was slow
C) The build failed
D) A database connection error

<details><summary>Answer</summary>

**A.** A `decimal` knows nothing about currency. 📖 🎫; 🔍 *Primitive obsession*.
</details>

**A3.** Why is `Money.Amount` get-only instead of `init`?
A) `init` is slower
B) `init` allows `money with { Amount = -5 }`, creating negative money without going through the constructor
C) EF Core does not support `init`
D) Records do not allow `init`

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 1*; 💥 step 2.
</details>

**A4.** What is the value of `Money.Vnd(10_000.6m)`?
A) `10,000.6 VND`
B) `10,000 VND`
C) Throws `DomainException`
D) `10,001 VND`

<details><summary>Answer</summary>

**D.** VND has 0 minor digits, rounded `AwayFromZero` on creation. 📖 🔭; test `Dong_has_no_minor_unit...`.
</details>

**A5.** What does `Math.Round(2.5m)` (without a `MidpointRounding`) return?
A) 3
B) 2.5
C) 2
D) Throws an exception

<details><summary>Answer</summary>

**C.** The default is banker's rounding (`ToEven`). 📖 🛠️ *Step 1* note; 🧯.
</details>

**A6.** What happens with `Money.Vnd(1m) + new Money(1m, Currency.Usd)`?
A) Throws `DomainException` — different currencies cannot be added
B) `2 VND`
C) `2 USD`
D) Converts automatically using an exchange rate

<details><summary>Answer</summary>

**A.** `EnsureSameCurrency`. 📖 🛠️ *Step 1*; test `Money_in_different_currencies_cannot_be_added`.
</details>

**A7.** What is an "aliasing" bug?
A) Two classes with the same name
B) Several places share one mutable object; changing it in one place changes it everywhere else
C) Giving a namespace an alias
D) Two variables with the same value but different references

<details><summary>Answer</summary>

**B.** The main reason a VO must be immutable. 📖 🔍 *Why immutability*.
</details>

**A8.** Why does `Address` use the `ValueObject` base class instead of a `record`?
A) Records do not support strings
B) Address has many properties
C) A base class is faster
D) To choose its own equality components: ignore `Note`, compare case-insensitively

<details><summary>Answer</summary>

**D.** 📖 🔍 the *record or base class* table; 🛠️ *Step 3*.
</details>

**A9.** Why is `Quantity` a record **class** and not a `readonly record struct`?
A) A struct's `default(Quantity)` has `Value = 0` without running the constructor → it skips validation
B) Structs have no equality
C) Structs cannot be used in a List
D) Structs cannot implement interfaces

<details><summary>Answer</summary>

**A.** 📖 🔍 the closing note; test `A_value_object_is_a_class_so_default_cannot_skip_validation`.
</details>

**A10.** How does a record containing a `List<string>` compare that list?
A) Element by element
B) It does not compare the list
C) By the list's reference
D) Compile error

<details><summary>Answer</summary>

**C.** A common trap. 📖 🔍 the *record or base class* table; 🧯.
</details>

**A11.** Which concept does `Address.WithStreet(...)` illustrate?
A) A side-effect-free function: it returns a new object and does not change the old one
B) Lazy loading
C) Factory Method
D) Builder

<details><summary>Answer</summary>

**A.** 📖 🔍 the characteristics table; test `Changing_the_street_returns_a_new_address...`.
</details>

**A12.** A customer adds `ip16-128` then `IP16-128`. After Lab 06, how many lines does the order have?
A) 2 lines
B) 1 line, with the quantities added up
C) A duplicate-SKU error
D) 0 lines

<details><summary>Answer</summary>

**B.** `Sku` normalises to upper case, so the two values are equal. 📖 🛠️ *Step 4*.
</details>

**A13.** In Lab 06, `PlaceOrderCommand` still uses `string`/`int`/`decimal`. Why?
A) The refactoring was forgotten
B) The Application may not know the Domain
C) JSON has no types
D) A command is the shape of the outside world; the handler converts to VOs at the boundary

<details><summary>Answer</summary>

**D.** 📖 🛠️ *Step 5*.
</details>

**A14.** Which test catches the Break & Fix (adding a `set` to `Money.Amount`)?
A) `Domain_does_not_depend_on_frameworks`
B) `Money_cannot_be_negative`
C) `A_value_object_has_no_setters(Money)`
D) No test

<details><summary>Answer</summary>

**C.** A convention test scanning every type in `SharedKernel`. 📖 💥.
</details>

**A15.** Why should `Money` not be created from a `double`?
A) `double` has binary rounding errors (0.1 + 0.2 ≠ 0.3)
B) `double` cannot be multiplied
C) `double` cannot be negative
D) C# does not allow it

<details><summary>Answer</summary>

**A.** 📖 🧯.
</details>

**A16.** Once you have always-valid VOs, should the Application validate the e-mail again "to be safe"?
A) Yes, the more validation the better
B) Yes, because the VO might be wrong
C) Only in production
D) No: the VO already guarantees validity; the Application only converts primitives → VOs

<details><summary>Answer</summary>

**D.** 📖 🧯 "Validating again in the Application".
</details>

**A17.** What are `ReferenceEquals(new Sku("a-1"), new Sku("A-1"))` and `new Sku("a-1") == new Sku("A-1")`, respectively?
A) true, true
B) false, false
C) false, true
D) true, false

<details><summary>Answer</summary>

**C.** Two objects, one value. 📖 🔭.
</details>

**A18.** `Address` in an order is a VO. In which context could it be an Entity?
A) Never
B) A postal-office address management system that must track each address over time
C) When the address is long
D) When it is saved to the database

<details><summary>Answer</summary>

**B.** VO or Entity depends on the Bounded Context. 📖 🎤 question 1.
</details>

## Part B — From the 📚 links

**B1.** Which example does Fowler use to illustrate an aliasing bug?
A) A shared `List`
B) A `Date` variable assigned to another variable, then `setDate` is called
C) A `String`
D) An `int`

<details><summary>Answer</summary>

**B.** The retirement date is assigned to the party date and then changed → both change. Conclusion: VOs should be
immutable. 📖 [Value Object — Fowler](https://martinfowler.com/bliki/ValueObject.html).
</details>

**B2.** According to Fowler, which are typical examples of value objects?
A) Customer, Order
B) Repository, Service
C) Point, Money, Range
D) Database, Controller

<details><summary>Answer</summary>

**C.** He also suggests replacing a `string` (for example a phone number) with a VO. 📖 [Value Object — Fowler](https://martinfowler.com/bliki/ValueObject.html).
</details>

**B3.** According to Fowler, what is an object compared by identity called?
A) Reference object
B) Data object
C) Transfer object
D) Static object

<details><summary>Answer</summary>

**A.** An Entity is a common kind of reference object. 📖 [Value Object — Fowler](https://martinfowler.com/bliki/ValueObject.html).
</details>

**B4.** Which method is Khorikov's improved Value Object base class built on?
A) `EqualsCore` and `GetHashCodeCore`
B) `Validate()`
C) `Clone()`
D) `GetEqualityComponents()`

<details><summary>Answer</summary>

**D.** The first version used `EqualsCore`/`GetHashCodeCore`; the improved one only lists the components. 📖 [Value Object: a better implementation](https://enterprisecraftsmanship.com/posts/value-object-better-implementation/).
</details>

**B5.** Why does Khorikov reject comparing VOs automatically with reflection?
A) Reflection is forbidden in .NET
B) It does not handle collections well and cannot exclude a field (for example `Comment`)
C) Reflection cannot read private fields
D) Reflection does not run on Linux

<details><summary>Answer</summary>

**B.** 📖 [Value Object: a better implementation](https://enterprisecraftsmanship.com/posts/value-object-better-implementation/).
</details>

**B6.** In Khorikov's `Money` example, why does `new Money("usd", 2.2222m)` equal `new Money("USD", 2.22m)`?
A) The equality components are `Currency.ToUpper()` and `Math.Round(Amount, 2)`
B) It compares `ToString()`
C) Money is a struct
D) It compares references

<details><summary>Answer</summary>

**A.** 📖 [Value Object: a better implementation](https://enterprisecraftsmanship.com/posts/value-object-better-implementation/).
</details>

**B7.** According to Microsoft, what are the two main characteristics of a value object?
A) It has an Id and is mutable
B) It is stored in its own table with a foreign key
C) No identity, and immutable
D) Async and thread-safe

<details><summary>Answer</summary>

**C.** Immutability also lets instances be reused. 📖 [Implement value objects](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/implement-value-objects) — *Important characteristics*.
</details>

**B8.** According to Microsoft, how does EF Core persist the `Address` value object of an `Order`?
A) A separate `DbSet<Address>`
B) As an owned entity type: `OwnsOne(o => o.Address)`, with default columns such as `Address_Street`
C) JSON in a single `string` column is mandatory
D) It cannot be persisted

<details><summary>Answer</summary>

**B.** Owned types are not discovered by convention; they must be declared. 📖 [Implement value objects](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/implement-value-objects) — *Persist value objects as owned entity types*.
</details>

**B9.** In Microsoft's example (without overloading `==`), what does `one == two` return for two `Address` objects with the
same values?
A) `true`
B) Throws an exception
C) Does not compile
D) `false`, while `Equals` returns `true`

<details><summary>Answer</summary>

**D.** That is why ShopFlow's base class overloads both `==` and `!=`. 📖 [Implement value objects](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/implement-value-objects) — *Value object comparison semantics*.
</details>

**B10.** According to *Evans Classification*, what are the three kinds of domain object?
A) Entity, Value Object, Service
B) Model, View, Controller
C) Aggregate, Repository, Factory
D) Command, Query, Event

<details><summary>Answer</summary>

**A.** 📖 [Evans Classification — Fowler](https://martinfowler.com/bliki/EvansClassification.html).
</details>

**B11.** According to Fowler (*Evans Classification*), what is one clear difference between values and entities?
A) Values are always larger than entities
B) Values are stored in a cache
C) Values override equality (and hash), entities usually do not
D) Entities have no methods

<details><summary>Answer</summary>

**C.** 📖 [Evans Classification — Fowler](https://martinfowler.com/bliki/EvansClassification.html).
</details>

**B12.** According to the C# documentation on `record`, what kind of immutability does a record have?
A) Deep immutability — everything inside is unchangeable
B) Shallow immutability — the contents of an inner array can still be changed
C) None
D) Only in Release builds

<details><summary>Answer</summary>

**B.** The docs also say records are not suited to be EF Core entity types. 📖 [Records — C# reference](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/record) — *Immutability*.
</details>
