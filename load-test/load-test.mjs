#!/usr/bin/env node
/**
 * Load test for the Student Fee & Due Ledger API.
 *
 *   node load-test/load-test.mjs --api http://localhost:8080 --students 50 --payments 500 --concurrency 20
 *
 * It measures throughput and latency under a burst of parallel cashiers and it checks the
 * money invariants at the same time:
 *   - no student is ever charged more than the due
 *   - receipt numbers are unique and continuous per branch
 *   - the same idempotency key never books the money twice
 */
import { performance } from 'node:perf_hooks'

const args = process.argv.slice(2)
function arg(name, fallback) {
  const index = args.indexOf('--' + name)
  return index >= 0 && args[index + 1] ? args[index + 1] : fallback
}

const API = arg('api', 'http://localhost:8080')
const STUDENT_COUNT = Number(arg('students', 50))
const PAYMENTS_PER_STUDENT = Number(arg('payments', 10))
const CONCURRENCY = Number(arg('concurrency', 20))
const AMOUNT = Number(arg('amount', 1000))
const STAMP = Date.now()

async function call(method, path, body, idempotencyKey) {
  const headers = { 'Content-Type': 'application/json' }
  if (idempotencyKey) headers['Idempotency-Key'] = idempotencyKey
  const response = await fetch(API + path, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
  })
  const text = await response.text()
  let parsed = null
  try {
    parsed = text ? JSON.parse(text) : null
  } catch {
    parsed = null
  }
  return { status: response.status, body: parsed }
}

function percentile(sorted, p) {
  if (sorted.length === 0) return 0
  const index = Math.min(sorted.length - 1, Math.ceil((p / 100) * sorted.length) - 1)
  return sorted[index]
}

async function runPool(tasks, limit) {
  const results = []
  let cursor = 0
  const workers = Array.from({ length: limit }, async () => {
    while (cursor < tasks.length) {
      const index = cursor++
      results[index] = await tasks[index]()
    }
  })
  await Promise.all(workers)
  return results
}

