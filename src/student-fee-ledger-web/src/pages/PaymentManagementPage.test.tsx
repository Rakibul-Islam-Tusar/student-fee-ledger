import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { PaymentManagementPage } from './PaymentManagementPage'
import type { Admission } from '../types/admission'
import type { Payment } from '../types/payment'

const {
  listAllAdmissions,
  listAllStudents,
  listAllBranches,
    listAdmissionPayments,
    createPayment,
    reversePayment,
} = vi.hoisted(() => ({
  listAllAdmissions: vi.fn(),
  listAllStudents: vi.fn(),
  listAllBranches: vi.fn(),
  listAdmissionPayments: vi.fn(),
  createPayment: vi.fn(),
  reversePayment: vi.fn(),
}))

vi.mock('../repositories/admissionRepository', () => ({ listAllAdmissions }))
vi.mock('../repositories/studentRepository', () => ({ listAllStudents }))
vi.mock('../repositories/branchRepository', () => ({ listAllBranches }))
vi.mock('../repositories/paymentRepository', () => ({
  listAdmissionPayments,
  createPayment,
  reversePayment,
}))

// The real adapter needs jQuery/Kendo, which jsdom does not load.
vi.mock('../components/kendo/KendoGrid', () => ({
  KendoGrid: ({
    data,
    onAction,
  }: {
    data: Payment[]
    onAction?: (action: string, payment: Payment) => void
  }) => (
    <div data-testid="kendo-grid">
      {data.map((payment) => (
        <div key={payment.paymentId}>
          <span>{payment.paymentCode}</span>
          <span>{payment.receiptNumber}</span>
          <button
            type="button"
            onClick={() => onAction?.('receipt', payment)}
          >
            Receipt {payment.paymentId}
          </button>
          {!payment.isReversed && (
            <button
              type="button"
              onClick={() => onAction?.('reverse', payment)}
            >
              Reverse {payment.paymentId}
            </button>
          )}
        </div>
      ))}
    </div>
  ),
}))

const sampleStudent = {
  studentId: 11,
  studentCode: 'STU-101226-1001',
  studentName: 'Rahim Uddin',
  mobile: '01712345678',
  address: null,
  createdAt: '2026-12-10T03:00:00Z',
  admissionCount: 1,
}

const sampleBranch = {
  branchId: 1,
  branchCode: '001',
  branchName: 'Main Campus',
  isActive: true,
}

const sampleAdmission: Admission = {
  admissionId: 1,
  admissionCode: 1,
  studentId: 11,
  studentCode: 'STU-101226-1001',
  studentName: 'Rahim Uddin',
  mobile: '01712345678',
  branchId: 1,
  branchCode: '001',
  branchName: 'Main Campus',
  programId: 2,
  programCode: 'PRG-001-101226-1001',
  programName: 'Diploma in Accounting',
  isPosted: true,
  isArchived: false,
  admissionDate: '2026-12-10T03:00:00Z',
  postedAt: '2026-12-10T04:00:00Z',
  archivedAt: null,
  totalFee: 4500,
  totalDiscount: 450,
  totalPayable: 4050,
  totalPaid: 0,
  due: 4050,
  courses: [],
}

const samplePayment: Payment = {
  paymentId: 7,
  paymentCode: 'PAY-0010000001',
  admissionId: 1,
  admissionCode: 1,
  studentCode: 'STU-101226-1001',
  studentName: 'Rahim Uddin',
  mobile: '01712345678',
  branchId: 1,
  branchCode: '001',
  branchName: 'Main Campus',
  amount: 1000,
  receiptNumber: '0010000001',
  receivedAt: '2026-12-10T05:00:00Z',
  postedAt: '2026-12-10T05:00:00Z',
  status: 'Posted',
  isReversed: false,
  admissionPayable: 4050,
  admissionPaid: 1000,
  admissionDue: 3050,
}

function renderPage() {
  render(
    <MemoryRouter>
      <PaymentManagementPage />
    </MemoryRouter>,
  )
}

async function selectAdmission() {
  fireEvent.change(await screen.findByLabelText('Student'), {
    target: { value: '11' },
  })
  fireEvent.change(await screen.findByLabelText('Admission'), {
    target: { value: '1' },
  })
}

