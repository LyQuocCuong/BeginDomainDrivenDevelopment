# Lab 01 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** What was the root cause of the "warehouse packed 40 unpaid orders" incident in SF-1002?
A) The database lost data
B) The word "confirmed" meant two different things to Sales and the Warehouse, and the code picked one meaning
C) The warehouse was short-staffed
D) The payment gateway returned a wrong code

<details><summary>Answer</summary>

**B.** A language bug, not a syntax bug: Sales read "confirmed" as "placed", the Warehouse as "paid". 📖 🔍 the table
*Each group has its own dialect*.
</details>

**A2.** Where is the Ubiquitous Language used?
A) Only in requirement documents
B) Only in code
C) Only in meetings with customers
D) Everywhere: conversations, tickets, documents, class/method/test names, error messages

<details><summary>Answer</summary>

**D.** "Ubiquitous" = present everywhere. If the meeting says "place an order" but the code says `Submit`, the language is
already broken. 📖 🔍 *Ubiquitous Language*.
</details>

**A3.** Why does the solution have **no** `OrderStatus.Confirmed` status?
A) Because "confirmed" is ambiguous — it is replaced by the precise words `AwaitingPayment` and `Paid`
B) Because C# does not allow an enum member named `Confirmed`
C) Because orders are never confirmed
D) Because `Confirmed` is too long

<details><summary>Answer</summary>

**A.** The glossary forbids words with two meanings; each meaning gets its own word. 📖 `solution/docs/glossary-ordering.md`,
section *Forbidden words*.
</details>

**A4.** What should a method that changes the order's state be named after?
A) The database table name
B) The HTTP verb (Post, Put)
C) The business verb the domain expert uses (`Place`, `ConfirmPayment`, `Cancel`)
D) The generic pattern `Process<Entity>`

<details><summary>Answer</summary>

**C.** Nouns → classes, business verbs → methods. 📖 🔍 the *Naming rules* table.
</details>

**A5.** In the Ordering glossary, how do "Cancel" and "Refund" differ?
A) Cancel applies to orders **not yet** paid; a **paid** order must be Refunded (a different process)
B) They are synonyms
C) Refund means deleting the order from the system
D) Cancel is only for warehouse staff

<details><summary>Answer</summary>

**A.** Linh: "Once it is paid, you don't cancel it any more, you refund it". Code: `Cancel()` refuses when `Paid`. 📖 🛠️
*Step 2*; glossary.
</details>

**A6.** Why did Hoa object to a "Deleted" status?
A) The word is too long
B) A cancelled order must still be kept for history; it is never deleted
C) The warehouse does not use computers
D) "Deleted" is an English word

<details><summary>Answer</summary>

**B.** "Deleted" is database language, not domain language; the business says "cancelled". 📖 `start/docs/interview-notes.md`;
glossary, section *Forbidden words*.
</details>

**A7.** Which error message reflects the Ubiquitous Language correctly?
A) `ERR_02`
B) `InvalidOperationException`
C) `Status mismatch: 1 != 3`
D) "The amount received must match the order total."

<details><summary>Answer</summary>

**D.** An error should state the business rule that was broken — support and domain experts can read it. 📖 🔍 the ✅ code
example; 🔭.
</details>

**A8.** What does `UbiquitousLanguageTests` in this lab check?
A) The performance of `Order`
B) Code coverage
C) Public names in the assembly contain no forbidden technical words, and the model has every concept/verb of the glossary
D) English spelling in comments

<details><summary>Answer</summary>

**C.** It is a "language lint" using reflection — it turns the glossary into something a machine can check. 📖 🛠️ *Step 4*.
</details>

**A9.** Which test name best reflects the Ubiquitous Language?
A) `Test_Order_3`
B) `Place_ShouldWork`
C) `A_paid_order_cannot_be_cancelled_it_must_be_refunded`
D) `ProcessData_type2_returns_status_3`

<details><summary>Answer</summary>

**C.** The test name is a business sentence with a condition and an outcome that a domain expert can read. 📖 🔍 the rules
table; 🛠️ *Step 3*.
</details>

