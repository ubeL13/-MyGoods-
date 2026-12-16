import { ROUTE_ACCESS } from '@/shared/config/access'
import type { TUserRole } from '@/shared/config/roles'
import { APP_ROUTES } from '@/shared/config/routes'

export type TAdminMenuGroup = {
  key: string
  label: string
  items: TAdminMenuItem[]
}

export type TAdminMenuItem = {
  key: string
  label: string
  path: string
  /** Кому показывать пункт. Те же правила, что у страницы в роутере. */
  allowedRoles: readonly TUserRole[]
}

/**
 * Пункты бокового меню. Новый раздел добавляется сюда после того,
 * как для него появился маршрут в APP_ROUTES и страница в роутере.
 * Группы повторяют модули продукта: каталог и заказы, склад, администрирование.
 */
export const ADMIN_MENU_GROUPS: TAdminMenuGroup[] = [
  {
    key: 'catalog',
    label: 'Каталог и заказы',
    items: [
      {
        key: 'products',
        label: 'Товары',
        path: APP_ROUTES.products,
        allowedRoles: ROUTE_ACCESS.products,
      },
      {
        key: 'categories',
        label: 'Категории',
        path: APP_ROUTES.categories,
        allowedRoles: ROUTE_ACCESS.categories,
      },
      {
        key: 'orders',
        label: 'Заказы',
        path: APP_ROUTES.orders,
        allowedRoles: ROUTE_ACCESS.orders,
      },
      {
        key: 'customers',
        label: 'Покупатели',
        path: APP_ROUTES.customers,
        allowedRoles: ROUTE_ACCESS.customers,
      },
    ],
  },
  {
    key: 'warehouse',
    label: 'Склад',
    items: [
      {
        key: 'warehouse',
        label: 'Остатки',
        path: APP_ROUTES.warehouse,
        allowedRoles: ROUTE_ACCESS.warehouse,
      },
      {
        key: 'supplies',
        label: 'Поставки',
        path: APP_ROUTES.supplies,
        allowedRoles: ROUTE_ACCESS.supplies,
      },
      {
        key: 'suppliers',
        label: 'Поставщики',
        path: APP_ROUTES.suppliers,
        allowedRoles: ROUTE_ACCESS.suppliers,
      },
      {
        key: 'write-offs',
        label: 'Списания',
        path: APP_ROUTES.writeOffs,
        allowedRoles: ROUTE_ACCESS.writeOffs,
      },
      {
        key: 'inventories',
        label: 'Инвентаризация',
        path: APP_ROUTES.inventories,
        allowedRoles: ROUTE_ACCESS.inventories,
      },
      {
        key: 'analytics',
        label: 'Аналитика',
        path: APP_ROUTES.analytics,
        allowedRoles: ROUTE_ACCESS.analytics,
      },
    ],
  },
  {
    key: 'administration',
    label: 'Администрирование',
    items: [
      {
        key: 'employees',
        label: 'Сотрудники',
        path: APP_ROUTES.employees,
        allowedRoles: ROUTE_ACCESS.employees,
      },
    ],
  },
]
