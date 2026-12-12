export interface Branch {
  id: string
  name: string
  code: number
  nextReceiptSeq: number
  receiptNumberPrefix: string
  createdAt: string
}

export interface Course {
  id: string
  programId: string
  programName: string
  name: string
  fee: number
  createdAt: string
}

export interface Program {
  id: string
  name: string
  courses: Course[]
  createdAt: string
}

export interface StudentCourseView {
  courseId: string
  courseName: string
  fee: number
  discount: number
  payable: number
}

export interface PaymentView {
  id: string
  receiptNumber: number
  receiptNumberText: string
  studentId: string
  studentName: string
  branchId: string
  branchName: string
  amount: number
  receivedAt: string
  reversed: boolean
  reversalId: string | null
  reversalReason: string | null
  reversedAt: string | null
}

export interface StudentSummary {
  id: string
  name: string
  mobile: string
  programName: string
  programId: string
  branchName: string
  branchId: string
  discountPercent: number
  totalFee: number
  totalDiscount: number
  totalPayable: number
  totalPaid: number
  due: number
  enrolledAt: string
}

export interface StudentDetails {
  id: string
  name: string
  mobile: string
  programName: string
  programId: string
  branchName: string
  branchId: string
  discountPercent: number
  totalFee: number
  totalDiscount: number
  totalPayable: number
  totalPaid: number
  due: number
  enrolledAt: string
  courses: StudentCourseView[]
  payments: PaymentView[]
}

export interface ReversalView {
  id: string
  paymentId: string
  receiptNumber: number
  receiptNumberText: string
  amount: number
  reason: string
  reversedAt: string
  branchId: string
  branchName: string
  studentName: string
}

export interface CollectionReport {
  branchId: string
  branchName: string
  date: string
  grossCollected: number
  reversedAmount: number
  netCollected: number
  paymentCount: number
  reversalCount: number
  payments: PaymentView[]
  reversals: ReversalView[]
}

export interface ProgramDueView {
  programId: string
  programName: string
  studentCount: number
  totalPayable: number
  totalPaid: number
  totalDue: number
}

export interface DueReport {
  branchId: string
  branchName: string
  studentCount: number
  totalPayable: number
  totalPaid: number
  totalDue: number
  programs: ProgramDueView[]
}
