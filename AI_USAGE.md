# AI usage

AI tools were used while writing this project. The brief allows it.

## Which tool, where

**MCode** - an agentic coding assistant running in a terminal - was used for the whole project:
it wrote the first draft of the backend, the frontend, the tests, the load test and the
documentation, and it ran the build, the test suites and the smoke test while the work was
going on.

| Area | How it was used |
|---|---|
| Backend scaffolding | The .NET project, EF Core model, migration and ASP.NET host were initially written by the assistant from the brief; the backend was later upgraded from .NET 8 / EF Core 8 to .NET 10 / EF Core 10. |
| Business logic | The discount rounding, the fee snapshot, the receipt sequence, the row locking and the reversal rules were implemented by the assistant, then reviewed line by line against the brief. |
| Frontend | The five screens, the API client, the branch picker, the Dhaka time helpers and the error handling were written by the assistant. |
| Tests | The xUnit suite, the Vitest suite, the bash smoke test and the Node load test were written by the assistant. |
| Documentation | README.md, DECISIONS.md and this file were drafted by the assistant and then rewritten by hand where the reasoning was mine. |
| Debugging | Every failing test in this project was diagnosed with the assistant's help, by reading logs, stack traces and the database state. |

No code was copied from a proprietary source; the whole project was written for this assignment.

## Where the AI got it wrong, and how it was found

Every mistake below was found by running the code, not by reading it.

1. **A regular expression was silently corrupted.** The mobile validation was written as
   `^01\d{9}$`, but the assistant wrote the file through a JavaScript string, where `\d`
   collapsed into a plain `d`. The result was a pattern that no phone number could ever
   match. *Found by:* the smoke test - every enrolment was rejected with a validation error
   even though the number was valid. *Fixed by:* using an explicit `[0-9]{11}` instead of a
   shorthand escape, and by checking the written file.

2. **The retry strategy broke every payment.** The first version enabled
   `EnableRetryOnFailure` on the Npgsql provider, which is incompatible with the explicit
   transactions the money logic depends on. Every payment returned a 500. *Found by:* the
   smoke test right after the first end to end run. *Fixed by:* removing the automatic retry and
   documenting why in DECISIONS.md - a money transaction should not be retried silently.

3. **The reversal endpoint returned 500 instead of 201.** The controller built the response
   with `CreatedAtAction`, and link generation could not find a matching route for it. *Found
   by:* the integration test that asserts a reversal answers 201. *Fixed by:* returning
   `StatusCode(201, ...)` instead of relying on link generation.

4. **A second, invisible foreign key.** The `Student.Payments` collection and the
   `Payment.Student` navigation were interpreted as two relationships, so EF Core created a
   shadow column `student_id1` next to `student_id`. *Found by:* the warning during
   `dotnet ef migrations add`. *Fixed by:* declaring the relationships explicitly on the
   dependent side.

5. **A stale cache showed an outdated receipt counter.** The branch list was cached for ten
   minutes and it contains the receipt counter, so the counter looked frozen after a payment.
   *Found by:* the smoke test that checks the sequence advanced by exactly one. *Fixed by:*
   invalidating the branch cache on every payment and reversal.

6. **Wrong expectations in the tests themselves.** Two of the unit tests asserted that 0% and
   100% are invalid discounts, and one explained a rounding rule with a sum that did not add up
   (`437.5 + 437.5 = 875`). *Found by:* the unit tests. *Fixed by:* correcting the
   expectations - the production code was right, the test was wrong.

7. **A smoke test that only worked once.** The first version of `scripts/smoke-test.sh` used a
   fixed student name and mobile number and asserted "exactly one student found", so the second
   run against the same database failed. *Found by:* running the script twice. *Fixed by:* giving
   the script its own branch, program and student per run, so it is repeatable.

8. **Frontend type errors.** A TypeScript project reference to a project with `noEmit`, unused
   imports, an unused destructured value and two different `vite` versions in the dependency
   tree. *Found by:* `tsc -b` and `npm run build`. *Fixed by:* correcting the tsconfig,
   removing the dead code and aligning the vite version with the one vitest expects.

## What was verified by hand, not by the assistant

* Every rule of the brief was checked against the implementation by reading the code and
  running the API, not by trusting a summary.
* The user interface was opened in a headless browser on every screen - no console error, no
  blank page, and the Bangla text renders correctly.
* The load test was run several times and the results in the README are the measured numbers of
  this machine, not an estimate.
* The git history was rebuilt by hand so that the commits describe the work in the order it was
  done, with a meaningful message for each step.
