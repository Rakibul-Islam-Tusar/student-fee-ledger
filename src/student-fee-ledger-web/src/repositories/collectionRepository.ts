import { apiBaseUrl } from '../services/apiConfig'
import type { BranchCollection } from '../types/collection'

export async function getBranchCollection(
  branchId: number,
  date: string,
): Promise<BranchCollection> {
  const response = await fetch(
    `${apiBaseUrl}/api/branches/${branchId}/collections?date=${encodeURIComponent(date)}`,
  )
  if (!response.ok) {
    const body = await response.json().catch(() => null)
    throw new Error(
      body?.message ?? body?.detail ?? body?.title ?? 'Unable to load collection report.',
    )
  }
  return response.json() as Promise<BranchCollection>
}
