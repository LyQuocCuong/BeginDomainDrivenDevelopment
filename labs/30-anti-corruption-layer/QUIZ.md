# Lab 30 — Quiz (30 questions)

> Take it **after** finishing the lab and reading the 📚 links. Open it in **Markdown preview** so the answers stay hidden.
> **Part A** (18 questions): lab knowledge · **Part B** (12 questions): from the 📚 links, each with its source.
> Scoring: **≥ 25/30** pass · 20–24: reread what you missed · < 20: redo the lab.

## Part A — Lab knowledge

**A1.** In this lab, what problem does the Anti-Corruption Layer solve?
A) It keeps SaoPay's and ViXanh's models (codes like "00", amounts x100, sp_ field names) out of Ordering's Domain and Application by translating them into ShopFlow's own PaymentResult
B) It speeds up calls to SaoPay
C) It encrypts payment data at rest
D) It replaces the domain's payment rules

<details><summary>Answer</summary>

**A.** 📖 🔍 "Someone else's model is not our model".
</details>

**A2.** Which class plays the TRANSLATOR role for SaoPay?
A) RecordPaymentHandler
B) SaoPayClient
C) PaymentEndpoints
D) SaoPayTranslator — the only place that knows "00" means paid, that amounts are x100 and how sp_TxnRef maps to OrderId

<details><summary>Answer</summary>

**D.** 📖 🛠️ table of roles, step 3.
</details>

**A3.** Which class plays the ADAPTER role, and what does it know?
A) Order: the payment rules
B) SaoPayTranslator: response codes
C) SaoPayClient: HTTP, JSON, signing the request and transport failures — but not what "00" means
D) IPaymentGateway: refunds

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 5.
</details>

**A4.** Why does `PaymentDeclineReason` have only four values while SaoPay documents dozens of codes?
A) Enums are limited to four values
B) ViXanh only has four codes
C) The internal model only names the reasons ShopFlow acts on differently; every other code becomes `Other`. A smaller internal model is a feature
D) The other codes are never sent

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 1.
</details>

**A5.** What did the domain (`Order`) have to change to accept payments from two providers?
A) A dependency on IPaymentNotificationChannel
B) A `ProviderCode` property
C) A new method per provider
D) Nothing: the use case still calls `order.ConfirmPayment(Money)` from Lab 21

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 2.
</details>

**A6.** SaoPay re-sends a successful notification for an order that is already Paid with the same amount. What does `RecordPaymentHandler` return, and why?
A) `order.not_awaiting_payment`, so SaoPay knows it was a duplicate
B) It pays the order a second time
C) An exception, to trigger a retry
D) Success without touching the order, so SaoPay receives "00" and stops re-sending

<details><summary>Answer</summary>

**D.** 📖 🛠️ step 2 (idempotency); test `The_same_notification_sent_twice_pays_the_order_once`.
</details>

**A7.** In what order does `SaoPayNotifications.Read` check a notification?
A) Signature first, then the required fields, then the merchant code, then translate
B) Translate, then check the signature
C) It only checks the signature if the code is "00"
D) Merchant code, then translate, then signature

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 4: an unsigned message is never even parsed.
</details>

**A8.** Why does `SaoPaySignature` sort fields with `StringComparer.Ordinal`?
A) Culture-sensitive sorting can order keys differently on machines with other cultures, so the signed string — and the HMAC — would not match the provider's
B) Ordinal sorting is required by HMAC-SHA512
C) It is faster
D) To remove empty fields

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 4; 🧯.
</details>

**A9.** What does the notification endpoint return when the signature is wrong?
A) Nothing; it closes the connection
B) HTTP 401 with Problem Details
C) HTTP 200 with SaoPay's own acknowledgement body (`RspCode "97"`), because that is the provider's protocol
D) HTTP 500

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 7; test `A_forged_SaoPay_IPN_is_answered_97_and_pays_nothing`.
</details>

**A10.** Where does the HMAC secret for SaoPay come from?
A) Configuration (`Payments:SaoPay:SecretKey` via user-secrets or the environment variable `Payments__SaoPay__SecretKey`); without it the provider is not wired and its URL answers 404
B) A constant in SaoPaySignature
C) The request itself
D) appsettings.json committed to git

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 4.
</details>

