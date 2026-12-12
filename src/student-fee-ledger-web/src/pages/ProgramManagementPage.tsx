import { useCallback, useEffect, useMemo, useState } from 'react'
import type { FormEvent } from 'react'
import { KendoGrid } from '../components/kendo/KendoGrid'
import type { KendoGridColumn } from '../components/kendo/KendoGrid'
import { BranchMultiColumnComboBox } from '../components/kendo/BranchMultiColumnComboBox'
import { listAllBranches } from '../repositories/branchRepository'
import { listAllCourses } from '../repositories/courseRepository'
import {
  activateProgram,
  createProgram,
  deactivateProgram,
  listAllPrograms,
  listProgramBranches,
  listProgramCourses,
  saveProgramBranches,
  saveProgramCourses,
  updateProgram,
} from '../repositories/programRepository'
import type { Branch } from '../types/branch'
import type { Course } from '../types/course'
import type { Program } from '../types/program'

type AssignmentRow = {
  branchId: number
  branchCode: string
  branchName: string
  seatCapacity: number
  assigned: boolean
}

type CourseAssignmentRow = {
  courseId: number
  courseCode: string
  courseName: string
  assigned: boolean
}

const programColumns: KendoGridColumn[] = [
  {
    field: 'programCode',
    title: 'Program Code',
    width: 170,
    filterable: { cell: { operator: 'contains', showOperators: false } },
  },
  {
    field: 'programName',
    title: 'Program Name',
    width: 235,
    minWidth: 170,
    filterable: { cell: { operator: 'contains', showOperators: false } },
    template:
      '<div class="program-name-cell">' +
      '<span class="program-name">#= programName #</span>' +
      '<span class="program-branch">' +
      '# if (primaryBranchCode) { #<span>#= primaryBranchCode # · #= primaryBranchName # · </span># } else { #<span>No branch · </span># } #' +
      '<span>#= courseCount # # if (courseCount == 1) { #course# } else { #courses# } #</span>' +
      '</span>' +
      '</div>',
  },
  {
    field: 'totalSeatCapacity',
    title: 'Seats',
    width: 100,
    template:
      '#= totalSeatCapacity # <span class="cell-muted">(#= branchCount #)</span>',
  },
  {
    field: 'isActive',
    title: 'Status',
    width: 88,
    template:
      '# if (isActive) { #<span class="branch-status branch-status--active">Active</span># } else { #<span class="branch-status branch-status--inactive">Inactive</span># } #',
  },
  {
    title: 'Actions',
    width: 292,
    sortable: false,
    filterable: false,
    groupable: false,
    menu: false,
    resizable: false,
    template:
      '<div class="program-row-actions">' +
      '<button type="button" class="k-button" data-action="edit" data-key="#= programId #">Edit</button>' +
      '<button type="button" class="k-button" data-action="branches" data-key="#= programId #">Branches</button>' +
      '<button type="button" class="k-button" data-action="courses" data-key="#= programId #">Courses</button>' +
      '# if (isActive) { #' +
      '<button type="button" class="k-button branch-action-danger" data-action="deactivate" data-key="#= programId #">Deactivate</button>' +
      '# } else { #' +
      '<button type="button" class="k-button branch-action-success" data-action="activate" data-key="#= programId #">Activate</button>' +
      '# } #' +
      '</div>',
  },
]

const programSearchFields = [
  'programCode',
  'programName',
  'primaryBranchCode',
  'primaryBranchName',
]

