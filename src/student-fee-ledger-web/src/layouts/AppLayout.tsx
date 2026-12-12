import { NavLink, Outlet } from 'react-router-dom'
import '../App.css'
import { BranchProvider } from '../contexts/CashierBranchProvider'
import { useBranchContext } from '../contexts/useBranchContext'
import { BranchMultiColumnComboBox } from '../components/kendo/BranchMultiColumnComboBox'

function LayoutContent() {
  const {
    branches,
    selectedBranchId,
    setSelectedBranchId,
    isLoading,
    error,
  } = useBranchContext()
  return (
    <div className="app-shell">
      <aside className="app-sidebar">
        <div className="app-brand">Student Fee &amp; Due Ledger</div>
        <nav className="app-nav" aria-label="Main navigation">
          <NavLink to="/" end>
            Dashboard
          </NavLink>
          <NavLink to="/branches">Branches</NavLink>
          <NavLink to="/programs">Programs</NavLink>
          <NavLink to="/courses">Courses</NavLink>
          <NavLink to="/students">Students</NavLink>
          <NavLink to="/admissions">Admissions</NavLink>
          <NavLink to="/payments">Due Collection</NavLink>
          <NavLink to="/collections">Daily Collection</NavLink>
        </nav>
      </aside>
      <main className="app-content">
        <header className="app-topbar">
          <div>
            <span className="topbar-label">Current cashier branch</span>
            <strong>
              {branches.find((branch) => String(branch.branchId) === selectedBranchId)?.branchName ??
                'All Branches'}
            </strong>
          </div>
          <div className="topbar-control">
            <label htmlFor="global-cashier-branch">Branch</label>
            <BranchMultiColumnComboBox
              id="global-cashier-branch"
              branches={branches}
              value={selectedBranchId ? Number(selectedBranchId) : ''}
              disabled={isLoading}
              onChange={(value) =>
                setSelectedBranchId(value === '' ? '' : String(value))
              }
            />
          </div>
          {error && <span className="topbar-error">{error}</span>}
        </header>
        <div className="app-main-content">
          <Outlet />
        </div>
      </main>
    </div>
  )
}

export function AppLayout() {
  return <BranchProvider><LayoutContent /></BranchProvider>
}
