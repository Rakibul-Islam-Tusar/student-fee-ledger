import { useCallback, useEffect, useMemo, useState } from 'react'
import type { FormEvent } from 'react'
import { KendoGrid } from '../components/kendo/KendoGrid'
import type { KendoGridColumn } from '../components/kendo/KendoGrid'
import {
  createStudent,
  listAllStudents,
  updateStudent,
} from '../repositories/studentRepository'
import type { Student } from '../types/student'

const mobilePattern = /^\+?[0-9][0-9 \-()]{5,28}$/

const studentColumns: KendoGridColumn[] = [
  {
    field: 'studentCode',
    title: 'Student Code',
    width: 165,
    filterable: { cell: { operator: 'contains', showOperators: false } },
  },
  {
    field: 'studentName',
    title: 'Student Name',
    width: 205,
    minWidth: 160,
    filterable: { cell: { operator: 'contains', showOperators: false } },
  },
  {
    field: 'mobile',
    title: 'Mobile',
    width: 140,
    filterable: { cell: { operator: 'contains', showOperators: false } },
  },
  {
    field: 'address',
    title: 'Address',
    width: 190,
    template:
      '# if (address) { #<span class="cell-muted">#= address #</span># } else { #<span class="cell-muted">—</span># } #',
  },
  {
    field: 'admissionCount',
    title: 'Admissions',
    width: 95,
  },
  {
    field: 'programs',
    title: 'Programs',
    width: 180,
    template: '#= (programs || []).join(", ") || "—" #',
  },
  {
    field: 'totalPayable',
    title: 'Payable',
    width: 105,
    template: '#= kendo.toString(totalPayable || 0, "n0") #',
  },
  {
    field: 'totalPaid',
    title: 'Paid',
    width: 95,
    template: '#= kendo.toString(totalPaid || 0, "n0") #',
  },
  {
    field: 'due',
    title: 'Due',
    width: 95,
    template: '#= kendo.toString(due || 0, "n0") #',
  },
  {
    title: 'Actions',
    width: 80,
    sortable: false,
    filterable: false,
    groupable: false,
    menu: false,
    resizable: false,
    template:
      '<div class="program-row-actions">' +
      '<a class="k-button" href="/students/#= studentId #">Details</a>' +
      '<button type="button" class="k-button" data-action="edit" data-key="#= studentId #">Edit</button>' +
      '</div>',
  },
]

const studentSearchFields = ['studentCode', 'studentName', 'mobile']

export function StudentManagementPage() {
  const [students, setStudents] = useState<Student[]>([])
  const [studentName, setStudentName] = useState('')
  const [mobile, setMobile] = useState('')
  const [address, setAddress] = useState('')
  const [editingStudent, setEditingStudent] = useState<Student | null>(null)
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')

  const loadStudents = useCallback(async () => {
    setLoading(true)
    setError('')
    setStudents([])
    try {
      setStudents(
        // Temporarily keep the student grid global; branch filtering is
        // intentionally disabled here.
        await listAllStudents(),
      )
    } catch (exception) {
      setError(
        exception instanceof Error ? exception.message : 'Unable to load students.',
      )
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    // oxlint-disable-next-line react/set-state-in-effect
    void loadStudents()
  }, [loadStudents])

  const withAdmissionsCount = useMemo(
    () => students.filter((student) => student.admissionCount > 0).length,
    [students],
  )

  function startEdit(student: Student) {
    setEditingStudent(student)
    setStudentName(student.studentName)
    setMobile(student.mobile)
    setAddress(student.address ?? '')
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }

  function resetForm() {
    setEditingStudent(null)
    setStudentName('')
    setMobile('')
    setAddress('')
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (studentName.trim().length < 2) {
      setError('Student name must contain at least 2 characters.')
      return
    }

    if (!mobilePattern.test(mobile.trim())) {
      setError(
        'Mobile number may contain digits, spaces, +, -, and parentheses only.',
      )
      return
    }

    const payload = {
      studentName: studentName.trim(),
      mobile: mobile.trim(),
      address: address.trim() === '' ? null : address.trim(),
    }

    setSaving(true)
    setError('')
    try {
      if (editingStudent) {
        await updateStudent(editingStudent.studentId, payload)
      } else {
        await createStudent(payload)
      }
      resetForm()
      await loadStudents()
    } catch (exception) {
      setError(
        exception instanceof Error ? exception.message : 'Unable to save student.',
      )
    } finally {
      setSaving(false)
    }
  }

  return (
    <section className="module-page">
      <div className="page-heading">
        <div>
          <span className="status-badge">Operations</span>
          <h1>Student Management</h1>
          <p>
            Register students once and reuse the record for every admission.
          </p>
        </div>
      </div>

      <form className="form-card" onSubmit={submit}>
        <div className="form-grid">
          <div className="form-field">
            <label htmlFor="student-name">Student name</label>
            <input
              id="student-name"
              value={studentName}
              maxLength={200}
              onChange={(event) => setStudentName(event.target.value)}
              placeholder="Enter student name"
            />
          </div>
          <div className="form-field">
            <label htmlFor="student-mobile">Mobile</label>
            <input
              id="student-mobile"
              value={mobile}
              maxLength={30}
              onChange={(event) => setMobile(event.target.value)}
              placeholder="e.g. 01712345678"
            />
          </div>
          <div className="form-field">
            <label htmlFor="student-address">Address</label>
            <input
              id="student-address"
              value={address}
              maxLength={300}
              onChange={(event) => setAddress(event.target.value)}
              placeholder="Optional"
            />
          </div>
        </div>

        <p className="grid-help form-hint">
          Student code is generated automatically. Mobile number is unique
          across all branches.
        </p>

        <div className="form-row">
          <button type="submit" disabled={saving}>
            {saving ? 'Saving...' : editingStudent ? 'Update' : 'Register'}
          </button>
          {editingStudent && (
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
        <span className="stat-chip">Total: {students.length}</span>
        <span className="stat-chip stat-chip--active">
          With admissions: {withAdmissionsCount}
        </span>
        <span className="stat-chip">
          Not admitted yet: {students.length - withAdmissionsCount}
        </span>
      </div>

      <div className="table-card">
        <div className="grid-heading">
          <h2>Students</h2>
          <p className="grid-help">
            Click a header to sort, use the search box or column menus to
            filter, drag columns to resize or group, and export the current
            view to Excel.
          </p>
        </div>

        {loading && students.length === 0 ? (
          <p>Loading students...</p>
        ) : (
          <KendoGrid
            columns={studentColumns}
            data={students}
            rowKey="studentId"
            pageSize={20}
            searchFields={studentSearchFields}
            searchPlaceholder="Search student code, name, or mobile..."
            exportFileName="students"
            onRefresh={() => void loadStudents()}
            onAction={(action, student) => {
              if (action === 'edit') {
                startEdit(student)
              }
            }}
          />
        )}
      </div>
    </section>
  )
}
