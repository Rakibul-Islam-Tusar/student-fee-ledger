import { useCallback, useEffect, useMemo, useState } from 'react'
import type { FormEvent } from 'react'
import { KendoGrid } from '../components/kendo/KendoGrid'
import type { KendoGridColumn } from '../components/kendo/KendoGrid'
import {
  activateCourse,
  createCourse,
  deactivateCourse,
  listAllCourses,
  updateCourse,
} from '../repositories/courseRepository'
import {
  createCourseFee,
  listCourseFees,
} from '../repositories/courseFeeRepository'
import type { Course, CourseFee } from '../types/course'

const courseColumns: KendoGridColumn[] = [
  {
    field: 'courseCode',
    title: 'Course Code',
    width: 165,
    filterable: { cell: { operator: 'contains', showOperators: false } },
  },
  {
    field: 'courseName',
    title: 'Course Name',
    width: 205,
    minWidth: 160,
    filterable: { cell: { operator: 'contains', showOperators: false } },
  },
  {
    field: 'programCount',
    title: 'Programs',
    width: 85,
  },
  {
    field: 'currentFeeAmount',
    title: 'Fee (Tk)',
    width: 105,
    template:
      '# if (currentFeeAmount === null) { #<span class="cell-muted">Not set</span># } else { #<span class="cell-strong">#= currentFeeAmount.toLocaleString() #</span># } #',
  },
  {
    field: 'isActive',
    title: 'Status',
    width: 85,
    template:
      '# if (isActive) { #<span class="branch-status branch-status--active">Active</span># } else { #<span class="branch-status branch-status--inactive">Inactive</span># } #',
  },
  {
    title: 'Actions',
    width: 250,
    sortable: false,
    filterable: false,
    groupable: false,
    menu: false,
    resizable: false,
    template:
      '<div class="program-row-actions">' +
      '<button type="button" class="k-button" data-action="edit" data-key="#= courseId #">Edit</button>' +
      '<button type="button" class="k-button" data-action="fees" data-key="#= courseId #">Fees</button>' +
      '# if (isActive) { #' +
      '<button type="button" class="k-button branch-action-danger" data-action="deactivate" data-key="#= courseId #">Deactivate</button>' +
      '# } else { #' +
      '<button type="button" class="k-button branch-action-success" data-action="activate" data-key="#= courseId #">Activate</button>' +
      '# } #' +
      '</div>',
  },
]

const courseSearchFields = ['courseCode', 'courseName']

function toDateTimeInputValue(date: Date) {
  const pad = (value: number) => String(value).padStart(2, '0')
  return (
    `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}` +
    `T${pad(date.getHours())}:${pad(date.getMinutes())}`
  )
}

function feeStatusClass(status: CourseFee['status']) {
  if (status === 'Current') {
    return 'branch-status branch-status--active'
  }

  if (status === 'Scheduled') {
    return 'branch-status fee-status--scheduled'
  }

  return 'branch-status branch-status--inactive'
}