**A11.** SaoPay answers a refund with code "91" (bank busy). What does the ACL turn it into, and what happens next?
A) A TimeoutException; it is retried
B) A PaymentRefusedException; nothing is retried
C) A PaymentGatewayUnavailableException, which the unchanged Lab 25 RetryingPaymentGateway retries
D) It is ignored

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 3; 💥 4.
</details>

**A12.** Why does `SaoPayClient` turn `HttpClient.Timeout` into a `TimeoutException` and NOT into `PaymentGatewayUnavailableException`?
A) Timeouts are rare
B) The retry decorator cannot catch TimeoutException
C) After a timeout we do not know whether the refund was paid, so it must not be retried automatically (Lab 25); unavailable means nothing happened
D) TimeoutException is faster to throw

<details><summary>Answer</summary>

**C.** 📖 🛠️ step 5; 🎤 7.
</details>

**A13.** Why is `SaoPayPaymentGateway` registered as TRANSIENT rather than singleton?
A) It depends on a typed HttpClient (`SaoPayClient`), which is transient; capturing it in a singleton would stop it from picking up DNS changes
B) Scrutor's Decorate requires transient
C) To create a new HMAC key per call
D) Singletons cannot implement interfaces

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 5; 📚 IHttpClientFactory.
</details>

**A14.** What do the SaoPay refund tests use instead of the real SaoPay API?
A) A fake SaoPay server written as an `HttpMessageHandler`: it checks the request the way SaoPay would (signature, x100, merchant) and answers scripted codes
B) WireMock in a container
C) A mocked IPaymentGateway
D) The SaoPay sandbox

<details><summary>Answer</summary>

**A.** 📖 🛠️ step 8; 🎤 8.
</details>

**A15.** What does the test `Two_providers_two_languages_one_meaning` demonstrate?
A) That SaoPay and ViXanh share an API
B) Two notifications that look nothing alike (GET, "00", x100, HMAC-SHA512 vs JSON, "SUCCESS", plain VND, HMAC-SHA256) produce the same order id and amount inside ShopFlow
C) That ViXanh is faster
D) That signatures are optional

<details><summary>Answer</summary>

**B.** 📖 🛠️ step 6.
</details>

**A16.** Break & Fix 1 reads `sp_ResponseCode == "00"` directly in the endpoint. Which of these did NOT happen?
A) Every Ordering domain test failed
B) ViXanh payments were never recorded
C) The architecture test caught the endpoint using SaoPay's types
D) A forged SaoPay IPN paid the order

<details><summary>Answer</summary>

**A.** 📖 💥 1: four tests failed — the architecture rule, an API convention test and two notification API tests; the domain tests stayed green.
</details>

**A17.** Break & Fix 2 removes the ÷100. Why does no customer get an order marked paid with the wrong amount?
A) The translator catches it
B) The aggregate still enforces that the amount received equals the amount due (`order.amount_mismatch`), so the order stays AwaitingPayment
C) SaoPay rejects it
D) The signature fails

<details><summary>Answer</summary>

**B.** 📖 💥 2: the domain rule from Lab 21 is the safety net; the ACL keeps the bug in one function.
</details>

**A18.** Why does the architecture rule look at the OUTERMOST declaring type instead of skipping compiler-generated types?
A) To make the test faster
B) An async method's body compiles into a nested state machine (`<Handle>d__N`); skipping those types would miss code like Break & Fix 1 inside an async endpoint
C) Nested types cannot reference other assemblies
D) NetArchTest requires it

<details><summary>Answer</summary>

**B.** 📖 💥 1 (first version missed it); 🧯 last row.
</details>

## Part B — From the 📚 links

**B1.** According to the Azure *Anti-Corruption Layer pattern*, who first described the pattern?
A) Eric Evans in Domain-Driven Design
B) Microsoft's eShop team
C) Martin Fowler in PoEAA
D) The Gang of Four

<details><summary>Answer</summary>

**A.** 📖 [Anti-Corruption Layer pattern — Azure Architecture Center](https://learn.microsoft.com/en-us/azure/architecture/patterns/anti-corruption-layer).
</details>

**B2.** When does the Azure ACL page say the pattern might NOT be suitable?
A) When the legacy system is slow
B) When a migration happens in stages
C) When there are no significant semantic differences between the new and legacy systems
D) When the systems have different semantics

<details><summary>Answer</summary>

**C.** 📖 [Anti-Corruption Layer pattern — Azure Architecture Center](https://learn.microsoft.com/en-us/azure/architecture/patterns/anti-corruption-layer).
</details>

**B3.** Which trade-offs of an ACL does the Azure page list?
A) It removes the need for testing
B) It makes the legacy system read-only
C) It may add latency to calls between the two systems, and it is an extra service to manage, scale and monitor
D) It forces both systems to share a database

