import type {
  Branch,
  CollectionReport,
  Course,
  DueReport,
  PaymentView,
  Program,
  ReversalView,
  StudentDetails,
  StudentSummary,
} from './types'

const rawBase = import.meta.env.VITE_API_BASE_URL || 'http://localhost:8080'
export const API_BASE = rawBase.endsWith('/') ? rawBase.slice(0, -1) : rawBase

export class ApiError extends Error {
  code: string
  details: string[]

  constructor(code: string, message: string, details: string[] = []) {
    super(message)
    this.code = code
    this.details = details
  }
}

type ErrorBody = {
  error?: {
    code?: string
    message?: string
    details?: string[] | null
  }
}

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  let response: Response

  try {
    response = await fetch(API_BASE + path, {
      ...init,
      headers: {
        'Content-Type': 'application/json',
        ...(init.headers || {}),
      },
    })
  } catch {
    throw new ApiError(
      'NETWORK_ERROR',
      'সার্ভারের সাথে সংযোগ করা যায়নি। ইন্টারনেট সংযোগ দেখে আবার চেষ্টা করুন।',
    )
  }

  if (response.status === 204) {
    return undefined as T
  }

  const text = await response.text()
  let body: unknown = null
  if (text) {
    try {
      body = JSON.parse(text)
    } catch {
      body = null
    }
  }

  if (!response.ok) {
    const errorBody = body as ErrorBody | null
    const error = errorBody && errorBody.error ? errorBody.error : null
    throw new ApiError(
      (error && error.code) || 'UNKNOWN_ERROR',
      (error && error.message) || 'কাজটি সম্পন্ন হয়নি। আবার চেষ্টা করুন।',
      (error && error.details) || [],
    )
  }

  return body as T
}

export const api = {
  listBranches: () => request<Branch[]>('/branches'),

  createBranch: (name: string) =>
    request<Branch>('/branches', {
      method: 'POST',
      body: JSON.stringify({ name }),
    }),

  listPrograms: () => request<Program[]>('/programs'),

  createProgram: (name: string, courses: Array<{ name: string; fee: number }>) =>
    request<Program>('/programs', {
      method: 'POST',
      body: JSON.stringify({ name, courses }),
    }),

  updateCourseFee: (courseId: string, fee: number) =>
    request<Course>('/courses/' + courseId, {
      method: 'PATCH',
      body: JSON.stringify({ fee }),
    }),

<<<<<<< HEAD
  addCourse: (programId: string, name: string, fee: number) =>
    request<Course>('/programs/' + programId + '/courses', { method: 'POST', body: JSON.stringify({ name, fee }) }),
  updateCourse: (courseId: string, name: string, fee: number) =>
    request<Course>('/courses/' + courseId + '/details', { method: 'PATCH', body: JSON.stringify({ name, fee }) }),
  deleteCourse: (courseId: string) => request<void>('/courses/' + courseId, { method: 'DELETE' }),
  updateProgram: (programId: string, name: string) =>
    request<Program>('/programs/' + programId, { method: 'PATCH', body: JSON.stringify({ name }) }),
  deleteProgram: (programId: string) => request<void>('/programs/' + programId, { method: 'DELETE' }),

=======
>>>>>>> origin/main
  listStudents: (search: string) => {
    const query = search.trim() ? '?search=' + encodeURIComponent(search.trim()) : ''
    return request<StudentSummary[]>('/students' + query)
  },

  getStudent: (studentId: string) => request<StudentDetails>('/students/' + studentId),

  enrollStudent: (payload: {
    name: string
    mobile: string
    branchId: string
    programId: string
    courseIds: string[]
    discountPercent: number
  }) =>
    request<StudentDetails>('/students', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),

  takePayment: (
    studentId: string,
    payload: { amount: number; branchId: string; receivedAt?: string | null },
    idempotencyKey: string,
  ) =>
    request<PaymentView>('/students/' + studentId + '/payments', {
      method: 'POST',
      headers: { 'Idempotency-Key': idempotencyKey },
      body: JSON.stringify(payload),
    }),

  reversePayment: (
    paymentId: string,
    payload: { reason: string; reversedAt?: string | null },
    idempotencyKey: string,
  ) =>
    request<ReversalView>('/payments/' + paymentId + '/reversal', {
      method: 'POST',
      headers: { 'Idempotency-Key': idempotencyKey },
      body: JSON.stringify(payload),
    }),

  getCollection: (branchId: string, date: string) =>
    request<CollectionReport>(
      '/branches/' + branchId + '/collections?date=' + encodeURIComponent(date),
    ),

  getDueReport: (branchId: string) =>
    request<DueReport>('/branches/' + branchId + '/due-report'),
}
