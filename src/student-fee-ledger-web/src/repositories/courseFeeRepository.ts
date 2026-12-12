import { apiBaseUrl } from '../services/apiConfig'
import type { CourseFee, CreateCourseFeePayload } from '../types/course'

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
        'The course fee request failed.',
    )
  }

  return response.json() as Promise<T>
}

export async function listCourseFees(courseId: number): Promise<CourseFee[]> {
  const response = await fetch(`${apiBaseUrl}/api/courses/${courseId}/fees`)
  return parseResponse<CourseFee[]>(response)
}

export async function createCourseFee(
  courseId: number,
  payload: CreateCourseFeePayload,
): Promise<CourseFee> {
  const response = await fetch(`${apiBaseUrl}/api/courses/${courseId}/fees`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload),
  })
  return parseResponse<CourseFee>(response)
}
