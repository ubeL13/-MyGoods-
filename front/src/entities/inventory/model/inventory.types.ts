import type { TPaginationParams } from '@/shared/api'

export type TInventoryStatus = 'InProgress' | 'Completed' | 'Cancelled'

export type TInventoryItem = {
  productId: string
  sku: string
  productName: string
  /** Остаток по учёту на момент запуска инвентаризации. */
  expectedQuantity: number
  /** Сколько штук сейчас в резерве под заказы. */
  reserved: number
  /** Фактически посчитано; null — ещё не посчитано. */
  countedQuantity: number | null
}

export type TInventory = {
  id: string
  number: number
  status: TInventoryStatus
  comment: string
  createdBy: string
  createdAt: string
  completedAt: string | null
  items: TInventoryItem[]
}

export type TInventoryListItem = {
  id: string
  number: number
  status: TInventoryStatus
  createdBy: string
  createdAt: string
  completedAt: string | null
  itemsCount: number
  countedCount: number
  discrepancyCount: number
}

export type TInventoriesFilters = {
  status?: TInventoryStatus
}

export type TInventoriesQuery = TPaginationParams & TInventoriesFilters

export type TInventoryStartValues = {
  /** Категория: в инвентаризацию попадут её товары и товары подкатегорий */
  categoryId: string
  createdBy: string
  comment: string | null
}

export type TInventoryCountValues = {
  items: { productId: string; countedQuantity: number | null }[]
}
