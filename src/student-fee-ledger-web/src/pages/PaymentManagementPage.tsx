import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { useParams, useSearchParams } from 'react-router-dom'
import { KendoGrid } from '../components/kendo/KendoGrid'
import type { KendoGridColumn } from '../components/kendo/KendoGrid'
import { StudentMultiColumnComboBox } from '../components/kendo/StudentMultiColumnComboBox'
import { AdmissionMultiColumnComboBox } from '../components/kendo/AdmissionMultiColumnComboBox'
import { listAllAdmissions } from '../repositories/admissionRepository'
import {
  createPayment,
  listAdmissionPayments,
  reversePayment,
} from '../repositories/paymentRepository'
import { listAllStudents } from '../repositories/studentRepository'
import type { Admission } from '../types/admission'
import type { Payment } from '../types/payment'
import type { Student } from '../types/student'
import { useBranchContext } from '../contexts/useBranchContext'

const taka = new Intl.NumberFormat('en-US', { maximumFractionDigits: 0 })

const statusTemplate =
  '# if (isReversed) { #<span class="branch-status branch-status--inactive">Reversed</span># } ' +
  'else { #<span class="branch-status branch-status--active">Posted</span># } #'

const paymentColumns: KendoGridColumn[] = [
  {
    field: 'paymentCode',
    title: 'Payment',
    width: 165,
    template:
      '<div class="cell-strong">#= paymentCode #</div>' +
      '<div class="cell-muted">Admission #= admissionCode #</div>',
    filterable: { cell: { operator: 'contains', showOperators: false } },
  },
  {
    field: 'receiptNumber',
    title: 'Receipt',
    width: 150,
    template: '<span class="cell-strong">#= receiptNumber #</span>',
    filterable: { cell: { operator: 'contains', showOperators: false } },
  },
  {
    field: 'amount',
    title: 'Amount',
    width: 100,
    template: '#= kendo.toString(amount, "n0") #',
  },
  {
      field: 'receivedAt',
    title: 'Received',
    width: 180,
    template:
      '#= new Date(receivedAt).toLocaleString("en-GB", { timeZone: "Asia/Dhaka", day: "2-digit", month: "short", year: "numeric", hour: "2-digit", minute: "2-digit" }) #',
  },
  {
    field: 'branchCode',
    title: 'Branch',
    width: 80,
  },
  {
    field: 'status',
    title: 'Status',
    width: 105,
    sortable: false,
    filterable: false,
    template: statusTemplate,
  },
  {
    title: 'Actions',
    width: 105,
    sortable: false,
    filterable: false,
    groupable: false,
    menu: false,
    resizable: false,
    template:
      '<div class="program-row-actions">' +
      '<button type="button" class="k-button" data-action="receipt" data-key="#= paymentId #">Receipt</button>' +
      '# if (!isReversed) { #' +
      '<button type="button" class="k-button" data-action="reverse" data-key="#= paymentId #">Reverse</button>' +
      '# } #' +
      '</div>',
  },
]

const paymentSearchFields = ['paymentCode', 'receiptNumber', 'branchCode']

function formatDateTime(value: string | null): string {
  if (!value) return '—'
  return new Date(value).toLocaleString('en-GB', {
    timeZone: 'Asia/Dhaka',
    day: '2-digit',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  })
}

function createIdempotencyKey(): string {
  if (typeof crypto !== 'undefined' && 'randomUUID' in crypto) {
    return crypto.randomUUID()
  }

  return `pay-${Date.now()}-${Math.random().toString(36).slice(2, 10)}`
}

