import { Alert, Form, Input, Modal } from 'antd'
import { useState } from 'react'

import {
  PASSWORD_MAX_LENGTH,
  PASSWORD_RULES,
  setEmployeePassword,
  type TEmployee,
} from '@/entities/employee'
import { getApiErrorMessage } from '@/shared/lib'

import styles from './employeePasswordModal.module.css'

type TPasswordFormValues = {
  password: string
}

type TEmployeePasswordModalProps = {
  employee: TEmployee
  /** Администратор меняет пароль самому себе */
  isSelf: boolean
  onSaved: () => void
  onCancel: () => void
}

export function EmployeePasswordModal({
  employee,
  isSelf,
  onSaved,
  onCancel,
}: TEmployeePasswordModalProps) {
  const [form] = Form.useForm<TPasswordFormValues>()
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [error, setError] = useState<string>()

  const handleFinish = async ({ password }: TPasswordFormValues) => {
    setIsSubmitting(true)
    setError(undefined)

    try {
      await setEmployeePassword(employee.id, password)
      onSaved()
    } catch (submitError) {
      setError(getApiErrorMessage(submitError))
    } finally {
      setIsSubmitting(false)
    }
  }

  const hint = isSelf
    ? 'После смены пароля нужно будет войти заново, на всех устройствах.'
    : 'Войти со старым паролем больше не получится. Новый передайте сотруднику: посмотреть его потом нельзя.'

  return (
    <Modal
      open
      title={`Новый пароль: ${employee.fullName}`}
      okText="Сменить пароль"
      cancelText="Отмена"
      confirmLoading={isSubmitting}
      onOk={() => form.submit()}
      onCancel={onCancel}
    >
      <Alert
        type={error ? 'error' : 'info'}
        title={error ?? hint}
        showIcon
        className={styles['employee-password__alert']}
      />

      <Form<TPasswordFormValues>
        form={form}
        layout="vertical"
        onFinish={handleFinish}
        disabled={isSubmitting}
      >
        <Form.Item<TPasswordFormValues>
          label="Новый пароль"
          name="password"
          rules={PASSWORD_RULES}
        >
          <Input.Password
            autoFocus
            autoComplete="new-password"
            maxLength={PASSWORD_MAX_LENGTH}
          />
        </Form.Item>
      </Form>
    </Modal>
  )
}
