export type TInventoryItemDto = {
  productId: string
  sku: string | null
  productName: string | null
  expectedQuantity: number
  reserved: number
  countedQuantity: number | null
}

export type TInventoryDto = {
  id: string
  number: number
  status: string
  comment: string | null
  createdBy: string
  createdAt: string
  completedAt: string | null
  items: TInventoryItemDto[]
}

export type TInventoryListItemDto = {
  id: string
  number: number
  status: string
  createdBy: string
  createdAt: string
  completedAt: string | null
  itemsCount: number
  countedCount: number
  discrepancyCount: number
}

export type TInventoriesPageDto = {
  data: TInventoryListItemDto[]
  meta: {
    page: number
    limit: number
    total: number
    totalPages: number
  }
}

export type TInventoriesQueryDto = {
  status?: string
  page: number
  limit: number
}

export type TInventoryStartDto = {
  /** Считаем товары этой категории и всех её подкатегорий */
  categoryId: string
  createdBy: string
  comment: string | null
}

export type TInventoryCountDto = {
  items: { productId: string; countedQuantity: number | null }[]
}
