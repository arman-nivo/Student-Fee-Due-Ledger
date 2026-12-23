import { describe, expect, it } from 'vitest'
import { dhakaWallClockToIso, formatDhakaDate, formatDhakaDateTime, todayDhaka } from './dhakaTime'

describe('Dhaka time helpers', () => {
  it('formats an instant in Bangladesh time regardless of the server timezone', () => {
    // 18:30 UTC on 1 January is 00:30 on 2 January in Dhaka (UTC+6)
    expect(formatDhakaDateTime('2026-01-01T18:30:00Z')).toContain('02 Jan 2026')
    expect(formatDhakaDate('2026-01-01T18:30:00Z')).toBe('02 Jan 2026')
  })

  it('keeps an instant on the same Dhaka day before 18:00 UTC', () => {
    expect(formatDhakaDate('2026-01-01T12:00:00Z')).toBe('01 Jan 2026')
  })

  it('turns a Dhaka wall clock into the matching UTC instant', () => {
    expect(dhakaWallClockToIso('2026-01-02 00:30')).toBe('2026-01-01T18:30:00.000Z')
    expect(dhakaWallClockToIso('2026-01-02 06:00')).toBe('2026-01-02T00:00:00.000Z')
  })

  it('returns the current Dhaka date in ISO form', () => {
    expect(todayDhaka()).toMatch(/^[0-9]{4}-[0-9]{2}-[0-9]{2}$/)
  })
})
