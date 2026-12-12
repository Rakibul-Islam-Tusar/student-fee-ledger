import { apiBaseUrl } from '../services/apiConfig'
import type { Dashboard } from '../types/dashboard'

export async function getDashboard(
  days = 7,
  branchId?: number,
): Promise<Dashboard> {
  const query = new URLSearchParams({ days: String(days) })
  if (branchId) query.set('branchId', String(branchId))
  const response = await fetch(`${apiBaseUrl}/api/dashboard?${query}`)
  if (!response.ok) {
    throw new Error('Unable to load dashboard summary.')
  }

  return response.json() as Promise<Dashboard>
}
