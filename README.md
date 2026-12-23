# Student Fee & Due Ledger

A branch wise fee collection ledger for a training institute.

An IT training institute runs several **branches** (counter locations) and several **programs**
(a batch, e.g. "Web Development - Spring 2027 Batch"). Every program contains **courses** with
their own fee. A student enrols at one branch, picks one or more courses of a program and may
get a percentage discount. Afterwards the student pays at any counter of any branch, in one or
more instalments, and every payment gets a **receipt number**. A mistake cannot be deleted - it
is **reversed** with a reason. At the end of the day every branch reconciles its cash with a
**daily collection report**.

The system has to survive the admission season, where many cashiers take payments for the same
student at the same time, and it has to keep the receipt numbers of a counter continuous - a
missing receipt number is treated by an auditor as a sign that money was moved.

| | |
|---|---|
| Backend | C# / .NET 10, ASP.NET Core Web API, EF Core 10, PostgreSQL, Redis |
| Frontend | React 18 + TypeScript, Vite, Ant Design 5 |
| Tests | xUnit (unit + integration against a real PostgreSQL), Vitest, bash smoke test, Node load test |

---

## Screens

| | |
|---|---|
| ![Setup](docs/screenshots/setup.png) | ![Enrollment](docs/screenshots/enrollment.png) |
| Setup: branches, programs, course fees | Enrollment with the live course wise calculation |
| ![Students](docs/screenshots/students.png) | ![Student details](docs/screenshots/student-details-paid.png) |
| Student list with search | Student details after a payment of 15,000 Taka |
| ![Collection](docs/screenshots/collection.png) | ![Due report](docs/screenshots/due-report.png) |
| Daily collection report | Bonus: due of a branch, grouped by program |

---

## Run it

<<<<<<< HEAD
=======
### One command

If PostgreSQL and Redis are installed on the machine:

```bash
bash scripts/run-local.sh
```

It starts PostgreSQL, Redis, the API on <http://localhost:8080> and the UI on
<http://localhost:5173>, applies the migrations and prints where everything lives.
`bash scripts/run-local.sh stop` stops the API and the UI again, `status` shows what is
running. Logs land in `run/api.log` and `run/frontend.log`.

### Step by step: the backend only (macOS)

**1. Install what it needs**

```bash
# .NET 10 SDK  ->  https://dotnet.microsoft.com/download/dotnet/10.0
brew install --cask dotnet-sdk        # or download the .pkg from the link above
brew install postgresql@16 && brew services start postgresql@16
brew install redis         && brew services start redis
```

**2. Create the database**

```bash
psql postgres -c "ALTER USER postgres PASSWORD 'postgres';"
createdb student_fee_ledger
```

Homebrew makes *your* macOS user the superuser, so the `ALTER USER` line is what lets the app
connect as `postgres`. If your PostgreSQL runs on another port, change `Port=5432` in the
connection string below.

**3. Start the API**

```bash
cd backend
export POSTGRES_CONNECTION="Host=localhost;Port=5432;Database=student_fee_ledger;Username=postgres;Password=postgres"
export REDIS_CONNECTION="localhost:6379"
dotnet run --project src/StudentFeeLedger.Api
```

You should see `Now listening on: http://0.0.0.0:8080`. The first start applies the
migrations and inserts the demo data (2 branches, 2 programs, 4 students).

**4. Check that it works**

```bash
curl http://localhost:8080/health
# {"status":"ok","postgres":"up","redis":"up","utcNow":"..."}
open http://localhost:8080/swagger
```

**5. The UI, in a second terminal**

```bash
cd frontend
npm install
npm run dev          # -> http://localhost:5173
```

**If something goes wrong**

| Message | What to do |
|---|---|
| `You must install .NET 10.0 to run this application` | Only a newer SDK is installed. Install the .NET 10 SDK, or run it with `DOTNET_ROLL_FORWARD=Major dotnet run --project src/StudentFeeLedger.Api` |
| `Connection refused` on port 5432 | PostgreSQL is not running: `brew services start postgresql@16` |
| `password authentication failed for user "postgres"` | Step 2's `ALTER USER` line was skipped |
| `Address already in use` on 8080 | Another process has the port: `ASPNETCORE_URLS=http://localhost:8081 dotnet run --project src/StudentFeeLedger.Api` |
| `redis: Connection refused` | Redis is not running: `brew services start redis` |

