import { apiBaseUrl } from '../services/apiConfig'
import type { PagedResponse } from '../types/branch'
import type { ProgramCourse, ProgramCourseAssignment } from '../types/course'
import type {
  CreateProgramPayload,
  Program,
  ProgramBranch,
  ProgramBranchAssignment,
  UpdateProgramPayload,
} from '../types/program'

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
        'The program request failed.',
    )
  }

  return response.json() as Promise<T>
}

/**
 * Fetches every program page so the Kendo Grid can offer client-side
 * sorting, filtering, grouping, and paging across the full list.
 */
export async function listAllPrograms(
  includeInactive = true,
): Promise<Program[]> {
  const pageSize = 100
  const items: Program[] = []
  let page = 1
  let totalCount = 0

  do {
    const query = new URLSearchParams({
      page: String(page),
      pageSize: String(pageSize),
      includeInactive: String(includeInactive),
    })
    const response = await fetch(`${apiBaseUrl}/api/programs?${query}`)
    const result = await parseResponse<PagedResponse<Program>>(response)

    items.push(...result.items)
    totalCount = result.totalCount
    page += 1

    if (result.items.length === 0) {
      break
    }
  } while (items.length < totalCount)

  return items
}

export async function createProgram(
  payload: CreateProgramPayload,
): Promise<Program> {
  const response = await fetch(`${apiBaseUrl}/api/programs`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload),
  })
  return parseResponse<Program>(response)
}

export async function updateProgram(
  programId: number,
  payload: UpdateProgramPayload,
): Promise<Program> {
  const response = await fetch(`${apiBaseUrl}/api/programs/${programId}`, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload),
  })
  return parseResponse<Program>(response)
}

export async function deactivateProgram(programId: number): Promise<Program> {
  const response = await fetch(
    `${apiBaseUrl}/api/programs/${programId}/deactivate`,
    { method: 'POST' },
  )
  return parseResponse<Program>(response)
}

export async function activateProgram(programId: number): Promise<Program> {
  const response = await fetch(
    `${apiBaseUrl}/api/programs/${programId}/activate`,
    { method: 'POST' },
  )
  return parseResponse<Program>(response)
}

export async function listProgramBranches(
  programId: number,
): Promise<ProgramBranch[]> {
  const response = await fetch(
    `${apiBaseUrl}/api/programs/${programId}/branches`,
  )
  return parseResponse<ProgramBranch[]>(response)
}

export async function saveProgramBranches(
  programId: number,
  assignments: ProgramBranchAssignment[],
): Promise<ProgramBranch[]> {
  const response = await fetch(
    `${apiBaseUrl}/api/programs/${programId}/branches`,
    {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ branches: assignments }),
    },
  )
  return parseResponse<ProgramBranch[]>(response)
}

export async function listProgramCourses(
  programId: number,
): Promise<ProgramCourse[]> {
  const response = await fetch(
    `${apiBaseUrl}/api/programs/${programId}/courses`,
  )
  return parseResponse<ProgramCourse[]>(response)
}

export async function saveProgramCourses(
  programId: number,
  assignments: ProgramCourseAssignment[],
): Promise<ProgramCourse[]> {
  const response = await fetch(
    `${apiBaseUrl}/api/programs/${programId}/courses`,
    {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ courses: assignments }),
    },
  )
  return parseResponse<ProgramCourse[]>(response)
}
