import { API_ENDPOINTS, apiClient } from '@/shared/api'

import type {
  TMovementsQuery,
  TWarehouseMovements,
} from '../model/analytics.types'

import type { TWarehouseMovementsDto } from './analytics.dto'
import { mapMovementsQuery, mapWarehouseMovementsDto } from './analytics.mapper'

export async function getWarehouseMovements(
  query: TMovementsQuery,
): Promise<TWarehouseMovements> {
  const { data } = await apiClient.get<TWarehouseMovementsDto>(
    API_ENDPOINTS.analytics.movements,
    { params: mapMovementsQuery(query) },
  )

  return mapWarehouseMovementsDto(data)
}
