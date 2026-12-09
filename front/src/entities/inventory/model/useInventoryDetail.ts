import { useEffect, useState } from 'react'

import { getApiErrorMessage, isNotFoundError } from '@/shared/lib'

import { getInventoryById } from '../api/inventory.service'

import type { TInventory } from './inventory.types'

type TLoadResult = {
  inventoryId: string
  inventory?: TInventory
  error?: string
  isNotFound?: boolean
}

export function useInventoryDetail(inventoryId: string) {
  const [result, setResult] = useState<TLoadResult | null>(null)

  useEffect(() => {
    let isCancelled = false

    getInventoryById(inventoryId)
      .then((inventory) => {
        if (isCancelled) return
        setResult({ inventoryId, inventory })
      })
      .catch((error: unknown) => {
        if (isCancelled) return
        setResult({
          inventoryId,
          error: getApiErrorMessage(error),
          isNotFound: isNotFoundError(error),
        })
      })

    return () => {
      isCancelled = true
    }
  }, [inventoryId])

  const isCurrent = result?.inventoryId === inventoryId

  return {
    inventory: isCurrent ? result?.inventory : undefined,
    isLoading: !isCurrent,
    error: isCurrent ? result?.error : undefined,
    isNotFound: isCurrent ? (result?.isNotFound ?? false) : false,
    replaceInventory: (inventory: TInventory) =>
      setResult({ inventoryId, inventory }),
  }
}
