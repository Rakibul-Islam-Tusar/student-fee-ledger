import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { CourseManagementPage } from './CourseManagementPage'

const {
  listAllCourses,
  createCourse,
  listCourseFees,
  createCourseFee,
} = vi.hoisted(() => ({
  listAllCourses: vi.fn(),
  createCourse: vi.fn(),
  listCourseFees: vi.fn(),
  createCourseFee: vi.fn(),
}))

vi.mock('../repositories/courseRepository', () => ({
  listAllCourses,
  listCourses: vi.fn(),
  createCourse,
  updateCourse: vi.fn(),
  deactivateCourse: vi.fn(),
  activateCourse: vi.fn(),
}))

vi.mock('../repositories/courseFeeRepository', () => ({
  listCourseFees,
  createCourseFee,
}))

// The real adapter needs jQuery/Kendo, which jsdom does not load.
vi.mock('../components/kendo/KendoGrid', () => ({
  KendoGrid: ({
    data,
    onAction,
  }: {
    data: Array<{
      courseId: number
      courseCode: string
      courseName: string
    }>
    onAction?: (action: string, course: unknown) => void
  }) => (
    <div data-testid="kendo-grid">
      {data.map((course) => (
        <div key={course.courseId}>
          <span>{course.courseCode}</span>
          <span>{course.courseName}</span>
          <button
            type="button"
            onClick={() => onAction?.('fees', course)}
          >
            Open fees {course.courseCode}
          </button>
        </div>
      ))}
    </div>
  ),
}))

const sampleCourse = {
  courseId: 5,
  courseCode: 'CRS-091226-1001',
  courseName: 'Financial Accounting',
  isActive: true,
  programCount: 2,
  currentFeeAmount: 4500,
}

const sampleFee = {
  courseFeeHistoryId: 9,
  courseId: 5,
  courseCode: 'CRS-091226-1001',
  courseName: 'Financial Accounting',
  feeAmount: 4500,
  effectiveFrom: '2026-12-01T00:00:00+06:00',
  effectiveTo: null,
  status: 'Current' as const,
}

describe('CourseManagementPage', () => {
  beforeEach(() => {
    listAllCourses.mockResolvedValue([])
    listCourseFees.mockResolvedValue([])
  })

  afterEach(() => {
    cleanup()
    vi.clearAllMocks()
  })

  it('renders courses returned by the repository', async () => {
    listAllCourses.mockResolvedValueOnce([sampleCourse])

    render(<CourseManagementPage />)

    expect(await screen.findByText('Financial Accounting')).toBeTruthy()
    expect(screen.getByText('CRS-091226-1001')).toBeTruthy()
  })

  it('validates and submits a new course', async () => {
    createCourse.mockResolvedValue(sampleCourse)

    render(<CourseManagementPage />)

    fireEvent.change(screen.getByLabelText('Course name'), {
      target: { value: 'Financial Accounting' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Create' }))

    await waitFor(() => {
      expect(createCourse).toHaveBeenCalledWith({
        courseName: 'Financial Accounting',
      })
    })
  })

  it('rejects a course name that is too short', async () => {
    render(<CourseManagementPage />)

    fireEvent.change(screen.getByLabelText('Course name'), {
      target: { value: 'A' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Create' }))

    expect(
      await screen.findByText('Course name must contain at least 2 characters.'),
    ).toBeTruthy()
    expect(createCourse).not.toHaveBeenCalled()
  })

  it('loads fee history and submits a new effective-dated fee', async () => {
    listAllCourses.mockResolvedValue([sampleCourse])
    listCourseFees.mockResolvedValue([sampleFee])
    createCourseFee.mockResolvedValue(sampleFee)

    render(<CourseManagementPage />)

    fireEvent.click(
      await screen.findByRole('button', {
        name: 'Open fees CRS-091226-1001',
      }),
    )

    expect(await screen.findByText('4,500 Tk')).toBeTruthy()
    expect(screen.getByText('Current')).toBeTruthy()

    fireEvent.change(screen.getByLabelText('Fee amount (Tk)'), {
      target: { value: '5000' },
    })
    fireEvent.change(screen.getByLabelText('Effective from'), {
      target: { value: '2026-12-15T09:00' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Add fee' }))

    await waitFor(() => {
      expect(createCourseFee).toHaveBeenCalled()
    })

    const [courseId, payload] = createCourseFee.mock.calls[0]
    expect(courseId).toBe(5)
    expect(payload.feeAmount).toBe(5000)
    expect(typeof payload.effectiveFrom).toBe('string')
    expect(Number.isNaN(Date.parse(payload.effectiveFrom))).toBe(false)
  })

  it('rejects a negative or fractional fee amount', async () => {
    listAllCourses.mockResolvedValue([sampleCourse])

    render(<CourseManagementPage />)

    fireEvent.click(
      await screen.findByRole('button', {
        name: 'Open fees CRS-091226-1001',
      }),
    )
    fireEvent.change(screen.getByLabelText('Fee amount (Tk)'), {
      target: { value: '12.5' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Add fee' }))

    expect(
      await screen.findByText(
        'Fee amount must be a whole number of Taka (0 or more).',
      ),
    ).toBeTruthy()
    expect(createCourseFee).not.toHaveBeenCalled()
  })
})
