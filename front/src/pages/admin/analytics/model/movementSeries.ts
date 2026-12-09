import type { TMovementDay } from '@/entities/analytics'

export type TMovementSeriesKey =
  | 'receivedQuantity'
  | 'shippedQuantity'
  | 'writtenOffQuantity'

export type TMovementSeries = {
  key: TMovementSeriesKey
  label: string
  /** CSS-переменная цвета, задана в analyticsPage.module.css */
  colorVar: string
}

export const RECEIVED_SERIES: TMovementSeries = {
  key: 'receivedQuantity',
  label: 'Поступило',
  colorVar: 'var(--series-received)',
}

export const SHIPPED_SERIES: TMovementSeries = {
  key: 'shippedQuantity',
  label: 'Отправлено',
  colorVar: 'var(--series-shipped)',
}

export const WRITTEN_OFF_SERIES: TMovementSeries = {
  key: 'writtenOffQuantity',
  label: 'Списано',
  colorVar: 'var(--series-written-off)',
}

/** Порядок фиксированный: цвет закреплён за видом движения, а не за местом. */
export const MOVEMENT_SERIES: TMovementSeries[] = [
  RECEIVED_SERIES,
  SHIPPED_SERIES,
  WRITTEN_OFF_SERIES,
]

export function getSeriesValue(
  day: TMovementDay,
  key: TMovementSeriesKey,
): number {
  return day[key]
}
