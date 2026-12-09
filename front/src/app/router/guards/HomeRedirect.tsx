import { Navigate } from 'react-router-dom'

import { useSession } from '@/entities/session'
import { getHomePath } from '@/shared/config/access'
import { FullPageLoader } from '@/shared/ui/FullPageLoader'

/** Главная: каждой роли — свой стартовый раздел */
export function HomeRedirect() {
  const { status, user } = useSession()

  if (status === 'loading') return <FullPageLoader />

  return <Navigate to={getHomePath(user?.role)} replace />
}
