# Lab 02 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** Which kind of sticky is at the centre of Event Storming?
A) Command
B) Actor
C) Domain event — something that happened, written in the past tense
D) Database table

<details><summary>Answer</summary>

**C.** Everyone can tell "what happened" in their own words without knowing anything about design. 📖 🔍 *What is Event
Storming*.
</details>

**A2.** Which name is a **domain event** that follows the convention?
A) *Order placed*
B) *Place order*
C) *Order*
D) *Order updated*

<details><summary>Answer</summary>

**A.** Past tense, with business meaning. An imperative is a command; a noun is a concept; "updated" is CRUD-speak. 📖 🔍
the sticky table; 🧯.
</details>

**A3.** What kind of sticky is "Whenever *Order placed*, reserve the stock"?
A) Command
B) Read model
C) Hotspot
D) Policy

<details><summary>Answer</summary>

**D.** Policy = an automatic reaction "whenever X happens, do Y", linking an event to the next command. 📖 🔍 the sticky
table; 🎤 question 2.
</details>

**A4.** How does a command differ from a domain event?
A) A command always succeeds
B) A command is a request that can be rejected; an event is a fact that has already happened
C) A command is written in the past tense
D) They do not differ

<details><summary>Answer</summary>

**B.** *Place order* can fail (empty order); *Order placed* has already happened. 📖 🎤 question 2.
</details>

**A5.** In ShopFlow, what kind of sticky is Hoa's "Pick list (by payment time)"?
A) Domain event
B) Read model — information people need to see in order to decide
C) External system
D) Policy

<details><summary>Answer</summary>

**B.** Warehouse staff look at the list to decide which order to pick. 📖 timeline row 9 in `event-storming-board.md`.
</details>

**A6.** What is a hotspot for in the workshop?
A) Marking the most important event
B) Marking an external system
C) Recording the participants' names
D) Marking conflicts and open questions, so the group does not get stuck arguing

<details><summary>Answer</summary>

**D.** For example H1 "reserve stock for 30 minutes or 24 hours?". Resolved later with the right decision maker. 📖 🔍
*Workshop process*, step 3.
</details>

**A7.** What is a pivotal event?
A) One of the few most important events, which split the timeline into phases
B) The first event on the board
C) The event carrying the most data
D) An event raised by an external system

<details><summary>Answer</summary>

**A.** ShopFlow: *Order placed*, *Payment confirmed*, *Order shipped*, *Order delivered*. Often also where a context
boundary runs. 📖 🔍; board Step 4.
</details>

**A8.** What is the right order of the workshop steps according to the lab?
A) Hotspots → Chaotic exploration → Enforce the timeline → Add concepts
B) Add concepts → Hotspots → Enforce the timeline → Chaotic exploration
C) Chaotic exploration → Enforce the timeline → Hotspots → Add concepts when needed
D) Enforce the timeline → Chaotic exploration → Add concepts → Hotspots

<details><summary>Answer</summary>

**C.** Stick freely first, order later, mark the hotspots, and only then add commands/policies/aggregates. 📖 🔍 *Workshop
process*.
</details>

**A9.** Which level of Event Storming suits inviting **the whole company** to find the big picture and candidate bounded
contexts?
A) Software Design
B) Process Modelling
C) Big Picture
D) Code review

<details><summary>Answer</summary>

**C.** Big Picture: 10–30+ people, the whole business. Process Modelling goes deep into one process; Software Design adds
aggregates for coding. 📖 🔍 the *Three levels* table.
</details>

**A10.** Why is `OrderUpdated(OrderId, NewStatus)` considered a bad event?
A) The name is too short
B) It describes a database row change, hides the business intent and cannot be tied to a clear policy
C) It lacks an `OccurredAt` field
D) C# does not allow `string` in a record

<details><summary>Answer</summary>

**B.** "Updated how?" → *Payment confirmed* / *Order cancelled* / *Unpaid order expired*, each with its own policy. 📖 🔍
*"OrderUpdated"*; 💥.
</details>

**A11.** What conflict does ShopFlow's hotspot H2 (COD) reveal?
A) The coupon also discounts shipping
B) A discount code is used more times than allowed
C) Support cannot look up an order's status
D) COD orders must be shipped before the money arrives, contradicting "only pick paid orders"

