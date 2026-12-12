import dayjs from 'dayjs'
import utc from 'dayjs/plugin/utc'
import timezone from 'dayjs/plugin/timezone'

dayjs.extend(utc)
dayjs.extend(timezone)

export const DHAKA = 'Asia/Dhaka'

/** Formats an ISO instant as Bangladesh local date and time, whatever the computer timezone is. */
export function formatDhakaDateTime(value: string | Date | null | undefined): string {
  if (!value) return '-'
  const parsed = dayjs(value)
  if (!parsed.isValid()) return '-'
  return parsed.tz(DHAKA).format('DD MMM YYYY, hh:mm A')
}

export function formatDhakaDate(value: string | Date | null | undefined): string {
  if (!value) return '-'
  const parsed = dayjs(value)
  if (!parsed.isValid()) return '-'
  return parsed.tz(DHAKA).format('DD MMM YYYY')
}

/** Today in Bangladesh, as YYYY-MM-DD. */
export function todayDhaka(): string {
  return dayjs().tz(DHAKA).format('YYYY-MM-DD')
}

/** Converts a Dhaka wall clock value (YYYY-MM-DD HH:mm) to a UTC ISO instant. */
export function dhakaWallClockToIso(value: string): string | null {
  const parsed = dayjs.tz(value, 'YYYY-MM-DD HH:mm', DHAKA)
  if (!parsed.isValid()) return null
  return parsed.toDate().toISOString()
}

/** The current time in Dhaka, formatted for the payment form. */
export function nowDhakaForInput(): string {
  return dayjs().tz(DHAKA).format('YYYY-MM-DD HH:mm')
}