**A10.** According to the glossary, when is an order considered **Paid**?
A) When the amount received exactly matches the order total
B) When the customer clicks "Place order"
C) When the warehouse has picked the goods
D) When the customer receives the confirmation e-mail

<details><summary>Answer</summary>

**A.** Nam's rule (accounting); under- or over-payment is handled separately. Code: `ConfirmPayment` checks
`amountReceived == TotalAmount`. 📖 interview notes; `Order.cs`.
</details>

**A11.** In Break & Fix, renaming `Place()` to `ProcessOrder()` leads to what?
A) The code no longer compiles
B) Nothing happens
C) The database fails
D) The language test turns red, and the domain expert can no longer read what the method means

<details><summary>Answer</summary>

**D.** `Process` is on the list of forbidden technical words; more importantly, "process" says nothing about which business
action happens. 📖 💥.
</details>

**A12.** You want to add a new concept, "partial refund", to the code. What is the right order?
A) Write the code first, update the glossary when there is time
B) Agree on it with the domain expert and add it to the glossary first, then put it into code
C) No glossary needed, the code is the documentation
D) Use a temporary name `HandlePartial` and rename later

<details><summary>Answer</summary>

**B.** The code follows the language, not the other way round. 📖 💥 step 4 (Fix).
</details>

**A13.** Which domain-expert interview technique does the lab recommend?
A) Ask for an abstract definition of each word
B) Ask for concrete examples ("tell me about the last time…") and ask "and then what?" to find the next state and exceptions
C) Send a survey form by e-mail
D) Read the legacy code aloud to the domain expert

<details><summary>Answer</summary>

**B.** Concrete examples reveal the real meaning and the exceptional cases (underpayment, cancelling after packing). 📖 🔍
*How to interview a domain expert*.
</details>

**A14.** The lab's glossary says "Scope: Ordering context". Why?
A) Only the Ordering team reads the glossary
B) The glossary is limited in length
C) A word only has a precise meaning inside one context; the Warehouse's "order" may be a different concept
D) Other contexts need no language

<details><summary>Answer</summary>

**C.** The language is unified **inside** a boundary — leading to Bounded Contexts in Lab 03. 📖 🔍 *A language is only
valid within one context*.
</details>

**A15.** What does `IsReadyForFulfillment` replace in the legacy code?
A) `CheckFlag(data)` — checking `Status == 3`
B) `ProcessData(data, 1)`
C) `ERR_03`
D) `OrderData.Amt`

<details><summary>Answer</summary>

**A.** Hoa's question "can this order be picked yet?" becomes a property with a business name. 📖 🔍 the ✅ code example.
</details>

**A16.** Which statement about the Ubiquitous Language is **false**?
A) It evolves as understanding of the domain grows
B) Renaming things in code to follow the new language is normal
C) It helps test the model when talking to domain experts
D) Once agreed, it must never change

<details><summary>Answer</summary>

**D.** The UL lives and evolves with the model; renaming is routine. 📖 🔍 *Ubiquitous Language* (the "Evolves" bullet).
</details>

**A17.** Which term does the glossary mark as **out of scope** for Ordering?
A) Picking / packing
B) Order Line
C) Place
D) Awaiting Payment

<details><summary>Answer</summary>

**A.** Pick/pack belongs to Fulfillment/Inventory — left for another context. 📖 glossary, section *Out of scope for
Ordering*.
</details>

**A18.** For a Vietnamese team, what is a sensible approach to names in code?
A) Translate every class name into Vietnamese without diacritics
B) Each developer chooses English or Vietnamese
C) English in code, with a glossary mapping each name 1-to-1 to the Vietnamese word the business uses daily
D) Use abbreviations to keep names short

<details><summary>Answer</summary>

**C.** What matters is consistency and a recorded mapping, not ad-hoc translation. 📖 🎤 question 4.
</details>

## Part B — From the 📚 links

**B1.** According to Fowler (*Ubiquitous Language*), what does Evans use this term for?
A) Translating documents into several languages
B) Standardising database table names
C) Building a common, rigorous language between developers and users
D) Writing code comments

<details><summary>Answer</summary>

**C.** 📖 [Ubiquitous Language](https://martinfowler.com/bliki/UbiquitousLanguage.html) — opening sentence.
</details>

**B2.** Same article: what should this language be based on?
A) The Domain Model used in the software
B) An English dictionary
C) The names of UI screens
D) The database schema

