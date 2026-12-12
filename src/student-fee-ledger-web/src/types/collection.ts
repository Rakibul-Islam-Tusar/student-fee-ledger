export type CollectionPayment = {
  paymentId: number
  paymentCode: string
  receiptNumber: string
  admissionId: number
  admissionCode: number
  studentCode: string
  studentName: string
  amount: number
  receivedAt: string
}

export type CollectionReversal = {
  reversalId: number
  reversalCode: string
  paymentId: number
  paymentCode: string
  receiptNumber: string
  amount: number
  reason: string
  reversedAt: string
}

export type BranchCollection = {
  branchId: number
  branchCode: string
  branchName: string
  date: string
  grossCollection: number
  totalReversals: number
  netCollection: number
  payments: CollectionPayment[]
  reversals: CollectionReversal[]
}
