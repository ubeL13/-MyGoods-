import { App, Button, Popconfirm } from 'antd'
import { useState } from 'react'

import { cancelInventory, type TInventory } from '@/entities/inventory'
import { getApiErrorMessage } from '@/shared/lib'

type TCancelInventoryButtonProps = {
  inventory: TInventory
  onCancelled: (inventory: TInventory) => void
}

export function CancelInventoryButton({
  inventory,
  onCancelled,
}: TCancelInventoryButtonProps) {
  const { message } = App.useApp()
  const [isSubmitting, setIsSubmitting] = useState(false)

  const handleCancel = async () => {
    setIsSubmitting(true)

    try {
      const updated = await cancelInventory(inventory.id)
      onCancelled(updated)
      message.success(`Инвентаризация №${updated.number} отменена`)
    } catch (error) {
      message.error(getApiErrorMessage(error))
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <Popconfirm
      title="Отменить инвентаризацию?"
      description="Остатки не изменятся, введённый пересчёт не сохранится в остатках."
      okText="Отменить инвентаризацию"
      okButtonProps={{ danger: true }}
      cancelText="Назад"
      onConfirm={handleCancel}
    >
      <Button danger loading={isSubmitting}>
        Отменить
      </Button>
    </Popconfirm>
  )
}
