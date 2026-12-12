import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { AdmissionManagementPage } from './AdmissionManagementPage'
import { AdmissionApiError } from '../repositories/admissionRepository'
import type { Admission } from '../types/admission'

const {
  listAllAdmissions,
  createAdmission,
  updateAdmission,
  postAdmission,
  archiveAdmission,
  listAllStudents,
  listAllBranches,
  listAllPrograms,
  listAllCourses,
  listProgramCourses,
} = vi.hoisted(() => ({
  listAllAdmissions: vi.fn(),
  createAdmission: vi.fn(),
  updateAdmission: vi.fn(),
  postAdmission: vi.fn(),
  archiveAdmission: vi.fn(),
  listAllStudents: vi.fn(),
  listAllBranches: vi.fn(),
  listAllPrograms: vi.fn(),
  listAllCourses: vi.fn(),
  listProgramCourses: vi.fn(),
}))

vi.mock('../repositories/admissionRepository', async (importOriginal) => {
  const actual =
    await importOriginal<typeof import('../repositories/admissionRepository')>()
  return {
    AdmissionApiError: actual.AdmissionApiError,
    listAllAdmissions,
    createAdmission,
    updateAdmission,
    postAdmission,
    archiveAdmission,
  }
})

vi.mock('../repositories/studentRepository', () => ({ listAllStudents }))
vi.mock('../repositories/branchRepository', () => ({ listAllBranches }))
vi.mock('../repositories/courseRepository', () => ({ listAllCourses }))
vi.mock('../repositories/programRepository', () => ({
  listAllPrograms,
  listProgramCourses,
}))

// The page only needs navigation to hand off to payment collection; the real
// router is exercised by AppRoutes.
vi.mock('react-router-dom', async (importOriginal) => {
  const actual = await importOriginal<typeof import('react-router-dom')>()
  return { ...actual, useNavigate: () => vi.fn() }
})

