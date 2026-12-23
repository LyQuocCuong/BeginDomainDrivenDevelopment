# Lab 12 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** Which name suits a domain event?
A) `PlaceOrder`
B) `OrderUpdate`
C) `OrderPlaced`
D) `OrderManagerEvent`

<details><summary>Answer</summary>

**C.** Past tense, business meaning. 📖 🔍 *The word "when"*; 🧯.
</details>

**A2.** What was the bug in ticket SF-1108?
A) The e-mail was sent from inside `Order.Place()` before knowing the save succeeded → when the DB failed, the customer
still got the e-mail
B) The e-mail was sent twice
C) The e-mail could not be sent
D) The e-mail was in the wrong language

<details><summary>Answer</summary>

**A.** 📖 🎫; 💥.
</details>

**A3.** In ShopFlow, what does an aggregate do with a domain event?
A) Sends it to the handlers immediately
B) Records it in its own list (raise); the application dispatches it later
C) Saves it to the database
D) Ignores it

<details><summary>Answer</summary>

**B.** 📖 🔍 *Raise vs Dispatch*.
</details>

**A4.** Why is `Raise` placed **after** the state has changed and every guard has passed?
A) To run faster
B) The compiler requires it
C) The handler needs to read the state
D) A rejected command must not produce an event for something that never happened

<details><summary>Answer</summary>

**D.** Test `A_rejected_command_records_no_event`. 📖 🛠️ *Step 2*.
</details>

**A5.** What does `PullDomainEvents()` do?
A) Returns a copy of the events and clears the list — each event is dispatched only once
B) Only reads the list
C) Dispatches the events
D) Saves the events to the DB

<details><summary>Answer</summary>

**A.** 📖 🛠️ *Step 1*.
</details>

**A6.** When does ShopFlow dispatch domain events?
A) As soon as they are raised
B) Before `SaveChangesAsync`
C) After `SaveChangesAsync` succeeds
D) Once an hour

<details><summary>Answer</summary>

**C.** 📖 🔍 *Dispatch before or after commit?*.
</details>

**A7.** What risk remains with "dispatch after commit", and which lab handles it?
A) The e-mail is sent twice — Lab 13
B) The process dies between saving and dispatching → the event is lost — the Outbox in Lab 28
C) No risk
D) It is slow — Lab 16

<details><summary>Answer</summary>

**B.** 📖 🔍 the before/after commit table.
</details>

**A8.** According to Marketing, when are loyalty points earned?
A) When the order is placed (`OrderPlaced`)
B) When it is shipped (`OrderShipped`)
C) On registration
D) When it is paid (`OrderPaid`)

<details><summary>Answer</summary>

**D.** 📖 🎫; test `Loyalty_points_are_earned_when_the_order_is_paid_not_when_it_is_placed`.
</details>

**A9.** In which layer does ShopFlow put domain event handlers?
A) Application
B) Domain
C) Api
D) Database

<details><summary>Answer</summary>

**A.** 📖 🛠️ *Step 4*; 🎤 question 5.
</details>

**A10.** What should a domain event contain?
A) The whole `Order` aggregate
B) The DbContext
C) The IDs and values needed, immutable
D) The HTTP request

<details><summary>Answer</summary>

**C.** Test `A_domain_event_carries_ids_and_values_never_an_aggregate`. 📖 🔍; 🧯.
</details>

**A11.** `OrderPlaced` has two handlers: the e-mail handler, registered first, and `ClearCartWhenOrderPlaced`. The SMTP server
is down. What happens with this lab's dispatcher?
A) The order is rolled back and the cart stays full
B) The order stays saved, the cart is **not** emptied and the request fails; a customer who tries again orders twice
C) The cart is emptied and the request succeeds
D) The e-mail is retried until the server is back

<details><summary>Answer</summary>

**B.** Handlers run one after the other, after the save, and the first error stops the rest. Test
`So_a_customer_who_tries_again_orders_twice`. 📖 🔍 *One event, several handlers*; 💥 scenario 2.
</details>

**A12.** Why is emptying the cart a separate handler rather than done in `Cart.Checkout`?
A) Cart has no Clear method
B) Emptying is slow
C) One aggregate per transaction (Lab 09); emptying the cart is its own transaction when `OrderPlaced` arrives
D) Marketing asked for it

<details><summary>Answer</summary>

**C.** 📖 the `ClearCartWhenOrderPlaced` code; Lab 11.
</details>

**A13.** Handler B only makes sense once handler A has finished. What is the best design?
A) Let A's work produce its own event and let B react to that one (or use a saga for a longer process)
B) Register A before B in the DI container and add a comment
C) Make B wait a few seconds
D) Rename the event to `OrderPlacing`

<details><summary>Answer</summary>

**A.** The registration order is a hidden dependency: test
`Which_handlers_ran_before_the_failure_depends_on_the_registration_order`. 📖 🔍 *One event, several handlers*; 🎤 question 7.
</details>

**A14.** Which word in a business requirement usually signals a domain event?
A) "if"
B) "always"
C) "must not"
D) "when"

<details><summary>Answer</summary>

**D.** 📖 🔍 *The word "when"*.
</details>

**A15.** How does a domain event differ from an integration event?
A) No difference
B) A domain event is in-process within one context; an integration event crosses service boundaries through a broker and is
a versioned contract
C) Integration events are only for tests
D) Domain events are always asynchronous

<details><summary>Answer</summary>

**B.** 📖 🔍 *Domain event vs Integration event*.
</details>

**A16.** In Break & Fix, calling `SmtpClient` in `Order.Place` turns which architecture test red?
A) `Infrastructure_does_not_depend_on_api`
B) `An_aggregate_has_no_public_constructor`
C) `Domain_does_not_depend_on_frameworks` (`System.Net.Mail`)
D) No test

