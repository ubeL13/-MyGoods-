import { useEffect, useState } from 'react'

import { getProducts, type TProductListItem } from '@/entities/product'
import type { TPaginatedResponse } from '@/shared/api'
import { getApiErrorMessage } from '@/shared/lib'

export const BELOW_MIN_PAGE_SIZE = 10

type TLoadResult = {
  page: number
  data?: TPaginatedResponse<TProductListItem>
  error?: string
}

/** Товары, у которых доступный остаток ниже минимального (настоящий API). */
export function useBelowMinProducts() {
  const [page, setPage] = useState(1)
  const [result, setResult] = useState<TLoadResult | null>(null)
  const [lastData, setLastData] = useState<
    TPaginatedResponse<TProductListItem> | undefined
  >()

  useEffect(() => {
    let isCancelled = false

    getProducts({
      page,
      pageSize: BELOW_MIN_PAGE_SIZE,
      belowMin: true,
      sortBy: 'stock',
      sortOrder: 'asc',
    })
      .then((data) => {
        if (isCancelled) return
        setResult({ page, data })
        setLastData(data)
      })
      .catch((error: unknown) => {
        if (!isCancelled) setResult({ page, error: getApiErrorMessage(error) })
      })

    return () => {
      isCancelled = true
    }
  }, [page])

  const isLoading = result?.page !== page

  return {
    products: lastData?.items ?? [],
    totalCount: lastData?.totalCount,
    page,
    isLoading,
    error: isLoading ? undefined : result?.error,
    changePage: setPage,
  }
}
