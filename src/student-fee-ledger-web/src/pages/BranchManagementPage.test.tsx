import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { BranchManagementPage } from './BranchManagementPage'

const { listAllBranches, createBranch } = vi.hoisted(() => ({
  listAllBranches: vi.fn(),
  createBranch: vi.fn(),
}))

vi.mock('../repositories/branchRepository', () => ({
  listAllBranches,
  listBranches: vi.fn(),
  createBranch,
  updateBranch: vi.fn(),
  deactivateBranch: vi.fn(),
  activateBranch: vi.fn(),
}))

// The real adapter needs jQuery/Kendo, which jsdom does not load.
// This stub keeps the page test focused on data flow and form behaviour.
vi.mock('../components/kendo/KendoGrid', () => ({
  KendoGrid: ({
    data,
  }: {
    data: Array<{ branchId: number; branchCode: string; branchName: string }>
  }) => (
    <div data-testid="kendo-grid">
      {data.map((branch) => (
        <div key={branch.branchId}>
          <span>{branch.branchCode}</span>
          <span>{branch.branchName}</span>
        </div>
      ))}
    </div>
  ),
}))

describe('BranchManagementPage', () => {
  afterEach(() => {
    cleanup()
    vi.clearAllMocks()
  })

  it('renders branches returned by the repository', async () => {
    listAllBranches.mockResolvedValueOnce([
      {
        branchId: 1,
        branchCode: '001',
        branchName: 'Main Branch',
        isActive: true,
      },
    ])

    render(<BranchManagementPage />)

    expect(await screen.findByText('Main Branch')).toBeTruthy()
    expect(screen.getByText('001')).toBeTruthy()
  })

  it('validates and submits a new branch', async () => {
    listAllBranches.mockResolvedValue([])
    createBranch.mockResolvedValue({
      branchId: 2,
      branchCode: '002',
      branchName: 'North Branch',
      isActive: true,
    })

    render(<BranchManagementPage />)

    const input = screen.getByLabelText('Branch name')
    fireEvent.change(input, { target: { value: 'North Branch' } })
    fireEvent.click(screen.getByRole('button', { name: 'Create' }))

    await waitFor(() => {
      expect(createBranch).toHaveBeenCalledWith({ branchName: 'North Branch' })
    })
  })
})
