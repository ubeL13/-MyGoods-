import type { TInventoryStatus } from '../model/inventory.types'

export const INVENTORY_STATUSES: TInventoryStatus[] = [
  'InProgress',
  'Completed',
  'Cancelled',
]

export const INVENTORY_STATUS_VIEW: Record<
  TInventoryStatus,
  { label: string; pluralLabel: string; color: string }
> = {
  InProgress: { label: 'Идёт', pluralLabel: 'Идут', color: 'processing' },
  Completed: {
    label: 'Завершена',
    pluralLabel: 'Завершённые',
    color: 'success',
  },
  Cancelled: { label: 'Отменена', pluralLabel: 'Отменённые', color: 'default' },
}
