export type Payment = {
  paymentId: number
  paymentCode: string
  admissionId: number
  admissionCode: number
  studentCode: string
  studentName: string
  mobile: string
  branchId: number
  branchCode: string
  branchName: string
  amount: number
  receiptNumber: string
  receivedAt: string
  postedAt: string | null
  status: string
  isReversed: boolean
  reversalReason?: string | null
  reversedAt?: string | null
  admissionPayable: number
  admissionPaid: number
  admissionDue: number
}

export type CreatePaymentPayload = {
  amount: number
  branchId: number
  receivedAt?: string | null
  idempotencyKey?: string | null
}
