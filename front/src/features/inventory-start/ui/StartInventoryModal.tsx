import { Alert, Form, Input, Modal, TreeSelect, Typography } from 'antd'
import { useState } from 'react'

import {
  buildCategoryTree,
  toCategoryTreeSelectData,
  useCategories,
} from '@/entities/category'
import { startInventory, type TInventory } from '@/entities/inventory'
import { getApiErrorMessage } from '@/shared/lib'

import styles from './startInventoryModal.module.css'

type TStartInventoryFormValues = {
  categoryId: string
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
  const {
    categories,
    isLoading: isCategoriesLoading,
    error: categoriesError,
  } = useCategories()
  const categoryTreeData = toCategoryTreeSelectData(
    buildCategoryTree(categories),
  )

  const handleFinish = async (values: TStartInventoryFormValues) => {
    setIsSubmitting(true)
    setError(undefined)

    try {
      const inventory = await startInventory({
        categoryId: values.categoryId,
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
        В инвентаризацию попадут товары в продаже из выбранной категории и всех
        её подкатегорий с текущим остатком по учёту. Остатки изменятся только
        после завершения.
      </Typography.Paragraph>

      {(error ?? categoriesError) && (
        <Alert
          type="error"
          message={error ?? categoriesError}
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
          label="Категория"
          name="categoryId"
          rules={[{ required: true, message: 'Выберите категорию' }]}
        >
          <TreeSelect
            showSearch
            treeNodeFilterProp="title"
            treeDefaultExpandAll
            loading={isCategoriesLoading}
            treeData={categoryTreeData}
            placeholder="Например, «Одежда» — с подкатегориями"
            notFoundContent={
              isCategoriesLoading ? 'Загрузка…' : 'Категорий пока нет'
            }
          />
        </Form.Item>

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
