import type { TableColumnsType } from 'antd'
import {
  App,
  Button,
  Flex,
  Input,
  InputNumber,
  Popconfirm,
  Segmented,
  Table,
  Typography,
} from 'antd'
import { useMemo, useState } from 'react'

import {
  completeInventory,
  saveInventoryCount,
  type TInventory,
  type TInventoryItem,
} from '@/entities/inventory'
import { getApiErrorMessage } from '@/shared/lib'

import styles from './inventoryCountForm.module.css'

type TInventoryCountFormProps = {
  inventory: TInventory
  onChanged: (inventory: TInventory) => void
}

type TRowsFilter = 'all' | 'notCounted' | 'diff'

const ROWS_FILTER_OPTIONS: { value: TRowsFilter; label: string }[] = [
  { value: 'all', label: 'Все' },
  { value: 'notCounted', label: 'Не посчитаны' },
  { value: 'diff', label: 'С расхождением' },
]

function getCompleteDescription(shortage: number, surplus: number) {
  if (shortage === 0 && surplus === 0)
    return 'Расхождений нет, остатки не изменятся.'

  return [
    shortage > 0 &&
      `На недостачу (${shortage} шт.) создадутся заявки на списание: остаток уменьшится, когда администратор их одобрит.`,
    surplus > 0 && `Излишек (${surplus} шт.) сразу добавится к остаткам.`,
    'Отменить это будет нельзя.',
  ]
    .filter(Boolean)
    .join(' ')
}

function toCountedMap(inventory: TInventory) {
  return Object.fromEntries(
    inventory.items.map((item) => [item.productId, item.countedQuantity]),
  ) as Record<string, number | null>
}

