import { useEffect, useMemo, useState } from 'react'
import { apiBaseUrl } from '../services/apiConfig'
import { getDashboard } from '../repositories/dashboardRepository'
import type { Dashboard } from '../types/dashboard'
import { useBranchContext } from '../contexts/useBranchContext'

const taka = new Intl.NumberFormat('en-US', { maximumFractionDigits: 0 })

function formatDate(value: string): string {
  return new Date(`${value}T00:00:00`).toLocaleDateString('en-GB', {
    day: '2-digit',
    month: 'short',
  })
}

export function HomePage() {
  const { selectedBranchId } = useBranchContext()
  const [dashboard, setDashboard] = useState<Dashboard | null>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    setDashboard(null)
    setError('')
    getDashboard(7, selectedBranchId ? Number(selectedBranchId) : undefined)
      .then(setDashboard)
      .catch((exception: unknown) => {
        setError(
          exception instanceof Error
            ? exception.message
            : 'Unable to load dashboard.',
        )
      })
  }, [selectedBranchId])

  const maxPayment = useMemo(
    () =>
      Math.max(
        1,
        ...(dashboard?.dailyPoints.map((point) => point.paymentAmount) ?? []),
      ),
    [dashboard],
  )
  const maxAdmissions = useMemo(
    () =>
      Math.max(
        1,
        ...(dashboard?.dailyPoints.map((point) => point.admissionCount) ?? []),
      ),
    [dashboard],
  )

  return (
    <section className="dashboard-page">
      <div className="page-heading">
        <span className="status-badge">Overview</span>
        <h1>Dashboard</h1>
        <p>Live student, admission, due, and collection summary.</p>
      </div>

      {error && <div className="error-message">{error}</div>}
      {!dashboard && !error && <p>Loading dashboard...</p>}
      {!selectedBranchId && !error && (
        <p>Showing statistics for all branches. Select a branch from the topbar to narrow this view.</p>
      )}

      {dashboard && (
        <>
          <div className="dashboard-stat-grid">
            <div className="dashboard-stat-card">
              <span>Active students</span>
              <strong>{dashboard.activeStudentCount}</strong>
            </div>
            <div className="dashboard-stat-card">
              <span>Active courses</span>
              <strong>{dashboard.activeCourseCount}</strong>
            </div>
            <div className="dashboard-stat-card">
              <span>Active programs</span>
              <strong>{dashboard.activeProgramCount}</strong>
            </div>
            <div className="dashboard-stat-card">
              <span>Active admissions</span>
              <strong>{dashboard.activeAdmissionCount}</strong>
            </div>
            <div className="dashboard-stat-card dashboard-stat-card--warning">
              <span>Due admissions</span>
              <strong>{dashboard.dueAdmissionCount}</strong>
            </div>
            <div className="dashboard-stat-card dashboard-stat-card--success">
              <span>Fully paid admissions</span>
              <strong>{dashboard.fullyPaidAdmissionCount}</strong>
            </div>
            <div className="dashboard-stat-card dashboard-stat-card--wide">
              <span>Total outstanding due</span>
              <strong>{taka.format(dashboard.totalOutstandingDue)} Tk</strong>
            </div>
          </div>

          <div className="dashboard-collection-grid">
            <div className="dashboard-panel">
              <h2>Today&apos;s collection</h2>
              <div className="collection-row">
                <span>Today&apos;s admissions</span>
                <strong>{taka.format(dashboard.todayAdmissionCollection)} Tk</strong>
              </div>
              <div className="collection-row">
                <span>Previous due admissions</span>
                <strong>
                  {taka.format(dashboard.todayPreviousDueCollection)} Tk
                </strong>
              </div>
              <div className="collection-row collection-row--total">
                <span>Total collection</span>
                <strong>{taka.format(dashboard.todayTotalCollection)} Tk</strong>
              </div>
            </div>

            <div className="dashboard-panel">
              <h2>Last 7 days</h2>
              <div
                className="dashboard-chart"
                aria-label="Daily admissions and collections"
              >
                {dashboard.dailyPoints.map((point) => (
                  <div className="dashboard-chart-column" key={point.date}>
                    <div className="dashboard-chart-bars">
                      <div className="dashboard-chart-track">
                        <div
                          className="dashboard-chart-bar dashboard-chart-bar--admission"
                          style={{
                            height: `${Math.max(
                              4,
                              (point.admissionCount / maxAdmissions) * 100,
                            )}%`,
                          }}
                          title={`${point.admissionCount} admissions`}
                        />
                      </div>
                      <div className="dashboard-chart-track">
                        <div
                          className="dashboard-chart-bar dashboard-chart-bar--payment"
                          style={{
                            height: `${Math.max(
                              4,
                              (point.paymentAmount / maxPayment) * 100,
                            )}%`,
                          }}
                          title={`${taka.format(point.paymentAmount)} Tk`}
                        />
                      </div>
                    </div>
                    <strong>{point.admissionCount}</strong>
                    <span>{formatDate(point.date)}</span>
                  </div>
                ))}
              </div>
              <p className="dashboard-chart-help">
                Blue bar = admissions; green bar = payment collection.
              </p>
            </div>
          </div>

          <p className="dashboard-source">
            As of {formatDate(dashboard.asOfDate)} · API: {apiBaseUrl}
          </p>
        </>
      )}
    </section>
  )
}
