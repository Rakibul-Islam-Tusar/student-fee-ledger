import { useContext } from 'react'
import { BranchContext } from './branchContext'

export function useBranchContext() {
  const value = useContext(BranchContext)
  return value ?? {
    branches: [],
    selectedBranchId: '1',
    setSelectedBranchId: () => undefined,
    isLoading: false,
    error: '',
    isGlobal: false,
  }
}
