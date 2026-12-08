import { Alert, Button, Card, Form, Input, Typography } from 'antd'
import { useState } from 'react'
import { Navigate, useNavigate, useSearchParams } from 'react-router-dom'

import { login, type TLoginValues, useSession } from '@/entities/session'
import { getHomePath } from '@/shared/config/access'
import { APP_ROUTES } from '@/shared/config/routes'
import { getApiErrorMessage, getSafeReturnUrl } from '@/shared/lib'
import { FullPageLoader } from '@/shared/ui/FullPageLoader'

import styles from './loginPage.module.css'

function getReturnUrl(searchParams: URLSearchParams): string | undefined {
  const returnUrl = getSafeReturnUrl(searchParams.get('returnUrl'))

  return returnUrl?.startsWith(APP_ROUTES.login) ? undefined : returnUrl
}

export function LoginPage() {
  const { status, user } = useSession()
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const [form] = Form.useForm<TLoginValues>()
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [error, setError] = useState<string>()

  if (status === 'loading') return <FullPageLoader />

  // Уже вошли (например, открыли /login во второй вкладке)
  if (status === 'authenticated' && !isSubmitting) {
    return (
      <Navigate
        to={getReturnUrl(searchParams) ?? getHomePath(user?.role)}
        replace
      />
    )
  }

  const handleSubmit = async (values: TLoginValues) => {
    setIsSubmitting(true)
    setError(undefined)

    try {
      const signedInUser = await login(values)
      navigate(getReturnUrl(searchParams) ?? getHomePath(signedInUser.role), {
        replace: true,
      })
    } catch (loginError) {
      setError(getApiErrorMessage(loginError))
      // Пароль после ошибки стираем, почту оставляем
      form.setFieldValue('password', '')
      setIsSubmitting(false)
    }
  }

  return (
    <section className={styles['login-page']}>
      <Card className={styles['login-page__card']}>
        <Typography.Title level={3} className={styles['login-page__title']}>
          Вход в MyGoods
        </Typography.Title>

        {error && (
          <Alert
            type="error"
            title={error}
            showIcon
            role="alert"
            className={styles['login-page__error']}
          />
        )}

        <Form<TLoginValues>
          form={form}
          layout="vertical"
          requiredMark={false}
          disabled={isSubmitting}
          onFinish={handleSubmit}
        >
          <Form.Item
            label="Почта"
            name="email"
            rules={[
              { required: true, message: 'Укажите почту' },
              { type: 'email', message: 'Неверный формат почты' },
            ]}
          >
            <Input
              type="email"
              autoComplete="username"
              autoFocus
              maxLength={254}
            />
          </Form.Item>

          <Form.Item
            label="Пароль"
            name="password"
            rules={[{ required: true, message: 'Укажите пароль' }]}
          >
            <Input.Password autoComplete="current-password" maxLength={128} />
          </Form.Item>

          <Button type="primary" htmlType="submit" block loading={isSubmitting}>
            Войти
          </Button>
        </Form>
      </Card>
    </section>
  )
}
