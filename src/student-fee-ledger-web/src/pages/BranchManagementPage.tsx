import { useCallback, useEffect, useMemo, useState } from 'react'
import type { FormEvent } from 'react'
import { KendoGrid } from '../components/kendo/KendoGrid'
import type { KendoGridColumn } from '../components/kendo/KendoGrid'
import {
  activateBranch,
  createBranch,
  deactivateBranch,
  listAllBranches,
  updateBranch,
} from '../repositories/branchRepository'
import type { Branch } from '../types/branch'

const branchColumns: KendoGridColumn[] = [
  {
    field: 'branchCode',
    title: 'Code',
    width: 130,
    filterable: { cell: { operator: 'contains', showOperators: false } },
  },
  {
    field: 'branchName',
    title: 'Branch Name',
    minWidth: 260,
    filterable: { cell: { operator: 'contains', showOperators: false } },
  },
  {
    field: 'isActive',
    title: 'Status',
    width: 160,
    template:
      '# if (isActive) { #<span class="branch-status branch-status--active">Active</span># } else { #<span class="branch-status branch-status--inactive">Inactive</span># } #',
  },
  {
    title: 'Actions',
    width: 300,
    sortable: false,
    filterable: false,
    groupable: false,
    menu: false,
    resizable: false,
    template:
      '<button type="button" class="k-button" data-action="edit" data-key="#= branchId #">Edit</button>' +
      '# if (isActive) { #' +
      '<button type="button" class="k-button branch-action-danger" data-action="deactivate" data-key="#= branchId #">Deactivate</button>' +
      '# } else { #' +
      '<button type="button" class="k-button branch-action-success" data-action="activate" data-key="#= branchId #">Activate</button>' +
      '# } #',
  },
]

const branchSearchFields = ['branchCode', 'branchName']

export function BranchManagementPage() {
  const [branches, setBranches] = useState<Branch[]>([])
  const [branchName, setBranchName] = useState('')
  const [editingBranch, setEditingBranch] = useState<Branch | null>(null)
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')

  const loadBranches = useCallback(async () => {
    setLoading(true)
    setError('')
    try {
      setBranches(await listAllBranches())
    } catch (exception) {
      setError(
        exception instanceof Error ? exception.message : 'Unable to load branches.',
      )
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    // oxlint-disable-next-line react/set-state-in-effect
    void loadBranches()
  }, [loadBranches])

  const activeCount = useMemo(
    () => branches.filter((branch) => branch.isActive).length,
    [branches],
  )

  function startEdit(branch: Branch) {
    setEditingBranch(branch)
    setBranchName(branch.branchName)
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }

  function resetForm() {
    setEditingBranch(null)
    setBranchName('')
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (branchName.trim().length < 2) {
      setError('Branch name must contain at least 2 characters.')
      return
    }

    setSaving(true)
    setError('')
    try {
      if (editingBranch) {
        await updateBranch(editingBranch.branchId, { branchName })
      } else {
        await createBranch({ branchName })
      }
      resetForm()
      await loadBranches()
    } catch (exception) {
      setError(
        exception instanceof Error ? exception.message : 'Unable to save branch.',
      )
    } finally {
      setSaving(false)
    }
  }

  async function deactivate(branch: Branch) {
    if (!window.confirm(`Deactivate ${branch.branchName}?`)) {
      return
    }

    setError('')
    try {
      await deactivateBranch(branch.branchId)
      await loadBranches()
    } catch (exception) {
      setError(
        exception instanceof Error
          ? exception.message
          : 'Unable to deactivate branch.',
      )
    }
  }

  async function activate(branch: Branch) {
    setError('')
    try {
      await activateBranch(branch.branchId)
      await loadBranches()
    } catch (exception) {
      setError(
        exception instanceof Error ? exception.message : 'Unable to activate branch.',
      )
    }
  }

  return (
    <section className="module-page">
      <div className="page-heading">
        <div>
          <span className="status-badge">Setup</span>
          <h1>Branch Management</h1>
          <p>Manage operational branches and their active status.</p>
        </div>
      </div>

      <form className="form-card" onSubmit={submit}>
        <label htmlFor="branch-name">Branch name</label>
        <div className="form-row">
          <input
            id="branch-name"
            value={branchName}
            maxLength={200}
            onChange={(event) => setBranchName(event.target.value)}
            placeholder="Enter branch name"
          />
          <button type="submit" disabled={saving}>
            {saving ? 'Saving...' : editingBranch ? 'Update' : 'Create'}
          </button>
          {editingBranch && (
            <button type="button" className="secondary-button" onClick={resetForm}>
              Cancel
            </button>
          )}
        </div>
      </form>

      {error && <div className="error-message">{error}</div>}

      <div className="stat-strip">
        <span className="stat-chip">Total: {branches.length}</span>
        <span className="stat-chip stat-chip--active">
          Active: {activeCount}
        </span>
        <span className="stat-chip stat-chip--inactive">
          Inactive: {branches.length - activeCount}
        </span>
      </div>

      <div className="table-card">
        <div className="grid-heading">
          <h2>Branches</h2>
          <p className="grid-help">
            Click a header to sort, use the search box or column menus to
            filter, drag column edges to resize, drag headers to reorder or
            group, and export the current view to Excel.
          </p>
        </div>

        {loading && branches.length === 0 ? (
          <p>Loading branches...</p>
        ) : (
          <KendoGrid
            columns={branchColumns}
            data={branches}
            rowKey="branchId"
            pageSize={20}
            searchFields={branchSearchFields}
            searchPlaceholder="Search code or name..."
            exportFileName="branches"
            onRefresh={() => void loadBranches()}
            onAction={(action, branch) => {
              if (action === 'edit') {
                startEdit(branch)
              } else if (action === 'deactivate') {
                void deactivate(branch)
              } else if (action === 'activate') {
                void activate(branch)
              }
            }}
          />
        )}
      </div>
    </section>
  )
}
