import { createContext } from 'react'
import type { Branch } from '../types/branch'

export type BranchContextValue = {
  branches: Branch[]
  selectedBranchId: string
  setSelectedBranchId: (value: string) => void
  isLoading: boolean
  error: string
  isGlobal: boolean
}

export const BranchContext = createContext<BranchContextValue | null>(null)
