import { useEffect, useState } from 'react'

import {
  getWarehouseMovements,
  type TMovementsQuery,
  type TWarehouseMovements,
} from '@/entities/analytics'
import { getApiErrorMessage } from '@/shared/lib'

type TLoadResult = {
  key: string
  data?: TWarehouseMovements
  error?: string
}

export function useWarehouseMovements(query: TMovementsQuery) {
  const [result, setResult] = useState<TLoadResult | null>(null)
  const { dateFrom, dateTo } = query
  const requestKey = `${dateFrom}|${dateTo}`

  useEffect(() => {
    let isCancelled = false

    getWarehouseMovements({ dateFrom, dateTo })
      .then((data) => {
        if (!isCancelled) setResult({ key: requestKey, data })
      })
      .catch((error: unknown) => {
        if (!isCancelled) {
          setResult({ key: requestKey, error: getApiErrorMessage(error) })
        }
      })

    return () => {
      isCancelled = true
    }
  }, [dateFrom, dateTo, requestKey])

  const isLoading = result?.key !== requestKey

  return {
    // Пока грузится новый период, показываем прошлый, чтобы экран не прыгал
    movements: result?.data,
    isLoading,
    error: isLoading ? undefined : result?.error,
  }
}