describe('PaymentManagementPage', () => {
  beforeEach(() => {
    listAllAdmissions.mockResolvedValue([sampleAdmission])
    listAllStudents.mockResolvedValue([sampleStudent])
    listAllBranches.mockResolvedValue([sampleBranch])
    listAdmissionPayments.mockResolvedValue([])
    createPayment.mockResolvedValue(samplePayment)
    reversePayment.mockResolvedValue({ ...samplePayment, isReversed: true })
    vi.spyOn(window, 'confirm').mockReturnValue(true)
  })

  afterEach(() => {
    cleanup()
    vi.clearAllMocks()
    vi.restoreAllMocks()
  })

  it('lists posted admissions with their outstanding due', async () => {
    renderPage()

    await selectAdmission()

    expect(await screen.findByText('Payable: 4,050 Tk')).toBeTruthy()
    expect(screen.getByText('Paid: 0 Tk')).toBeTruthy()
    expect(screen.getByText('Due: 4,050 Tk')).toBeTruthy()
    await waitFor(() => {
      expect(listAdmissionPayments).toHaveBeenCalledWith(1)
    })
  })

  it('posts a partial payment and shows the generated receipt', async () => {
    renderPage()
    await selectAdmission()

    fireEvent.change(screen.getByLabelText('Amount (Tk)'), {
      target: { value: '1000' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Post payment' }))

    await waitFor(() => {
      expect(createPayment).toHaveBeenCalledTimes(1)
    })

    const [admissionId, payload] = createPayment.mock.calls[0]
    expect(admissionId).toBe(1)
    expect(payload).toMatchObject({
      amount: 1000,
      branchId: 1,
    })
    expect(payload.idempotencyKey).toEqual(expect.any(String))

    const panel = await screen.findByTestId('receipt-panel')
    expect(panel.textContent).toContain('0010000001')
    expect(panel.textContent).toContain('1,000 Tk')
  })

  it('blocks an amount above the outstanding due before calling the API', async () => {
    renderPage()
    await selectAdmission()

    fireEvent.change(screen.getByLabelText('Amount (Tk)'), {
      target: { value: '5000' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Post payment' }))

    expect(
      await screen.findByText(
        'Payment amount cannot exceed the outstanding due of 4,050 Tk.',
      ),
    ).toBeTruthy()
    expect(createPayment).not.toHaveBeenCalled()
  })

  it('shows a stored receipt from payment history', async () => {
    listAdmissionPayments.mockResolvedValue([samplePayment])
    renderPage()
    await selectAdmission()

    fireEvent.click(await screen.findByRole('button', { name: 'Receipt 7' }))

    const panel = await screen.findByTestId('receipt-panel')
    expect(panel.textContent).toContain('0010000001')
  })

  it('requires a reason and confirmation before reversing a payment', async () => {
    listAdmissionPayments.mockResolvedValue([samplePayment])
    vi.spyOn(window, 'prompt').mockReturnValue('')
    renderPage()
    await selectAdmission()

    fireEvent.click(await screen.findByRole('button', { name: 'Reverse 7' }))

    expect(await screen.findByText('A reversal reason is required.')).toBeTruthy()
    expect(reversePayment).not.toHaveBeenCalled()
  })

  it('reverses a payment and refreshes payment history and totals', async () => {
    listAdmissionPayments.mockResolvedValue([samplePayment])
    vi.spyOn(window, 'prompt').mockReturnValue('Wrong amount')
    vi.spyOn(window, 'confirm').mockReturnValue(true)
    reversePayment.mockResolvedValue({ ...samplePayment, isReversed: true })
    listAllAdmissions
      .mockResolvedValueOnce([sampleAdmission])
      .mockResolvedValueOnce([{ ...sampleAdmission, totalPaid: 0, due: 4050 }])
    renderPage()
    await selectAdmission()

    fireEvent.click(await screen.findByRole('button', { name: 'Reverse 7' }))

    await waitFor(() => {
      expect(reversePayment).toHaveBeenCalledWith(7, 'Wrong amount')
      expect(listAdmissionPayments).toHaveBeenCalledTimes(2)
    })
    expect(
      await screen.findByText('Payment PAY-0010000001 was reversed successfully.'),
    ).toBeTruthy()
  })
})
