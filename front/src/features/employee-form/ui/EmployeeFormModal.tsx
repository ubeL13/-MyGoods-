import { Alert, Form, Input, Modal, Select } from 'antd'
import { useState } from 'react'

import {
  createEmployee,
  PASSWORD_MAX_LENGTH,
  PASSWORD_RULES,
  type TEmployee,
  type TEmployeeCreateValues,
  updateEmployee,
} from '@/entities/employee'
import { STAFF_ROLES, USER_ROLE_LABELS } from '@/shared/config/roles'
import { getApiErrorMessage, isConflictError } from '@/shared/lib'

import styles from './employeeFormModal.module.css'

const LOGIN_PATTERN = /^\s*[A-Za-z0-9._-]{3,50}\s*$/

const ROLE_OPTIONS = STAFF_ROLES.map((role) => ({
  value: role,
  label: USER_ROLE_LABELS[role],
}))

type TEmployeeFormModalProps = {
  /** Не указан — создаём нового */
  employee?: TEmployee
  /** Администратор редактирует самого себя */
  isSelf: boolean
  onSaved: (employee: TEmployee) => void
  onCancel: () => void
}

export function EmployeeFormModal({
  employee,
  isSelf,
  onSaved,
  onCancel,
}: TEmployeeFormModalProps) {
  const [form] = Form.useForm<TEmployeeCreateValues>()
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [error, setError] = useState<string>()

  const isEdit = Boolean(employee)

  const handleFinish = async (values: TEmployeeCreateValues) => {
    setIsSubmitting(true)
    setError(undefined)

    try {
      const saved = employee
        ? await updateEmployee(employee.id, values)
        : await createEmployee(values)
      onSaved(saved)
    } catch (submitError) {
      const message = getApiErrorMessage(submitError)

      if (isConflictError(submitError)) {
        // При создании занят логин, при изменении нельзя снять роль
        // с последнего администратора
        form.setFields([
          { name: employee ? 'role' : 'login', errors: [message] },
        ])
      } else {
        setError(message)
      }
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <Modal
      open
      title={isEdit ? 'Редактирование сотрудника' : 'Новый сотрудник'}
      okText={isEdit ? 'Сохранить' : 'Создать'}
      cancelText="Отмена"
      confirmLoading={isSubmitting}
      onOk={() => form.submit()}
      onCancel={onCancel}
    >
      {error && (
        <Alert
          type="error"
          title={error}
          showIcon
          className={styles['employee-form__error']}
        />
      )}

      <Form<TEmployeeCreateValues>
        form={form}
        layout="vertical"
        initialValues={{
          login: employee?.login,
          fullName: employee?.fullName,
          role: employee?.role,
        }}
        onFinish={handleFinish}
        disabled={isSubmitting}
      >
        <Form.Item<TEmployeeCreateValues>
          label="Имя и фамилия"
          name="fullName"
          rules={[
            {
              required: true,
              whitespace: true,
              message: 'Укажите имя сотрудника',
            },
          ]}
        >
          <Input
            autoFocus
            autoComplete="off"
            maxLength={200}
            placeholder="Иван Петров"
          />
        </Form.Item>

        <Form.Item<TEmployeeCreateValues>
          label="Логин"
          name="login"
          extra={isEdit ? 'Логин изменить нельзя' : undefined}
          rules={[
            { required: true, whitespace: true, message: 'Укажите логин' },
            {
              pattern: LOGIN_PATTERN,
              message:
                'От 3 до 50 символов: латинские буквы, цифры, точка, дефис, подчёркивание',
            },
          ]}
        >
          <Input
            disabled={isEdit || isSubmitting}
            autoComplete="off"
            autoCapitalize="none"
            spellCheck={false}
            placeholder="i.petrov"
          />
        </Form.Item>

        <Form.Item<TEmployeeCreateValues>
          label="Роль"
          name="role"
          extra={
            isSelf
              ? 'Свою роль изменить нельзя, это может сделать другой администратор'
              : undefined
          }
          rules={[{ required: true, message: 'Выберите роль' }]}
        >
          <Select
            disabled={isSelf || isSubmitting}
            placeholder="Выберите роль"
            options={ROLE_OPTIONS}
          />
        </Form.Item>

        {!isEdit && (
          <Form.Item<TEmployeeCreateValues>
            label="Пароль"
            name="password"
            extra="Передайте пароль сотруднику: посмотреть его потом нельзя, только задать новый"
            rules={PASSWORD_RULES}
          >
            <Input.Password
              autoComplete="new-password"
              maxLength={PASSWORD_MAX_LENGTH}
            />
          </Form.Item>
        )}
      </Form>
    </Modal>
  )
}
