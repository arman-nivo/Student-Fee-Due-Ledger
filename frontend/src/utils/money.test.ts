import { describe, expect, it } from 'vitest'
import { allocateDiscount, calculateDiscount, formatMoney } from './money'

describe('calculateDiscount', () => {
  it('rounds a half taka up', () => {
    expect(calculateDiscount(875, 10)).toBe(88)
  })

  it('rounds 187.5 up to 188', () => {
    expect(calculateDiscount(1875, 10)).toBe(188)
  })

  it('keeps whole values exact', () => {
    expect(calculateDiscount(1000, 10)).toBe(100)
    expect(calculateDiscount(1875, 0)).toBe(0)
    expect(calculateDiscount(1875, 100)).toBe(1875)
  })

  it('rounds a half away from zero', () => {
    expect(calculateDiscount(3, 50)).toBe(2)
  })
})

describe('allocateDiscount', () => {
  it('never exceeds the total and always adds up to it', () => {
    const fees = [875, 1000]
    const total = calculateDiscount(1875, 10)
    const parts = allocateDiscount(fees, 10)
    expect(parts.reduce((sum, value) => sum + value, 0)).toBe(total)
  })

  it('splits a half taka remainder to one course', () => {
    const parts = allocateDiscount([875, 1000], 10)
    expect(parts).toEqual([88, 100])
  })

  it('handles a single course', () => {
    expect(allocateDiscount([875], 10)).toEqual([88])
  })

  it('returns nothing for no courses', () => {
    expect(allocateDiscount([], 10)).toEqual([])
  })
})

describe('formatMoney', () => {
  it('formats whole taka with separators', () => {
    expect(formatMoney(45000)).toBe('45,000')
  })

  it('treats missing values as zero', () => {
    expect(formatMoney(null)).toBe('0')
    expect(formatMoney(undefined)).toBe('0')
  })
})
