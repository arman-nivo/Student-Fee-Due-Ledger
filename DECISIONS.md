# Decisions

The brief does not answer every question. This file lists every point where it was ambiguous or
silent, what was decided, why, what the trade off is, and what would change in production.

---

## 1. A student belongs to the branch where they enrolled

**The brief:** "Student কোনো একটা branch-এ গিয়ে একটা program-এ ভর্তি হয়" - a student goes to
one branch and enrols in a program. The bonus report is "একটা branch-এ ভর্তি হওয়া সব
student-এর মোট due", the total due of all students **enrolled at** a branch.

**Decision:** `students.branch_id` stores the branch of the enrolment. It is separate from the
branch of a payment - a student may pay at any counter of any branch, and every payment keeps
its own branch.

**Why:** The bonus report can only be built if the enrolment branch is known, and the enrolment
branch is exactly what the brief describes.

**Trade off:** A student can only be enrolled once (one branch, one program). A student who
changes branch or wants a second program needs a second enrolment, which then has its own fee
snapshot. In production I would model "enrolments" as its own entity with a status, so that a
student can hold several enrolments and a transfer is a new record instead of an update.

---

## 2. How the discount is split over the courses

**The brief:** only the **total** discount is defined: "মোট discount = মোট fee ×
discountPercent ÷ ১০০, পূর্ণটাকায় round করা. ঠিক .৫ হলে উপরে যাবে". The UI has to show a
course wise fee, discount and payable.

**Decision:** the total is rounded **once** and then split over the courses with the largest
remainder method: every course gets `floor(fee × percent ÷ 100)` and the remaining taka go to
the courses with the biggest fractional part (ties broken by the course order).

**Why:** rounding every course on its own would break the total - 875 and 875 Taka at 10% give
88 + 88 = 176, but the rule says the total is 175. The largest remainder method is the standard
way to split an integer total without losing or inventing a taka, and it guarantees that the
course wise parts add up to the total exactly.

**Trade off:** the split is not "fair" in the sense of being proportional for every course, it is
only proportional up to one taka. With 15,000 and 18,000 Taka courses at 15% the split is
2,250 / 2,700, which happens to be exact; with 875 and 1,000 Taka at 10% one course carries one
taka more. A per course rounding would be simpler to explain but would contradict the total rule
of the brief.

---

## 3. The receipt number format

**The brief:** 10 digits, the number has to show which branch it belongs to, the sequence has to
be continuous, no number may be skipped or given twice - "একসাথে অনেক payment এলেও, বা কিছু
payment ব্যর্থহলেও এই নিয়ম ভাঙবে না".

**Decision:** `receipt = branchCode × 10,000,000 + sequence`, printed as 10 digits.
The branch code is a 3 digit number (1…999) that is assigned when the branch is created, the
sequence counts from 1 inside the branch. So `0010000042` is receipt 42 of branch 001.

**Why:** it satisfies all three requirements at once - ten digits, the branch is readable from
the number, and the per branch sequence is continuous. A three digit branch code leaves room for
999 branches, and seven digits leave room for 9,999,999 receipts per branch, which is far beyond
what a counter will ever need.

**Trade off:** a receipt number is only unique per branch prefix, not globally - two branches can
hold the same sequence. That is intentional, because the branch code is part of the number. If a
global uniqueness were wanted, the branch code would have to be part of the sequence itself,
which would make the numbers much longer.

---

## 4. How the receipt sequence stays gap free

**Decision:** the counter lives in `branches.next_receipt_seq` and is incremented **inside the
payment transaction** while the branch row is locked with `SELECT … FOR UPDATE`.

**Why:** a PostgreSQL `SEQUENCE` is not transactional - `nextval` is not rolled back, so a
failed payment would burn a number and the audit would see a gap. A counter in a locked row is
rolled back together with the payment, so a failed or rejected payment never consumes a number.
The unique index `uq_payments_branch_receipt` is the second line of defence.

**Trade off:** the payments of one branch are serialised on that row. That is exactly what a
counter needs - one receipt after the other - and it is not a bottleneck in practice (see the
load test). In production I would keep this design and only move to a partitioned sequence if a
single branch ever needed more than the measured throughput.

---

## 5. A reversal is a new record, not a flag on the payment

**The brief:** "Payment মোছা বা বদলানো যাবে না, ভুল হলে reverse করতে হবে."

