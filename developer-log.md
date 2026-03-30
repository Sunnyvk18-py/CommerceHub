# Developer Log — CommerceHub

## Contents

- [AI Strategy](#ai-strategy)
- [Phase-Based Development Workflow](#phase-based-development-workflow)
- [Sample Prompt — How I Instructed Cursor](#sample-prompt--how-i-instructed-cursor)
- [Human Review — Corrections to AI Output](#human-review--corrections-to-ai-output)
- [Verification](#verification)
- [Concurrency Safety Verification](#concurrency-safety-verification)
- [Design Decision — Health Check Endpoint](#design-decision--health-check-endpoint)

## Overview

This log documents how I used AI tools to build the CommerceHub
microservice assessment. My approach was to direct the AI as an
architect directs a team — I made every design decision, defined
every constraint, and caught every error. The AI generated code
based on my specifications.

Tools used:
- Claude (suggestions on structure, trade-offs, and what to watch for — I chose what to adopt)
- Cursor (code generation inside the project from my prompts)

---

## AI Strategy

I broke the entire build into numbered phases before writing any code.
Each phase had a defined scope and explicit boundaries.

Before each Cursor prompt I provided:
- The exact file to modify
- The exact method signature to implement
- The MongoDB operation required
- What exceptions to throw and when
- An explicit list of what NOT to touch

Every prompt had a Rules section. This prevented the AI from
over-engineering, jumping ahead, or modifying unrelated files.

## Phase-Based Development Workflow

1. Architecture design only — no code written
2. Project structure and folder setup
3. Infrastructure wiring (MongoDB, RabbitMQ, DI, settings)
4. Models, DTOs, interfaces, and event contracts
5. Repository and service implementations — one method at a time
6. Unit tests
7. Docker, cleanup, and documentation

---

## Sample Prompt — How I Instructed Cursor

Every Cursor prompt I wrote followed this exact structure.
Here is a real example from Phase 5 — implementing the atomic
stock decrement:

**Prompt sent to Cursor:**

```
"Implement the stock decrement method in ProductRepository.

Requirements:
- Use a single atomic MongoDB operation
- The operation must check stock is sufficient AND 
  decrement it in one step
- No read-then-write pattern — that causes race conditions
- Return true if the operation succeeded
- Return false if stock was insufficient or product not found
- Do not modify any other method in the file"
```

Why this structure worked:

- Single method, single file, single responsibility
- The intent was specified clearly — no read-then-write,
  atomic only — leaving no room for the AI to choose
  the wrong pattern
- The Rules section explicitly blocked common AI mistakes
- The build verification step caught errors immediately
- Each prompt built on the previous confirmed working state

This pattern was repeated for every method in the codebase.

---

## Human Review — Corrections to AI Output

Below are four concrete cases where the AI output was wrong or
incomplete. I caught each one, specified the fix, and verified
the behavior before treating the phase as done.

### Audit 1 — Duplicate ProductId in Checkout (Logic Bug)

During live testing I submitted a checkout request with the same
productId appearing twice in the items array. The AI-generated
CheckoutAsync processed each line separately, creating two order
items for the same product instead of consolidating them.

Stock math was technically correct but the order document contained
duplicate entries which would cause data integrity issues and a
confusing response for API consumers.

I directed the fix: group request items by productId and sum
quantities before processing. One line item per product in the
final order regardless of how the request was structured.

Result after fix:
- Duplicate products consolidated into single line item
- Stock reduced by total combined quantity
- TotalPrice remained correct
- Order response structure clean and consistent

Test that proved it:
Checkout request with same productId twice at quantity 1 each.
Before fix: order returned with 2 identical line items.
After fix: order returned with 1 line item at quantity 2.

---

### Audit 2 — Missing Status Field on UpdateOrderRequest

After implementation was complete I ran a full audit and found that
UpdateOrderRequest had no Status property. The service had a Shipped
guard that checked existing order status, but there was no way for
an API caller to ever set an order to Shipped. The guard was dead
code that could never trigger.

The assignment explicitly states updates must be blocked if status
is already Shipped — which implies the PUT endpoint is how you
transition to Shipped in the first place.

I directed the fix: add Status field to UpdateOrderRequest with
regex validation restricting values to Confirmed or Shipped, and
apply it in the service.

Result after fix:
- PUT with status Shipped returned updated order with Shipped status
- Second PUT on same order returned 400 Bad Request
- Error message: "Cannot update a Shipped order"

---

### Audit 3 — Swagger Broken in Docker

The AI wrote Swagger registration inside an IsDevelopment() guard
in Program.cs. Docker runs in Production environment by default.
A reviewer running docker-compose up and navigating to
localhost:5000/swagger would get a 404 with no explanation.

I caught this during pre-Docker review and directed the fix:
remove the environment gate so Swagger is always available.

Result after fix:
Swagger responds correctly at localhost:5000/swagger in both
Development and Production environments.

---

### Audit 4 — Leftover Scaffold Endpoints in Swagger

After implementing the 4 required endpoints the scaffolded
placeholder methods were still present in both controllers.
A reviewer opening Swagger would see endpoints returning strings
like "Orders list placeholder" alongside real endpoints.

I directed removal of all placeholder methods while keeping
only the 4 implemented endpoints.

Result after fix:
Swagger shows exactly 4 endpoints. Nothing else.

---

## Verification

### AI-Assisted Test Generation

I prompted Claude to identify every possible failure mode
of CheckoutAsync before writing any tests. The prompt was:

"What are all the ways CheckoutAsync could fail? List every
failure mode including edge cases and concurrency scenarios."

Claude returned this list:
- Product not found
- Insufficient stock at pre-check
- Stock passes pre-check but atomic decrement fails
  (race condition)
- RabbitMQ publish fails after order is created
- Invalid product ID format
- Empty items list
- Duplicate product IDs in the same request

I kept these as test cases:
- Product not found → KeyNotFoundException
- Insufficient stock → InvalidOperationException
- Decrement returns false → InvalidOperationException
- Valid request → confirmed order with correct TotalPrice
- Event published exactly once on success

I skipped these and documented why:
- RabbitMQ failure after order creation → this is the
  dual-write limitation documented in Known Limitations.
  Testing it requires stopping RabbitMQ mid-request which
  is an integration test, not a unit test.
- Empty items list → covered by DTO validation tests
  in the Validation folder, not service layer.

The race condition test case was one I had not planned
explicitly. Claude surfacing it led directly to
CheckoutAsync_DecrementReturnsFalse_ThrowsInvalidOperationException
— the test that proves the atomic operation handles
concurrent stock exhaustion correctly.

18 tests total — all passing:
- Validation logic (DataAnnotations on checkout DTOs: quantity ≤ 0, empty items list; plus insufficient stock in service tests)
- Stock decrement correctness (happy path and race condition)
- Event emission (PublishAsync called exactly once on success)
- Error paths (product not found, order not found, shipped guard,
  invalid ObjectId format)

All tests run without infrastructure — repositories and publisher
fully mocked with Moq.

---

### Concurrency Safety Verification

During review I confirmed the stock adjustment logic used a single
atomic FindOneAndUpdateAsync operation with a compound filter:

  Id == productId AND StockQuantity >= Math.Abs(adjustment)

Without the second condition, concurrent requests could both pass
the stock check and both decrement, producing negative stock values.

I enforced this filter pattern across both DecrementStockAsync
and AdjustStockAsync before treating the implementation as correct.

Verified by: submitting negative adjustments exceeding available
stock. Result: 400 Bad Request every time. MongoDB confirmed stock
value unchanged.

To prove the atomic stock operation works under real concurrent
load, I ran a live race test against the running Docker environment.

Setup:

- Set one product `stockQuantity` to `1`
- Fired two simultaneous `POST /api/orders/checkout` requests
  for the same product with quantity `1`

Result:

| Request | HTTP Status | Outcome |
|---------|-------------|---------|
| First   | 201 Created | Order created, stock decremented |
| Second  | 400 Bad Request | "Stock reservation failed. Please retry." |

MongoDB after both requests: `stockQuantity = 0` (not -1)

This proves the `FindOneAndUpdateAsync` compound filter prevents
double-selling. The second request found `stockQuantity` already 0,
failed the `Gte` filter, returned null, and the service correctly
rejected it.

A two-step read-then-write pattern would have allowed both requests
to pass the stock check and produce `stockQuantity = -1`. The atomic
operation makes that impossible.

---

### Live API Verification

After Docker was confirmed running I tested every failure case
manually through Swagger:

| Test | Expected | Result |
|------|----------|--------|
| Checkout valid request | 201 with order | Passed |
| Checkout product not found | 404 | Passed |
| Checkout insufficient stock | 400 | Passed |
| Checkout duplicate productIds | consolidated items | Passed |
| GET valid order id | 200 with order | Passed |
| GET invalid id format | 400 | Passed |
| GET missing order | 404 | Passed |
| PUT update to Shipped | 200 status=Shipped | Passed |
| PUT on Shipped order | 400 blocked | Passed |
| PATCH stock positive | 200 stock increased | Passed |
| PATCH stock negative exceeds stock | 400 | Passed |

---

### One-Step Docker Verification

Final verification: clean docker-compose up --build from zero state.

- MongoDB started and passed healthcheck
- RabbitMQ started and passed healthcheck
- mongo-seed inserted 3 products and exited cleanly
- API connected to both services on first attempt
- Swagger live at localhost:5000/swagger
- Checkout worked end-to-end immediately with seed data

No manual steps required at any point.

---

### Known Limitation — Multi-Item Partial Failure

Each product stock decrement is atomic at the individual document
level. However a multi-item checkout across several products is not
a single MongoDB transaction. If the second decrement fails after
the first succeeds, the first product's stock remains decremented
with no order created.

This is a known tradeoff. MongoDB transactions require a replica set
which is out of scope for this assessment. The assignment requires
atomic stock updates per product — which is fully implemented. A
production system would address this with a transactional outbox
pattern or saga orchestration.

If RabbitMQ is unavailable after order creation the order persists in
MongoDB but no event is emitted. This dual-write limitation is
documented and would be addressed with an outbox pattern in production.

---

### Design Decision — Health Check Endpoint

I deliberately excluded a MongoDB health check endpoint from the API.

ASP.NET Core health check middleware exists for this purpose in
production systems. However it was out of scope for this assessment.

Docker Compose already handles this responsibility — the mongodb
and rabbitmq services both have healthcheck configurations, and the
api service uses depends_on with condition: service_healthy. The API
will not start until both infrastructure services pass their health
checks.

This was a conscious decision to use the right tool for the job
rather than adding an endpoint that duplicates existing infrastructure
behavior.

---

Last verified: March 30 2026  
Repository: https://github.com/Sunnyvk18-py/CommerceHub
