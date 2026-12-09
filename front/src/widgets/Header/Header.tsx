import { Button, Flex, Tag, Typography } from 'antd'
import { useState } from 'react'
import { NavLink, useNavigate } from 'react-router-dom'

import { logout, useSession } from '@/entities/session'
import { USER_ROLE_LABELS } from '@/shared/config/roles'
import { APP_ROUTES } from '@/shared/config/routes'

import styles from './header.module.css'

export function Header() {
  const { user } = useSession()
  const navigate = useNavigate()
  const [isLoggingOut, setIsLoggingOut] = useState(false)

  const handleLogout = async () => {
    setIsLoggingOut(true)
    await logout()
    setIsLoggingOut(false)
    navigate(APP_ROUTES.login, { replace: true })
  }

  return (
    <Flex
      justify="space-between"
      align="center"
      className={styles['header__inner']}
    >
      <NavLink to={APP_ROUTES.home} className={styles['header__home']}>
        MyGoods
      </NavLink>

      {user && (
        <Flex align="center" gap="small" className={styles['header__user']}>
          <Typography.Text strong>{user.fullName}</Typography.Text>
          <Tag>{USER_ROLE_LABELS[user.role]}</Tag>
          <Button type="text" loading={isLoggingOut} onClick={handleLogout}>
            Выйти
          </Button>
        </Flex>
      )}
    </Flex>
  )
}
