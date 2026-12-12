import { Alert } from 'antd'
import { ApiError } from '../api/client'

type Props = {
  error: unknown
  onClose?: () => void
}

/** Turns any thrown value into a message the cashier can act on. */
export function describeError(error: unknown): { message: string; details: string[] } {
  if (error instanceof ApiError) {
    return { message: error.message, details: error.details }
  }
  if (error instanceof Error && error.message) {
    return { message: error.message, details: [] }
  }
  return { message: 'কাজটি সম্পন্ন হয়নি। আবার চেষ্টা করুন।', details: [] }
}

export default function ErrorAlert({ error, onClose }: Props) {
  if (!error) return null
  const described = describeError(error)
  return (
    <Alert
      type="error"
      showIcon
      closable={Boolean(onClose)}
      onClose={onClose}
      message={described.message}
      description={
        described.details.length > 0 ? (
          <ul style={{ margin: 0, paddingLeft: 18 }}>
            {described.details.map((detail, index) => (
              <li key={index}>{detail}</li>
            ))}
          </ul>
        ) : undefined
      }
      style={{ marginBottom: 16 }}
    />
  )
}