>>>>>>> origin/main
### With Docker (everything at once)

```bash
git clone <this repository>
cd student-fee-ledger
docker compose up --build
```

* API: <http://localhost:8080>  (Swagger UI: <http://localhost:8080/swagger>)
* UI: <http://localhost:5173>

<<<<<<< HEAD
=======
If a port on your machine is already taken (a local PostgreSQL on 5432 is common), move it
without editing the file:

```bash
POSTGRES_PORT=55432 REDIS_PORT=6380 API_PORT=8080 UI_PORT=5173 docker compose up --build
```

**If the image build fails with `NETSDK1064` or a missing package:** a stale `bin/` or
`obj/` folder was copied into the image. Both `backend/.dockerignore` and
`frontend/.dockerignore` keep those folders out, so pull the latest version before trying
again.

>>>>>>> origin/main
### Without Docker

You need PostgreSQL and Redis running locally.

```bash
# 1. database
createdb student_fee_ledger

# 2. backend
cd backend
export POSTGRES_CONNECTION="Host=localhost;Port=5432;Database=student_fee_ledger;Username=postgres;Password=postgres"
export REDIS_CONNECTION="localhost:6379"
dotnet run --project src/StudentFeeLedger.Api
# -> http://localhost:8080

# 3. frontend (second terminal)
cd frontend
npm install
npm run dev
# -> http://localhost:5173
```

The backend applies its EF Core migrations on start. On an empty database it also creates a small
demo data set (two branches, two programs, four students) so the UI can be explored immediately -
set `SEED_DEMO_DATA=false` to start completely empty.

### Environment variables

| Variable | Default | Meaning |
|---|---|---|
| `POSTGRES_CONNECTION` | `Host=localhost;Port=5432;Database=student_fee_ledger;Username=postgres;Password=postgres` | PostgreSQL connection string. A `postgres://user:pass@host/db` URL also works. |
| `REDIS_CONNECTION` | `localhost:6379` | Redis connection string. A `redis://host:port` URL also works. |
| `ASPNETCORE_URLS` | `http://0.0.0.0:8080` | Where the API listens. |
| `SEED_DEMO_DATA` | `true` | Insert the demo data into an empty database. |
| `CACHE_KEY_PREFIX` | `sfl:v1` | Namespace for the Redis keys, so several environments can share one Redis. |
| `VITE_API_BASE_URL` (frontend) | `http://localhost:8080` | Backend URL the browser talks to. |

---

## The rules the system implements

**Money.** Every amount is a whole Taka integer. `discountPercent` is between 0 and 100 with at
most two decimals.

**Discount.** `totalDiscount = round(totalFee × discountPercent ÷ 100)`, rounded to whole Taka
with half values rounded up (87.5 → 88). The total is rounded once, not every course, and the
total is then split over the selected courses with the largest remainder method so the course
wise parts add up to the total exactly.

**Fee snapshot.** The fee of a course is copied onto the student at enrolment time
(`student_courses.fee`). Changing a course fee later never changes the fee, discount, payable
or due of an already enrolled student.

**Due.** `due = totalPayable − sum(payments that are not reversed)`. Taking more than the due is
rejected with **422**, no matter how many cashiers do it at the same time.

**Receipt numbers.** Every receipt number has 10 digits: a 3 digit branch code plus a 7 digit
sequence that is continuous per branch, so a receipt always shows which branch issued it. The
sequence is handed out under a row lock inside the same transaction as the payment, therefore no
number is ever skipped or repeated - not even when a payment fails or when payments arrive in
parallel.

**Payments are never edited or deleted.** A mistake is corrected with a reversal, which is a
separate audit row with a reason. A payment can be reversed only once; a second attempt gets
**409**. The receipt number of a reversed payment is never handed out again.

**Collection report.** A payment is counted on the day it was received, a reversal is counted on
the day the reversal happened, in the branch of the original payment. A day means a
**Bangladesh day (Asia/Dhaka, UTC+6)** no matter which timezone the server or the cashier's
computer is in. Because of that, reversing a payment later never changes a report that was
already closed.

