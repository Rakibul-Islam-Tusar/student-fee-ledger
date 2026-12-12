export type Program = {
  programId: number
  programCode: string
  programName: string
  isActive: boolean
  primaryBranchId: number | null
  primaryBranchCode: string | null
  primaryBranchName: string | null
  seatCapacity: number
  totalSeatCapacity: number
  branchCount: number
  courseCount: number
}

export type ProgramBranch = {
  branchProgramId: number
  branchId: number
  branchCode: string
  branchName: string
  seatCapacity: number
  isActive: boolean
}

export type ProgramBranchAssignment = {
  branchId: number
  seatCapacity: number
  isActive: boolean
}

export type CreateProgramPayload = {
  programName: string
  branchId: number
  seatCapacity: number
}

export type UpdateProgramPayload = {
  programName: string
}
