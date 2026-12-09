import type { TableColumnsType } from 'antd'
import { Alert, Button, Flex, Table, Tabs, Typography } from 'antd'
import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'

import {
  INVENTORY_STATUS_VIEW,
  INVENTORY_STATUSES,
  InventoryStatusTag,
  type TInventoryListItem,
  type TInventoryStatus,
} from '@/entities/inventory'
import { StartInventoryModal } from '@/features/inventory-start'
import { APP_ROUTES } from '@/shared/config/routes'
import { formatDateTime } from '@/shared/lib'

import { useInventoriesPage } from '../model/useInventoriesPage'

import styles from './inventoriesPage.module.css'

const PAGE_SIZE_OPTIONS = [10, 20, 50]

const ALL_STATUSES_KEY = 'all'

const STATUS_TABS = [
  { key: ALL_STATUSES_KEY, label: 'Все' },
  ...INVENTORY_STATUSES.map((status) => ({
    key: status,
    label: INVENTORY_STATUS_VIEW[status].pluralLabel,
  })),
]

const columns: TableColumnsType<TInventoryListItem> = [
  {
    title: '№',
    dataIndex: 'number',
    width: 80,
    render: (number: number, inventory) => (
      <Link to={APP_ROUTES.inventoryDetail(inventory.id)}>{number}</Link>
    ),
  },
  {
    title: 'Начата',
    dataIndex: 'createdAt',
    width: 200,
    render: (createdAt: string) => formatDateTime(createdAt),
  },
  {
    title: 'Завершена',
    dataIndex: 'completedAt',
    width: 200,
    render: (completedAt: string | null, inventory) =>
      completedAt && inventory.status === 'Completed'
        ? formatDateTime(completedAt)
        : '—',
  },
  {
    title: 'Кто проводит',
    dataIndex: 'createdBy',
  },
  {
    title: 'Посчитано',
    key: 'progress',
    align: 'right',
    width: 120,
    render: (_, inventory) =>
      `${inventory.countedCount} из ${inventory.itemsCount}`,
  },
  {
    title: 'Расхождений',
    dataIndex: 'discrepancyCount',
    align: 'right',
    width: 130,
    render: (count: number) =>
      count > 0 ? (
        <Typography.Text type="warning">{count}</Typography.Text>
      ) : (
        '—'
      ),
  },
  {
    title: 'Статус',
    dataIndex: 'status',
    width: 130,
    render: (status: TInventoryStatus) => (
      <InventoryStatusTag status={status} />
    ),
  },
]

export function InventoriesPage() {
  const navigate = useNavigate()
  const [isStartOpen, setIsStartOpen] = useState(false)
  const {
    inventories,
    totalCount,
    page,
    pageSize,
    filters,
    isLoading,
    error,
    changePage,
    changeFilters,
  } = useInventoriesPage()

  const active = inventories.find((item) => item.status === 'InProgress')

  return (
    <section>
      <Flex
        justify="space-between"
        align="center"
        wrap
        gap="middle"
        className={styles['inventories-page__header']}
      >
        <Typography.Title
          level={2}
          className={styles['inventories-page__title']}
        >
          Инвентаризация
        </Typography.Title>
        <Button
          type="primary"
          disabled={Boolean(active)}
          onClick={() => setIsStartOpen(true)}
        >
          Начать инвентаризацию
        </Button>
      </Flex>

      {active && (
        <Alert
          type="info"
          showIcon
          message={`Идёт инвентаризация №${active.number}: посчитано ${active.countedCount} из ${active.itemsCount}. Новую можно начать после её завершения.`}
          action={
            <Button
              size="small"
              type="primary"
              onClick={() => navigate(APP_ROUTES.inventoryDetail(active.id))}
            >
              Продолжить
            </Button>
          }
          className={styles['inventories-page__alert']}
        />
      )}

      <Tabs
        activeKey={filters.status ?? ALL_STATUSES_KEY}
        items={STATUS_TABS}
        onChange={(key) =>
          changeFilters({
            status:
              key === ALL_STATUSES_KEY ? undefined : (key as TInventoryStatus),
          })
        }
      />

      {error && (
        <Alert
          type="error"
          message={error}
          showIcon
          className={styles['inventories-page__alert']}
        />
      )}

      <Table<TInventoryListItem>
        rowKey="id"
        columns={columns}
        dataSource={inventories}
        loading={isLoading}
        scroll={{ x: 900 }}
        locale={{ emptyText: 'Инвентаризаций пока не было' }}
        pagination={{
          current: page,
          pageSize,
          total: totalCount,
          showSizeChanger: true,
          pageSizeOptions: PAGE_SIZE_OPTIONS,
          showTotal: (total) => `Всего инвентаризаций: ${total}`,
          onChange: changePage,
        }}
      />

      {isStartOpen && (
        <StartInventoryModal
          onCancel={() => setIsStartOpen(false)}
          onStarted={(inventory) => {
            setIsStartOpen(false)
            navigate(APP_ROUTES.inventoryDetail(inventory.id))
          }}
        />
      )}
    </section>
  )
}