**No future timestamps.** `receivedAt` may be back dated (for a payment taken earlier on the same
day) but never in the future.

**Double click protection.** The UI sends an `Idempotency-Key` header with every payment and
reversal. The same key can only book the money once; a retry answers with the original receipt
instead of taking the money twice.

---

## API

| # | Method | Path | Purpose |
|---|---|---|---|
| 1 | POST | `/branches` | Create a branch |
| 2 | GET | `/branches` | All branches |
| 3 | POST | `/programs` | Create a program with its courses |
| 4 | GET | `/programs` | All programs, courses and current fees |
| 5 | PATCH | `/courses/{courseId}` | Change the fee of a course |
| 6 | POST | `/students` | Enrol a student |
| 7 | GET | `/students?search=` | All students with payable, paid and due (search by name or mobile) |
| 8 | GET | `/students/{studentId}` | Full account of one student |
| 9 | POST | `/students/{studentId}/payments` | Take money (`Idempotency-Key` header) |
| 10 | POST | `/payments/{paymentId}/reversal` | Reverse a payment (`Idempotency-Key` header) |
| 11 | GET | `/branches/{branchId}/collections?date=YYYY-MM-DD` | Daily collection report |
| + | GET | `/students/{studentId}/payments` | Payments of one student |
| + | GET | `/branches/{branchId}/due-report` | **Bonus**: total due of a branch, grouped by program |
| + | GET | `/health` | Liveness of the API, PostgreSQL and Redis |

Errors always come back as JSON with a message in Bangla that the cashier can act on:

```json
{
  "error": {
    "code": "AMOUNT_EXCEEDS_DUE",
    "message": "বাকি টাকা 500 টাকা, তার বেশি টাকা নেওয়া যাবে না।",
    "details": []
  }
}
```

---

## How the money stays correct

The interesting part of this assignment is not the CRUD, it is the concurrency. All of it is
handled by the database, so it also works when several instances of the app run side by side.

**One lock order, always.** `student → branch → payment`. Every write path takes the locks in
that order, which makes a deadlock impossible.

**Taking money** (`PaymentService.CreateAsync`, one transaction):

1. `SELECT … FROM students WHERE id = … FOR UPDATE` - the student row is locked first, so two
   cashiers working on the same student are serialised.
2. The due is calculated **after** the lock is held. Under `READ COMMITTED` the query then sees
   every payment that is already committed, so the second cashier sees the money the first one
   just took.
3. The amount is checked against the due; too much is rejected with 422 and the transaction is
   rolled back.
4. `SELECT … FROM branches WHERE id = … FOR UPDATE` - the branch row is locked and its counter
   is incremented in the same transaction as the payment. A rolled back payment therefore does
   not burn a receipt number, and two parallel payments can never get the same number.
5. The payment row is written and the transaction is committed. The counter increment and the
   payment commit together.

**Reversing** (`PaymentService.ReverseAsync`) locks the student first and then the payment, and
writes a row into `payment_reversals`. A unique index on `payment_id` makes a second reversal
impossible - the database, not the application, enforces "only once".

**Idempotency.** `uq_payments_student_idempotency_key` is a unique index on
`(student_id, idempotency_key)`. A retried request finds the existing payment and answers with
it instead of booking the money again.

**Two instances.** All of this lives in the database, so it also holds when several instances of
the app run side by side. Verified with two instances (`:8080` and `:8081`) against one
database: 40 parallel payments for a single student with a due of 10,000 Taka, split over both
instances, resulted in exactly 10 accepted payments (the full due), 30 rejections with 422 and
receipt numbers 1…10 with no gap and no duplicate.

**Automatic retries are switched off on purpose.** EF Core's retrying execution strategy cannot
run inside a user initiated transaction, and a money transaction that is silently retried is
exactly what should not happen. The idempotency key plus the row locks make a retry safe anyway.

### What Redis is used for

Redis is a **cache, never the source of truth**.

| Key | Content | TTL | Invalidated by |
|---|---|---|---|
| `sfl:v1:branches` | branch list incl. the receipt counter | 10 min | branch created, payment, reversal |
| `sfl:v1:programs` | programs with courses and fees | 10 min | program created, fee changed |
| `sfl:v1:collection:{branchId}:{date}` | one daily collection report | 60 s | payment or reversal on that branch and day |
| `sfl:v1:due-report:{branchId}` | due per program of a branch | 60 s | enrolment, payment, reversal |

