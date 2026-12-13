# Lab 11 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** What is the main purpose of a Factory in DDD?
A) Create objects faster
B) Encapsulate complex creation logic, return an aggregate that is valid from the start, named after the UL
C) Replace the repository
D) Create database tables

<details><summary>Answer</summary>

**B.** 📖 🔍 *Creating an aggregate is business logic*.
</details>

**A2.** What was the security hole in ticket SF-1107?
A) Passwords stored as plain text
B) No HTTPS
C) The checkout API accepted prices sent by the client
D) SQL injection

<details><summary>Answer</summary>

**C.** 📖 🎫; 🎤 question 5.
</details>

**A3.** What kind of factory is `Cart.Checkout(...)`?
A) A factory method on one aggregate that creates another aggregate
B) Abstract Factory
C) Reconstitution
D) Singleton

<details><summary>Answer</summary>

**A.** 📖 🔍 the *Factory forms* table.
</details>

**A4.** Why doesn't `Cart.Checkout` empty the cart?
A) It was forgotten
B) Cart has no Clear method
C) Emptying the cart is slow
D) Emptying the cart changes a second aggregate in the same transaction; Lab 12 empties it on the `OrderPlaced` event

<details><summary>Answer</summary>

**D.** 📖 🔍 *Cart.Checkout*; test `Checking_out_does_not_empty_the_cart_in_the_same_transaction`.
</details>

**A5.** What happens when a cart with 21 products checks out?
A) Throws `DomainException` — the factory calls `Order.AddLine`, so the Order's 20-line invariant is still checked
B) An order with 21 lines is created
C) Two orders are created
D) The 21st product is skipped

<details><summary>Answer</summary>

**A.** 📖 🔍 *Cart.Checkout*; 🔭.
</details>

**A6.** How does `Customer.Reconstitute` differ from `Customer.Register`?
A) They are identical
B) `Reconstitute` generates a new Id
C) `Reconstitute` rebuilds an existing customer with its stored Id, without applying the rules for new ones
D) `Register` is for the database

<details><summary>Answer</summary>

**C.** 📖 🔍 *Creating vs reconstituting*.
</details>

**A7.** What happens when a product is no longer in the price list at checkout?
A) It gets a price of 0
B) `PriceList.PriceOf` throws a "no longer sold" `DomainException` and the checkout stops
C) The old price in the cart is used
D) The product is skipped

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 1*; test `A_product_that_is_no_longer_sold_stops_the_checkout`.
</details>

**A8.** Why does `CartItem` (Lab 09) have no price, with the price fetched at checkout?
A) So the price is correct at the moment of purchase and no stale or client-supplied price is trusted
B) To save memory
C) Money cannot be stored
D) EF Core requires it

<details><summary>Answer</summary>

**A.** Test `Checkout_prices_the_order_from_the_catalog_not_from_the_client`. 📖 🔭.
</details>

**A9.** How does `OrderBuilder` differ from setting fields through reflection?
A) It is faster
B) No difference
C) The builder goes through the real domain methods, so it cannot build an order the domain would refuse
D) The builder uses the database

<details><summary>Answer</summary>

**C.** 📖 🔍 *A builder for tests*; test `The_builder_cannot_build_what_the_domain_refuses`.
</details>

**A10.** Which aggregates does the test `An_aggregate_has_no_public_constructor` scan?
A) Only Order
B) Order, Cart, Customer
C) Every class in the Domain
D) Only value objects

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 2*.
</details>

**A11.** In Break & Fix, what do `public Order()` + `Status { get; set; }` allow you to create?
A) A valid order
B) Nothing
C) A Draft order
D) A "paid" order with no lines and no customer

<details><summary>Answer</summary>

**D.** 📖 💥 step 3.
</details>

**A12.** Why does `Cart.Checkout` take a `PriceList` instead of calling `ICatalogPrices` itself?
A) To keep the factory pure: the application fetches prices through the port (I/O at the edge) and passes them in
B) Interfaces cannot be used in the Domain
C) PriceList is faster
D) Cart has no constructor

<details><summary>Answer</summary>

**A.** 📖 🔍 *Cart.Checkout*.
</details>

**A13.** When should you extract a separate Factory class instead of a static factory method?
A) Always
B) Never
C) When creation needs several data sources and long logic that would bloat the aggregate
D) When using records

<details><summary>Answer</summary>

**C.** 📖 🔍 the *Factory forms* table; 🧯.
</details>

**A14.** Why shouldn't `Reconstitute` send a welcome e-mail?
A) E-mail is slow
B) That customer already exists — rebuilding from storage is not a "new registration" event
C) There is no SMTP
D) Reconstitute is private

<details><summary>Answer</summary>

**B.** 📖 🧯.
</details>

**A15.** What is `PlaceOrderCommand` (which takes a `UnitPrice`) still used for in the lab?
A) The back office creating orders by hand; the storefront uses `CheckoutCartCommand`
B) The storefront
C) The mobile app
D) Nothing any more

<details><summary>Answer</summary>

**A.** 📖 🛠️ *Step 4*.
</details>

