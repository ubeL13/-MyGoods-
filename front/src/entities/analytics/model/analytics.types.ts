/** Движения товаров за один день. Дата в формате YYYY-MM-DD. */
export type TMovementDay = {
  date: string
  receivedQuantity: number
  suppliesCount: number
  shippedQuantity: number
  ordersCount: number
  writtenOffQuantity: number
  writeOffsCount: number
}

export type TMovementTotals = Omit<TMovementDay, 'date'>

export type TWarehouseMovements = {
  dateFrom: string
  dateTo: string
  totals: TMovementTotals
  /** Каждый день периода по порядку, включая дни без движений. */
  days: TMovementDay[]
}

export type TMovementsQuery = {
  dateFrom: string
  dateTo: string
}
