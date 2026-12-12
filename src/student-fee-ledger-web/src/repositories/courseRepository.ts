import { apiBaseUrl } from '../services/apiConfig'
import type { PagedResponse } from '../types/branch'
import type {
  Course,
  CreateCoursePayload,
  UpdateCoursePayload,
} from '../types/course'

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
        'The course request failed.',
    )
  }

  return response.json() as Promise<T>
}

/**
 * Fetches every course page so the Kendo Grid can offer client-side
 * sorting, filtering, grouping, and paging across the full list.
 */
export async function listAllCourses(
  includeInactive = true,
): Promise<Course[]> {
  const pageSize = 100
  const items: Course[] = []
  let page = 1
  let totalCount = 0

  do {
    const query = new URLSearchParams({
      page: String(page),
      pageSize: String(pageSize),
      includeInactive: String(includeInactive),
    })
    const response = await fetch(`${apiBaseUrl}/api/courses?${query}`)
    const result = await parseResponse<PagedResponse<Course>>(response)

    items.push(...result.items)
    totalCount = result.totalCount
    page += 1

    if (result.items.length === 0) {
      break
    }
  } while (items.length < totalCount)

  return items
}

export async function createCourse(
  payload: CreateCoursePayload,
): Promise<Course> {
  const response = await fetch(`${apiBaseUrl}/api/courses`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload),
  })
  return parseResponse<Course>(response)
}

export async function updateCourse(
  courseId: number,
  payload: UpdateCoursePayload,
): Promise<Course> {
  const response = await fetch(`${apiBaseUrl}/api/courses/${courseId}`, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload),
  })
  return parseResponse<Course>(response)
}

export async function deactivateCourse(courseId: number): Promise<Course> {
  const response = await fetch(
    `${apiBaseUrl}/api/courses/${courseId}/deactivate`,
    { method: 'POST' },
  )
  return parseResponse<Course>(response)
}

export async function activateCourse(courseId: number): Promise<Course> {
  const response = await fetch(
    `${apiBaseUrl}/api/courses/${courseId}/activate`,
    { method: 'POST' },
  )
  return parseResponse<Course>(response)
}
