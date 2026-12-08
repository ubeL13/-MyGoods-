/**
 * Роли сотрудников. Значения совпадают с тем, что отдаёт бэкенд
 * в поле user.role (enum UserRole в .NET, сериализуется строкой).
 * В коде используйте USER_ROLE, а не строковые литералы.
 */
export const USER_ROLE = {
  admin: 'Admin',
  manager: 'Manager',
  storekeeper: 'Storekeeper',
} as const

export type TUserRole = (typeof USER_ROLE)[keyof typeof USER_ROLE]

export const USER_ROLE_LABELS: Record<TUserRole, string> = {
  Admin: 'Администратор',
  Manager: 'Менеджер',
  Storekeeper: 'Кладовщик',
}

export function isUserRole(value: string): value is TUserRole {
  return Object.values<string>(USER_ROLE).includes(value)
}

/** Все сотрудники */
export const STAFF_ROLES = [
  USER_ROLE.admin,
  USER_ROLE.manager,
  USER_ROLE.storekeeper,
] as const satisfies readonly TUserRole[]

/** Каталог, оформление заказов и поставок, покупатели: администратор и менеджер */
export const MANAGEMENT_ROLES = [
  USER_ROLE.admin,
  USER_ROLE.manager,
] as const satisfies readonly TUserRole[]

/** Работа склада (списания, инвентаризация): администратор и кладовщик */
export const WAREHOUSE_ROLES = [
  USER_ROLE.admin,
  USER_ROLE.storekeeper,
] as const satisfies readonly TUserRole[]

/** Только администратор: поставщики, сотрудники, аналитика */
export const ADMIN_ROLES = [
  USER_ROLE.admin,
] as const satisfies readonly TUserRole[]

export function hasAnyRole(
  role: TUserRole | undefined,
  allowedRoles: readonly TUserRole[],
): boolean {
  return role !== undefined && allowedRoles.includes(role)
}
