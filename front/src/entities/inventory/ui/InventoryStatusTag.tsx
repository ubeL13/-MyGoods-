import { Tag } from 'antd'

import { INVENTORY_STATUS_VIEW } from '../lib/inventoryStatus'
import type { TInventoryStatus } from '../model/inventory.types'

type TInventoryStatusTagProps = {
  status: TInventoryStatus
}

export function InventoryStatusTag({ status }: TInventoryStatusTagProps) {
  const { label, color } = INVENTORY_STATUS_VIEW[status]

  return <Tag color={color}>{label}</Tag>
}
