export type Course = {
  courseId: number
  courseCode: string
  courseName: string
  isActive: boolean
  programCount: number
  currentFeeAmount: number | null
}

export type CourseFee = {
  courseFeeHistoryId: number
  courseId: number
  courseCode: string
  courseName: string
  feeAmount: number
  effectiveFrom: string
  effectiveTo: string | null
  status: 'Scheduled' | 'Current' | 'Expired'
}

export type CreateCourseFeePayload = {
  feeAmount: number
  effectiveFrom: string
}

export type ProgramCourse = {
  programCourseId: number
  courseId: number
  courseCode: string
  courseName: string
  isActive: boolean
}

export type ProgramCourseAssignment = {
  courseId: number
  isActive: boolean
}

export type CreateCoursePayload = {
  courseName: string
}

export type UpdateCoursePayload = {
  courseName: string
}