**Decision:** `payment_reversals` is a separate table with `payment_id` unique. The payment
row keeps its original amount, receipt number and `receivedAt` forever.

**Why:** the payment itself is never modified, so the audit trail shows what was really written
at the counter. The unique index is what guarantees "a payment is reversed at most once" - the
second attempt gets a 409 from the database, not from a check that could race.

**Trade off:** every "is this payment reversed" question has to join two tables. The student
queries do that with a `NOT EXISTS` sub query, which PostgreSQL turns into an anti join, so the
cost is small. A `reversed_at` column on the payment would be faster to read but would mean
writing to the payment row.

---

## 6. Which day a payment and a reversal belong to

**The brief:** "Collection report-এ payment গোনা হবে তার receivedAt-এর দিনে. Reversal গোনা হবে
যেদিন reverse করা হয়েছে সেদিনে, মূল payment-এর branch-এ. তাই পরে reverse হলেও কোনো দিনের
report বদলাবে না."

**Decision:** exactly as written. The report of a day sums the payments `receivedAt` of that day
and subtracts the reversals `reversed_at` of that day, both in the branch of the payment. A
payment received on day 1 and reversed on day 5 is still counted as collected on day 1, and day 5
shows the reversal.

**Why:** a closed day must not change afterwards - that is the point of the rule. The cash of day
1 was counted with that receipt on day 1, and the correction is a separate event with its own
date.

**Trade off:** the net of day 1 does not show the later reversal, so the two days do not add up to
the current state of the student. The report therefore shows three numbers - collected,
reversed, net - and the student page always shows the current due. In production I would add a
"cash reconciliation" view that can mark a day as closed and show the open differences.

---

## 7. "Day" means a Bangladesh day, always

**Decision:** the day boundary is a fixed UTC+06:00 offset. A report for 2026-01-02 selects
`received_at >= 2026-01-01T18:00:00Z AND received_at < 2026-01-02T18:00:00Z`.

**Why:** Bangladesh has observed UTC+06:00 without daylight saving since 2009, so the fixed
offset is exact and it does not depend on the tz database of the server. The day is converted to
a UTC range instead of a SQL date expression, which keeps the query index friendly
(`ix_payments_branch_received_at`).

**Trade off:** if Bangladesh ever introduces daylight saving, the offset has to change. The
conversion is in one place (`DhakaTime`), so it would be a small change. The UI converts every
timestamp with `Asia/Dhaka` through dayjs, so the browser always shows the local time of the
cashier, whatever timezone the computer is set to.

---

## 8. The money cannot be booked in the future

**Decision:** `receivedAt` in the future is rejected with 422. A tolerance of 60 seconds is
allowed for clock differences between instances.

**Why:** the brief says "receivedAt ভবিষ্যতের হতে পারবে না". A small tolerance keeps a
misconfigured server from rejecting legitimate payments when several instances have slightly
different clocks.

**Trade off:** with the tolerance a payment can be booked up to one minute in the future, which
would land in tomorrow's report if it happens right at midnight. If that matters, the tolerance
should be zero and the servers should run NTP.

---

## 9. Double clicking must not take the money twice

**Decision:** two layers. The UI disables the button while the request is running, and every
payment and reversal sends an `Idempotency-Key` header (a UUID that is kept for the life of
the form and replaced after a success). The database has a unique index on
`(student_id, idempotency_key)`.

**Why:** the button state alone cannot survive a retry, a flaky network or a double click that
lands while the first request is still in flight. The unique index is the real guarantee: the
second request finds the existing payment and answers 200 with the original receipt instead of
booking the money again.

**Trade off:** the idempotency keys stay in the table forever. In production they would get a
retention job, and the unique index would be partial (`WHERE idempotency_key IS NOT NULL`) -
which it already is.

---

## 10. ORM, schema and migrations

<<<<<<< HEAD
**Decision:** EF Core 10 with Npgsql, snake_case column names, one initial migration, applied on
startup with a retry loop. The project was upgraded from EF Core 8 to EF Core 10.
=======
**Decision:** EF Core 8 with Npgsql, snake_case column names, one initial migration, applied on
startup with a retry loop.
>>>>>>> origin/main

**Why:** EF Core is the default ORM for .NET, the migrations give the reviewer a readable schema
history, and applying them on startup means "clone, run, works" without a separate migration
step.

