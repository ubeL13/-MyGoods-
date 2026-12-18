import { useEffect, useState } from 'react'

import {
  getEmployees,
  type TEmployee,
  type TEmployeesFilters,
} from '@/entities/employee'
import type { TPaginatedResponse, TPaginationParams } from '@/shared/api'
import { getApiErrorMessage } from '@/shared/lib'

export const DEFAULT_PAGE_SIZE = 20

type TLoadResult = {
  key: string
  data?: TPaginatedResponse<TEmployee>
  error?: string
}

export function useEmployeesPage() {
  const [pagination, setPagination] = useState<TPaginationParams>({
    page: 1,
    pageSize: DEFAULT_PAGE_SIZE,
  })
  const [filters, setFilters] = useState<TEmployeesFilters>({})
  const [reloadKey, setReloadKey] = useState(0)
  const [result, setResult] = useState<TLoadResult | null>(null)
  const [lastData, setLastData] = useState<
    TPaginatedResponse<TEmployee> | undefined
  >()

  const { page, pageSize } = pagination
  const requestKey = JSON.stringify({ page, pageSize, reloadKey, ...filters })

  useEffect(() => {
    let isCancelled = false

    getEmployees({ page, pageSize, ...filters })
      .then((data) => {
        if (isCancelled) return
        // Последнюю строку страницы заблокировали при включённом фильтре
        if (data.items.length === 0 && page > 1) {
          setPagination((prev) => ({ ...prev, page: page - 1 }))
          return
        }
        setResult({ key: requestKey, data })
        setLastData(data)
      })
      .catch((error: unknown) => {
        if (isCancelled) return
        setResult({ key: requestKey, error: getApiErrorMessage(error) })
      })

    return () => {
      isCancelled = true
    }
  }, [page, pageSize, filters, requestKey])

  const isLoading = result?.key !== requestKey

  return {
    employees: lastData?.items ?? [],
    totalCount: lastData?.totalCount ?? 0,
    page,
    pageSize,
    filters,
    isLoading,
    error: isLoading ? undefined : result?.error,
    reload: () => setReloadKey((key) => key + 1),
    changePage: (nextPage: number, nextPageSize: number) =>
      setPagination({
        page: nextPageSize === pageSize ? nextPage : 1,
        pageSize: nextPageSize,
      }),
    changeFilters: (nextFilters: TEmployeesFilters) => {
      setFilters(nextFilters)
      setPagination((prev) => ({ ...prev, page: 1 }))
    },
  }
}
