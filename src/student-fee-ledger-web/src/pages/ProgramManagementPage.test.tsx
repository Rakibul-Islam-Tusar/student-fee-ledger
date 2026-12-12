import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { ProgramManagementPage } from './ProgramManagementPage'

const {
  listAllPrograms,
  listAllBranches,
  listAllCourses,
  createProgram,
  listProgramBranches,
  saveProgramBranches,
  listProgramCourses,
  saveProgramCourses,
} = vi.hoisted(() => ({
  listAllPrograms: vi.fn(),
  listAllBranches: vi.fn(),
  listAllCourses: vi.fn(),
  createProgram: vi.fn(),
  listProgramBranches: vi.fn(),
  saveProgramBranches: vi.fn(),
  listProgramCourses: vi.fn(),
  saveProgramCourses: vi.fn(),
}))

vi.mock('../repositories/programRepository', () => ({
  listAllPrograms,
  createProgram,
  updateProgram: vi.fn(),
  deactivateProgram: vi.fn(),
  activateProgram: vi.fn(),
  listProgramBranches,
  saveProgramBranches,
  listProgramCourses,
  saveProgramCourses,
}))

vi.mock('../repositories/branchRepository', () => ({
  listAllBranches,
  listBranches: vi.fn(),
  createBranch: vi.fn(),
  updateBranch: vi.fn(),
  deactivateBranch: vi.fn(),
  activateBranch: vi.fn(),
}))

vi.mock('../repositories/courseRepository', () => ({
  listAllCourses,
  listCourses: vi.fn(),
  createCourse: vi.fn(),
  updateCourse: vi.fn(),
  deactivateCourse: vi.fn(),
  activateCourse: vi.fn(),
}))

// The real adapter needs jQuery/Kendo, which jsdom does not load.
// This stub keeps the page test focused on data flow and form behaviour.
vi.mock('../components/kendo/KendoGrid', () => ({
  KendoGrid: ({
    data,
    onAction,
  }: {
    data: Array<{ programId: number; programCode: string; programName: string }>
    onAction?: (action: string, item: unknown) => void
  }) => (
    <div data-testid="kendo-grid">
      {data.map((program) => (
        <div key={program.programId}>
          <span>{program.programCode}</span>
          <span>{program.programName}</span>
          <button
            type="button"
            onClick={() => onAction?.('branches', program)}
          >
            Open branches {program.programCode}
          </button>
          <button
            type="button"
            onClick={() => onAction?.('courses', program)}
          >
            Open courses {program.programCode}
          </button>
        </div>
      ))}
    </div>
  ),
}))

const sampleProgram = {
  programId: 7,
  programCode: 'PRG-001-091226-1001',
  programName: 'Business Administration',
  isActive: true,
  primaryBranchId: 1,
  primaryBranchCode: '001',
  primaryBranchName: 'Main Branch',
  seatCapacity: 60,
  totalSeatCapacity: 60,
  branchCount: 1,
  courseCount: 2,
}

const sampleBranch = {
  branchId: 1,
  branchCode: '001',
  branchName: 'Main Branch',
  isActive: true,
}

const sampleCourse = {
  courseId: 5,
  courseCode: 'CRS-091226-1001',
  courseName: 'Financial Accounting',
  isActive: true,
  programCount: 1,
}

describe('ProgramManagementPage', () => {
  beforeEach(() => {
    listAllBranches.mockResolvedValue([sampleBranch])
    listAllCourses.mockResolvedValue([sampleCourse])
    listAllPrograms.mockResolvedValue([])
    listProgramBranches.mockResolvedValue([])
    saveProgramBranches.mockResolvedValue([])
    listProgramCourses.mockResolvedValue([])
    saveProgramCourses.mockResolvedValue([])
  })

  afterEach(() => {
    cleanup()
    vi.clearAllMocks()
  })

  it('renders programs returned by the repository', async () => {
    listAllPrograms.mockResolvedValueOnce([sampleProgram])

    render(<ProgramManagementPage />)

    expect(await screen.findByText('Business Administration')).toBeTruthy()
    expect(screen.getByText('PRG-001-091226-1001')).toBeTruthy()
  })

  it('submits a new program with its branch and seat capacity', async () => {
    createProgram.mockResolvedValue(sampleProgram)

    render(<ProgramManagementPage />)

    await screen.findByText('001 — Main Branch')

    fireEvent.change(screen.getByLabelText('Program name'), {
      target: { value: 'Business Administration' },
    })
    fireEvent.change(screen.getByLabelText('Branch'), {
      target: { value: '1' },
    })
    fireEvent.change(screen.getByLabelText('Seat capacity'), {
      target: { value: '60' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Create' }))

    await waitFor(() => {
      expect(createProgram).toHaveBeenCalledWith({
        programName: 'Business Administration',
        branchId: 1,
        seatCapacity: 60,
      })
    })
  })

  it('loads and saves branch seat assignments', async () => {
    listAllPrograms.mockResolvedValueOnce([sampleProgram])
    listAllPrograms.mockResolvedValue([sampleProgram])
    listProgramBranches.mockResolvedValueOnce([
      {
        branchProgramId: 10,
        branchId: 1,
        branchCode: '001',
        branchName: 'Main Branch',
        seatCapacity: 60,
        isActive: true,
      },
    ])

    render(<ProgramManagementPage />)

    const action = await screen.findByRole('button', {
      name: 'Open branches PRG-001-091226-1001',
    })
    fireEvent.click(action)

    const seats = await screen.findByLabelText('Seat capacity for Main Branch')
    fireEvent.change(seats, { target: { value: '80' } })
    fireEvent.click(screen.getByRole('button', { name: 'Save branches' }))

    await waitFor(() => {
      expect(saveProgramBranches).toHaveBeenCalledWith(7, [
        { branchId: 1, seatCapacity: 80, isActive: true },
      ])
    })
  })

  it('loads, ticks, and saves program courses', async () => {
    listAllPrograms.mockResolvedValueOnce([sampleProgram])
    listAllPrograms.mockResolvedValue([sampleProgram])
    listProgramCourses.mockResolvedValueOnce([
      {
        programCourseId: 3,
        courseId: 5,
        courseCode: 'CRS-091226-1001',
        courseName: 'Financial Accounting',
        isActive: true,
      },
    ])

    render(<ProgramManagementPage />)

    const action = await screen.findByRole('button', {
      name: 'Open courses PRG-001-091226-1001',
    })
    fireEvent.click(action)

    const checkbox = await screen.findByLabelText('Assign Financial Accounting')
    expect((checkbox as HTMLInputElement).checked).toBe(true)
    fireEvent.click(checkbox)
    fireEvent.click(screen.getByRole('button', { name: 'Save courses' }))

    await waitFor(() => {
      expect(saveProgramCourses).toHaveBeenCalledWith(7, [])
    })
  })
})