<details><summary>Answer</summary>

**D.** The real rule turns out to be "only pick orders **allowed to ship**" — modelled as a state machine in Lab 21. 📖
board Step 3, H2.
</details>

**A12.** Which sticky represents the payment gateway and the carrier?
A) External system
B) Actor
C) Policy
D) Aggregate

<details><summary>Answer</summary>

**A.** External systems send callbacks/webhooks that produce events (*Payment confirmed*, *Order delivered*). 📖 🔍 the
sticky table.
</details>

**A13.** From the board, how do you find candidate aggregates?
A) Group commands/events around the thing that makes the decision and holds the rule (constraint)
B) Each database table is an aggregate
C) Each actor is an aggregate
D) Each UI screen is an aggregate

<details><summary>Answer</summary>

**A.** For example `StockItem` decides whether stock can be reserved. 📖 🎤 question 5; board Step 5.
</details>

**A14.** Which sign on the board suggests a **bounded context boundary**?
A) The area with the most stickies
B) The orange area
C) The area whose actor is the customer
D) Where the language changes, and where pivotal events are

<details><summary>Answer</summary>

**D.** The warehouse says "pick, pack, dispatch", accounting says "reconcile, refund" — the language changes ≈ the context
changes. 📖 🔭; board Step 5 *Observations*.
</details>

**A15.** Which sentence in the transcript signals a **hotspot**?
A) "The customer adds a product to the cart"
B) "Staff pack the order and print the waybill"
C) "That isn't decided yet" / "Who decides?" / "Nobody does this today"
D) "The customer clicks Place order"

<details><summary>Answer</summary>

**C.** Open questions and responsibilities nobody owns are hotspots. 📖 🛠️ *Step 1*, tips for reading the transcript.
</details>

**A16.** What does `EventNamingTests` in this lab check?
A) Event publishing performance
B) Events are in the past tense, use no CRUD words, have exactly 4 pivotal events, split into ≥ 4 areas
C) Events are saved to the database
D) Events have exactly 5 properties

<details><summary>Answer</summary>

**B.** The workshop's conventions become a test that runs in the build. 📖 🛠️ *Step 2*.
</details>

**A17.** Who **must** be present for an effective Event Storming session?
A) Only developers
B) Only the project manager
C) Domain experts together with developers
D) Only customers

<details><summary>Answer</summary>

**C.** Without domain experts, the board is just the developers' guesswork. 📖 🧯 "Only developers attended".
</details>

**A18.** How does this lab's event catalog differ from the real domain events of Lab 12?
A) No difference
B) This lab uses classes, Lab 12 uses structs
C) This lab publishes events through RabbitMQ
D) This lab only records the workshop's outcome; Lab 12 is where aggregates raise events and a dispatcher handles them

<details><summary>Answer</summary>

**D.** 📖 🛠️ the note at the end of *Step 2*.
</details>

## Part B — From the 📚 links

**B1.** How does the official eventstorming.com site describe EventStorming?
A) An online diagramming tool
B) An event-driven programming framework
C) An event naming standard
D) A flexible workshop format for collaborative exploration of complex business domains

<details><summary>Answer</summary>

**D.** 📖 [EventStorming](https://www.eventstorming.com/) — introduction.
</details>

**B2.** Which workshop "styles" does eventstorming.com list?
A) Big, Medium, Small, Tiny
B) Improve, Envision, Explore, Design
C) Plan, Do, Check, Act
D) Discover, Decompose, Define, Deliver

<details><summary>Answer</summary>

**B.** Improve an organisation, envision a startup's model, explore a new service, design critical software. 📖
[EventStorming](https://www.eventstorming.com/) — *Styles*.
</details>

**B3.** According to the DDD Crew cheat sheet, what colour is a domain event and how is it written?
A) Orange, a verb in the past tense
B) Blue, an imperative verb
C) Yellow, a noun
D) Pink, a question

<details><summary>Answer</summary>

**A.** 📖 [EventStorming Glossary & Cheat Sheet](https://github.com/ddd-crew/eventstorming-glossary-cheat-sheet) — *Glossary*.
</details>

**B4.** Which sticky does the cheat sheet use for a **Policy**?
A) A small yellow post-it
B) A wide pink post-it
C) A large lilac post-it
D) A small red sticker