Deliberately **not** in Redis: receipt counters (they have to be gap free and transactional),
idempotency keys (they have to survive a restart and cannot be lost), and student dues (they are
computed from the database while the student row is locked). Every cache call fails soft - if
Redis is down the app keeps working from PostgreSQL, the cache is simply cold. `GET /health`
reports the state of both.

---

## Tests

```bash
# backend: unit + integration tests (needs a local PostgreSQL)
cd backend
dotnet test tests/StudentFeeLedger.Tests/StudentFeeLedger.Tests.csproj

# frontend unit tests
cd frontend
npm install
npm test

# end to end smoke test against a running instance (33 checks)
bash scripts/smoke-test.sh http://localhost:8080
```

The integration tests create a throw away PostgreSQL database per test class and drop it
afterwards, so they can be run against a normal local PostgreSQL. Set `TEST_POSTGRES_CONNECTION`
if your database is not on `localhost:5432` with the `postgres` user.

**41 backend tests** cover the discount rounding, the fee snapshot, the validation rules, the
receipt format, the reversal rules, the Bangladesh day boundaries of the collection report and
the concurrency behaviour:

* ten cashiers in parallel on one student can never collect more than the due - the rest get 422
* twelve parallel payments at one counter get receipt numbers 1…12 with no gap and no duplicate
* five parallel reversals of the same payment: exactly one wins, the others get 409
* five parallel requests with one idempotency key book the money once
* a payment received at 18:30 UTC is counted on the **next** Bangladesh day

**14 frontend tests** cover the money rounding (the same rule as the backend) and the Dhaka time
conversion.

---

## Load test

```bash
node load-test/load-test.mjs --api http://localhost:8080 --students 50 --payments 10 --concurrency 20
```

The script creates its own branch, program and students, fires a burst of parallel payments,
then lets 50 parallel cashiers compete for the money of a single student. It prints the
throughput and the latency percentiles and checks the money invariants.

Measured on the development machine (2 vCPU, PostgreSQL and Redis on the same box, API in Release
mode, 500 requests, concurrency 20):

| | run 1 | run 2 | run 3 |
|---|---|---|---|
| requests | 500 | 500 | 500 |
| created | 500 | 500 | 500 |
| failed | 0 | 0 | 0 |
| throughput | 117.8 req/s | 139.9 req/s | 140.0 req/s |
| latency p50 | 158.9 ms | 137.4 ms | 138.3 ms |
| latency p95 | 363.2 ms | 258.4 ms | 258.1 ms |
| latency p99 | 450.6 ms | 300.5 ms | 311.4 ms |

Contention phase (50 parallel payments for one student with a due of 10,000 Taka):

| | result |
|---|---|
| accepted | 10 (exactly the due) |
| rejected with 422 | 40 |
| due afterwards | 0 |
| receipt numbers | unique and continuous |
| over collection | none |

The numbers are from a small shared machine; on real hardware with the database on its own server
the throughput is much higher. What matters here is that nothing was lost, duplicated or
over-collected while 140 requests per second were hitting the API.

---

## Repository layout

```
backend/
  src/StudentFeeLedger.Api/      API, domain model, migrations, services
  tests/StudentFeeLedger.Tests/  xUnit unit and integration tests
frontend/
  src/api/                       typed API client
  src/pages/                     the five screens
  src/utils/                     Dhaka time and money helpers
load-test/                       Node load test with correctness checks
scripts/smoke-test.sh            end to end smoke test over HTTP
docs/                            screenshots
DECISIONS.md                     every ambiguous point and how it was decided
AI_USAGE.md                      which AI tool was used where, and what it got wrong
```

---

## Notes

* The UI is in Bangla, because the cashiers of the institute are Bangladeshi. All timestamps are
  rendered in Asia/Dhaka regardless of the timezone of the browser.
* There is no login, as the brief requires. The branch of the cashier is picked in the dropdown at
  the top and every payment is booked under that branch.
* Everything the brief asks for can be done from the UI - no Postman, no direct database access.
