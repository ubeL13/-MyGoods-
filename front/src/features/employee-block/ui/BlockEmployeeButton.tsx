import { App, Button, Popconfirm } from 'antd'
import { useState } from 'react'

import { setEmployeeActive, type TEmployee } from '@/entities/employee'
import { getApiErrorMessage } from '@/shared/lib'

type TBlockEmployeeButtonProps = {
  employee: TEmployee
  onChange: (employee: TEmployee) => void
}

export function BlockEmployeeButton({
  employee,
  onChange,
}: TBlockEmployeeButtonProps) {
  const { message } = App.useApp()
  const [isSubmitting, setIsSubmitting] = useState(false)

  const toggle = async () => {
    setIsSubmitting(true)

    try {
      const updated = await setEmployeeActive(employee.id, !employee.isActive)
      onChange(updated)
      message.success(
        updated.isActive
          ? `${updated.fullName}: доступ возвращён`
          : `${updated.fullName}: доступ закрыт`,
      )
    } catch (error) {
      message.error(getApiErrorMessage(error))
    } finally {
      setIsSubmitting(false)
    }
  }

  if (!employee.isActive) {
    return (
      <Button size="small" loading={isSubmitting} onClick={toggle}>
        Разблокировать
      </Button>
    )
  }

  return (
    <Popconfirm
      placement="topRight"
      title="Заблокировать сотрудника?"
      description="Войти он больше не сможет. Если он сейчас в системе, доступ закроется в течение 15 минут."
      okText="Заблокировать"
      cancelText="Отмена"
      onConfirm={toggle}
    >
      <Button size="small" danger loading={isSubmitting}>
        Заблокировать
      </Button>
    </Popconfirm>
  )
}
