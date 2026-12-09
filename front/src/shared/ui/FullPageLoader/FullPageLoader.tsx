import { Flex, Spin } from 'antd'

export function FullPageLoader() {
  return (
    <Flex
      align="center"
      justify="center"
      style={{ minHeight: '60vh' }}
      role="status"
      aria-label="Проверяем вход"
    >
      <Spin size="large" />
    </Flex>
  )
}
