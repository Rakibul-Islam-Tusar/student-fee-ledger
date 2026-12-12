import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { StudentManagementPage } from './StudentManagementPage'

const { listAllStudents, createStudent } = vi.hoisted(() => ({
  listAllStudents: vi.fn(),
  createStudent: vi.fn(),
}))

vi.mock('../repositories/studentRepository', () => ({
  listAllStudents,
  createStudent,
  updateStudent: vi.fn(),
}))

// The real adapter needs jQuery/Kendo, which jsdom does not load.
vi.mock('../components/kendo/KendoGrid', () => ({
  KendoGrid: ({
    data,
    onAction,
  }: {
    data: Array<{
      studentId: number
      studentCode: string
      studentName: string
      mobile: string
    }>
    onAction?: (action: string, student: unknown) => void
  }) => (
    <div data-testid="kendo-grid">
      {data.map((student) => (
        <div key={student.studentId}>
          <span>{student.studentCode}</span>
          <span>{student.studentName}</span>
          <span>{student.mobile}</span>
          <button
            type="button"
            onClick={() => onAction?.('edit', student)}
          >
            Edit {student.studentCode}
          </button>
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
  address: 'Dhaka',
  createdAt: '2026-12-10T03:00:00Z',
  admissionCount: 1,
}

describe('StudentManagementPage', () => {
  beforeEach(() => {
    listAllStudents.mockResolvedValue([])
  })

  afterEach(() => {
    cleanup()
    vi.clearAllMocks()
  })

  it('renders students returned by the repository', async () => {
    listAllStudents.mockResolvedValueOnce([sampleStudent])

    render(<StudentManagementPage />)

    expect(await screen.findByText('Rahim Uddin')).toBeTruthy()
    expect(screen.getByText('STU-101226-1001')).toBeTruthy()
    expect(screen.getByText('01712345678')).toBeTruthy()
  })

  it('registers a new student with a trimmed payload', async () => {
    createStudent.mockResolvedValue(sampleStudent)

    render(<StudentManagementPage />)

    fireEvent.change(screen.getByLabelText('Student name'), {
      target: { value: '  Rahim Uddin  ' },
    })
    fireEvent.change(screen.getByLabelText('Mobile'), {
      target: { value: '01712345678' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Register' }))

    await waitFor(() => {
      expect(createStudent).toHaveBeenCalledWith({
        studentName: 'Rahim Uddin',
        mobile: '01712345678',
        address: null,
      })
    })
  })

  it('rejects an invalid mobile number before calling the repository', async () => {
    render(<StudentManagementPage />)

    fireEvent.change(screen.getByLabelText('Student name'), {
      target: { value: 'Rahim Uddin' },
    })
    fireEvent.change(screen.getByLabelText('Mobile'), {
      target: { value: 'abc12' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Register' }))

    expect(
      await screen.findByText(
        'Mobile number may contain digits, spaces, +, -, and parentheses only.',
      ),
    ).toBeTruthy()
    expect(createStudent).not.toHaveBeenCalled()
  })
})
