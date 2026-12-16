import {
  ADMIN_ROLES,
  MANAGEMENT_ROLES,
  STAFF_ROLES,
  type TUserRole,
  USER_ROLE,
  WAREHOUSE_ROLES,
} from './roles'
import { APP_ROUTES } from './routes'

/**
 * Кто куда может зайти. Используется роутером (RequireRole)
 * и боковым меню, чтобы правила были в одном месте.
 * Бэкенд должен проверять те же правила у себя (см. контракт 16.2–16.3).
 */
export const ROUTE_ACCESS = {
  products: STAFF_ROLES,
  productDetail: STAFF_ROLES,
  productCreate: MANAGEMENT_ROLES,
  productEdit: MANAGEMENT_ROLES,
  categories: MANAGEMENT_ROLES,
  orders: STAFF_ROLES,
  orderDetail: STAFF_ROLES,
  orderCreate: MANAGEMENT_ROLES,
  customers: MANAGEMENT_ROLES,
  customerDetail: MANAGEMENT_ROLES,
  warehouse: STAFF_ROLES,
  supplies: STAFF_ROLES,
  supplyDetail: STAFF_ROLES,
  supplyCreate: WAREHOUSE_ROLES,
  suppliers: ADMIN_ROLES,
  writeOffs: WAREHOUSE_ROLES,
  writeOffDetail: WAREHOUSE_ROLES,
  inventories: WAREHOUSE_ROLES,
  inventoryDetail: WAREHOUSE_ROLES,
  analytics: ADMIN_ROLES,
  employees: ADMIN_ROLES,
} as const satisfies Record<string, readonly TUserRole[]>

/** Действия внутри страниц, которые доступны не всем, кто видит страницу */
export const ACTION_ACCESS = {
  /** Отменить заказ */
  orderCancel: MANAGEMENT_ROLES,
  /** Принять поставку на склад */
  supplyReceive: WAREHOUSE_ROLES,
  /** Отменить поставку */
  supplyCancel: WAREHOUSE_ROLES,
  /** Одобрить или отклонить заявку на списание */
  writeOffReview: ADMIN_ROLES,
} as const satisfies Record<string, readonly TUserRole[]>

const HOME_BY_ROLE: Record<TUserRole, string> = {
  [USER_ROLE.admin]: APP_ROUTES.products,
  [USER_ROLE.manager]: APP_ROUTES.orders,
  [USER_ROLE.storekeeper]: APP_ROUTES.warehouse,
}

export function getHomePath(role: TUserRole | undefined): string {
  return role ? HOME_BY_ROLE[role] : APP_ROUTES.login
}