**A16.** What error does a "12-parameter constructor" invite?
A) It does not compile
B) It is slow
C) It uses too much memory
D) Passing parameters of the same type in the wrong order (for example `discount` and `shipping`)

<details><summary>Answer</summary>

**D.** 📖 🎫.
</details>

**A17.** Does EF Core need a public constructor to rebuild a stored entity (reconstitution)?
A) No — EF Core can use a private constructor (Lab 16)
B) Yes, mandatory
C) Only with SQLite
D) Only with records

<details><summary>Answer</summary>

**A.** 📖 🔍 the *Factory forms* table; 🧯.
</details>

**A18.** `OrderBuilder.AnOrder().Paid().Build()` declares no lines. What is the result?
A) It throws because there are no lines
B) A Paid order with one valid default line
C) A Draft order
D) `null`

<details><summary>Answer</summary>

**B.** Sensible defaults. 📖 test `The_builder_only_states_what_matters_the_rest_has_sensible_defaults`.
</details>

## Part B — From the 📚 links

**B1.** What else is Factory Method called (refactoring.guru)?
A) Virtual Constructor
B) Static Builder
C) Object Pool
D) Service Locator

<details><summary>Answer</summary>

**A.** 📖 [Factory Method](https://refactoring.guru/design-patterns/factory-method).
</details>

**B2.** What is the "problem" example for Factory Method on refactoring.guru?
A) A banking app
B) A logistics app tightly coupled to `Truck`, which wants to add `Ship`
C) A video game
D) A chat app

<details><summary>Answer</summary>

**B.** 📖 [Factory Method](https://refactoring.guru/design-patterns/factory-method) — *Problem*.
</details>

**B3.** According to refactoring.guru, can a factory method return an existing object?
A) Never
B) It only returns null
C) Yes — for example from a cache or an object pool
D) Only with a Singleton

<details><summary>Answer</summary>

**C.** Creating products is not the creator's main responsibility. 📖 [Factory Method](https://refactoring.guru/design-patterns/factory-method) — *Structure*.
</details>

**B4.** Which drawback of Factory Method is listed?
A) It does not follow Open/Closed
B) It causes tight coupling
C) It cannot be tested
D) The code may become more complicated because many new subclasses are needed

<details><summary>Answer</summary>

**D.** Pros: avoids tight coupling, SRP, OCP. 📖 [Factory Method](https://refactoring.guru/design-patterns/factory-method) — *Pros and Cons*.
</details>

**B5.** According to refactoring.guru, Factory Method is a specialisation of which pattern?
A) Template Method
B) Observer
C) Strategy
D) Decorator

<details><summary>Answer</summary>

**A.** 📖 [Factory Method](https://refactoring.guru/design-patterns/factory-method) — *Relations with Other Patterns*.
</details>

**B6.** When does Factory Method fit (refactoring.guru)?
A) When there is only one object type forever
B) When you do not know beforehand the exact types to create, or you want to reuse objects instead of rebuilding them
C) When there is no inheritance
D) When using a database

<details><summary>Answer</summary>

**B.** 📖 [Factory Method](https://refactoring.guru/design-patterns/factory-method) — *Applicability*.
</details>

**B7.** What is Builder's intent?
A) Ensure there is only one instance
B) Copy objects
C) Construct complex objects step by step
D) Track changes

<details><summary>Answer</summary>

**C.** The same construction code can produce different representations. 📖 [Builder](https://refactoring.guru/design-patterns/builder) — *Intent*.
</details>

**B8.** Which constructor problem does Builder solve?
A) The telescoping constructor — a huge constructor with many parameters, most of them unused
B) Private constructors
C) Static constructors
D) Copy constructors

<details><summary>Answer</summary>

**A.** 📖 [Builder](https://refactoring.guru/design-patterns/builder) — *Problem*; *Applicability*.
</details>

**B9.** What is the Director's role in Builder, and is it mandatory?
A) Saves the product to the database; mandatory
B) Creates the builder; mandatory
C) Replaces the builder; mandatory
D) Defines the order of the construction steps; optional

<details><summary>Answer</summary>

**D.** 📖 [Builder](https://refactoring.guru/design-patterns/builder) — *Director*.
</details>

**B10.** In Builder, why is the product usually retrieved from the builder rather than the director?
A) The director does not exist
B) Concrete builders may produce products that share no common interface
C) The builder is faster
D) The director is static

<details><summary>Answer</summary>

**B.** 📖 [Builder](https://refactoring.guru/design-patterns/builder) — *Structure*.
</details>

**B11.** Does Builder let other objects access the product while it is being built?
A) Yes, always
B) Only the director
C) No
D) Only when the product is a record

<details><summary>Answer</summary>

**C.** 📖 [Builder](https://refactoring.guru/design-patterns/builder) — *Solution*.
</details>

**B12.** According to refactoring.guru, how does Abstract Factory differ from Builder?
A) Abstract Factory returns the product immediately; Builder lets you run extra steps before fetching the product
B) They are identical
C) Builder returns the product immediately; Abstract Factory lets you run extra steps
D) Abstract Factory is only for tests

<details><summary>Answer</summary>

**A.** 📖 [Builder](https://refactoring.guru/design-patterns/builder) — *Relations with Other Patterns*.
</details>
