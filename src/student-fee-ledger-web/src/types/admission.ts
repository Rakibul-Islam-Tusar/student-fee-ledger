export type AdmissionCourseInput = {
  courseId: number
  discountPercent: number
}

export type CreateAdmissionPayload = {
  studentId: number
  branchId: number
  programId: number
  courses: AdmissionCourseInput[]
  confirmRepeatedProgram: boolean
  confirmRepeatedCourse: boolean
}

export type UpdateAdmissionPayload = {
  studentId: number
  branchId: number
  programId: number
  courses: AdmissionCourseInput[]
}

export type AdmissionCourse = {
  admissionCourseId: number
  courseId: number
  courseCode: string
  courseName: string
  courseFeeHistoryId: number
  feeSnapshot: number
  discountPercent: number
  discountAmount: number
  payableAmount: number
}

export type Admission = {
  admissionId: number
  admissionCode: number
  studentId: number
  studentCode: string
  studentName: string
  mobile: string
  branchId: number
  branchCode: string
  branchName: string
  programId: number
  programCode: string
  programName: string
  isPosted: boolean
  isArchived: boolean
  admissionDate: string
  postedAt: string | null
  archivedAt: string | null
  totalFee: number
  totalDiscount: number
  totalPayable: number
  totalPaid: number
  due: number
  courses: AdmissionCourse[]
}
