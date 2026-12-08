import { Navigate, Outlet, useLocation } from 'react-router-dom'

import { useSession } from '@/entities/session'
import { APP_ROUTES } from '@/shared/config/routes'
import { FullPageLoader } from '@/shared/ui/FullPageLoader'

/** Пускает дальше только вошедших. Остальных — на вход с адресом возврата. */
export function RequireAuth() {
  const { status } = useSession()
  const location = useLocation()

  if (status === 'loading') return <FullPageLoader />

  if (status === 'anonymous') {
    const returnUrl = `${location.pathname}${location.search}`
    const search = new URLSearchParams({ returnUrl }).toString()

    return <Navigate to={`${APP_ROUTES.login}?${search}`} replace />
  }

  return <Outlet />
}
