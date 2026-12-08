import { Button, Result } from 'antd'
import type { ReactNode } from 'react'
import { useNavigate } from 'react-router-dom'

import { useSession } from '@/entities/session'
import { hasAnyRole, type TUserRole } from '@/shared/config/roles'
import { APP_ROUTES } from '@/shared/config/routes'

type TRequireRoleProps = {
  allowedRoles: readonly TUserRole[]
  children: ReactNode
}

/**
 * Скрывает страницу от ролей без доступа. Это удобство для пользователя,
 * а не защита: настоящую проверку делает бэкенд (403 на запросы).
 */
export function RequireRole({ allowedRoles, children }: TRequireRoleProps) {
  const { user } = useSession()
  const navigate = useNavigate()

  if (!hasAnyRole(user?.role, allowedRoles)) {
    return (
      <Result
        status="403"
        title="Нет доступа"
        subTitle="Этот раздел недоступен для вашей роли. Если доступ нужен, обратитесь к администратору."
        extra={
          <Button type="primary" onClick={() => navigate(APP_ROUTES.home)}>
            На главную
          </Button>
        }
      />
    )
  }

  return <>{children}</>
}
