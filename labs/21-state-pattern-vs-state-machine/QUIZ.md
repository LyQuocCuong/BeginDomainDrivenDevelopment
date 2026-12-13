# Lab 21 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** What was the root problem with "an enum + guards in each method" up to Lab 20?
A) It was slow
B) The same rule ("which statuses may be refunded") was repeated in many places, and nowhere showed the whole lifecycle
C) It could not be saved to the DB
D) Enums cannot be used in C#

<details><summary>Answer</summary>

**B.** 📖 🔍 *Transition rules scattered everywhere*.
</details>

**A2.** What are Lab 21's four new statuses?
A) Placed, Confirmed, Closed, Archived
B) Pending, Failed, Expired, Done
C) Packed, Delivered, ReturnRequested, Returned
D) OnHold, Disputed, Lost, Found

<details><summary>Answer</summary>

**C.** 📖 🎫.
</details>

**A3.** How do "transition rules" differ from "state-dependent behaviour"?
A) Transition rules answer "which trigger is allowed where, and where does it lead". State-dependent behaviour is the same
call doing different work depending on the state
B) They are the same thing
C) Transition rules live in the API
D) State-dependent behaviour is an event

<details><summary>Answer</summary>

**A.** 📖 🔍 *Three concepts that get mixed up*.
</details>

**A4.** Why does production choose a transition table over the State Pattern?
A) The State Pattern is forbidden
B) A table is faster
C) ShopFlow's statuses differ mainly in their transition rules. A table is the smallest, every row can be tested, a
diagram can be generated from it, and the Domain needs no dependency
D) No reason

<details><summary>Answer</summary>

**C.** 📖 ⚖️.
</details>

**A5.** In `Order`, what is the **only** place that assigns `Status`?
A) The constructor
B) `Move(trigger)`, using `OrderLifecycle.Next`
C) EF Core
D) Every method

<details><summary>Answer</summary>

**B.** 📖 🛠️ *Step 2*.
</details>

**A6.** Why does `Move` **throw** when there is no transition, instead of returning a `Result`?
A) Results are slow
B) It was forgotten
C) So the client can catch it
D) The method has already checked `CanFire`. Reaching `Move` without a matching row is a programming bug

<details><summary>Answer</summary>

**D.** 📖 🛠️ *Step 2*; 💥 scenario 2.
</details>

**A7.** How is a partial refund modelled in the table?
A) It is not modelled
B) The trigger `RefundPartially` returns to the same state (a self-transition). `RefundInFull` leads to Refunded
C) A new `PartiallyRefunded` state
D) A boolean flag

<details><summary>Answer</summary>

**B.**
</details>

**A8.** What happens when an order in Delivered is to be refunded?
A) It is refunded straight away
B) It must go through the return flow: RequestReturn → ReceiveReturn → Returned, and only then be refunded
C) The order is cancelled
D) It can never be refunded

<details><summary>Answer</summary>

**B.** Test `A_delivered_order_is_refunded_only_through_a_return`.
</details>

**A9.** Which state does RejectReturn take the order back to?
A) Delivered
B) Cancelled
C) Refunded
D) Shipped

<details><summary>Answer</summary>

**A.**
</details>

**A10.** How many questions does `LifecycleContractTests` ask of each implementation?
A) 18
B) 10
C) 11
D) 110 (10 states × 11 triggers), checking both the allowed and the refused directions

<details><summary>Answer</summary>

**D.** 📖 🛠️ *Step 1*.
</details>

**A11.** Why is the BA's table (`ApprovedLifecycle`) written **independently** of `OrderLifecycle`?
A) To make it longer
B) If the test took its expectations from the production code itself, it would always be green and check nothing
C) Because it is in a different language
D) xUnit requires it

<details><summary>Answer</summary>

**B.**
</details>

**A12.** What does the test `The_documented_diagram_is_the_one_the_code_runs` protect?
A) Speed
B) SQL performance
C) The diagram the BA reads in `docs/order-lifecycle.md` always matches the table the code runs
D) That Mermaid is installed correctly

<details><summary>Answer</summary>

**C.** 📖 🛠️ *Step 3*.
</details>

**A13.** In the Stateless version, where is the state stored?
A) Outside the machine (accessor/mutator), so the aggregate still owns `Status`
B) Inside the machine
C) In a separate DB
D) In a static field

<details><summary>Answer</summary>

**A.** 📖 🛠️ *Step 4*.
</details>

**A14.** Which feature does `PermitIf(RequestReturn, ReturnRequested, _returnWindowOpen, "within 7 days")` illustrate?
A) Hierarchical states
B) A guard clause: the transition is only allowed when the condition holds
C) An entry action
D) A parameterised trigger

<details><summary>Answer</summary>

**B.** Test `Stateless_guards_a_transition_with_PermitIf`.
</details>

**A15.** In the lab's State Pattern, what is `RefundableState` for?
A) Storing the amount
B) Calling the DB
C) Grouping the refund rules shared by Paid, Packed, Shipped and Returned instead of copying them 4 times
D) Ending the lifecycle

<details><summary>Answer</summary>

**C.**
</details>

