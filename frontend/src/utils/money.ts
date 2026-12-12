/** Formats a whole Taka amount with thousand separators. */
export function formatMoney(amount: number | null | undefined): string {
  const value = typeof amount === 'number' && isFinite(amount) ? amount : 0
  return value.toLocaleString('en-BD')
}

/**
 * Same rounding rule as the backend: total discount = total fee * percent / 100,
 * rounded to whole Taka with half values rounded up.
 */
export function calculateDiscount(totalFee: number, discountPercent: number): number {
  const raw = (totalFee * discountPercent) / 100
  return Math.floor(raw + 0.5)
}

/**
 * Splits the total discount over the courses with the largest remainder method so that the
 * course wise parts always add up to the total discount.
 */
export function allocateDiscount(fees: number[], discountPercent: number): number[] {
  if (fees.length === 0) return []
  const exact = fees.map((fee) => (fee * discountPercent) / 100)
  const floors = exact.map((value) => Math.floor(value))
  const total = calculateDiscount(
    fees.reduce((sum, fee) => sum + fee, 0),
    discountPercent,
  )
  let toDistribute = total - floors.reduce((sum, value) => sum + value, 0)
  const order = exact
    .map((value, index) => ({ index, remainder: value - Math.floor(value) }))
    .sort((a, b) => b.remainder - a.remainder || a.index - b.index)

  const result = floors.slice()
  let cursor = 0
  while (toDistribute > 0 && order.length > 0) {
    result[order[cursor % order.length].index] += 1
    toDistribute -= 1
    cursor += 1
  }
  return result
}

export function newIdempotencyKey(): string {
  if (typeof crypto !== 'undefined' && 'randomUUID' in crypto) {
    return crypto.randomUUID()
  }
  return 'key-' + Date.now().toString(36) + '-' + Math.random().toString(36).slice(2, 10)
}
