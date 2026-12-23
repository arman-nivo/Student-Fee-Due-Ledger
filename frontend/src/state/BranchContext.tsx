import { createContext, useContext, useEffect, useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { api } from '../api/client'
import type { Branch } from '../api/types'

type BranchContextValue = {
  branches: Branch[]
  loading: boolean
  error: string | null
  selectedBranchId: string | null
  selectedBranch: Branch | null
  setSelectedBranchId: (id: string) => void
  reloadBranches: () => Promise<void>
}

const BranchContext = createContext<BranchContextValue | null>(null)
const STORAGE_KEY = 'sfl.selectedBranchId'

export function BranchProvider({ children }: { children: ReactNode }) {
  const [branches, setBranches] = useState<Branch[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [selectedBranchId, setSelectedBranchIdState] = useState<string | null>(() => {
    if (typeof window === 'undefined') return null
    return window.localStorage.getItem(STORAGE_KEY)
  })

  const reloadBranches = async () => {
    try {
      setLoading(true)
      const result = await api.listBranches()
      setBranches(result)
      setError(null)
      setSelectedBranchIdState((current) => {
        if (current && result.some((branch) => branch.id === current)) return current
        const first = result.length > 0 ? result[0].id : null
        if (first) window.localStorage.setItem(STORAGE_KEY, first)
        return first
      })
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Branch লোড করা যায়নি।')
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    void reloadBranches()
  }, [])

  const setSelectedBranchId = (id: string) => {
    setSelectedBranchIdState(id)
    window.localStorage.setItem(STORAGE_KEY, id)
  }

  const value = useMemo<BranchContextValue>(
    () => ({
      branches,
      loading,
      error,
      selectedBranchId,
      selectedBranch: branches.find((branch) => branch.id === selectedBranchId) || null,
      setSelectedBranchId,
      reloadBranches,
    }),
    [branches, loading, error, selectedBranchId],
  )

  return <BranchContext.Provider value={value}>{children}</BranchContext.Provider>
}

export function useBranches(): BranchContextValue {
  const context = useContext(BranchContext)
  if (!context) {
    throw new Error('useBranches must be used inside BranchProvider')
  }
  return context
}