**A16.** What does Break & Fix scenario 1 (a switch missing the `RejectReturn` branch) produce?
A) No red test
B) 1 red test, exactly `ReturnRequested --RejectReturn--> expected Delivered, got refused`
C) A compile error
D) Every test is red

<details><summary>Answer</summary>

**B.** 📖 💥.
</details>

**A17.** Why does adding a new state need no DB migration?
A) The state is not stored
B) EF generates it
C) Because of PostgreSQL
D) Status is stored as text (`HasConversion<string>()`), so adding or reordering members does not change the schema (as
long as names are ≤ 20 characters)

<details><summary>Answer</summary>

**D.** 📖 🔭.
</details>

**A18.** What is `order.PermittedTriggers` for?
A) Telling what can be done right now, for example to decide which buttons show on the back-office screen
B) Logging
C) Counting orders
D) Checking concurrency

<details><summary>Answer</summary>

**A.** 📖 🛠️ *Step 2*.
</details>

## Part B — From the 📚 links

**B1.** According to *Refactoring.Guru — State*, what is the intent of the State pattern?
A) Build complex objects step by step
B) Notify many objects
C) Let an object change its behaviour when its internal state changes, as if it changed its class
D) Wrap extra behaviour around an object

<details><summary>Answer</summary>

**C.** 📖 [Refactoring.Guru — State](https://refactoring.guru/design-patterns/state).
</details>

**B2.** Same page: which concept is the State pattern closely related to?
A) Finite-State Machine
B) Dependency Injection
C) Event Sourcing
D) Observer

<details><summary>Answer</summary>

**A.** 📖 [Refactoring.Guru — State](https://refactoring.guru/design-patterns/state) — *Problem*.
</details>

**B3.** Same page: what is the biggest weakness of a state machine built with `if`/`switch`?
A) It does not run
B) Huge conditionals that grow with every new state
C) It uses a lot of RAM
D) It cannot be tested

<details><summary>Answer</summary>

**B.** 📖 [Refactoring.Guru — State](https://refactoring.guru/design-patterns/state).
</details>

**B4.** Same page: who may trigger a state transition?
A) Only the context
B) Only the client
C) No one
D) Both the context and the concrete states

<details><summary>Answer</summary>

**D.** 📖 [Refactoring.Guru — State](https://refactoring.guru/design-patterns/state) — *Structure*.
</details>

**B5.** Same page: which drawback (con) of the State pattern is listed?
A) It violates Open/Closed
B) It can be overkill if the state machine has only a few states or rarely changes
C) It cannot be used in C#
D) It is slow

<details><summary>Answer</summary>

**B.** 📖 [Refactoring.Guru — State](https://refactoring.guru/design-patterns/state) — *Pros and Cons*.
</details>

**B6.** Same page: how does State differ from Strategy?
A) No difference
B) Strategies hold state
C) Strategies are independent and unaware of each other. States may know about each other (one state switches to
another)
D) State has no interface

<details><summary>Answer</summary>

**C.** 📖 [Refactoring.Guru — State](https://refactoring.guru/design-patterns/state) — *Relations with Other Patterns*.
</details>

**B7.** According to the Stateless README, how is external state storage configured?
A) The `StateMachine` constructor takes two functions: one that reads the state and one that writes it
B) Through a config file
C) Through a database
D) It is not supported

<details><summary>Answer</summary>

**A.** 📖 [Stateless](https://github.com/dotnet-state-machine/stateless).
</details>

**B8.** According to the Stateless README, what happens by default when a trigger that is not allowed is fired?
A) It is ignored
B) It returns false
C) It throws an exception. `Ignore(trigger)` or `OnUnhandledTrigger` can change that
D) It returns to the initial state

<details><summary>Answer</summary>

**C.** 📖 [Stateless](https://github.com/dotnet-state-machine/stateless).
</details>

**B9.** According to the Stateless README, how does `PermitReentry` differ from `InternalTransition`?
A) They are the same
B) `PermitReentry` reruns the state's exit and entry actions. `InternalTransition` handles the trigger without changing
state
C) `InternalTransition` changes state
D) `PermitReentry` does not exist

<details><summary>Answer</summary>

**B.** 📖 [Stateless](https://github.com/dotnet-state-machine/stateless).
</details>

**B10.** According to the Stateless README, what properties should guards (`PermitIf`) have?
A) They call the DB
B) They have side effects
C) They run once
D) The guards within a state must be mutually exclusive and side-effect free, since they run on every fire

<details><summary>Answer</summary>

**D.** 📖 [Stateless](https://github.com/dotnet-state-machine/stateless).
</details>

**B11.** According to the Stateless README, which formats can the library export diagrams to?
A) DOT, Mermaid and PlantUML
B) Only PNG
C) Only SVG
D) It cannot export

<details><summary>Answer</summary>

**A.** 📖 [Stateless](https://github.com/dotnet-state-machine/stateless).
</details>

**B12.** According to *Mermaid — State diagrams*, what does `[*]` mean?
A) An error state
B) Every state
C) The start or end state, depending on the arrow's direction (`[*] --> s1` is the start, `s1 --> [*]` is the end)
D) A comment

<details><summary>Answer</summary>

**C.** 📖 [Mermaid — State diagrams](https://mermaid.js.org/syntax/stateDiagram.html).
</details>
