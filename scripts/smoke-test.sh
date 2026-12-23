#!/usr/bin/env bash
# End to end smoke test for the Student Fee & Due Ledger API.
# It creates its own branch, program and student, so it can be run any number of times
# against the same database without interfering with existing data.
# Usage: bash scripts/smoke-test.sh [API_BASE_URL]
set -u
API="${1:-http://localhost:8080}"
STAMP=$(date +%s)
MOBILE="019$(printf '%08d' $((STAMP % 100000000)))"
STUDENT_NAME="Smoke Student $STAMP"
PASS=0
FAIL=0

check() {
  local name="$1" expected="$2" actual="$3"
  if [ "$expected" = "$actual" ]; then
    PASS=$((PASS + 1))
    printf '  PASS  %-56s %s\n' "$name" "$actual"
  else
    FAIL=$((FAIL + 1))
    printf '  FAIL  %-56s expected=%s actual=%s\n' "$name" "$expected" "$actual"
  fi
}

jqv() { jq -r "$1"; }

echo "== setup: dedicated branch, program and courses =="
BRANCH_NAME="Smoke Branch $STAMP"
BRANCH=$(curl -s -X POST "$API/branches" -H 'Content-Type: application/json' -d "{\"name\":\"$BRANCH_NAME\"}")
BRANCH_ID=$(echo "$BRANCH" | jqv '.id')
BRANCH_PREFIX=$(echo "$BRANCH" | jqv '.receiptNumberPrefix')
check "branch created" "1" "$(echo "$BRANCH" | jqv 'if .id then 1 else 0 end')"
check "branch code is 3 digits" "3" "$(echo -n "$BRANCH_PREFIX" | wc -c | tr -d ' ')"

PROGRAM_NAME="Smoke Batch $STAMP"
PROGRAM=$(curl -s -X POST "$API/programs" -H 'Content-Type: application/json' -d "{\"name\":\"$PROGRAM_NAME\",\"courses\":[{\"name\":\"Alpha\",\"fee\":875},{\"name\":\"Beta\",\"fee\":1000}]}")
PROGRAM_ID=$(echo "$PROGRAM" | jqv '.id')
COURSE_A=$(echo "$PROGRAM" | jqv '.courses[0].id')
COURSE_B=$(echo "$PROGRAM" | jqv '.courses[1].id')

echo "== enrollment =="
STUDENT=$(curl -s -X POST "$API/students" -H 'Content-Type: application/json' -d "{\"name\":\"$STUDENT_NAME\",\"mobile\":\"$MOBILE\",\"branchId\":\"$BRANCH_ID\",\"programId\":\"$PROGRAM_ID\",\"courseIds\":[\"$COURSE_A\",\"$COURSE_B\"],\"discountPercent\":10}")
STUDENT_ID=$(echo "$STUDENT" | jqv '.id')
check "total fee = 875 + 1000" "1875" "$(echo "$STUDENT" | jqv '.totalFee')"
check "discount 187.5 rounds up to 188" "188" "$(echo "$STUDENT" | jqv '.totalDiscount')"
check "payable = 1875 - 188" "1687" "$(echo "$STUDENT" | jqv '.totalPayable')"
check "course wise discount sums to total" "188" "$(echo "$STUDENT" | jqv '[.courses[].discount] | add')"
check "course wise payable sums to total" "1687" "$(echo "$STUDENT" | jqv '[.courses[].payable] | add')"

echo "== invalid input =="
CODE=$(curl -s -o /tmp/smoke_err.json -w '%{http_code}' -X POST "$API/students" -H 'Content-Type: application/json' -d "{\"name\":\"X\",\"mobile\":\"123\",\"branchId\":\"$BRANCH_ID\",\"programId\":\"$PROGRAM_ID\",\"courseIds\":[\"$COURSE_A\"],\"discountPercent\":150}")
check "invalid enrollment rejected with 400" "400" "$CODE"
CODE=$(curl -s -o /dev/null -w '%{http_code}' -X POST "$API/students" -H 'Content-Type: application/json' -d "{\"name\":\"Bad Percent\",\"mobile\":\"01700000002\",\"branchId\":\"$BRANCH_ID\",\"programId\":\"$PROGRAM_ID\",\"courseIds\":[\"$COURSE_A\"],\"discountPercent\":10.555}")
check "discount with 3 decimals rejected with 400" "400" "$CODE"

echo "== fee change does not touch enrolled students =="
curl -s -X PATCH "$API/courses/$COURSE_A" -H 'Content-Type: application/json' -d '{"fee":5000}' > /dev/null
AFTER=$(curl -s "$API/students/$STUDENT_ID")
check "student fee unchanged after catalogue change" "1875" "$(echo "$AFTER" | jqv '.totalFee')"
check "student payable unchanged after catalogue change" "1687" "$(echo "$AFTER" | jqv '.totalPayable')"