<details><summary>Answer</summary>

**C.** 📖 💥.
</details>

**A17.** How does `DomainEventDispatcher` find the handlers?
A) It builds `IDomainEventHandler<RuntimeTypeOfTheEvent>` and gets every handler registered in DI
B) It reads a configuration file
C) It calls every class in the assembly
D) Each event is hard-coded

<details><summary>Answer</summary>

**A.** 📖 🛠️ *Step 3*.
</details>

**A18.** What is the benefit of domain events when adding a new reaction (for example sending an SMS)?
A) `Order` has to change
B) Every handler has to change
C) It cannot be done
D) Just add a new handler; `Order` does not change

<details><summary>Answer</summary>

**D.** 📖 🔍 the *Why not call it directly* table; 🔭.
</details>

## Part B — From the 📚 links

**B1.** In Udi Dahan's article, how is a domain event represented?
A) A class inheriting `Exception`
B) A simple POCO marked with an `IDomainEvent` marker interface
C) A database table
D) A broker message

<details><summary>Answer</summary>

**B.** 📖 [Domain Events – Salvation](https://udidahan.com/2009/06/14/domain-events-salvation/) — *Make Roles Explicit*.
</details>

**B2.** According to Udi Dahan, how does an entity raise an event?
A) By calling the static class `DomainEvents.Raise(...)`
B) By returning the event from the method
C) By writing to a log
D) By sending it over HTTP

<details><summary>Answer</summary>

**A.** He argues the static class does not hurt testability (using a `Register` callback). 📖 [Domain Events – Salvation](https://udidahan.com/2009/06/14/domain-events-salvation/) — *How to raise domain events*.
</details>

**B3.** What does Udi Dahan advise handlers to avoid?
A) Reading the database
B) Using interfaces
C) Blocking operations (for example calling SMTP), preferring one-way messaging
D) Using async

<details><summary>Answer</summary>

**C.** Handlers run on the same thread and in the same transaction as the domain code. 📖 [Domain Events – Salvation](https://udidahan.com/2009/06/14/domain-events-salvation/) — *Who handles domain events*.
</details>

**B4.** What problem of the static events class does Jimmy Bogard point out?
A) No problem
B) It is far too slow
C) It does not support generics
D) It dispatches immediately → side effects run at the point of raising, making the domain model hard to test

<details><summary>Answer</summary>

**D.** 📖 [A better domain events pattern](https://lostechies.com/jimmybogard/2014/05/13/a-better-domain-events-pattern/).
</details>

**B5.** What is Bogard's alternative?
A) Record events in a collection on the entity and dispatch them right before the transaction commits (hooking into
`SaveChanges` with EF)
B) Do not use events
C) Static, but async
D) Send events by e-mail

<details><summary>Answer</summary>

**A.** 📖 [A better domain events pattern](https://lostechies.com/jimmybogard/2014/05/13/a-better-domain-events-pattern/).
</details>

**B6.** What does Bogard say about a side effect that must change another entity **immediately**?
A) Use a static event
B) Pass that entity in as a parameter
C) Use a new thread
D) Never do it

<details><summary>Answer</summary>

**B.** 📖 [A better domain events pattern](https://lostechies.com/jimmybogard/2014/05/13/a-better-domain-events-pattern/).
</details>

**B7.** According to Microsoft, how should a domain event class be named?
A) A bare verb (`StartOrder`)
B) Ending in `Command`
C) In the past tense, for example `OrderStartedDomainEvent`, and the class should be immutable
D) A generic noun (`OrderEvent`)

<details><summary>Answer</summary>

**C.** 📖 [Domain events: design and implementation](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/domain-events-design-implementation) — *Implement domain events*.
</details>

**B8.** According to Microsoft, when should integration events be published?
A) Before saving the entity
B) Only once the entity has been saved successfully, and always asynchronously
C) In the constructor
D) Never

<details><summary>Answer</summary>

**B.** Domain events, in contrast, are dispatched in-process. 📖 [Domain events: design and implementation](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/domain-events-design-implementation) — *Domain events versus integration events*.
</details>

**B9.** According to Microsoft (the deferred approach), what does dispatching right **after** `SaveChanges` lead to?
A) A single transaction
B) No handlers needed
C) Certain data loss
D) Several transactions, requiring eventual consistency and compensating actions

<details><summary>Answer</summary>

**D.** Dispatching **before** `SaveChanges` gives one transaction. 📖 [Domain events: design and implementation](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/domain-events-design-implementation) — *The deferred approach*.
</details>

**B10.** According to Microsoft, where do domain event handlers belong?
A) The application layer — the domain model layer should not contain handlers
B) The domain model layer
C) The database
D) The UI

<details><summary>Answer</summary>

**A.** 📖 [Domain events: design and implementation](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/domain-events-design-implementation).
</details>

**B11.** According to Khorikov, what is wrong with "dispatch before commit"?
A) Nothing
B) It is too fast
C) It falls short when side effects span several transactions — for example the e-mail goes out before the order is saved
D) It does not support NHibernate

<details><summary>Answer</summary>

**C.** His summary: avoid dispatching before the commit. 📖 [Domain events: simple and reliable solution](https://enterprisecraftsmanship.com/posts/domain-events-simple-reliable-solution/).
</details>

**B12.** How does Khorikov describe the solution "save the events with the domain object into an events table + a
background worker"?
A) Complex and unreliable
B) Simple and reliable, but not easy to implement
C) Only for tests
D) Not feasible

<details><summary>Answer</summary>

**B.** This is the idea behind the Outbox (Lab 28). 📖 [Domain events: simple and reliable solution](https://enterprisecraftsmanship.com/posts/domain-events-simple-reliable-solution/).
</details>
