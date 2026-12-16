import type { TableColumnsType } from 'antd'
import {
  Alert,
  App,
  Button,
  Flex,
  Input,
  Segmented,
  Select,
  Space,
  Table,
  Tag,
  Typography,
} from 'antd'
import { useState } from 'react'

import type { TEmployee } from '@/entities/employee'
import { logout, refreshSession, useSession } from '@/entities/session'
import { BlockEmployeeButton } from '@/features/employee-block'
import { EmployeeFormModal } from '@/features/employee-form'
import { EmployeePasswordModal } from '@/features/employee-password'
import {
  STAFF_ROLES,
  type TUserRole,
  USER_ROLE_LABELS,
} from '@/shared/config/roles'

import { useEmployeesPage } from '../model/useEmployeesPage'

import styles from './employeesPage.module.css'

const PAGE_SIZE_OPTIONS = [10, 20, 50]

const ROLE_OPTIONS = STAFF_ROLES.map((role) => ({
  value: role,
  label: USER_ROLE_LABELS[role],
}))

type TStatusFilter = 'all' | 'active' | 'blocked'

const STATUS_OPTIONS: { label: string; value: TStatusFilter }[] = [
  { label: 'Все', value: 'all' },
  { label: 'Активные', value: 'active' },
  { label: 'Заблокированные', value: 'blocked' },
]

const STATUS_TO_IS_ACTIVE: Record<TStatusFilter, boolean | undefined> = {
  all: undefined,
  active: true,
  blocked: false,
}

type TModalState =
  | { type: 'create' }
  | { type: 'edit'; employee: TEmployee }
  | { type: 'password'; employee: TEmployee }

export function EmployeesPage() {
  const { message } = App.useApp()
  const { user } = useSession()
  const {
    employees,
    totalCount,
    page,
    pageSize,
    filters,
    isLoading,
    error,
    reload,
    changePage,
    changeFilters,
  } = useEmployeesPage()
  const [status, setStatus] = useState<TStatusFilter>('all')
  const [modal, setModal] = useState<TModalState | null>(null)

  const closeModal = () => setModal(null)

  const handleSaved = (employee: TEmployee) => {
    message.success(
      modal?.type === 'edit'
        ? 'Изменения сохранены'
        : `Сотрудник «${employee.fullName}» создан`,
    )
    closeModal()
    reload()

    // Своё имя показано в шапке, оно приходит вместе с сессией
    if (employee.id === user?.id) {
      refreshSession().catch(() => {
        // Имя обновится при следующем продлении сессии
      })
    }
  }

  const handlePasswordSaved = (employee: TEmployee) => {
    message.success('Пароль изменён')
    closeModal()

    // Сервер завершил все сессии сотрудника. Если это мы сами, сразу выходим,
    // иначе выкинет посреди работы, когда истечёт access-токен
    if (employee.id === user?.id) void logout()
  }

  const columns: TableColumnsType<TEmployee> = [
    {
      title: 'Имя',
      dataIndex: 'fullName',
      render: (fullName: string, employee) => (
        <Space size="small" wrap>
          {fullName}
          {employee.id === user?.id && <Tag color="blue">Это вы</Tag>}
        </Space>
      ),
    },
    {
      title: 'Логин',
      dataIndex: 'login',
      width: 170,
    },
    {
      title: 'Роль',
      dataIndex: 'role',
      width: 150,
      render: (role: TUserRole) => USER_ROLE_LABELS[role],
    },
    {
      title: 'Статус',
      dataIndex: 'isActive',
      width: 140,
      render: (isActive: boolean) =>
        isActive ? (
          <Tag color="green">Активен</Tag>
        ) : (
          <Tag color="red">Заблокирован</Tag>
        ),
    },
    {
      title: '',
      key: 'actions',
      width: 380,
      align: 'right',
      render: (_, employee) => (
        <Space size="small">
          <Button
            size="small"
            onClick={() => setModal({ type: 'edit', employee })}
          >
            Изменить
          </Button>
          <Button
            size="small"
            onClick={() => setModal({ type: 'password', employee })}
          >
            Сменить пароль
          </Button>
          {employee.id !== user?.id && (
            <BlockEmployeeButton employee={employee} onChange={reload} />
          )}
        </Space>
      ),
    },
  ]

  return (
    <section>
      <Flex
        justify="space-between"
        align="center"
        wrap
        gap="middle"
        className={styles['employees-page__header']}
      >
        <Typography.Title level={2} className={styles['employees-page__title']}>
          Сотрудники
        </Typography.Title>
        <Button type="primary" onClick={() => setModal({ type: 'create' })}>
          Добавить сотрудника
        </Button>
      </Flex>

      <Flex
        gap="middle"
        align="center"
        wrap
        className={styles['employees-page__filters']}
      >
        <Segmented<TStatusFilter>
          value={status}
          options={STATUS_OPTIONS}
          onChange={(value) => {
            setStatus(value)
            changeFilters({ ...filters, isActive: STATUS_TO_IS_ACTIVE[value] })
          }}
        />
        <Select<TUserRole>
          allowClear
          aria-label="Роль"
          placeholder="Все роли"
          value={filters.role}
          options={ROLE_OPTIONS}
          onChange={(role?: TUserRole) => changeFilters({ ...filters, role })}
          className={styles['employees-page__role']}
        />
        <Input.Search
          allowClear
          placeholder="Имя или логин"
          maxLength={200}
          onSearch={(search) =>
            changeFilters({ ...filters, search: search.trim() || undefined })
          }
          className={styles['employees-page__search']}
        />
      </Flex>

      {error && (
        <Alert
          type="error"
          title={error}
          showIcon
          className={styles['employees-page__error']}
        />
      )}

      <Table<TEmployee>
        rowKey="id"
        columns={columns}
        dataSource={employees}
        loading={isLoading}
        scroll={{ x: 1050 }}
        locale={{ emptyText: 'Сотрудники не найдены' }}
        pagination={{
          current: page,
          pageSize,
          total: totalCount,
          showSizeChanger: true,
          pageSizeOptions: PAGE_SIZE_OPTIONS,
          showTotal: (total) => `Всего сотрудников: ${total}`,
          onChange: changePage,
        }}
      />

      {(modal?.type === 'create' || modal?.type === 'edit') && (
        <EmployeeFormModal
          employee={modal.type === 'edit' ? modal.employee : undefined}
          isSelf={modal.type === 'edit' && modal.employee.id === user?.id}
          onSaved={handleSaved}
          onCancel={closeModal}
        />
      )}

      {modal?.type === 'password' && (
        <EmployeePasswordModal
          employee={modal.employee}
          isSelf={modal.employee.id === user?.id}
          onSaved={() => handlePasswordSaved(modal.employee)}
          onCancel={closeModal}
        />
      )}
    </section>
  )
}
