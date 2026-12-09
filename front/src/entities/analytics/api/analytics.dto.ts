// Контракт GET /api/v1/analytics/warehouse/movements (15.2).
// Подробно: Контракт_API_аналитика.md

export type TMovementDayDto = {
  date: string
  receivedQuantity: number
  suppliesCount: number
  shippedQuantity: number
  ordersCount: number
  writtenOffQuantity: number
  writeOffsCount: number
}

export type TMovementTotalsDto = Omit<TMovementDayDto, 'date'>

export type TWarehouseMovementsDto = {
  dateFrom: string
  dateTo: string
  totals: TMovementTotalsDto
  days: TMovementDayDto[]
}

export type TMovementsQueryDto = {
  dateFrom: string
  dateTo: string
}
