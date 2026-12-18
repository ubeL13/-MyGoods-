import { API_ENDPOINTS, apiClient, type TPaginatedResponse } from '@/shared/api'

import type {
  TInventoriesQuery,
  TInventory,
  TInventoryCountValues,
  TInventoryListItem,
  TInventoryStartValues,
} from '../model/inventory.types'

import type {
  TInventoriesPageDto,
  TInventoryCountDto,
  TInventoryDto,
  TInventoryStartDto,
} from './inventory.dto'
import {
  mapInventoriesPageDto,
  mapInventoriesQuery,
  mapInventoryDto,
} from './inventory.mapper'

export async function getInventories(
  query: TInventoriesQuery,
): Promise<TPaginatedResponse<TInventoryListItem>> {
  const { data } = await apiClient.get<TInventoriesPageDto>(
    API_ENDPOINTS.inventories.list,
    { params: mapInventoriesQuery(query) },
  )

  return mapInventoriesPageDto(data)
}

export async function getInventoryById(
  inventoryId: string,
): Promise<TInventory> {
  const { data } = await apiClient.get<TInventoryDto>(
    API_ENDPOINTS.inventories.byId(inventoryId),
  )

  return mapInventoryDto(data)
}

export async function startInventory(
  values: TInventoryStartValues,
): Promise<TInventory> {
  const body: TInventoryStartDto = values

  const { data } = await apiClient.post<TInventoryDto>(
    API_ENDPOINTS.inventories.list,
    body,
  )

  return mapInventoryDto(data)
}

export async function saveInventoryCount(
  inventoryId: string,
  values: TInventoryCountValues,
): Promise<TInventory> {
  const body: TInventoryCountDto = values

  const { data } = await apiClient.put<TInventoryDto>(
    API_ENDPOINTS.inventories.items(inventoryId),
    body,
  )

  return mapInventoryDto(data)
}

export async function completeInventory(
  inventoryId: string,
): Promise<TInventory> {
  const { data } = await apiClient.post<TInventoryDto>(
    API_ENDPOINTS.inventories.complete(inventoryId),
  )

  return mapInventoryDto(data)
}

export async function cancelInventory(
  inventoryId: string,
): Promise<TInventory> {
  const { data } = await apiClient.post<TInventoryDto>(
    API_ENDPOINTS.inventories.cancel(inventoryId),
  )

  return mapInventoryDto(data)
}
