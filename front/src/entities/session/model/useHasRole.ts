import { hasAnyRole, type TUserRole } from '@/shared/config/roles'

import { useSession } from './sessionStore'

/** Показывать ли кнопку или блок текущему пользователю */
export function useHasRole(allowedRoles: readonly TUserRole[]): boolean {
  return hasAnyRole(useSession().user?.role, allowedRoles)
}