export function ProgramManagementPage() {
  const [programs, setPrograms] = useState<Program[]>([])
  const [branches, setBranches] = useState<Branch[]>([])
  const [courses, setCourses] = useState<Course[]>([])
  const [programName, setProgramName] = useState('')
  const [branchId, setBranchId] = useState<number | ''>('')
  const [seatCapacity, setSeatCapacity] = useState('0')
  const [editingProgram, setEditingProgram] = useState<Program | null>(null)
  const [managingProgram, setManagingProgram] = useState<Program | null>(null)
  const [managingCoursesProgram, setManagingCoursesProgram] =
    useState<Program | null>(null)
  const [assignmentRows, setAssignmentRows] = useState<AssignmentRow[]>([])
  const [courseRows, setCourseRows] = useState<CourseAssignmentRow[]>([])
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [assignmentLoading, setAssignmentLoading] = useState(false)
  const [assignmentSaving, setAssignmentSaving] = useState(false)
  const [courseLoading, setCourseLoading] = useState(false)
  const [courseSaving, setCourseSaving] = useState(false)
  const [error, setError] = useState('')
  const [assignmentError, setAssignmentError] = useState('')
  const [courseError, setCourseError] = useState('')

  const loadPrograms = useCallback(async () => {
    setLoading(true)
    setError('')
    try {
      const [programList, branchList, courseList] = await Promise.all([
        listAllPrograms(),
        listAllBranches(),
        listAllCourses(),
      ])
      setPrograms(programList)
      setBranches(branchList)
      setCourses(courseList)
    } catch (exception) {
      setError(
        exception instanceof Error
          ? exception.message
          : 'Unable to load programs.',
      )
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    // oxlint-disable-next-line react/set-state-in-effect
    void loadPrograms()
  }, [loadPrograms])

  const activeBranches = useMemo(
    () => branches.filter((branch) => branch.isActive),
    [branches],
  )

  const selectableBranches = editingProgram ? branches : activeBranches

  const activeCount = useMemo(
    () => programs.filter((program) => program.isActive).length,
    [programs],
  )

  const totalSeats = useMemo(
    () => programs.reduce((sum, program) => sum + program.totalSeatCapacity, 0),
    [programs],
  )

  function startEdit(program: Program) {
    setEditingProgram(program)
    setProgramName(program.programName)
    setBranchId(program.primaryBranchId ?? '')
    setSeatCapacity(String(program.seatCapacity))
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }

  function resetForm() {
    setEditingProgram(null)
    setProgramName('')
    setSeatCapacity('0')
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (programName.trim().length < 2) {
      setError('Program name must contain at least 2 characters.')
      return
    }

    if (!editingProgram) {
      if (branchId === '') {
        setError('Select the branch that owns this program code.')
        return
      }

      if (Number(seatCapacity) < 0) {
        setError('Seat capacity cannot be negative.')
        return
      }
    }

    setSaving(true)
    setError('')
    try {
      if (editingProgram) {
        await updateProgram(editingProgram.programId, { programName })
      } else {
        await createProgram({
          programName,
          branchId: Number(branchId),
          seatCapacity: Number(seatCapacity),
        })
      }
      resetForm()
      await loadPrograms()
    } catch (exception) {
      setError(
        exception instanceof Error ? exception.message : 'Unable to save program.',
      )
    } finally {
      setSaving(false)
    }
  }

  async function deactivate(program: Program) {
    if (!window.confirm(`Deactivate ${program.programName}?`)) {
      return
    }

    setError('')
    try {
      await deactivateProgram(program.programId)
      await loadPrograms()
    } catch (exception) {
      setError(
        exception instanceof Error
          ? exception.message
          : 'Unable to deactivate program.',
      )
    }
  }

  async function activate(program: Program) {
    setError('')
    try {
      await activateProgram(program.programId)
      await loadPrograms()
    } catch (exception) {
      setError(
        exception instanceof Error
          ? exception.message
          : 'Unable to activate program.',
      )
    }
  }

  async function openBranches(program: Program) {
    setManagingProgram(program)
    setAssignmentRows([])
    setAssignmentError('')
    setAssignmentLoading(true)
    try {
      const assigned = await listProgramBranches(program.programId)
      const byBranch = new Map(assigned.map((item) => [item.branchId, item]))
      setAssignmentRows(
        branches.map((branch) => ({
          branchId: branch.branchId,
          branchCode: branch.branchCode,
          branchName: branch.branchName,
          seatCapacity: byBranch.get(branch.branchId)?.seatCapacity ?? 0,
          assigned: byBranch.has(branch.branchId),
        })),
      )
    } catch (exception) {
      setAssignmentError(
        exception instanceof Error
          ? exception.message
          : 'Unable to load program branches.',
      )
    } finally {
      setAssignmentLoading(false)
    }
  }

  function closeBranches() {
    setManagingProgram(null)
    setAssignmentRows([])
    setAssignmentError('')
  }

  function updateAssignment(branchIdToUpdate: number, patch: Partial<AssignmentRow>) {
    setAssignmentRows((rows) =>
      rows.map((row) =>
        row.branchId === branchIdToUpdate ? { ...row, ...patch } : row,
      ),
    )
  }

  async function submitAssignments() {
    if (!managingProgram) {
      return
    }

    const assignments = assignmentRows
      .filter((row) => row.assigned)
      .map((row) => ({
        branchId: row.branchId,
        seatCapacity: Math.max(0, Math.trunc(row.seatCapacity) || 0),
        isActive: true,
      }))

    if (assignments.length === 0) {
      setAssignmentError('At least one branch must remain assigned.')
      return
    }

    setAssignmentSaving(true)
    setAssignmentError('')
    try {
      await saveProgramBranches(managingProgram.programId, assignments)
      closeBranches()
      await loadPrograms()
    } catch (exception) {
      setAssignmentError(
        exception instanceof Error
          ? exception.message
          : 'Unable to save branch seat capacity.',
      )
    } finally {
      setAssignmentSaving(false)
    }
  }

  async function openCourses(program: Program) {
    setManagingCoursesProgram(program)
    setCourseRows([])
    setCourseError('')
    setCourseLoading(true)
    try {
      const assigned = await listProgramCourses(program.programId)
      const byCourse = new Map(assigned.map((item) => [item.courseId, item]))
      setCourseRows(
        courses.map((course) => ({
          courseId: course.courseId,
          courseCode: course.courseCode,
          courseName: course.courseName,
          assigned: byCourse.has(course.courseId),
        })),
      )
    } catch (exception) {
      setCourseError(
        exception instanceof Error
          ? exception.message
          : 'Unable to load program courses.',
      )
    } finally {
      setCourseLoading(false)
    }
  }

  function closeCourses() {
    setManagingCoursesProgram(null)
    setCourseRows([])
    setCourseError('')
  }

  function updateCourseAssignment(courseIdToUpdate: number, assigned: boolean) {
    setCourseRows((rows) =>
      rows.map((row) =>
        row.courseId === courseIdToUpdate ? { ...row, assigned } : row,
      ),
    )
  }

  async function submitCourses() {
    if (!managingCoursesProgram) {
      return
    }

    const assignments = courseRows
      .filter((row) => row.assigned)
      .map((row) => ({ courseId: row.courseId, isActive: true }))

    setCourseSaving(true)
    setCourseError('')
    try {
      await saveProgramCourses(managingCoursesProgram.programId, assignments)
      closeCourses()
      await loadPrograms()
    } catch (exception) {
      setCourseError(
        exception instanceof Error
          ? exception.message
          : 'Unable to save program courses.',
      )
    } finally {
      setCourseSaving(false)
    }
  }

  return (
    <section className="module-page">
      <div className="page-heading">
        <div>
          <span className="status-badge">Setup</span>
          <h1>Program Management</h1>
          <p>
            Manage programs, branch seat capacity, courses, and active status.
          </p>
        </div>
      </div>

      <form className="form-card" onSubmit={submit}>
        <div className="form-grid program-form-grid">
          <div className="form-field">
            <label htmlFor="program-name">Program name</label>
            <input
              id="program-name"
              value={programName}
              maxLength={200}
              onChange={(event) => setProgramName(event.target.value)}
              placeholder="Enter program name"
            />
          </div>

          <div className="form-field">
            <label htmlFor="program-branch">Branch</label>
            <BranchMultiColumnComboBox
              id="program-branch"
              branches={selectableBranches}
              value={branchId}
              disabled={editingProgram !== null}
              onChange={setBranchId}
            />
          </div>

          <div className="form-field">
            <label htmlFor="program-seat-capacity">Seat capacity</label>
            <input
              id="program-seat-capacity"
              type="number"
              min={0}
              value={seatCapacity}
              disabled={editingProgram !== null}
              onChange={(event) => setSeatCapacity(event.target.value)}
            />
          </div>
        </div>

        <div className="form-row">
          <button type="submit" disabled={saving}>
            {saving ? 'Saving...' : editingProgram ? 'Update' : 'Create'}
          </button>
          {editingProgram && (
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
        <span className="stat-chip">Total: {programs.length}</span>
        <span className="stat-chip stat-chip--active">
          Active: {activeCount}
        </span>
        <span className="stat-chip stat-chip--inactive">
          Inactive: {programs.length - activeCount}
        </span>
        <span className="stat-chip">Total seats: {totalSeats}</span>
      </div>

      {managingProgram && (
        <div className="table-card assignment-card">
          <div className="grid-heading">
            <h2>Branch seat capacity — {managingProgram.programName}</h2>
            <p className="grid-help">
              Program code {managingProgram.programCode}. Tick a branch to
              assign this program and set its seat capacity. A branch with
              admissions cannot be removed.
            </p>
          </div>

          {assignmentLoading ? (
            <p>Loading branches...</p>
          ) : (
            <table className="assignment-table">
              <thead>
                <tr>
                  <th>Assigned</th>
                  <th>Branch</th>
                  <th>Seat capacity</th>
                </tr>
              </thead>
              <tbody>
                {assignmentRows.map((row) => (
                  <tr key={row.branchId}>
                    <td>
                      <input
                        type="checkbox"
                        checked={row.assigned}
                        aria-label={`Assign ${row.branchName}`}
                        onChange={(event) =>
                          updateAssignment(row.branchId, {
                            assigned: event.target.checked,
                          })
                        }
                      />
                    </td>
                    <td>
                      <span className="cell-code">{row.branchCode}</span>{' '}
                      {row.branchName}
                    </td>
                    <td>
                      <input
                        type="number"
                        min={0}
                        value={row.seatCapacity}
                        disabled={!row.assigned}
                        aria-label={`Seat capacity for ${row.branchName}`}
                        onChange={(event) =>
                          updateAssignment(row.branchId, {
                            seatCapacity: Number(event.target.value),
                          })
                        }
                      />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}

          {assignmentError && (
            <div className="error-message">{assignmentError}</div>
          )}

          <div className="form-row">
            <button
              type="button"
              disabled={assignmentSaving}
              onClick={() => void submitAssignments()}
            >
              {assignmentSaving ? 'Saving...' : 'Save branches'}
            </button>
            <button
              type="button"
              className="secondary-button"
              onClick={closeBranches}
            >
              Close
            </button>
          </div>
        </div>
      )}

      {managingCoursesProgram && (
        <div className="table-card assignment-card">
          <div className="grid-heading">
            <h2>Courses — {managingCoursesProgram.programName}</h2>
            <p className="grid-help">
              Program code {managingCoursesProgram.programCode}. Tick the
              courses offered under this program. A course that admissions
              already use cannot be removed.
            </p>
          </div>

          {courseLoading ? (
            <p>Loading courses...</p>
          ) : (
            <table className="assignment-table">
              <thead>
                <tr>
                  <th>Assigned</th>
                  <th>Course</th>
                </tr>
              </thead>
              <tbody>
                {courseRows.map((row) => (
                  <tr key={row.courseId}>
                    <td>
                      <input
                        type="checkbox"
                        checked={row.assigned}
                        aria-label={`Assign ${row.courseName}`}
                        onChange={(event) =>
                          updateCourseAssignment(
                            row.courseId,
                            event.target.checked,
                          )
                        }
                      />
                    </td>
                    <td>
                      <span className="cell-code">{row.courseCode}</span>{' '}
                      {row.courseName}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}

          {!courseLoading && courseRows.length === 0 && (
            <p className="grid-help">
              No courses exist yet. Create courses from the Courses page first.
            </p>
          )}

          {courseError && (
            <div className="error-message">{courseError}</div>
          )}

          <div className="form-row">
            <button
              type="button"
              disabled={courseSaving}
              onClick={() => void submitCourses()}
            >
              {courseSaving ? 'Saving...' : 'Save courses'}
            </button>
            <button
              type="button"
              className="secondary-button"
              onClick={closeCourses}
            >
              Close
            </button>
          </div>
        </div>
      )}

      <div className="table-card">
        <div className="grid-heading">
          <h2>Programs</h2>
          <p className="grid-help">
            Click a header to sort, use the search box or column menus to
            filter, drag columns to resize or group, and export the current
            view to Excel. Seat totals show the assigned branch count in
            brackets.
          </p>
        </div>

        {loading && programs.length === 0 ? (
          <p>Loading programs...</p>
        ) : (
          <KendoGrid
            columns={programColumns}
            data={programs}
            rowKey="programId"
            pageSize={20}
            searchFields={programSearchFields}
            searchPlaceholder="Search program code, name, or branch..."
            exportFileName="programs"
            onRefresh={() => void loadPrograms()}
            onAction={(action, program) => {
              if (action === 'edit') {
                startEdit(program)
              } else if (action === 'branches') {
                void openBranches(program)
              } else if (action === 'courses') {
                void openCourses(program)
              } else if (action === 'deactivate') {
                void deactivate(program)
              } else if (action === 'activate') {
                void activate(program)
              }
            }}
          />
        )}
      </div>
    </section>
  )
}
