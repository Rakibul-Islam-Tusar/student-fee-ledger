import { useCallback, useEffect, useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { listAllBranches } from '../repositories/branchRepository'
import type { Branch } from '../types/branch'
import { BranchContext } from './branchContext'

export function BranchProvider({ children }: { children: ReactNode }) {
  const [branches, setBranches] = useState<Branch[]>([])
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState('')
  const [selectedBranchId, setSelectedBranchIdState] = useState(
    () => localStorage.getItem('cashierBranchId') ?? '',
  )

  useEffect(() => {
    setIsLoading(true)
    listAllBranches(false)
      .then((items) => {
        setBranches(items)
        setError('')
        const saved = localStorage.getItem('cashierBranchId')
        const valid = items.some((branch) => String(branch.branchId) === saved)
        if (valid) {
          setSelectedBranchIdState(saved!)
        } else {
          // A fresh browser starts with all branches instead of silently
          // choosing the first branch.
          setSelectedBranchIdState('')
          localStorage.removeItem('cashierBranchId')
        }
      })
      .catch((exception: unknown) => {
        setBranches([])
        setError(exception instanceof Error ? exception.message : 'Unable to load branches.')
      })
      .finally(() => setIsLoading(false))
  }, [])

  const setSelectedBranchId = useCallback((value: string) => {
    if (value && !branches.some((branch) => String(branch.branchId) === value)) {
      return
    }
    setSelectedBranchIdState(value)
    if (value) localStorage.setItem('cashierBranchId', value)
    else localStorage.removeItem('cashierBranchId')
  }, [branches])

  const value = useMemo(
    () => ({
      branches,
      selectedBranchId,
      setSelectedBranchId,
      isLoading,
      error,
      isGlobal: true,
    }),
    [branches, selectedBranchId, setSelectedBranchId, isLoading, error],
  )
  return <BranchContext.Provider value={value}>{children}</BranchContext.Provider>
}