export function CourseManagementPage() {
  const [courses, setCourses] = useState<Course[]>([])
  const [courseName, setCourseName] = useState('')
  const [editingCourse, setEditingCourse] = useState<Course | null>(null)
  const [feeCourse, setFeeCourse] = useState<Course | null>(null)
  const [feeRows, setFeeRows] = useState<CourseFee[]>([])
  const [feeAmount, setFeeAmount] = useState('')
  const [feeEffectiveFrom, setFeeEffectiveFrom] = useState('')
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [feeLoading, setFeeLoading] = useState(false)
  const [feeSaving, setFeeSaving] = useState(false)
  const [error, setError] = useState('')
  const [feeError, setFeeError] = useState('')

  const loadCourses = useCallback(async () => {
    setLoading(true)
    setError('')
    try {
      setCourses(await listAllCourses())
    } catch (exception) {
      setError(
        exception instanceof Error ? exception.message : 'Unable to load courses.',
      )
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    // oxlint-disable-next-line react/set-state-in-effect
    void loadCourses()
  }, [loadCourses])

  const activeCount = useMemo(
    () => courses.filter((course) => course.isActive).length,
    [courses],
  )

  const linkedCount = useMemo(
    () => courses.filter((course) => course.programCount > 0).length,
    [courses],
  )

  const feeConfiguredCount = useMemo(
    () => courses.filter((course) => course.currentFeeAmount !== null).length,
    [courses],
  )

  function startEdit(course: Course) {
    setEditingCourse(course)
    setCourseName(course.courseName)
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }

  function resetForm() {
    setEditingCourse(null)
    setCourseName('')
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (courseName.trim().length < 2) {
      setError('Course name must contain at least 2 characters.')
      return
    }

    setSaving(true)
    setError('')
    try {
      if (editingCourse) {
        await updateCourse(editingCourse.courseId, { courseName })
      } else {
        await createCourse({ courseName })
      }
      resetForm()
      await loadCourses()
    } catch (exception) {
      setError(
        exception instanceof Error ? exception.message : 'Unable to save course.',
      )
    } finally {
      setSaving(false)
    }
  }

  async function deactivate(course: Course) {
    if (!window.confirm(`Deactivate ${course.courseName}?`)) {
      return
    }

    setError('')
    try {
      await deactivateCourse(course.courseId)
      await loadCourses()
    } catch (exception) {
      setError(
        exception instanceof Error
          ? exception.message
          : 'Unable to deactivate course.',
      )
    }
  }

  async function activate(course: Course) {
    setError('')
    try {
      await activateCourse(course.courseId)
      await loadCourses()
    } catch (exception) {
      setError(
        exception instanceof Error ? exception.message : 'Unable to activate course.',
      )
    }
  }

  async function loadFeeHistory(courseId: number) {
    setFeeLoading(true)
    setFeeError('')
    try {
      setFeeRows(await listCourseFees(courseId))
    } catch (exception) {
      setFeeError(
        exception instanceof Error
          ? exception.message
          : 'Unable to load course fees.',
      )
    } finally {
      setFeeLoading(false)
    }
  }

  function openFees(course: Course) {
    setFeeCourse(course)
    setFeeRows([])
    setFeeError('')
    setFeeAmount('')
    setFeeEffectiveFrom(toDateTimeInputValue(new Date()))
    void loadFeeHistory(course.courseId)
  }

  function closeFees() {
    setFeeCourse(null)
    setFeeRows([])
    setFeeError('')
    setFeeAmount('')
  }

  async function submitFee(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!feeCourse) {
      return
    }

    const amount = Number(feeAmount)
    if (feeAmount.trim() === '' || !Number.isInteger(amount) || amount < 0) {
      setFeeError('Fee amount must be a whole number of Taka (0 or more).')
      return
    }

    if (!feeEffectiveFrom) {
      setFeeError('Effective date and time is required.')
      return
    }

    setFeeSaving(true)
    setFeeError('')
    try {
      await createCourseFee(feeCourse.courseId, {
        feeAmount: amount,
        effectiveFrom: new Date(feeEffectiveFrom).toISOString(),
      })
      setFeeAmount('')
      setFeeEffectiveFrom(toDateTimeInputValue(new Date()))
      await loadFeeHistory(feeCourse.courseId)
      await loadCourses()
    } catch (exception) {
      setFeeError(
        exception instanceof Error
          ? exception.message
          : 'Unable to add the course fee.',
      )
    } finally {
      setFeeSaving(false)
    }
  }

  return (
    <section className="module-page">
      <div className="page-heading">
        <div>
          <span className="status-badge">Setup</span>
          <h1>Course Management</h1>
          <p>Manage the global course catalogue, fees, and active status.</p>
        </div>
      </div>

      <form className="form-card" onSubmit={submit}>
        <div className="form-grid form-grid--single">
          <div className="form-field">
            <label htmlFor="course-name">Course name</label>
            <input
              id="course-name"
              value={courseName}
              maxLength={200}
              onChange={(event) => setCourseName(event.target.value)}
              placeholder="Enter course name"
            />
          </div>
        </div>

        <p className="grid-help form-hint">
          Courses are global. Attach a course to one or more programs from
          Program Management → Courses.
        </p>

        <div className="form-row">
          <button type="submit" disabled={saving}>
            {saving ? 'Saving...' : editingCourse ? 'Update' : 'Create'}
          </button>
          {editingCourse && (
            <button
              type="button"
              className="secondary-button"
              onClick={resetForm}
            >
              Cancel
            </button>
          )}
        </div>
      </form>

      {error && <div className="error-message">{error}</div>}

      <div className="stat-strip">
        <span className="stat-chip">Total: {courses.length}</span>
        <span className="stat-chip stat-chip--active">
          Active: {activeCount}
        </span>
        <span className="stat-chip stat-chip--inactive">
          Inactive: {courses.length - activeCount}
        </span>
        <span className="stat-chip">Linked to programs: {linkedCount}</span>
        <span className="stat-chip">Fees configured: {feeConfiguredCount}</span>
      </div>

      {feeCourse && (
        <div className="table-card assignment-card">
          <div className="grid-heading">
            <h2>Course fees — {feeCourse.courseName}</h2>
            <p className="grid-help">
              Course code {feeCourse.courseCode}. Fees are effective-dated and
              append-only: adding a fee closes the previous period, and existing
              admissions keep their snapshotted fee. A new effective date must
              be later than the latest one.
            </p>
          </div>

          {feeLoading ? (
            <p>Loading fee history...</p>
          ) : feeRows.length === 0 ? (
            <p className="grid-help">
              No fee is configured for this course yet.
            </p>
          ) : (
            <table className="assignment-table">
              <thead>
                <tr>
                  <th>Amount</th>
                  <th>Effective from</th>
                  <th>Effective to</th>
                  <th>Status</th>
                </tr>
              </thead>
              <tbody>
                {feeRows.map((row) => (
                  <tr key={row.courseFeeHistoryId}>
                    <td>{row.feeAmount.toLocaleString()} Tk</td>
                    <td>{new Date(row.effectiveFrom).toLocaleString()}</td>
                    <td>
                      {row.effectiveTo
                        ? new Date(row.effectiveTo).toLocaleString()
                        : 'Open'}
                    </td>
                    <td>
                      <span className={feeStatusClass(row.status)}>
                        {row.status}
                      </span>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}

          {feeError && <div className="error-message">{feeError}</div>}

          <form className="form-grid fee-form" onSubmit={submitFee} noValidate>
            <div className="form-field">
              <label htmlFor="fee-amount">Fee amount (Tk)</label>
              <input
                id="fee-amount"
                type="number"
                min="0"
                step="1"
                value={feeAmount}
                onChange={(event) => setFeeAmount(event.target.value)}
                placeholder="e.g. 4500"
              />
            </div>
            <div className="form-field">
              <label htmlFor="fee-effective-from">Effective from</label>
              <input
                id="fee-effective-from"
                type="datetime-local"
                value={feeEffectiveFrom}
                onChange={(event) => setFeeEffectiveFrom(event.target.value)}
              />
            </div>
            <div className="form-field fee-form-action">
              <button type="submit" disabled={feeSaving}>
                {feeSaving ? 'Adding...' : 'Add fee'}
              </button>
            </div>
          </form>

          <div className="form-row">
            <button
              type="button"
              className="secondary-button"
              onClick={closeFees}
            >
              Close
            </button>
          </div>
        </div>
      )}

      <div className="table-card">
        <div className="grid-heading">
          <h2>Courses</h2>
          <p className="grid-help">
            Click a header to sort, use the search box or column menus to
            filter, drag columns to resize or group, and export the current
            view to Excel.
          </p>
        </div>

        {loading && courses.length === 0 ? (
          <p>Loading courses...</p>
        ) : (
          <KendoGrid
            columns={courseColumns}
            data={courses}
            rowKey="courseId"
            pageSize={20}
            searchFields={courseSearchFields}
            searchPlaceholder="Search course code or name..."
            exportFileName="courses"
            onRefresh={() => void loadCourses()}
            onAction={(action, course) => {
              if (action === 'edit') {
                startEdit(course)
              } else if (action === 'fees') {
                openFees(course)
              } else if (action === 'deactivate') {
                void deactivate(course)
              } else if (action === 'activate') {
                void activate(course)
              }
            }}
          />
        )}
      </div>
    </section>
  )
}
