import { App as AntdApp, ConfigProvider } from 'antd'
import ruRU from 'antd/locale/ru_RU'
import { RouterProvider } from 'react-router-dom'

import { setupApiInterceptors } from '@/app/api'
import { router } from '@/app/router'
import { initSession } from '@/entities/session'

setupApiInterceptors()
initSession()

export function AppProviders() {
  return (
    <ConfigProvider
      locale={ruRU}
      theme={{ token: { colorBgLayout: '#ffffff' } }}
    >
      <AntdApp>
        <RouterProvider router={router} />
      </AntdApp>
    </ConfigProvider>
  )
}
