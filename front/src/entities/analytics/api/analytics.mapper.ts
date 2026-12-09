import type {
  TMovementDay,
  TMovementsQuery,
  TMovementTotals,
  TWarehouseMovements,
} from '../model/analytics.types'

import type {
  TMovementDayDto,
  TMovementsQueryDto,
  TMovementTotalsDto,
  TWarehouseMovementsDto,
} from './analytics.dto'

export function mapMovementsQuery(query: TMovementsQuery): TMovementsQueryDto {
  return { dateFrom: query.dateFrom, dateTo: query.dateTo }
}

function mapTotalsDto(dto: TMovementTotalsDto): TMovementTotals {
  return {
    receivedQuantity: dto.receivedQuantity,
    suppliesCount: dto.suppliesCount,
    shippedQuantity: dto.shippedQuantity,
    ordersCount: dto.ordersCount,
    writtenOffQuantity: dto.writtenOffQuantity,
    writeOffsCount: dto.writeOffsCount,
  }
}

function mapDayDto(dto: TMovementDayDto): TMovementDay {
  return { date: dto.date, ...mapTotalsDto(dto) }
}

export function mapWarehouseMovementsDto(
  dto: TWarehouseMovementsDto,
): TWarehouseMovements {
  return {
    dateFrom: dto.dateFrom,
    dateTo: dto.dateTo,
    totals: mapTotalsDto(dto.totals),
    days: dto.days.map(mapDayDto),
  }
}