<details><summary>Answer</summary>

**A.** Language and model are bound together: changing the language means changing the model. 📖 [Ubiquitous Language](https://martinfowler.com/bliki/UbiquitousLanguage.html).
</details>

**B3.** According to Fowler, why must the language be **rigorous**?
A) Domain experts like jargon
B) English has many synonyms
C) The law requires it
D) Software does not cope well with ambiguity

<details><summary>Answer</summary>

**D.** 📖 [Ubiquitous Language](https://martinfowler.com/bliki/UbiquitousLanguage.html).
</details>

**B4.** What does Fowler give as an important way to **test** the model?
A) Run a load test
B) Use the language itself in conversations with domain experts
C) Draw a class diagram
D) Count lines of code

<details><summary>Answer</summary>

**B.** If a sentence sounds odd to the domain expert, the model has a problem. 📖 [Ubiquitous Language](https://martinfowler.com/bliki/UbiquitousLanguage.html).
</details>

**B5.** In the Evans quote in *Ubiquitous Language*, what is the domain experts' responsibility?
A) Write code
B) Object to terms or structures that are awkward or inadequate to convey domain understanding
C) Review pull requests
D) Design the database

<details><summary>Answer</summary>

**B.** Developers, in turn, must watch for ambiguity or inconsistency that will trip up design. 📖 [Ubiquitous Language](https://martinfowler.com/bliki/UbiquitousLanguage.html) — the Evans quote.
</details>

**B6.** According to Fowler (*Bounded Context*), what is a Bounded Context in DDD?
A) A database pattern
B) A kind of microservice
C) A Clean Architecture concept
D) A central pattern, the focus of DDD's strategic design section

<details><summary>Answer</summary>

**D.** 📖 [Bounded Context](https://martinfowler.com/bliki/BoundedContext.html) — first paragraph.
</details>

**B7.** In the *Bounded Context* example of an electricity utility, which word has several meanings?
A) "Meter"
B) "Invoice"
C) "Grid"
D) "Account"

<details><summary>Answer</summary>

**A.** A "meter" can be the connection between the grid and a location, between the grid and a customer, or the physical
meter itself. 📖 [Bounded Context](https://martinfowler.com/bliki/BoundedContext.html).
</details>

**B8.** According to *Bounded Context*, which two polysemes (one word, many meanings) come up often?
A) "Order" and "Invoice"
B) "User" and "Role"
C) "Customer" and "Product"
D) "Price" and "Discount"

<details><summary>Answer</summary>

**C.** That is also why Lab 03 splits ShopFlow's `Product`. 📖 [Bounded Context](https://martinfowler.com/bliki/BoundedContext.html).
</details>

**B9.** What does *Bounded Context* say about unifying **one** model for an entire large domain?
A) It is not feasible or cost-effective; each Bounded Context has its own unified model
B) It is a mandatory goal of DDD
C) It is only possible with microservices
D) It should be done at the very start of the project

<details><summary>Answer</summary>

**A.** 📖 [Bounded Context](https://martinfowler.com/bliki/BoundedContext.html).
</details>

**B10.** According to Fowler, what usually drives where Bounded Context boundaries are drawn?
A) The code folder structure
B) The programming language
C) Human culture — different language calls for a different model
D) The number of database tables

<details><summary>Answer</summary>

**C.** 📖 [Bounded Context](https://martinfowler.com/bliki/BoundedContext.html).
</details>

**B11.** According to *Bounded Context*, what does it mean for a model to be "unified"?
A) Shared by every team
B) Stored in one database
C) Written in one programming language
D) Internally consistent, with no contradictions

<details><summary>Answer</summary>

**D.** 📖 [Bounded Context](https://martinfowler.com/bliki/BoundedContext.html).
</details>

**B12.** According to Fowler, how are the relationships between Bounded Contexts usually shown?
A) A sequence diagram
B) A context map
C) An ER diagram
D) A Gantt chart

<details><summary>Answer</summary>

**B.** The topic of Lab 04. 📖 [Bounded Context](https://martinfowler.com/bliki/BoundedContext.html).
</details>
