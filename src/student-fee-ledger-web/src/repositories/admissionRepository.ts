import { apiBaseUrl } from '../services/apiConfig'
import type { PagedResponse } from '../types/branch'
import type {
  Admission,
  CreateAdmissionPayload,
  UpdateAdmissionPayload,
} from '../types/admission'

export class AdmissionApiError extends Error {
  requiresConfirmation: boolean

  constructor(message: string, requiresConfirmation = false) {
    super(message)
    this.name = 'AdmissionApiError'
    this.requiresConfirmation = requiresConfirmation
  }
}

async function parseResponse<T>(response: Response): Promise<T> {
  if (!response.ok) {
    const body = await response.json().catch(() => null)
    const validationMessage = body?.errors
      ? (Object.values(body.errors).flat()[0] as string | undefined)
      : undefined
    throw new AdmissionApiError(
      validationMessage ??
        body?.message ??
        body?.detail ??
        body?.title ??
        'The admission request failed.',
      body?.requiresConfirmation === true,
    )
  }

  return response.json() as Promise<T>
}

/**
 * Fetches every admission page so the Kendo Grid can offer client-side
 * sorting, filtering, grouping, and paging across the full list.
 */
export async function listAllAdmissions(
  includeArchived = false,
  branchId?: number,
): Promise<Admission[]> {
  const pageSize = 100
  const items: Admission[] = []
  let page = 1
  let totalCount = 0

  do {
    const query = new URLSearchParams({
      page: String(page),
      pageSize: String(pageSize),
      includeArchived: String(includeArchived),
    })
    if (branchId) query.set('branchId', String(branchId))
    const response = await fetch(`${apiBaseUrl}/api/admissions?${query}`)
    const result = await parseResponse<PagedResponse<Admission>>(response)

    items.push(...result.items)
    totalCount = result.totalCount
    page += 1

    if (result.items.length === 0) {
      break
    }
  } while (items.length < totalCount)

  return items
}

export async function createAdmission(
  payload: CreateAdmissionPayload,
): Promise<Admission> {
  const response = await fetch(`${apiBaseUrl}/api/admissions`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload),
  })
  return parseResponse<Admission>(response)
}

export async function updateAdmission(
  admissionId: number,
  payload: UpdateAdmissionPayload,
): Promise<Admission> {
  const response = await fetch(`${apiBaseUrl}/api/admissions/${admissionId}`, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload),
  })
  return parseResponse<Admission>(response)
}

export async function postAdmission(admissionId: number): Promise<Admission> {
  const response = await fetch(
    `${apiBaseUrl}/api/admissions/${admissionId}/post`,
    { method: 'POST' },
  )
  return parseResponse<Admission>(response)
}

export async function archiveAdmission(admissionId: number): Promise<Admission> {
  const response = await fetch(
    `${apiBaseUrl}/api/admissions/${admissionId}/archive`,
    { method: 'POST' },
  )
  return parseResponse<Admission>(response)
}