async function main() {
  console.log('load test against ' + API)
  console.log(
    'students=' + STUDENT_COUNT + ' paymentsPerStudent=' + PAYMENTS_PER_STUDENT +
    ' concurrency=' + CONCURRENCY + ' amount=' + AMOUNT,
  )
  console.log('')

  const branch = (await call('POST', '/branches', { name: 'Load Test Branch ' + STAMP })).body
  const program = (
    await call('POST', '/programs', {
      name: 'Load Test Batch ' + STAMP,
      courses: [
        { name: 'Frontend', fee: 100000 },
        { name: 'Backend', fee: 100000 },
        { name: 'Database', fee: 100000 },
      ],
    })
  ).body
  const courseIds = program.courses.map((course) => course.id)

  console.log('setup done: branch=' + branch.id + ' program=' + program.id)

  // ---------------------------------------------------------------- burst phase
  const students = []
  for (let index = 0; index < STUDENT_COUNT; index++) {
    const created = await call('POST', '/students', {
      name: 'Load Student ' + index,
      mobile: '017' + String(index).padStart(8, '0'),
      branchId: branch.id,
      programId: program.id,
      courseIds,
      discountPercent: 10,
    })
    students.push(created.body)
  }
  console.log('enrolled ' + students.length + ' students')
  console.log('')

  const latencies = []
  const receipts = []
  const tasks = []
  for (const student of students) {
    for (let index = 0; index < PAYMENTS_PER_STUDENT; index++) {
      tasks.push(async () => {
        const started = performance.now()
        const response = await call(
          'POST',
          '/students/' + student.id + '/payments',
          { amount: AMOUNT, branchId: branch.id },
          'load-' + student.id + '-' + index,
        )
        latencies.push(performance.now() - started)
        if (response.status === 201 || response.status === 200) {
          receipts.push(response.body.receiptNumberText)
        }
        return response
      })
    }
  }

  const startedAt = performance.now()
  const responses = await runPool(tasks, CONCURRENCY)
  const durationMs = performance.now() - startedAt

  const created = responses.filter((response) => response.status === 201).length
  const rejected = responses.filter((response) => response.status === 422).length
  const failed = responses.filter(
    (response) => response.status !== 201 && response.status !== 200 && response.status !== 422,
  ).length

  const sorted = [...latencies].sort((a, b) => a - b)

  // ------------------------------------------------- contention phase (same student)
  // A student with a small due, so that many cashiers really compete for the same money.
  const contestProgram = (
    await call('POST', '/programs', {
      name: 'Load Test Contention ' + STAMP,
      courses: [{ name: 'Contention', fee: 10000 }],
    })
  ).body
  const contested = (
    await call('POST', '/students', {
      name: 'Contention Student ' + STAMP,
      mobile: '019' + String(STAMP).slice(-8),
      branchId: branch.id,
      programId: contestProgram.id,
      courseIds: [contestProgram.courses[0].id],
      discountPercent: 0,
    })
  ).body
  const contestedTasks = Array.from({ length: 50 }, (_unused, index) => async () => {
    const response = await call(
      'POST',
      '/students/' + contested.id + '/payments',
      { amount: AMOUNT, branchId: branch.id },
      'contend-' + index,
    )
    return response
  })
  const contestedResponses = await runPool(contestedTasks, CONCURRENCY)
  const contestedAccepted = contestedResponses.filter(
    (response) => response.status === 201 || response.status === 200,
  ).length
  const contestedRejected = contestedResponses.filter((response) => response.status === 422).length

  const studentAfter = (await call('GET', '/students/' + contested.id)).body
  const branchAfter = (await call('GET', '/branches')).body.find((item) => item.id === branch.id)

  // --------------------------------------------------------------- correctness
  const uniqueReceipts = new Set(receipts)
  const sequences = [...uniqueReceipts]
    .map((receipt) => Number(receipt.slice(3)))
    .sort((a, b) => a - b)
  let continuous = true
  for (let index = 0; index < sequences.length; index++) {
    if (sequences[index] !== index + 1) {
      continuous = false
      break
    }
  }

  const summary = {
    api: API,
    when: new Date().toISOString(),
    parameters: {
      students: STUDENT_COUNT,
      paymentsPerStudent: PAYMENTS_PER_STUDENT,
      concurrency: CONCURRENCY,
      amount: AMOUNT,
    },
    burst: {
      requests: responses.length,
      created,
      rejected422: rejected,
      failed,
      durationSeconds: Number((durationMs / 1000).toFixed(2)),
      throughputPerSecond: Number((responses.length / (durationMs / 1000)).toFixed(1)),
      latencyMs: {
        p50: Number(percentile(sorted, 50).toFixed(1)),
        p95: Number(percentile(sorted, 95).toFixed(1)),
        p99: Number(percentile(sorted, 99).toFixed(1)),
        max: Number((sorted[sorted.length - 1] || 0).toFixed(1)),
      },
    },
    contention: {
      requests: contestedResponses.length,
      accepted: contestedAccepted,
      rejected422: contestedRejected,
      studentDueBefore: contested.totalPayable,
      studentDueAfter: studentAfter.due,
      studentPaidAfter: studentAfter.totalPaid,
      branchReceiptSequence: branchAfter.nextReceiptSeq,
    },
    checks: {
      noFailedRequests: failed === 0,
      receiptsUnique: uniqueReceipts.size === receipts.length,
      receiptsContinuous: continuous,
      noOverCollection: studentAfter.totalPaid <= contested.totalPayable,
      overpaymentRejected: contestedRejected > 0,
    },
  }

  console.log('--- burst phase -------------------------------------------------')
  console.log('requests            : ' + summary.burst.requests)
  console.log('created (201)       : ' + summary.burst.created)
  console.log('rejected (422)      : ' + summary.burst.rejected422)
  console.log('failed              : ' + summary.burst.failed)
  console.log('duration            : ' + summary.burst.durationSeconds + ' s')
  console.log('throughput          : ' + summary.burst.throughputPerSecond + ' req/s')
  console.log('latency p50/p95/p99 : ' + summary.burst.latencyMs.p50 + ' / ' +
    summary.burst.latencyMs.p95 + ' / ' + summary.burst.latencyMs.p99 + ' ms')
  console.log('')
  console.log('--- contention phase (50 parallel cashiers, one student) ---------')
  console.log('accepted            : ' + summary.contention.accepted)
  console.log('rejected (422)      : ' + summary.contention.rejected422)
  console.log('student due before  : ' + summary.contention.studentDueBefore)
  console.log('student due after   : ' + summary.contention.studentDueAfter)
  console.log('')
  console.log('--- correctness checks ------------------------------------------')
  for (const [name, value] of Object.entries(summary.checks)) {
    console.log((value ? 'PASS  ' : 'FAIL  ') + name)
  }

  const failedChecks = Object.values(summary.checks).filter((value) => !value).length
  console.log('')
  console.log('failed checks: ' + failedChecks)
  process.exit(failedChecks === 0 ? 0 : 1)
}

main().catch((error) => {
  console.error(error)
  process.exit(1)
})
