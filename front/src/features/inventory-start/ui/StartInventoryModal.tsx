import { Alert, Form, Input, Modal, Typography } from 'antd'
import { useState } from 'react'

import { startInventory, type TInventory } from '@/entities/inventory'
import { getApiErrorMessage } from '@/shared/lib'

import styles from './startInventoryModal.module.css'

type TStartInventoryFormValues = {
  createdBy: string
  comment?: string
}

type TStartInventoryModalProps = {
  onStarted: (inventory: TInventory) => void
  onCancel: () => void
}

export function StartInventoryModal({
  onStarted,
  onCancel,
}: TStartInventoryModalProps) {
  const [form] = Form.useForm<TStartInventoryFormValues>()
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [error, setError] = useState<string>()

  const handleFinish = async (values: TStartInventoryFormValues) => {
    setIsSubmitting(true)
    setError(undefined)

    try {
      const inventory = await startInventory({
        createdBy: values.createdBy.trim(),
        comment: values.comment?.trim() || null,
      })
      onStarted(inventory)
    } catch (submitError) {
      setError(getApiErrorMessage(submitError))
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <Modal
      open
      title="Начать инвентаризацию"
      okText="Начать"
      cancelText="Отмена"
      confirmLoading={isSubmitting}
      onOk={() => form.submit()}
      onCancel={onCancel}
    >
      <Typography.Paragraph type="secondary">
        В инвентаризацию попадут все товары в продаже с текущим остатком по
        учёту. Остатки изменятся только после завершения.
      </Typography.Paragraph>

      {error && (
        <Alert
          type="error"
          message={error}
          showIcon
          className={styles['start-inventory__error']}
        />
      )}

      <Form<TStartInventoryFormValues>
        form={form}
        layout="vertical"
        initialValues={{ createdBy: '' }}
        onFinish={handleFinish}
        disabled={isSubmitting}
      >
        <Form.Item<TStartInventoryFormValues>
          label="Кто проводит"
          name="createdBy"
          rules={[
            { required: true, whitespace: true, message: 'Укажите имя' },
            { max: 100, message: 'Не длиннее 100 символов' },
          ]}
        >
          <Input placeholder="Имя кладовщика" />
        </Form.Item>

        <Form.Item<TStartInventoryFormValues>
          label="Комментарий"
          name="comment"
          rules={[{ max: 500, message: 'Не длиннее 500 символов' }]}
        >
          <Input.TextArea
            autoSize={{ minRows: 2, maxRows: 4 }}
            placeholder="Например: плановая в конце месяца"
          />
        </Form.Item>
      </Form>
    </Modal>
  )
}
