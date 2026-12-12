import { apiBaseUrl } from '../services/apiConfig'
import type { PagedResponse } from '../types/branch'
import type {
  CreateStudentPayload,
  Student,
  UpdateStudentPayload,
} from '../types/student'

async function parseResponse<T>(response: Response): Promise<T> {
  if (!response.ok) {
    const body = await response.json().catch(() => null)
    const validationMessage = body?.errors
      ? (Object.values(body.errors).flat()[0] as string | undefined)
      : undefined
    throw new Error(
      validationMessage ??
        body?.message ??
        body?.detail ??
        body?.title ??
        'The student request failed.',
    )
  }

  return response.json() as Promise<T>
}

/**
 * Fetches every student page so the Kendo Grid can offer client-side sorting,
 * filtering, grouping, and paging across the full list.
 */
export async function listAllStudents(branchId?: number): Promise<Student[]> {
  const pageSize = 100
  const items: Student[] = []
  let page = 1
  let totalCount = 0

  do {
    const query = new URLSearchParams({
      page: String(page),
      pageSize: String(pageSize),
    })
    if (branchId) query.set('branchId', String(branchId))
    const response = await fetch(`${apiBaseUrl}/api/students?${query}`)
    const result = await parseResponse<PagedResponse<Student>>(response)

    items.push(...result.items)
    totalCount = result.totalCount
    page += 1

    if (result.items.length === 0) {
      break
    }
  } while (items.length < totalCount)

  return items
}

export async function createStudent(
  payload: CreateStudentPayload,
): Promise<Student> {
  const response = await fetch(`${apiBaseUrl}/api/students`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload),
  })
  return parseResponse<Student>(response)
}

export async function updateStudent(
  studentId: number,
  payload: UpdateStudentPayload,
): Promise<Student> {
  const response = await fetch(`${apiBaseUrl}/api/students/${studentId}`, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload),
  })
  return parseResponse<Student>(response)
}
