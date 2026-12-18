import type { TableColumnsType } from 'antd'
import {
  Alert,
  Button,
  Card,
  Descriptions,
  Flex,
  Result,
  Segmented,
  Skeleton,
  Table,
  Typography,
} from 'antd'
import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'

import {
  InventoryStatusTag,
  type TInventory,
  type TInventoryItem,
  useInventoryDetail,
} from '@/entities/inventory'
import { CancelInventoryButton } from '@/features/inventory-cancel'
import { InventoryCountForm } from '@/features/inventory-count'
import { APP_ROUTES } from '@/shared/config/routes'
import { formatDateTime } from '@/shared/lib'

import styles from './inventoryDetailPage.module.css'

type TResultFilter = 'all' | 'diff'

function diffOf(item: TInventoryItem) {
  return item.countedQuantity === null
    ? null
    : item.countedQuantity - item.expectedQuantity
}

function getSummary(inventory: TInventory) {
  let shortage = 0
  let surplus = 0
  let diffCount = 0

  for (const item of inventory.items) {
    const diff = diffOf(item)
    if (!diff) continue
    diffCount += 1
    if (diff < 0) shortage += -diff
    else surplus += diff
  }

  return { shortage, surplus, diffCount }
}

function formatSummary({
  shortage,
  surplus,
  diffCount,
}: ReturnType<typeof getSummary>) {
  if (diffCount === 0) return 'Расхождений нет'

  const parts = [
    shortage > 0 && `недостача ${shortage} шт.`,
    surplus > 0 && `излишек ${surplus} шт.`,
  ].filter(Boolean)

  const results = [
    shortage > 0 && 'На недостачу созданы заявки на списание.',
    surplus > 0 && 'Излишек добавлен к остаткам.',
  ].filter(Boolean)

  return `Товаров с расхождением: ${diffCount} (${parts.join(', ')}). ${results.join(' ')}`
}

const resultColumns: TableColumnsType<TInventoryItem> = [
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
    title: 'Факт',
    dataIndex: 'countedQuantity',
    align: 'right',
    width: 100,
    render: (counted: number | null) =>
      counted === null ? '—' : `${counted} шт.`,
  },
  {
    title: 'Расхождение',
    key: 'diff',
    align: 'right',
    width: 130,
    render: (_, item) => {
      const diff = diffOf(item)
      if (!diff) return '—'
      return (
        <Typography.Text type={diff < 0 ? 'danger' : 'warning'}>
          {diff > 0 ? `+${diff}` : diff} шт.
        </Typography.Text>
      )
    },
  },
]

export function InventoryDetailPage() {
  const { inventoryId = '' } = useParams<{ inventoryId: string }>()
  const navigate = useNavigate()
  const [resultFilter, setResultFilter] = useState<TResultFilter>('diff')
  const { inventory, isLoading, error, isNotFound, replaceInventory } =
    useInventoryDetail(inventoryId)

  if (isNotFound) {
    return (
      <Result
        status="404"
        title="Инвентаризация не найдена"
        subTitle="Возможно, ссылка устарела."
        extra={
          <Button
            type="primary"
            onClick={() => navigate(APP_ROUTES.inventories)}
          >
            К инвентаризациям
          </Button>
        }
      />
    )
  }

  const summary = inventory && getSummary(inventory)
  const resultItems =
    inventory && resultFilter === 'diff'
      ? inventory.items.filter((item) => Boolean(diffOf(item)))
      : inventory?.items

  return (
    <section>
      <Link
        to={APP_ROUTES.inventories}
        className={styles['inventory-detail__back']}
      >
        ← К инвентаризациям
      </Link>

      {isLoading && <Skeleton active paragraph={{ rows: 8 }} />}

      {error && <Alert type="error" message={error} showIcon />}

      {inventory && summary && (
        <>
          <Flex
            align="center"
            gap="small"
            wrap
            className={styles['inventory-detail__header']}
          >
            <Typography.Title
              level={2}
              className={styles['inventory-detail__title']}
            >
              Инвентаризация №{inventory.number}
            </Typography.Title>
            <InventoryStatusTag status={inventory.status} />
            {inventory.status === 'InProgress' && (
              <CancelInventoryButton
                inventory={inventory}
                onCancelled={replaceInventory}
              />
            )}
          </Flex>

          <Card
            title="Инвентаризация"
            className={styles['inventory-detail__card']}
          >
            <Descriptions
              column={1}
              bordered
              size="small"
              items={[
                {
                  key: 'createdBy',
                  label: 'Кто проводит',
                  children: inventory.createdBy,
                },
                {
                  key: 'created',
                  label: 'Начата',
                  children: formatDateTime(inventory.createdAt),
                },
                {
                  key: 'completed',
                  label:
                    inventory.status === 'Cancelled' ? 'Отменена' : 'Завершена',
                  children: inventory.completedAt
                    ? formatDateTime(inventory.completedAt)
                    : '—',
                },
                {
                  key: 'items',
                  label: 'Товаров',
                  children: inventory.items.length,
                },
                ...(inventory.status === 'Completed'
                  ? [
                      {
                        key: 'result',
                        label: 'Итог',
                        children: formatSummary(summary),
                      },
                    ]
                  : []),
                {
                  key: 'comment',
                  label: 'Комментарий',
                  children: inventory.comment || '—',
                },
              ]}
            />
          </Card>

          {inventory.status === 'InProgress' ? (
            <Card
              title="Пересчёт: укажите фактическое количество"
              className={styles['inventory-detail__card']}
            >
              <InventoryCountForm
                inventory={inventory}
                onChanged={replaceInventory}
              />
            </Card>
          ) : (
            <Card
              title="Результаты пересчёта"
              extra={
                <Segmented<TResultFilter>
                  value={resultFilter}
                  options={[
                    { value: 'diff', label: 'С расхождением' },
                    { value: 'all', label: 'Все товары' },
                  ]}
                  onChange={setResultFilter}
                />
              }
              className={styles['inventory-detail__card']}
            >
              <Table<TInventoryItem>
                rowKey="productId"
                columns={resultColumns}
                dataSource={resultItems}
                scroll={{ x: 650 }}
                locale={{
                  emptyText:
                    resultFilter === 'diff' ? 'Расхождений нет' : 'Нет товаров',
                }}
                pagination={{ pageSize: 50, hideOnSinglePage: true }}
              />
            </Card>
          )}
        </>
      )}
    </section>
  )
}
