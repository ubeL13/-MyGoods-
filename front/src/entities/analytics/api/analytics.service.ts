import type {
  TMovementsQuery,
  TWarehouseMovements,
} from '../model/analytics.types'

import { mapMovementsQuery, mapWarehouseMovementsDto } from './analytics.mapper'
import { getWarehouseMovementsMock } from './analytics.mock'

// TODO(15.2): заменить мок на apiClient.get(API_ENDPOINTS.analytics.movements),
// когда бэкенд аналитики будет в develop.

export async function getWarehouseMovements(
  query: TMovementsQuery,
): Promise<TWarehouseMovements> {
  const data = await getWarehouseMovementsMock(mapMovementsQuery(query))

  return mapWarehouseMovementsDto(data)
}
