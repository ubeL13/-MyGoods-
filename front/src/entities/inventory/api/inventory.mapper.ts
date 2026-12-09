import type { TPaginatedResponse } from '@/shared/api'

import type {
  TInventoriesQuery,
  TInventory,
  TInventoryListItem,
  TInventoryStatus,
} from '../model/inventory.types'

import type {
  TInventoriesPageDto,
  TInventoriesQueryDto,
  TInventoryDto,
  TInventoryListItemDto,
} from './inventory.dto'

export function mapInventoryDto(dto: TInventoryDto): TInventory {
  return {
    id: dto.id,
    number: dto.number,
    status: dto.status as TInventoryStatus,
    comment: dto.comment ?? '',
    createdBy: dto.createdBy,
    createdAt: dto.createdAt,
    completedAt: dto.completedAt,
    items: dto.items.map((item) => ({
      productId: item.productId,
      sku: item.sku ?? '',
      productName: item.productName ?? '',
      expectedQuantity: item.expectedQuantity,
      reserved: item.reserved,
      countedQuantity: item.countedQuantity,
    })),
  }
}

export function mapInventoryListItemDto(
  dto: TInventoryListItemDto,
): TInventoryListItem {
  return {
    id: dto.id,
    number: dto.number,
    status: dto.status as TInventoryStatus,
    createdBy: dto.createdBy,
    createdAt: dto.createdAt,
    completedAt: dto.completedAt,
    itemsCount: dto.itemsCount,
    countedCount: dto.countedCount,
    discrepancyCount: dto.discrepancyCount,
  }
}

export function mapInventoriesPageDto(
  dto: TInventoriesPageDto,
): TPaginatedResponse<TInventoryListItem> {
  return {
    items: dto.data.map(mapInventoryListItemDto),
    page: dto.meta.page,
    pageSize: dto.meta.limit,
    totalCount: dto.meta.total,
  }
}

export function mapInventoriesQuery(
  query: TInventoriesQuery,
): TInventoriesQueryDto {
  return {
    status: query.status,
    page: query.page,
    limit: query.pageSize,
  }
}
