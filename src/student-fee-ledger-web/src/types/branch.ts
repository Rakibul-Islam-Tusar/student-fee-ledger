export type Branch = {
  branchId: number
  branchCode: string
  branchName: string
  isActive: boolean
}

export type PagedResponse<T> = {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
}
