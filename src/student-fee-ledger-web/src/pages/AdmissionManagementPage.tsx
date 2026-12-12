import { useCallback, useEffect, useMemo, useState } from 'react'
import type { FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { KendoGrid } from '../components/kendo/KendoGrid'
import type { KendoGridColumn } from '../components/kendo/KendoGrid'
import { StudentMultiColumnComboBox } from '../components/kendo/StudentMultiColumnComboBox'
import { ProgramMultiColumnComboBox } from '../components/kendo/ProgramMultiColumnComboBox'
import {
  AdmissionApiError,
  archiveAdmission,
  createAdmission,
  listAllAdmissions,
  postAdmission,
  updateAdmission,
} from '../repositories/admissionRepository'
import { listAllCourses } from '../repositories/courseRepository'
import {
  listAllPrograms,
  listProgramCourses,
} from '../repositories/programRepository'
import { listAllStudents } from '../repositories/studentRepository'
import type { Admission, AdmissionCourseInput } from '../types/admission'
import type { Course, ProgramCourse } from '../types/course'
import type { Program } from '../types/program'
import type { Student } from '../types/student'
import { useBranchContext } from '../contexts/useBranchContext'

const discountPattern = /^\d+(\.\d{1,2})?$/
const taka = new Intl.NumberFormat('en-US', { maximumFractionDigits: 0 })

const statusTemplate =
  '# if (isArchived) { #<span class="branch-status branch-status--inactive">Archived</span># } ' +
  'else if (isPosted) { #<span class="branch-status branch-status--active">Posted</span># } ' +
  'else { #<span class="branch-status fee-status--scheduled">Unposted</span># } #'

const admissionColumns: KendoGridColumn[] = [
  {
    field: 'admissionCode',
    title: 'Code',
    width: 90,
    filterable: false,
  },
  {
    field: 'studentCode',
    title: 'Student',
    width: 135,
    template:
      '<div class="cell-strong">#= studentCode #</div><div class="cell-muted">#= studentName #</div>',
    filterable: { cell: { operator: 'contains', showOperators: false } },
  },
  {
    field: 'branchCode',
    title: 'Branch',
    width: 94,
    filterable: false,
  },
  {
    field: 'programCode',
    title: 'Program',
    width: 140,
    template:
      '<div class="cell-strong admission-program-code">#= programCode #</div>' +
      '<div class="cell-muted">#= programName # · #= courses.length # course(s)</div>',
    filterable: { cell: { operator: 'contains', showOperators: false } },
  },
  {
    field: 'totalPayable',
    title: 'Payable',
    width: 98,
    filterable: false,
    template: '#= kendo.toString(totalPayable, "n0") #',
  },
  {
    field: 'due',
    title: 'Due',
    width: 79,
    filterable: false,
    template: '#= kendo.toString(due, "n0") #',
  },
  {
    field: 'isPosted',
    title: 'Status',
    width: 108,
    sortable: false,
    filterable: false,
    template: statusTemplate,
  },
  {
    title: 'Actions',
    width: 140,
    sortable: false,
    filterable: false,
    groupable: false,
    menu: false,
    resizable: false,
    template:
      '<div class="program-row-actions admission-actions">' +
      '<button type="button" class="k-button" data-action="edit" data-key="#= admissionId #">Edit</button>' +
      '# if (isPosted && !isArchived && due > 0) { #' +
      '<button type="button" class="k-button" data-action="receive" data-key="#= admissionId #">Payment details</button>' +
      '# } #' +
      '# if (!isPosted && !isArchived) { #' +
      '<button type="button" class="k-button" data-action="post" data-key="#= admissionId #">Post</button>' +
      '<button type="button" class="k-button" data-action="archive" data-key="#= admissionId #">Archive</button>' +
      '# } #' +
      '</div>',
  },
]

const admissionSearchFields = [
  'studentCode',
  'studentName',
  'mobile',
  'branchCode',
  'programCode',
]

export function AdmissionManagementPage() {
  const { branches, selectedBranchId, isGlobal } = useBranchContext()
  const navigate = useNavigate()
  const [admissions, setAdmissions] = useState<Admission[]>([])
  const [students, setStudents] = useState<Student[]>([])
  const [programs, setPrograms] = useState<Program[]>([])
  const [courses, setCourses] = useState<Course[]>([])
  const [programCourses, setProgramCourses] = useState<ProgramCourse[]>([])

  const [includeArchived, setIncludeArchived] = useState(false)
  const [editing, setEditing] = useState<Admission | null>(null)
  const [studentId, setStudentId] = useState('')
  const [branchId, setBranchId] = useState(selectedBranchId)
  const [programId, setProgramId] = useState('')
  const [selections, setSelections] = useState<Record<number, string>>({})

  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')

  const loadAdmissions = useCallback(async () => {
    setLoading(true)
    setError('')
    setAdmissions([])
    try {
      const list = await listAllAdmissions(
        includeArchived,
        // Admissions remain a global list. Branch selection is used by the
        // form and by due collection/report screens, not as a grid filter.
        undefined,
      )
      setAdmissions(list)
    } catch (exception) {
      setError(
        exception instanceof Error
          ? exception.message
          : 'Unable to load admissions.',
      )
    } finally {
      setLoading(false)
    }
  }, [includeArchived, selectedBranchId])

  useEffect(() => {
    // oxlint-disable-next-line react/set-state-in-effect
    setBranchId(selectedBranchId)
  }, [selectedBranchId])

  useEffect(() => {
    // oxlint-disable-next-line react/set-state-in-effect
    void loadAdmissions()
  }, [loadAdmissions])

  useEffect(() => {
    async function loadMasterData() {
      try {
        const [studentList, programList, courseList] =
          await Promise.all([
            listAllStudents(),
            listAllPrograms(false),
            listAllCourses(false),
          ])
        setStudents(studentList)
        setPrograms(programList)
        setCourses(courseList)
      } catch (exception) {
        setError(
          exception instanceof Error
            ? exception.message
            : 'Unable to load admission reference data.',
        )
      }
    }

    void loadMasterData()
  }, [])

  useEffect(() => {
    if (!programId) {
      // oxlint-disable-next-line react/set-state-in-effect
      setProgramCourses([])
      return
    }

    let cancelled = false
    listProgramCourses(Number(programId))
      .then((list) => {
        if (!cancelled) {
          setProgramCourses(list.filter((course) => course.isActive))
        }
      })
      .catch((exception: unknown) => {
        if (!cancelled) {
          setError(
            exception instanceof Error
              ? exception.message
              : 'Unable to load program courses.',
          )
        }
      })

    return () => {
      cancelled = true
    }
  }, [programId])

  const feeByCourse = useMemo(
    () => new Map(courses.map((course) => [course.courseId, course.currentFeeAmount])),
    [courses],
  )

  const preview = useMemo(() => {
    let totalFee = 0
    let totalDiscount = 0

    for (const [courseIdText, discountText] of Object.entries(selections)) {
      const fee = feeByCourse.get(Number(courseIdText)) ?? 0
      const percent = Number(discountText === '' ? '0' : discountText)
      if (!Number.isFinite(percent)) {
        continue
      }
      totalFee += fee
      totalDiscount += Math.round((fee * percent) / 100)
    }

    return {
      totalFee,
      totalDiscount,
      payable: totalFee - totalDiscount,
    }
  }, [selections, feeByCourse])

  function resetForm() {
    setEditing(null)
    setStudentId('')
    setBranchId(selectedBranchId)
    setProgramId('')
    setSelections({})
    setError('')
  }

  function startEdit(admission: Admission) {
    setEditing(admission)
    setStudentId(String(admission.studentId))
    setBranchId(String(admission.branchId))
    setProgramId(String(admission.programId))
    setSelections(
      Object.fromEntries(
        admission.courses.map((course) => [
          course.courseId,
          String(course.discountPercent),
        ]),
      ),
    )
    setError('')
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }

  function toggleCourse(courseId: number, selected: boolean) {
    setSelections((current) => {
      const next = { ...current }
      if (selected) {
        next[courseId] = next[courseId] ?? '0'
      } else {
        delete next[courseId]
      }
      return next
    })
  }

  function buildPayload(): {
    studentId: number
    branchId: number
    programId: number
    courses: AdmissionCourseInput[]
  } {
    const selectedCourseIds = Object.keys(selections).map(Number)
    if (selectedCourseIds.length === 0) {
      throw new Error('Select at least one course.')
    }

    const selectedCourses = selectedCourseIds.map((courseId) => {
      const discountText = selections[courseId] ?? '0'
      const percent = Number(discountText)
      if (
        !discountPattern.test(discountText) ||
        !Number.isFinite(percent) ||
        percent < 0 ||
        percent > 100
      ) {
        throw new Error(
          'Discount must be between 0 and 100 with at most two decimal places.',
        )
      }

      return { courseId, discountPercent: percent }
    })

    return {
      studentId: Number(studentId),
      branchId: Number(branchId),
      programId: Number(programId),
      courses: selectedCourses,
    }
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')

    if (!studentId || !branchId || !programId) {
      setError('Select a student, branch, and program.')
      return
    }

    let payload: {
      studentId: number
      branchId: number
      programId: number
      courses: AdmissionCourseInput[]
    }
    try {
      payload = buildPayload()
    } catch (exception) {
      setError(exception instanceof Error ? exception.message : 'Invalid admission.')
      return
    }

    setSaving(true)
    try {
      if (editing) {
        await updateAdmission(editing.admissionId, payload)
      } else {
        await createWithConfirmation(payload)
      }
      resetForm()
      await loadAdmissions()
    } catch (exception) {
      setError(
        exception instanceof Error
          ? exception.message
          : 'Unable to save the admission.',
      )
    } finally {
      setSaving(false)
    }
  }

  async function createWithConfirmation(payload: {
    studentId: number
    branchId: number
    programId: number
    courses: AdmissionCourseInput[]
  }) {
    try {
      return await createAdmission({
        ...payload,
        confirmRepeatedProgram: false,
        confirmRepeatedCourse: false,
      })
    } catch (exception) {
      if (
        exception instanceof AdmissionApiError &&
        exception.requiresConfirmation
      ) {
        const confirmed = window.confirm(exception.message)
        if (!confirmed) {
          throw new Error('Admission cancelled.')
        }

        return await createAdmission({
          ...payload,
          confirmRepeatedProgram: true,
          confirmRepeatedCourse: true,
        })
      }

      throw exception
    }
  }

  async function handleAction(action: string, admission: Admission) {
    if (action === 'edit') {
      startEdit(admission)
      return
    }

    if (action === 'receive') {
      navigate(`/admissions/${admission.admissionId}/payments`)
      return
    }

    setError('')
    try {
      if (action === 'post') {
        if (!window.confirm(`Post admission ${admission.admissionCode}?`)) {
          return
        }
        await postAdmission(admission.admissionId)
      } else if (action === 'archive') {
        if (!window.confirm(`Archive admission ${admission.admissionCode}?`)) {
          return
        }
        await archiveAdmission(admission.admissionId)
      } else {
        return
      }

      await loadAdmissions()
    } catch (exception) {
      setError(
        exception instanceof Error
          ? exception.message
          : 'Unable to update the admission.',
      )
    }
  }

  const postedCount = admissions.filter((item) => item.isPosted).length
  const archivedCount = admissions.filter((item) => item.isArchived).length
  const unpostedCount = admissions.filter(
    (item) => !item.isPosted && !item.isArchived,
  ).length

  return (
    <section className="module-page">
      <div className="page-heading">
        <div>
          <span className="status-badge">Operations</span>
          <h1>Admission Management</h1>
          <p>
            Create, review, post, and archive admissions with fixed fee and
            discount snapshots.
          </p>
        </div>
      </div>

      <form className="form-card" onSubmit={submit} noValidate>
        <div className="form-grid admission-form-grid">
          <div className="form-field admission-branch-summary">
            <span className="cell-muted">Selected branch</span>
            <strong>
              {branches.find((branch) => String(branch.branchId) === selectedBranchId)?.branchName ??
                'Choose a branch from the topbar'}
            </strong>
          </div>

          <div className="form-field">
            <label htmlFor="admission-student">Student</label>
            <StudentMultiColumnComboBox
              id="admission-student"
              students={students}
              value={studentId ? Number(studentId) : ''}
              onChange={(value) => setStudentId(value === '' ? '' : String(value))}
            />
          </div>

          {!isGlobal && <div className="form-field">
            <label htmlFor="admission-branch">Branch</label>
            <select
              id="admission-branch"
              value={branchId}
              onChange={(event) => setBranchId(event.target.value)}
            >
              <option value="1">Branch 1</option>
            </select>
          </div>}

          <div className="form-field">
            <label htmlFor="admission-program">Program</label>
            <ProgramMultiColumnComboBox
              id="admission-program"
              programs={programs}
              value={programId ? Number(programId) : ''}
              onChange={(value) => setProgramId(value === '' ? '' : String(value))}
            />
          </div>
        </div>

        <div className="course-picker">
          <h2>Courses and discounts</h2>
          {!programId && (
            <p className="grid-help">Select a program to load its courses.</p>
          )}
          {programId && programCourses.length === 0 && (
            <p className="grid-help">
              This program has no active courses mapped yet.
            </p>
          )}
          {programCourses.length > 0 && (
            <div className="course-picker-list">
              {programCourses.map((course) => {
                const fee = feeByCourse.get(course.courseId) ?? null
                const selected = course.courseId in selections
                return (
                  <div className="course-picker-row" key={course.courseId}>
                    <label className="course-picker-check">
                      <input
                        type="checkbox"
                        checked={selected}
                        disabled={fee === null}
                        aria-label={`Select ${course.courseCode}`}
                        onChange={(event) =>
                          toggleCourse(course.courseId, event.target.checked)
                        }
                      />
                      <span className="cell-strong">{course.courseCode}</span>
                      <span>{course.courseName}</span>
                    </label>
                    <span className="cell-muted">
                      {fee === null ? 'No fee set' : `${taka.format(fee)} Tk`}
                    </span>
                    <input
                      type="number"
                      min={0}
                      max={100}
                      step="0.01"
                      className="discount-input"
                      aria-label={`Discount percent for ${course.courseCode}`}
                      disabled={!selected}
                      value={selections[course.courseId] ?? '0'}
                      onChange={(event) =>
                        setSelections((current) => ({
                          ...current,
                          [course.courseId]: event.target.value,
                        }))
                      }
                    />
                    <span className="cell-muted">%</span>
                  </div>
                )
              })}
            </div>
          )}
        </div>

        <div className="fee-preview">
          <span>Course fees: {taka.format(preview.totalFee)} Tk</span>
          <span>Discount: {taka.format(preview.totalDiscount)} Tk</span>
          <span className="cell-strong">
            Payable: {taka.format(preview.payable)} Tk
          </span>
        </div>

        <p className="grid-help form-hint">
          Fee and discount are snapshotted from the fee effective at admission
          time. Posting locks the admission; unposted admissions can be edited
          or archived.
        </p>

        <div className="form-row">
          <button type="submit" disabled={saving}>
            {saving
              ? 'Saving...'
              : editing
                ? 'Update admission'
                : 'Create admission'}
          </button>
          {editing && (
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
        <span className="stat-chip">Total: {admissions.length}</span>
        <span className="stat-chip stat-chip--active">
          Posted: {postedCount}
        </span>
        <span className="stat-chip">Unposted: {unpostedCount}</span>
        <span className="stat-chip">Archived: {archivedCount}</span>
        <label className="stat-chip stat-chip--toggle">
          <input
            type="checkbox"
            checked={includeArchived}
            onChange={(event) => setIncludeArchived(event.target.checked)}
          />
          Include archived
        </label>
      </div>

      <div className="table-card">
        <div className="grid-heading">
          <h2>Admissions</h2>
          <p className="grid-help">
            Click a header to sort, use the search box or column menus to
            filter, drag columns to resize or group, and export the current
            view to Excel.
          </p>
        </div>

        {loading && admissions.length === 0 ? (
          <p>Loading admissions...</p>
        ) : (
          <KendoGrid
            columns={admissionColumns}
            data={admissions}
            rowKey="admissionId"
            pageSize={20}
            searchFields={admissionSearchFields}
            searchPlaceholder="Search student, mobile, branch, or program..."
            exportFileName="admissions"
            onRefresh={() => void loadAdmissions()}
            onAction={(action, admission) =>
              void handleAction(action, admission)
            }
          />
        )}
      </div>
    </section>
  )
}
