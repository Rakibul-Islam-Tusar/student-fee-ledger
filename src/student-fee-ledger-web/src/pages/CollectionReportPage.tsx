import { useCallback, useEffect, useState } from 'react'
import { getBranchCollection } from '../repositories/collectionRepository'
import type { BranchCollection } from '../types/collection'
import { useBranchContext } from '../contexts/useBranchContext'

const taka = new Intl.NumberFormat('en-US', { maximumFractionDigits: 0 })

function today(): string {
  const value = new Date()
  const year = value.getFullYear()
  const month = String(value.getMonth() + 1).padStart(2, '0')
  const day = String(value.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

export function CollectionReportPage() {
  const { selectedBranchId } = useBranchContext()
  const [date, setDate] = useState(today)
  const [report, setReport] = useState<BranchCollection | null>(null)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState('')

  const loadReport = useCallback(async () => {
    if (!selectedBranchId || !date) {
      setReport(null)
      setError('Select a cashier branch from the topbar and a date.')
      return
    }
    setLoading(true)
    setError('')
    setReport(null)
    try {
      setReport(await getBranchCollection(Number(selectedBranchId), date))
    } catch (exception) {
      setReport(null)
      setError(exception instanceof Error ? exception.message : 'Unable to load collection report.')
    } finally {
      setLoading(false)
    }
  }, [date, selectedBranchId])

  useEffect(() => {
    void loadReport()
  }, [loadReport])

  return (
    <section className="module-page">
      <div className="page-heading">
        <div>
          <span className="status-badge">Finance</span>
          <h1>Daily Collection</h1>
          <p>Branch-wise payment and reversal reconciliation by Bangladesh business date.</p>
        </div>
      </div>

      <form className="form-card" onSubmit={(event) => { event.preventDefault(); void loadReport() }}>
        <div className="form-grid">
          <div className="form-field">
            <span className="cell-muted">Selected branch</span>
            <strong>{report?.branchName ?? 'Choose a branch from the topbar'}</strong>
          </div>
          <div className="form-field">
            <label htmlFor="collection-date">Date</label>
            <input id="collection-date" type="date" value={date} onChange={(event) => setDate(event.target.value)} />
          </div>
        </div>
        <button type="submit" disabled={loading}>{loading ? 'Loading...' : 'View report'}</button>
      </form>

      {error && <div className="error-message">{error}</div>}

      {report && (
        <>
          <div className="stat-strip">
            <span className="stat-chip">Gross: {taka.format(report.grossCollection)} Tk</span>
            <span className="stat-chip">Reversals: {taka.format(report.totalReversals)} Tk</span>
            <span className="stat-chip stat-chip--active">Net: {taka.format(report.netCollection)} Tk</span>
          </div>
          <div className="table-card">
            <h2>Payments</h2>
            {report.payments.length === 0 ? <p>No payments received on this date.</p> : (
              <div className="table-wrapper"><table><thead><tr><th>Receipt</th><th>Student</th><th>Amount</th><th>Received</th></tr></thead>
                <tbody>{report.payments.map((payment) => <tr key={payment.paymentId}><td>{payment.receiptNumber}</td><td>{payment.studentName}</td><td>{taka.format(payment.amount)} Tk</td><td>{new Date(payment.receivedAt).toLocaleString('en-GB', { timeZone: 'Asia/Dhaka' })}</td></tr>)}</tbody>
              </table></div>
            )}
          </div>
          <div className="table-card">
            <h2>Reversals</h2>
            {report.reversals.length === 0 ? <p>No reversals recorded on this date.</p> : (
              <div className="table-wrapper"><table><thead><tr><th>Reversal</th><th>Receipt</th><th>Amount</th><th>Reason</th><th>Reversed</th></tr></thead>
                <tbody>{report.reversals.map((reversal) => <tr key={reversal.reversalId}><td>{reversal.reversalCode}</td><td>{reversal.receiptNumber}</td><td>{taka.format(reversal.amount)} Tk</td><td>{reversal.reason}</td><td>{new Date(reversal.reversedAt).toLocaleString('en-GB', { timeZone: 'Asia/Dhaka' })}</td></tr>)}</tbody>
              </table></div>
            )}
          </div>
        </>
      )}
    </section>
  )
}