// The real adapter needs jQuery/Kendo, which jsdom does not load.
vi.mock('../components/kendo/KendoGrid', () => ({
  KendoGrid: ({
    data,
    onAction,
  }: {
    data: Admission[]
    onAction?: (action: string, admission: Admission) => void
  }) => (
    <div data-testid="kendo-grid">
      {data.map((admission) => (
        <div key={admission.admissionId}>
          <span>{admission.admissionCode}</span>
          <span>{admission.studentName}</span>
          <span>{admission.programCode}</span>
          <button
            type="button"
            onClick={() => onAction?.('edit', admission)}
          >
            Edit {admission.admissionId}
          </button>
          {!admission.isPosted && !admission.isArchived && (
            <>
              <button
                type="button"
                onClick={() => onAction?.('post', admission)}
              >
                Post {admission.admissionId}
              </button>
              <button
                type="button"
                onClick={() => onAction?.('archive', admission)}
              >
                Archive {admission.admissionId}
              </button>
            </>
          )}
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
  address: null,
  createdAt: '2026-12-10T03:00:00Z',
  admissionCount: 0,
}

const sampleBranch = {
  branchId: 1,
  branchCode: '001',
  branchName: 'Main Campus',
  isActive: true,
}

const sampleProgram = {
  programId: 2,
  programCode: 'PRG-001-101226-1001',
  programName: 'Diploma in Accounting',
  isActive: true,
  primaryBranchId: 1,
  primaryBranchCode: '001',
  primaryBranchName: 'Main Campus',
  seatCapacity: 40,
  totalSeatCapacity: 40,
  branchCount: 1,
  courseCount: 2,
}

const sampleCourses = [
  {
    courseId: 5,
    courseCode: 'CRS-101226-1001',
    courseName: 'Financial Accounting',
    isActive: true,
    programCount: 1,
    currentFeeAmount: 4500,
  },
  {
    courseId: 6,
    courseCode: 'CRS-101226-1002',
    courseName: 'Business Mathematics',
    isActive: true,
    programCount: 1,
    currentFeeAmount: 3500,
  },
]

const sampleProgramCourses = sampleCourses.map((course) => ({
  programCourseId: course.courseId + 100,
  courseId: course.courseId,
  courseCode: course.courseCode,
  courseName: course.courseName,
  isActive: true,
}))

const sampleAdmission: Admission = {
  admissionId: 1,
  admissionCode: 1,
  studentId: 11,
  studentCode: 'STU-101226-1001',
  studentName: 'Rahim Uddin',
  mobile: '01712345678',
  branchId: 1,
  branchCode: '001',
  branchName: 'Main Campus',
  programId: 2,
  programCode: 'PRG-001-101226-1001',
  programName: 'Diploma in Accounting',
  isPosted: false,
  isArchived: false,
  admissionDate: '2026-12-10T03:00:00Z',
  postedAt: null,
  archivedAt: null,
  totalFee: 4500,
  totalDiscount: 450,
  totalPayable: 4050,
  totalPaid: 0,
  due: 4050,
  courses: [
    {
      admissionCourseId: 9,
      courseId: 5,
      courseCode: 'CRS-101226-1001',
      courseName: 'Financial Accounting',
      courseFeeHistoryId: 3,
      feeSnapshot: 4500,
      discountPercent: 10,
      discountAmount: 450,
      payableAmount: 4050,
    },
  ],
}

describe('AdmissionManagementPage', () => {
  beforeEach(() => {
    listAllAdmissions.mockResolvedValue([])
    listAllStudents.mockResolvedValue([sampleStudent])
    listAllBranches.mockResolvedValue([sampleBranch])
    listAllPrograms.mockResolvedValue([sampleProgram])
    listAllCourses.mockResolvedValue(sampleCourses)
    listProgramCourses.mockResolvedValue(sampleProgramCourses)
    createAdmission.mockResolvedValue(sampleAdmission)
    postAdmission.mockResolvedValue({ ...sampleAdmission, isPosted: true })
    archiveAdmission.mockResolvedValue({ ...sampleAdmission, isArchived: true })
    vi.spyOn(window, 'confirm').mockReturnValue(true)
  })

  afterEach(() => {
    cleanup()
    vi.clearAllMocks()
    vi.restoreAllMocks()
  })

  it('renders admissions returned by the repository', async () => {
    listAllAdmissions.mockResolvedValue([sampleAdmission])

    render(<AdmissionManagementPage />)

    expect(await screen.findByText('Rahim Uddin')).toBeTruthy()
    expect(screen.getByText('PRG-001-101226-1001')).toBeTruthy()
  })

  it('creates an admission with the selected course and discount', async () => {
    render(<AdmissionManagementPage />)

    await screen.findByText(/STU-101226-1001/)

    fireEvent.change(screen.getByLabelText('Student'), {
      target: { value: '11' },
    })
    fireEvent.change(screen.getByLabelText('Branch'), {
      target: { value: '1' },
    })
    fireEvent.change(screen.getByLabelText('Program'), {
      target: { value: '2' },
    })

    fireEvent.click(
      await screen.findByLabelText('Select CRS-101226-1001'),
    )
    fireEvent.change(
      screen.getByLabelText('Discount percent for CRS-101226-1001'),
      { target: { value: '10' } },
    )

    expect(await screen.findByText('Payable: 4,050 Tk')).toBeTruthy()

    fireEvent.click(screen.getByRole('button', { name: 'Create admission' }))

    await waitFor(() => {
      expect(createAdmission).toHaveBeenCalled()
    })

    expect(createAdmission).toHaveBeenCalledWith({
      studentId: 11,
      branchId: 1,
      programId: 2,
      courses: [{ courseId: 5, discountPercent: 10 }],
      confirmRepeatedProgram: false,
      confirmRepeatedCourse: false,
    })
  })

  it('retries with confirmation when repeated enrollment is flagged', async () => {
    createAdmission
      .mockRejectedValueOnce(
        new AdmissionApiError(
          'This student already has an active admission in the selected program.',
          true,
        ),
      )
      .mockResolvedValueOnce(sampleAdmission)

    render(<AdmissionManagementPage />)

    await screen.findByText(/STU-101226-1001/)
    fireEvent.change(screen.getByLabelText('Student'), {
      target: { value: '11' },
    })
    fireEvent.change(screen.getByLabelText('Branch'), {
      target: { value: '1' },
    })
    fireEvent.change(screen.getByLabelText('Program'), {
      target: { value: '2' },
    })
    fireEvent.click(await screen.findByLabelText('Select CRS-101226-1001'))
    fireEvent.click(screen.getByRole('button', { name: 'Create admission' }))

    await waitFor(() => {
      expect(createAdmission).toHaveBeenCalledTimes(2)
    })

    expect(window.confirm).toHaveBeenCalled()
    expect(createAdmission.mock.calls[1][0]).toMatchObject({
      confirmRepeatedProgram: true,
      confirmRepeatedCourse: true,
    })
  })

  it('posts an unposted admission after confirmation', async () => {
    listAllAdmissions.mockResolvedValue([sampleAdmission])

    render(<AdmissionManagementPage />)

    fireEvent.click(await screen.findByRole('button', { name: 'Post 1' }))

    await waitFor(() => {
      expect(postAdmission).toHaveBeenCalledWith(1)
    })
    expect(window.confirm).toHaveBeenCalled()
  })

  it('archives an unposted admission after confirmation', async () => {
    listAllAdmissions.mockResolvedValue([sampleAdmission])

    render(<AdmissionManagementPage />)

    fireEvent.click(await screen.findByRole('button', { name: 'Archive 1' }))

    await waitFor(() => {
      expect(archiveAdmission).toHaveBeenCalledWith(1)
    })
    expect(window.confirm).toHaveBeenCalled()
  })

  it('rejects a discount with more than two decimal places', async () => {
    render(<AdmissionManagementPage />)

    await screen.findByText(/STU-101226-1001/)
    fireEvent.change(screen.getByLabelText('Student'), {
      target: { value: '11' },
    })
    fireEvent.change(screen.getByLabelText('Branch'), {
      target: { value: '1' },
    })
    fireEvent.change(screen.getByLabelText('Program'), {
      target: { value: '2' },
    })
    fireEvent.click(await screen.findByLabelText('Select CRS-101226-1001'))
    fireEvent.change(
      screen.getByLabelText('Discount percent for CRS-101226-1001'),
      { target: { value: '10.555' } },
    )
    fireEvent.click(screen.getByRole('button', { name: 'Create admission' }))

    expect(
      await screen.findByText(
        'Discount must be between 0 and 100 with at most two decimal places.',
      ),
    ).toBeTruthy()
    expect(createAdmission).not.toHaveBeenCalled()
  })
})