export function PaymentManagementPage() {
  const { selectedBranchId } = useBranchContext()
  const { admissionId: admissionRouteId } = useParams()
  const [searchParams] = useSearchParams()
  const isAdmissionDetails = Boolean(admissionRouteId)
  const [admissions, setAdmissions] = useState<Admission[]>([])
  const [students, setStudents] = useState<Student[]>([])
  const [payments, setPayments] = useState<Payment[]>([])

  const [studentId, setStudentId] = useState('')
  const [admissionId, setAdmissionId] = useState('')
  const [amount, setAmount] = useState('')
  const [receivedAt, setReceivedAt] = useState('')

  const [loading, setLoading] = useState(true)
  const [loadingPayments, setLoadingPayments] = useState(false)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [receipt, setReceipt] = useState<Payment | null>(null)
  const [success, setSuccess] = useState('')
  const [reversingPaymentId, setReversingPaymentId] = useState<number | null>(
    null,
  )

  const idempotencyKeyRef = useRef<string | null>(null)
  const appliedDeepLinkRef = useRef(false)

  const loadReferenceData = useCallback(async () => {
    setLoading(true)
    setError('')
    setAdmissions([])
    setStudents([])
    try {
      const [admissionList, studentList] = await Promise.all([
        listAllAdmissions(false, selectedBranchId ? Number(selectedBranchId) : undefined),
        listAllStudents(selectedBranchId ? Number(selectedBranchId) : undefined),
      ])
      setAdmissions(admissionList)
      setStudents(studentList)
    } catch (exception) {
      setError(
        exception instanceof Error
          ? exception.message
          : 'Unable to load payment reference data.',
      )
    } finally {
      setLoading(false)
    }
  }, [selectedBranchId])

  useEffect(() => {
    // oxlint-disable-next-line react/set-state-in-effect
    void loadReferenceData()
  }, [loadReferenceData])

  const studentAdmissions = useMemo(
    () =>
      admissions.filter(
        (admission) =>
        admission.studentId === Number(studentId) &&
          (!selectedBranchId || admission.branchId === Number(selectedBranchId)) &&
          admission.isPosted &&
          !admission.isArchived,
      ),
    [admissions, selectedBranchId, studentId],
  )

  const selectedAdmission = useMemo(
    () =>
      studentAdmissions.find(
        (admission) => admission.admissionId === Number(admissionId),
      ) ?? null,
    [studentAdmissions, admissionId],
  )

  // Open a specific admission when arriving from the admission grid.
  useEffect(() => {
    if (appliedDeepLinkRef.current || admissions.length === 0) {
      return
    }

    const requested = Number(
      admissionRouteId ?? searchParams.get('admissionId') ?? '',
    )
    if (!Number.isFinite(requested) || requested <= 0) {
      appliedDeepLinkRef.current = true
      return
    }

    const target = admissions.find(
      (admission) =>
        admission.admissionId === requested &&
        (!selectedBranchId || admission.branchId === Number(selectedBranchId)) &&
        admission.isPosted &&
        !admission.isArchived,
    )
    if (target) {
      // oxlint-disable-next-line react/set-state-in-effect
      setStudentId(String(target.studentId))
      // oxlint-disable-next-line react/set-state-in-effect
      setAdmissionId(String(target.admissionId))
    }

    appliedDeepLinkRef.current = true
  }, [admissionRouteId, admissions, searchParams, selectedBranchId])

  useEffect(() => {
    if (!admissionId) {
      // oxlint-disable-next-line react/set-state-in-effect
      setPayments([])
      return
    }

    let cancelled = false
    // oxlint-disable-next-line react/set-state-in-effect
    setLoadingPayments(true)
    listAdmissionPayments(Number(admissionId))
      .then((list) => {
        if (!cancelled) {
          setPayments(list)
        }
      })
      .catch((exception: unknown) => {
        if (!cancelled) {
          setError(
            exception instanceof Error
              ? exception.message
              : 'Unable to load payment history.',
          )
        }
      })
      .finally(() => {
        if (!cancelled) {
          setLoadingPayments(false)
        }
      })

    return () => {
      cancelled = true
    }
  }, [admissionId])

  const postedAdmissions = useMemo(
    () =>
      admissions.filter(
        (admission) =>
          (!selectedBranchId || admission.branchId === Number(selectedBranchId)) &&
          admission.isPosted &&
          !admission.isArchived,
      ),
    [admissions, selectedBranchId],
  )
  const collectedTotal = postedAdmissions.reduce(
    (total, admission) => total + admission.totalPaid,
    0,
  )
  const outstandingTotal = postedAdmissions.reduce(
    (total, admission) => total + Math.max(0, admission.due),
    0,
  )

  function changeStudent(value: string) {
    setStudentId(value)
    setAdmissionId('')
    setPayments([])
    setReceipt(null)
    setError('')
    setSuccess('')
    idempotencyKeyRef.current = null
  }

  function changeAdmission(value: string) {
    setAdmissionId(value)
    setReceipt(null)
    setError('')
    setSuccess('')
    idempotencyKeyRef.current = null

  }

  async function refreshAfterPayment(admissionIdValue: number) {
    const [admissionList, paymentList] = await Promise.all([
      listAllAdmissions(false, selectedBranchId ? Number(selectedBranchId) : undefined),
      listAdmissionPayments(admissionIdValue),
    ])
    setAdmissions(admissionList)
    setPayments(paymentList)
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')

    if (!selectedAdmission) {
      setError('Select a posted admission to collect a payment.')
      return
    }

    if (!selectedBranchId) {
      setError('Select a cashier branch from the topbar.')
      return
    }

    const numericAmount = Number(amount)
    if (!Number.isInteger(numericAmount) || numericAmount <= 0) {
      setError('Payment amount must be a positive whole Taka amount.')
      return
    }

    if (numericAmount > selectedAdmission.due) {
      setError(
        `Payment amount cannot exceed the outstanding due of ${taka.format(
          selectedAdmission.due,
        )} Tk.`,
      )
      return
    }

    if (receivedAt) {
      const receivedDate = new Date(receivedAt)
      if (Number.isNaN(receivedDate.getTime())) {
        setError('Received date and time is invalid.')
        return
      }
      if (receivedDate.getTime() > Date.now()) {
        setError('Received date and time cannot be in the future.')
        return
      }
    }

    if (
      !window.confirm(
        `Post payment of ${taka.format(numericAmount)} Tk for admission ${
          selectedAdmission.admissionCode
        }? A receipt will be generated.`,
      )
    ) {
      return
    }

    const key = idempotencyKeyRef.current ?? createIdempotencyKey()
    idempotencyKeyRef.current = key

    setSaving(true)
    try {
      const created = await createPayment(selectedAdmission.admissionId, {
        amount: numericAmount,
        branchId: Number(selectedBranchId),
        receivedAt: receivedAt ? new Date(receivedAt).toISOString() : null,
        idempotencyKey: key,
      })

      idempotencyKeyRef.current = null
      setReceipt(created)
      setAmount('')
      setReceivedAt('')
      await refreshAfterPayment(selectedAdmission.admissionId)
    } catch (exception) {
      setError(
        exception instanceof Error
          ? exception.message
          : 'Unable to post the payment.',
      )
    } finally {
      setSaving(false)
    }
  }

  async function handlePaymentAction(action: string, payment: Payment) {
    if (action === 'receipt') {
      setReceipt(payment)
      return
    }

    if (action !== 'reverse' || payment.isReversed || reversingPaymentId !== null) {
      return
    }

    const reason = window.prompt(
      `Why should payment ${payment.paymentCode} be reversed?`,
    )
    if (reason === null) {
      return
    }

    const normalizedReason = reason.trim()
    if (!normalizedReason) {
      setError('A reversal reason is required.')
      return
    }

    if (
      !window.confirm(
        `Reverse payment ${payment.paymentCode}? This will restore ${taka.format(
          payment.amount,
        )} Tk to the admission due.`,
      )
    ) {
      return
    }

    setError('')
    setSuccess('')
    setReversingPaymentId(payment.paymentId)
    try {
      await reversePayment(payment.paymentId, normalizedReason)
      const [admissionList, paymentList] = await Promise.all([
      listAllAdmissions(false, selectedBranchId ? Number(selectedBranchId) : undefined),
        listAdmissionPayments(payment.admissionId),
      ])
      setAdmissions(admissionList)
      setPayments(paymentList)
      setSuccess(`Payment ${payment.paymentCode} was reversed successfully.`)
    } catch (exception) {
      setError(
        exception instanceof Error
          ? exception.message
          : 'Unable to reverse the payment.',
      )
    } finally {
      setReversingPaymentId(null)
    }
  }

  return (
    <section className="module-page">
      <div className="page-heading">
        <div>
          <span className="status-badge">Finance</span>
          <h1>
            {isAdmissionDetails ? 'Payment Details' : 'Due Collection'}
          </h1>
          <p>
            {isAdmissionDetails
              ? 'Review payment history and collect an installment for this admission.'
              : 'Collect installments against posted admissions and issue branch-sequential receipts.'}
          </p>
        </div>
      </div>

      <form className="form-card" onSubmit={submit} noValidate>
        <div className="form-grid">
          <div className="form-field">
            <label htmlFor="payment-student">Student</label>
            <StudentMultiColumnComboBox
              id="payment-student"
              students={students}
              value={studentId ? Number(studentId) : ''}
              onChange={(value) => changeStudent(value === '' ? '' : String(value))}
            />
          </div>
          <div className="form-field">
            <label htmlFor="payment-admission">Admission</label>
            <AdmissionMultiColumnComboBox
              id="payment-admission"
              admissions={studentAdmissions}
              value={admissionId ? Number(admissionId) : ''}
              disabled={!studentId || studentAdmissions.length === 0}
              onChange={(value) => changeAdmission(value === '' ? '' : String(value))}
            />
          </div>
        </div>

        {selectedAdmission && (
          <div className="fee-preview">
            <span>Payable: {taka.format(selectedAdmission.totalPayable)} Tk</span>
            <span>Paid: {taka.format(selectedAdmission.totalPaid)} Tk</span>
            <span className="cell-strong">
              Due: {taka.format(selectedAdmission.due)} Tk
            </span>
          </div>
        )}

        <div className="form-grid payment-amount-grid">
          <div className="form-field">
            <label htmlFor="payment-amount">Amount (Tk)</label>
            <input
              id="payment-amount"
              type="number"
              min={1}
              step={1}
              value={amount}
              disabled={!selectedAdmission}
              onChange={(event) => setAmount(event.target.value)}
              placeholder="Whole Taka"
            />
          </div>
          <div className="form-field">
            <label htmlFor="payment-received-at">Received date and time</label>
            <input
              id="payment-received-at"
              type="datetime-local"
              value={receivedAt}
              disabled={!selectedAdmission}
              onChange={(event) => setReceivedAt(event.target.value)}
            />
          </div>
          <div className="form-field payment-full-due">
            <span className="cell-muted">Optional timestamp</span>
            <button
              type="button"
              className="secondary-button"
              disabled={!selectedAdmission || selectedAdmission.due <= 0}
              onClick={() =>
                selectedAdmission &&
                setAmount(String(selectedAdmission.due))
              }
            >
              Set full due
            </button>
          </div>
        </div>

        <p className="grid-help form-hint">
          Only posted admissions accept payments. The receipt serial is scoped
           by collection branch; leave the timestamp blank to
          use the current Bangladesh time.
        </p>

        <div className="form-row">
          <button
            type="submit"
             disabled={saving || !selectedAdmission || !selectedBranchId}
          >
            {saving ? 'Posting...' : 'Post payment'}
          </button>
          <span className="cell-muted">
            {selectedAdmission
              ? `Outstanding due: ${taka.format(selectedAdmission.due)} Tk`
              : 'Select an admission to continue.'}
          </span>
        </div>
      </form>

      {error && <div className="error-message">{error}</div>}
      {success && <div className="success-message">{success}</div>}

      {receipt && (
        <div className="receipt-panel" data-testid="receipt-panel">
          <div className="receipt-head">
            <div>
              <span className="status-badge">Receipt</span>
              <h2>{receipt.receiptNumber}</h2>
              <p className="cell-muted">
                Payment {receipt.paymentCode} · Admission{' '}
                {receipt.admissionCode}
              </p>
            </div>
            <div className="receipt-actions">
              <button
                type="button"
                className="secondary-button"
                onClick={() => window.print()}
              >
                Print receipt
              </button>
            </div>
          </div>
          <div className="receipt-grid">
            <div>
              <span className="cell-muted">Student</span>
              <div className="cell-strong">{receipt.studentName}</div>
              <div className="cell-muted">
                {receipt.studentCode} · {receipt.mobile}
              </div>
            </div>
            <div>
              <span className="cell-muted">Collection branch</span>
              <div className="cell-strong">
                {receipt.branchCode} — {receipt.branchName}
              </div>
            </div>
            <div>
              <span className="cell-muted">Amount</span>
              <div className="cell-strong">{taka.format(receipt.amount)} Tk</div>
            </div>
            <div>
              <span className="cell-muted">Received</span>
              <div className="cell-strong">
                {formatDateTime(receipt.receivedAt)}
              </div>
            </div>
            <div>
              <span className="cell-muted">Posted</span>
              <div className="cell-strong">
                {formatDateTime(receipt.postedAt)}
              </div>
            </div>
            <div>
              <span className="cell-muted">Remaining due</span>
              <div className="cell-strong">
                {taka.format(receipt.admissionDue)} Tk
              </div>
            </div>
          </div>
        </div>
      )}

      <div className="stat-strip">
        <span className="stat-chip">
          Posted admissions: {postedAdmissions.length}
        </span>
        <span className="stat-chip stat-chip--active">
          Collected: {taka.format(collectedTotal)} Tk
        </span>
        <span className="stat-chip">
          Outstanding: {taka.format(outstandingTotal)} Tk
        </span>
      </div>

      <div className="table-card">
        <div className="grid-heading">
          <h2>Payment history</h2>
          <p className="grid-help">
            Posted payments are immutable. Select an admission to load its
            receipt history.
          </p>
        </div>

        {loading ? (
          <p>Loading payments...</p>
        ) : admissionId && loadingPayments && payments.length === 0 ? (
          <p>Loading payment history...</p>
        ) : (
          <KendoGrid
            columns={paymentColumns}
            data={payments}
            rowKey="paymentId"
            pageSize={20}
            searchFields={paymentSearchFields}
            searchPlaceholder="Search payment code, receipt, or branch..."
            exportFileName="payments"
            onRefresh={() => {
              if (admissionId) {
                void listAdmissionPayments(Number(admissionId)).then(setPayments)
              }
            }}
            onAction={handlePaymentAction}
          />
        )}
      </div>
    </section>
  )
}