echo "== payments =="
SEQ_BEFORE=$(echo "$BRANCH" | jqv '.nextReceiptSeq')
PAY=$(curl -s -X POST "$API/students/$STUDENT_ID/payments" -H 'Content-Type: application/json' -H 'Idempotency-Key: smoke-key-1' -d "{\"amount\":500,\"branchId\":\"$BRANCH_ID\"}")
PAYMENT_ID=$(echo "$PAY" | jqv '.id')
RECEIPT=$(echo "$PAY" | jqv '.receiptNumberText')
check "receipt number has 10 digits" "10" "$(echo -n "$RECEIPT" | wc -c | tr -d ' ')"
check "receipt starts with the branch code" "$BRANCH_PREFIX" "$(echo "$RECEIPT" | cut -c1-3)"

curl -s -X POST "$API/students/$STUDENT_ID/payments" -H 'Content-Type: application/json' -H 'Idempotency-Key: smoke-key-1' -d "{\"amount\":500,\"branchId\":\"$BRANCH_ID\"}" > /dev/null
check "same idempotency key does not book twice" "500" "$(curl -s "$API/students/$STUDENT_ID" | jqv '.totalPaid')"

CODE=$(curl -s -o /tmp/smoke_overpay.json -w '%{http_code}' -X POST "$API/students/$STUDENT_ID/payments" -H 'Content-Type: application/json' -d "{\"amount\":999999,\"branchId\":\"$BRANCH_ID\"}")
check "overpayment rejected with 422" "422" "$CODE"
CODE=$(curl -s -o /dev/null -w '%{http_code}' -X POST "$API/students/$STUDENT_ID/payments" -H 'Content-Type: application/json' -d "{\"amount\":0,\"branchId\":\"$BRANCH_ID\"}")
check "zero amount rejected with 400" "400" "$CODE"
CODE=$(curl -s -o /dev/null -w '%{http_code}' -X POST "$API/students/$STUDENT_ID/payments" -H 'Content-Type: application/json' -d "{\"amount\":100,\"branchId\":\"$BRANCH_ID\",\"receivedAt\":\"2030-01-01T00:00:00Z\"}")
check "future payment date rejected with 422" "422" "$CODE"

echo "== reversal =="
CODE=$(curl -s -o /tmp/smoke_noreason.json -w '%{http_code}' -X POST "$API/payments/$PAYMENT_ID/reversal" -H 'Content-Type: application/json' -d '{"reason":"  "}')
check "reversal without a reason rejected with 400" "400" "$CODE"
curl -s -X POST "$API/payments/$PAYMENT_ID/reversal" -H 'Content-Type: application/json' -d '{"reason":"ভুল করে টাকা নেওয়া হয়েছে"}' > /dev/null
CODE=$(curl -s -o /tmp/smoke_dup_rev.json -w '%{http_code}' -X POST "$API/payments/$PAYMENT_ID/reversal" -H 'Content-Type: application/json' -d '{"reason":"আবার"}')
check "second reversal rejected with 409" "409" "$CODE"
check "reversed payment no longer counts as paid" "0" "$(curl -s "$API/students/$STUDENT_ID" | jqv '.totalPaid')"
check "due is back to full after reversal" "1687" "$(curl -s "$API/students/$STUDENT_ID" | jqv '.due')"

echo "== receipt numbers are continuous =="
check "branch sequence advanced exactly once" "$((SEQ_BEFORE + 1))" "$(curl -s "$API/branches" | jq -r --arg n "$BRANCH_NAME" '.[] | select(.name==$n) | .nextReceiptSeq')"

echo "== collection report =="
TODAY=$(TZ=Asia/Dhaka date +%F)
REPORT=$(curl -s "$API/branches/$BRANCH_ID/collections?date=$TODAY")
check "report date" "$TODAY" "$(echo "$REPORT" | jqv '.date')"
check "gross collection of the day" "500" "$(echo "$REPORT" | jqv '.grossCollected')"
check "reversal counted on the reversal day" "500" "$(echo "$REPORT" | jqv '.reversedAmount')"
check "net collection" "0" "$(echo "$REPORT" | jqv '.netCollected')"
check "yesterday is untouched by today" "0" "$(curl -s "$API/branches/$BRANCH_ID/collections?date=$(TZ=Asia/Dhaka date -d yesterday +%F)" | jqv '.grossCollected')"

echo "== bonus due report =="
DUE=$(curl -s "$API/branches/$BRANCH_ID/due-report")
check "due report has the smoke program" "1" "$(echo "$DUE" | jq -r --arg n "$PROGRAM_NAME" '[.programs[] | select(.programName==$n)] | length')"
check "due report program due" "1687" "$(echo "$DUE" | jq -r --arg n "$PROGRAM_NAME" '[.programs[] | select(.programName==$n)][0].totalDue')"
check "due report program students" "1" "$(echo "$DUE" | jq -r --arg n "$PROGRAM_NAME" '[.programs[] | select(.programName==$n)][0].studentCount')"

echo "== search =="
check "search by name finds the student" "1" "$(curl -s --get --data-urlencode "search=$STUDENT_NAME" "$API/students" | jqv 'length')"
check "search by mobile finds the student" "1" "$(curl -s --get --data-urlencode "search=$MOBILE" "$API/students" | jqv 'length')"
check "search for an unknown name returns nothing" "0" "$(curl -s --get --data-urlencode "search=no-such-student-xyz" "$API/students" | jqv 'length')"

echo
echo "passed=$PASS failed=$FAIL"
[ "$FAIL" -eq 0 ]