<details><summary>Answer</summary>

**C.** Policy: "whenever X happens, we do Y". 📖 [cheat sheet](https://github.com/ddd-crew/eventstorming-glossary-cheat-sheet) — *Glossary*.
</details>

**B5.** According to the cheat sheet, what was the "Constraint" sticky (large pale yellow) previously called?
A) Policy
B) Read model
C) Aggregate — now considered a legacy term
D) Hotspot

<details><summary>Answer</summary>

**C.** 📖 [cheat sheet](https://github.com/ddd-crew/eventstorming-glossary-cheat-sheet) — *Glossary*.
</details>

**B6.** According to the cheat sheet, how many people does a Big Picture EventStorming usually have, and what is it for?
A) About 10–30+ people; assessing the health of an existing line of business or exploring a new startup model
B) 2–3 developers; designing classes
C) 1 person; writing documentation
D) 100+ people; voting on technology

<details><summary>Answer</summary>

**A.** 📖 [cheat sheet](https://github.com/ddd-crew/eventstorming-glossary-cheat-sheet) — *Big Picture EventStorming*.
</details>

**B7.** According to the cheat sheet, what is the order of the EventStorming workshop steps?
A) Hotspots → Timeline → Exploration → Concepts
B) Concepts → Exploration → Timeline → Hotspots
C) Timeline → Concepts → Hotspots → Exploration
D) Chaotic exploration → Enforce the timeline → Hotspots → Add concepts when needed

<details><summary>Answer</summary>

**D.** 📖 [cheat sheet](https://github.com/ddd-crew/eventstorming-glossary-cheat-sheet) — *Cheat Sheet › Workshop process*.
</details>

**B8.** How does the cheat sheet describe the facilitator's role?
A) The person who makes the final design decision
B) A neutral role, always the first to arrive in the room and the last to leave
C) The most important domain expert
D) The person who writes the code after the workshop

<details><summary>Answer</summary>

**B.** 📖 [cheat sheet](https://github.com/ddd-crew/eventstorming-glossary-cheat-sheet) — *Cheat Sheet › Preparations / Workshop process*.
</details>

**B9.** On the EventStorming paper roll, how are time and parallel flows shown?
A) Time runs left to right; parallel flows are stacked top to bottom
B) Time runs top to bottom; parallel flows left to right
C) In a circle
D) There is no convention

<details><summary>Answer</summary>

**A.** 📖 [cheat sheet](https://github.com/ddd-crew/eventstorming-glossary-cheat-sheet) — *Core Concepts* (Timeline).
</details>

**B10.** What are the 8 steps of the DDD Starter Modelling Process, in order?
A) Discover, Understand, Code, Define, Connect, Organise, Strategize, Decompose
B) Define, Discover, Decompose, Design, Develop, Deploy, Deliver, Done
C) Understand, Discover, Define, Decompose, Connect, Code, Strategize, Organise
D) Understand, Discover, Decompose, Strategize, Connect, Organise, Define, Code

<details><summary>Answer</summary>

**D.** 📖 [DDD Starter Modelling Process](https://github.com/ddd-crew/ddd-starter-modelling-process) — *The Process*.
</details>

**B11.** In the DDD Starter Modelling Process, which step suggests EventStorming as a technique?
A) Code
B) Discover — and the README stresses that the discovery step cannot be skipped
C) Organise
D) Connect

<details><summary>Answer</summary>

**B.** 📖 [DDD Starter Modelling Process](https://github.com/ddd-crew/ddd-starter-modelling-process) — the *Discover* step.
</details>

**B12.** What does the DDD Starter Modelling Process README say about the order of the steps?
A) They must be done strictly in sequence, with no going back
B) Only steps 1 and 8 are needed
C) It is not a linear sequence; iterate between steps 2 (Discover) and 6 (Organise) before moving on to 7 (Define)
D) Step 8 (Code) must come first

<details><summary>Answer</summary>

**C.** 📖 [DDD Starter Modelling Process](https://github.com/ddd-crew/ddd-starter-modelling-process) — *How to Adapt the Process?*.
</details>
