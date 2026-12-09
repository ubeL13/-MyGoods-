import type { TPaginatedResponse } from '@/shared/api'

import type {
  TInventoriesQuery,
  TInventory,
  TInventoryCountValues,
  TInventoryListItem,
  TInventoryStartValues,
} from '../model/inventory.types'

import {
  mapInventoriesPageDto,
  mapInventoriesQuery,
  mapInventoryDto,
} from './inventory.mapper'
import {
  cancelInventoryMock,
  completeInventoryMock,
  getInventoriesMock,
  getInventoryByIdMock,
  saveInventoryCountMock,
  startInventoryMock,
} from './inventory.mock'

// TODO(13.2): заменить моки на apiClient и API_ENDPOINTS.inventories,
// когда бэкенд инвентаризации будет в develop.

export async function getInventories(
  query: TInventoriesQuery,
): Promise<TPaginatedResponse<TInventoryListItem>> {
  const data = await getInventoriesMock(mapInventoriesQuery(query))

  return mapInventoriesPageDto(data)
}

export async function getInventoryById(
  inventoryId: string,
): Promise<TInventory> {
  const data = await getInventoryByIdMock(inventoryId)

  return mapInventoryDto(data)
}

export async function startInventory(
  values: TInventoryStartValues,
): Promise<TInventory> {
  const data = await startInventoryMock(values)

  return mapInventoryDto(data)
}

export async function saveInventoryCount(
  inventoryId: string,
  values: TInventoryCountValues,
): Promise<TInventory> {
  const data = await saveInventoryCountMock(inventoryId, values)

  return mapInventoryDto(data)
}

export async function completeInventory(
  inventoryId: string,
): Promise<TInventory> {
  const data = await completeInventoryMock(inventoryId)

  return mapInventoryDto(data)
}

export async function cancelInventory(
  inventoryId: string,
): Promise<TInventory> {
  const data = await cancelInventoryMock(inventoryId)

  return mapInventoryDto(data)
}
