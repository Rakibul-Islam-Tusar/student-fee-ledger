import { apiBaseUrl } from '../services/apiConfig'
import type { PagedResponse } from '../types/branch'
import type { CreatePaymentPayload, Payment } from '../types/payment'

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
        'The payment request failed.',
    )
  }

  return response.json() as Promise<T>
}

/**
 * Fetches every payment page for an admission so the Kendo Grid can offer
 * client-side search, sorting, and export across the complete history.
 */
export async function listAdmissionPayments(
  admissionId: number,
): Promise<Payment[]> {
  const pageSize = 100
  const items: Payment[] = []
  let page = 1
  let totalCount = 0

  do {
    const query = new URLSearchParams({
      page: String(page),
      pageSize: String(pageSize),
    })
    const response = await fetch(
      `${apiBaseUrl}/api/admissions/${admissionId}/payments?${query}`,
    )
    const result = await parseResponse<PagedResponse<Payment>>(response)

    items.push(...result.items)
    totalCount = result.totalCount
    page += 1

    if (result.items.length === 0) {
      break
    }
  } while (items.length < totalCount)

  return items
}

export async function createPayment(
  admissionId: number,
  payload: CreatePaymentPayload,
): Promise<Payment> {
  const response = await fetch(
    `${apiBaseUrl}/api/admissions/${admissionId}/payments`,
    {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload),
    },
  )
  return parseResponse<Payment>(response)
}

export async function getPayment(paymentId: number): Promise<Payment> {
  const response = await fetch(`${apiBaseUrl}/api/payments/${paymentId}`)
  return parseResponse<Payment>(response)
}

export async function reversePayment(
  paymentId: number,
  reason: string,
): Promise<Payment> {
  const response = await fetch(
    `${apiBaseUrl}/api/payments/${paymentId}/reversal`,
    {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ reason }),
    },
  )
  return parseResponse<Payment>(response)
}
