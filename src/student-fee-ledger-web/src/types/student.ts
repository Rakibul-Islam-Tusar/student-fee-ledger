export type Student = {
  studentId: number
  studentCode: string
  studentName: string
  mobile: string
  address: string | null
  createdAt: string
  admissionCount: number
  programs?: string[]
  totalPayable?: number
  totalPaid?: number
  due?: number
}

export type CreateStudentPayload = {
  studentName: string
  mobile: string
  address: string | null
}

export type UpdateStudentPayload = {
  studentName: string
  mobile: string
  address: string | null
}