export function InventoryCountForm({
  inventory,
  onChanged,
}: TInventoryCountFormProps) {
  const { message } = App.useApp()
  const [counted, setCounted] = useState(() => toCountedMap(inventory))
  const [isDirty, setIsDirty] = useState(false)
  const [isSaving, setIsSaving] = useState(false)
  const [isCompleting, setIsCompleting] = useState(false)
  const [search, setSearch] = useState('')
  const [rowsFilter, setRowsFilter] = useState<TRowsFilter>('all')

  const isBusy = isSaving || isCompleting

  const countedOf = (item: TInventoryItem) => counted[item.productId] ?? null
  const diffOf = (item: TInventoryItem) => {
    const value = countedOf(item)
    return value === null ? null : value - item.expectedQuantity
  }

  const stats = useMemo(() => {
    let countedCount = 0
    let shortage = 0
    let surplus = 0
    let diffCount = 0

    for (const item of inventory.items) {
      const value = counted[item.productId] ?? null
      if (value === null) continue
      countedCount += 1
      const diff = value - item.expectedQuantity
      if (diff !== 0) diffCount += 1
      if (diff < 0) shortage += -diff
      if (diff > 0) surplus += diff
    }

    return { countedCount, shortage, surplus, diffCount }
  }, [counted, inventory.items])

  const total = inventory.items.length
  const notCountedCount = total - stats.countedCount
  const belowReserve = inventory.items.filter((item) => {
    const value = countedOf(item)
    return value !== null && value < item.reserved
  })

  const visibleItems = inventory.items.filter((item) => {
    const query = search.trim().toLowerCase()
    if (
      query &&
      !item.productName.toLowerCase().includes(query) &&
      !item.sku.toLowerCase().includes(query)
    ) {
      return false
    }
    if (rowsFilter === 'notCounted') return countedOf(item) === null
    if (rowsFilter === 'diff') {
      const diff = diffOf(item)
      return diff !== null && diff !== 0
    }
    return true
  })

  const changeCounted = (productId: string, value: number | null) => {
    setCounted((prev) => ({ ...prev, [productId]: value }))
    setIsDirty(true)
  }

  const fillNotCountedByExpected = () => {
    setCounted((prev) => {
      const next = { ...prev }
      for (const item of inventory.items) {
        if (next[item.productId] === null || next[item.productId] === undefined)
          next[item.productId] = item.expectedQuantity
      }
      return next
    })
    setIsDirty(true)
  }

  const save = async () => {
    const updated = await saveInventoryCount(inventory.id, {
      items: inventory.items.map((item) => ({
        productId: item.productId,
        countedQuantity: countedOf(item),
      })),
    })
    setIsDirty(false)
    return updated
  }

  const handleSave = async () => {
    setIsSaving(true)

    try {
      const updated = await save()
      onChanged(updated)
      message.success('Пересчёт сохранён')
    } catch (error) {
      message.error(getApiErrorMessage(error))
    } finally {
      setIsSaving(false)
    }
  }

  const handleComplete = async () => {
    setIsCompleting(true)

    try {
      if (isDirty) await save()
      const updated = await completeInventory(inventory.id)
      onChanged(updated)
      message.success(
        stats.shortage > 0
          ? `Инвентаризация №${updated.number} завершена, заявки на списание недостачи созданы`
          : `Инвентаризация №${updated.number} завершена`,
      )
    } catch (error) {
      message.error(getApiErrorMessage(error))
    } finally {
      setIsCompleting(false)
    }
  }

  const columns: TableColumnsType<TInventoryItem> = [
    {
      title: 'Артикул',
      dataIndex: 'sku',
      width: 110,
      render: (sku: string) => sku || '—',
    },
    {
      title: 'Товар',
      dataIndex: 'productName',
      render: (name: string) => name || '—',
    },
    {
      title: 'По учёту',
      dataIndex: 'expectedQuantity',
      align: 'right',
      width: 100,
      render: (quantity: number) => `${quantity} шт.`,
    },
    {
      title: 'В резерве',
      dataIndex: 'reserved',
      align: 'right',
      width: 100,
      render: (reserved: number) => (reserved > 0 ? `${reserved} шт.` : '—'),
    },
    {
      title: 'Факт',
      key: 'counted',
      width: 140,
      render: (_, item) => {
        const value = countedOf(item)
        return (
          <InputNumber
            min={0}
            precision={0}
            suffix="шт."
            placeholder="—"
            value={value}
            status={
              value !== null && value < item.reserved ? 'warning' : undefined
            }
            disabled={isBusy}
            onChange={(next) => changeCounted(item.productId, next)}
            className={styles['inventory-count__input']}
          />
        )
      },
    },
    {
      title: 'Расхождение',
      key: 'diff',
      align: 'right',
      width: 130,
      render: (_, item) => {
        const diff = diffOf(item)
        if (diff === null) {
          return <Typography.Text type="secondary">не посчитан</Typography.Text>
        }
        if (diff === 0)
          return <Typography.Text type="secondary">—</Typography.Text>
        return (
          <Typography.Text type={diff < 0 ? 'danger' : 'warning'}>
            {diff > 0 ? `+${diff}` : diff} шт.
          </Typography.Text>
        )
      },
    },
  ]

  return (
    <>
      <Flex
        wrap
        gap="middle"
        align="center"
        className={styles['inventory-count__toolbar']}
      >
        <Input.Search
          allowClear
          placeholder="Товар или артикул"
          onChange={(event) => setSearch(event.target.value)}
          className={styles['inventory-count__search']}
        />
        <Segmented<TRowsFilter>
          value={rowsFilter}
          options={ROWS_FILTER_OPTIONS}
          onChange={setRowsFilter}
        />
        <Button
          onClick={fillNotCountedByExpected}
          disabled={isBusy || notCountedCount === 0}
        >
          Непосчитанные = по учёту
        </Button>
      </Flex>

      <Table<TInventoryItem>
        rowKey="productId"
        columns={columns}
        dataSource={visibleItems}
        scroll={{ x: 800 }}
        locale={{ emptyText: 'Нет товаров по фильтру' }}
        pagination={{ pageSize: 50, hideOnSinglePage: true }}
      />

      <Flex
        justify="space-between"
        align="center"
        wrap
        gap="middle"
        className={styles['inventory-count__footer']}
      >
        <Flex vertical gap={4}>
          <Typography.Text strong>
            Посчитано {stats.countedCount} из {total}
            {stats.diffCount > 0 &&
              ` · расхождений: ${stats.diffCount} (недостача ${stats.shortage} шт., излишек ${stats.surplus} шт.)`}
          </Typography.Text>
          {belowReserve.length > 0 && (
            <Typography.Text type="warning">
              У {belowReserve.length} поз. факт меньше резерва под заказы.
              Завершить можно, но одобрить списание недостачи не получится, пока
              не разберётесь с заказами.
            </Typography.Text>
          )}
        </Flex>

        <Flex gap="small">
          <Button onClick={handleSave} loading={isSaving} disabled={isBusy}>
            Сохранить пересчёт
          </Button>
          <Popconfirm
            title="Завершить инвентаризацию?"
            description={
              <div className={styles['inventory-count__confirm']}>
                {getCompleteDescription(stats.shortage, stats.surplus)}
              </div>
            }
            okText="Завершить"
            cancelText="Назад"
            onConfirm={handleComplete}
            disabled={notCountedCount > 0 || isBusy}
          >
            <Button
              type="primary"
              loading={isCompleting}
              disabled={notCountedCount > 0 || isBusy}
            >
              Завершить инвентаризацию
            </Button>
          </Popconfirm>
        </Flex>
      </Flex>

      {notCountedCount > 0 && (
        <Typography.Text
          type="secondary"
          className={styles['inventory-count__hint']}
        >
          Чтобы завершить, укажите факт по всем товарам (осталось{' '}
          {notCountedCount}). Пересчёт можно сохранять по ходу и вернуться к
          нему позже.
        </Typography.Text>
      )}
    </>
  )
}
