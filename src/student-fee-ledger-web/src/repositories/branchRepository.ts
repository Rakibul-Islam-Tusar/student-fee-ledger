import { apiBaseUrl } from '../services/apiConfig'
import type { Branch, PagedResponse } from '../types/branch'

type BranchPayload = {
  branchName: string
}

async function parseResponse<T>(response: Response): Promise<T> {
  if (!response.ok) {
    const body = await response.json().catch(() => null)
    throw new Error(body?.message ?? 'The branch request failed.')
  }

  return response.json() as Promise<T>
}

export async function listBranches(
  includeInactive = true,
): Promise<PagedResponse<Branch>> {
  const query = new URLSearchParams({
    page: '1',
    pageSize: '100',
    includeInactive: String(includeInactive),
  })
  const response = await fetch(`${apiBaseUrl}/api/branches?${query}`)
  return parseResponse<PagedResponse<Branch>>(response)
}

/**
 * Fetches every branch page so the Kendo Grid can offer client-side
 * sorting, filtering, grouping, and paging across the full list.
 */
export async function listAllBranches(
  includeInactive = true,
): Promise<Branch[]> {
  const pageSize = 100
  const items: Branch[] = []
  let page = 1
  let totalCount = 0

  do {
    const query = new URLSearchParams({
      page: String(page),
      pageSize: String(pageSize),
      includeInactive: String(includeInactive),
    })
    const response = await fetch(`${apiBaseUrl}/api/branches?${query}`)
    const result = await parseResponse<PagedResponse<Branch>>(response)

    items.push(...result.items)
    totalCount = result.totalCount
    page += 1

    if (result.items.length === 0) {
      break
    }
  } while (items.length < totalCount)

  return items
}

export async function createBranch(payload: BranchPayload): Promise<Branch> {
  const response = await fetch(`${apiBaseUrl}/api/branches`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload),
  })
  return parseResponse<Branch>(response)
}

export async function updateBranch(
  branchId: number,
  payload: BranchPayload,
): Promise<Branch> {
  const response = await fetch(`${apiBaseUrl}/api/branches/${branchId}`, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(payload),
  })
  return parseResponse<Branch>(response)
}

export async function deactivateBranch(branchId: number): Promise<Branch> {
  const response = await fetch(
    `${apiBaseUrl}/api/branches/${branchId}/deactivate`,
    { method: 'POST' },
  )
  return parseResponse<Branch>(response)
}

export async function activateBranch(branchId: number): Promise<Branch> {
  const response = await fetch(
    `${apiBaseUrl}/api/branches/${branchId}/activate`,
    { method: 'POST' },
  )
  return parseResponse<Branch>(response)
}