<details><summary>Answer</summary>

**C.** 📖 [Anti-Corruption Layer pattern — Azure Architecture Center](https://learn.microsoft.com/en-us/azure/architecture/patterns/anti-corruption-layer).
</details>

**B4.** What does the Azure ACL page recommend about the layer and trust boundaries?
A) Because the layer crosses trust boundaries, enforce input validation and sanitization there, and plan observability (correlation IDs, structured logging)
B) Skip validation because the legacy system is trusted
C) Disable logging for performance
D) Put business rules in the layer

<details><summary>Answer</summary>

**A.** 📖 [Anti-Corruption Layer pattern — Azure Architecture Center](https://learn.microsoft.com/en-us/azure/architecture/patterns/anti-corruption-layer).
</details>

**B5.** According to Fowler's *Gateway*, what logic should a gateway contain?
A) Caching and retry only
B) Nothing; it is a pure interface
C) All business logic that involves the external system
D) Only the logic that translates between domestic and foreign concepts; logic built on top belongs in the gateway's clients

<details><summary>Answer</summary>

**D.** 📖 [Gateway — Martin Fowler](https://martinfowler.com/articles/gateway-pattern.html).
</details>

**B6.** How does Fowler distinguish a Gateway from a Facade?
A) A facade is usually written by the provider of a service for general use; a gateway is written by the client for its own particular use
B) They are the same
C) A facade always talks over HTTP
D) A gateway always wraps a database

<details><summary>Answer</summary>

**A.** 📖 [Gateway — Martin Fowler](https://martinfowler.com/articles/gateway-pattern.html).
</details>

**B7.** What does Fowler say about using a gateway just to make it easier to swap the external system later?
A) It is the main reason to use one
B) It is forbidden
C) It only applies to databases
D) It is hardly ever a reason on its own; encapsulating the awkward foreign API is justification enough

<details><summary>Answer</summary>

**D.** 📖 [Gateway — Martin Fowler](https://martinfowler.com/articles/gateway-pattern.html).
</details>

**B8.** According to refactoring.guru, how does Adapter differ from Facade?
A) Adapter defines a new, simpler interface for a whole subsystem
B) Adapter makes an existing interface usable and usually wraps one object; Facade defines a new, simpler interface for a whole subsystem
C) Facade wraps exactly one object
D) They are identical

<details><summary>Answer</summary>

**B.** 📖 [Adapter — refactoring.guru](https://refactoring.guru/design-patterns/adapter).
</details>

**B9.** Which drawback of Facade does refactoring.guru warn about?
A) It cannot be tested
B) It can become a god object coupled to all classes of an app
C) It forbids subsystem classes from talking to each other
D) It always requires multiple inheritance

<details><summary>Answer</summary>

**B.** 📖 [Facade — refactoring.guru](https://refactoring.guru/design-patterns/facade).
</details>

**B10.** Why does Stripe's webhook guide insist on verifying the `Stripe-Signature` header?
A) To make delivery faster
B) Without it, an attacker could send fake events to your endpoint to trigger actions such as fulfilling orders
C) Because Stripe needs the response signed
D) Because Stripe events are encrypted

<details><summary>Answer</summary>

**B.** 📖 [Receive Stripe events in your webhook endpoint — Stripe Docs](https://docs.stripe.com/webhooks).
</details>

**B11.** What does Stripe's webhook guide say about duplicate events?
A) Use the `created` timestamp to drop duplicates
B) They never happen
C) Your endpoint can receive the same event more than once; guard against it by logging the event IDs you have processed and skipping those already logged
D) Return an error so Stripe stops sending

<details><summary>Answer</summary>

**C.** 📖 [Receive Stripe events in your webhook endpoint — Stripe Docs](https://docs.stripe.com/webhooks).
</details>

**B12.** What does Microsoft's documentation say `CryptographicOperations.FixedTimeEquals` takes time proportional to?
A) The values of the bytes
B) The number of matching bytes
C) Nothing; it is constant for all inputs
D) The length of the sequences, not their values — it only short-circuits when the lengths differ

<details><summary>Answer</summary>

**D.** 📖 [CryptographicOperations.FixedTimeEquals — .NET API](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.cryptographicoperations.fixedtimeequals).
</details>