**Trade off:** applying migrations on startup needs write access to the database at boot, which
is not allowed in some managed setups. For those, `dotnet ef database update` should run as a
release job instead; the code already supports that by skipping the automatic migration.

---

## 11. What is cached in Redis

**Decision:** only the setup data (branches, programs with their courses) and the report
aggregates (daily collection, due per program). Everything else is read from PostgreSQL.

**Why:** the cached data is read often and changes rarely, and a stale branch list or program
list is not a money problem. The receipt counter, the idempotency keys and the dues are money
and are therefore never cached - they have to be read inside the locked transaction, and a cache
could not be trusted to be consistent with the transaction that writes it.

**Trade off:** the student list is not cached, so it reads from the database on every search.
With a large number of students this would need a cache with an invalidation on every payment.
Every cache call fails soft, so a Redis outage slows the app down but never corrupts anything,
and `GET /health` shows the state of Redis.

---

## 12. The automatic database retry is switched off

**Decision:** `EnableRetryOnFailure` is not enabled.

**Why:** EF Core's retrying execution strategy cannot be combined with a user initiated
transaction - it throws as soon as a transaction is started. The alternative is to wrap every
transaction in `CreateExecutionStrategy()`, which would re-run the whole transaction on a
transient error. For a money transaction that is exactly the behaviour that needs to be thought
about twice: the retry is safe here because of the idempotency key and the row locks, but the
simpler and more predictable option was to keep the transactions plain.

**Trade off:** a transient connection error surfaces as an error to the cashier instead of being
retried silently. The UI shows a clear message and the cashier can press the button again -
which is safe, because the idempotency key makes the second attempt the same request.

---

## 13. Search, validation and other small things

* **Search:** one `?search=` parameter that matches the name **or** the mobile number, case
  insensitive, partial match. Two separate parameters would be more explicit, but the brief says
  "নাম বা মোবাইল দিয়ে খোঁজা যাবে" - one search box for both.
* **Mobile number:** must be 11 digits starting with 01. The brief does not say, and being too
  strict would block real numbers.
* **Name:** at least 2 characters. The minimum is a guess to catch empty input, nothing more.
* **Payment of zero or a negative amount:** 400 (invalid input). More than the due: 422 (business
  rule), exactly as the brief demands.
* **A student can only pick courses of the chosen program:** otherwise the fee snapshot would mix
  two programs.
* **No delete endpoints.** Branches and programs are referenced by money records, so they cannot
  be deleted. In production they would get an `is_active` flag instead of disappearing.
* **Pagination:** the student list returns everything. The brief does not ask for it and the
  institute has thousands of students, not millions. In production this would be the first thing
  to add, together with a server side sort.
* **Payment timestamp in the UI:** the optional date time field is interpreted as Dhaka wall clock
  time and converted to UTC before it is sent, so the value the cashier types is the value that
  is stored.
* **Hash routing in the frontend** (`#/students/...`): the built app works from any static host
  or file path without a server rewrite rule.
* **The branch picker of the UI** lives in the header and is remembered in `localStorage`. It
  is the default branch for enrolment, payments, the collection report and the due report.

---

## 14. What would change in production

1. **Identity.** There is no login, as the brief asks. In production every payment would carry
   the id of the cashier who took the money, and the setup screens would be behind an admin role.
   The branch picker would then be a default instead of the only context.
2. **Audit of the setup.** Changing a fee or creating a branch is as sensitive as a payment.
   Those changes would get the same audit trail as the money movements.
3. **Receipt printing.** The receipt number exists to be handed over and to be checked later.
   A printable receipt with the branch, the student and the amount would be the obvious next
   feature.
4. **Cash reconciliation.** A branch manager marks a day as closed and the system compares the
   counted cash with the report; the difference becomes a "short/over" record.
5. **Connection pooling.** With several instances, PgBouncer in transaction mode is needed, and
   the application would have to keep its transactions short.
6. **Reporting at scale.** The collection report is a range query over one index today. With
   millions of payments a daily summary table (branch, day, amount) maintained by the same
   transaction would answer the report in constant time.
7. **Observability.** A metric for the gap between the receipt counter and the number of
   receipts, a metric for rejected overpayments, and an alert on any gap - that is what an
   auditor would look at first.
8. **Idempotency keys and old data.** A retention job for idempotency keys, and archiving
   instead of deleting anything.
