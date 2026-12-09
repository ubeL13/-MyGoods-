import type { TableColumnsType } from 'antd'
import {
  Alert,
  Button,
  Card,
  Col,
  DatePicker,
  Flex,
  Row,
  Segmented,
  Skeleton,
  Statistic,
  Table,
  Typography,
} from 'antd'
import dayjs, { type Dayjs } from 'dayjs'
import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'

import type { TMovementDay } from '@/entities/analytics'
import {
  StockStatusTag,
  type TProductListItem,
  type TStockStatus,
} from '@/entities/product'
import { APP_ROUTES } from '@/shared/config/routes'

import {
  RECEIVED_SERIES,
  SHIPPED_SERIES,
  WRITTEN_OFF_SERIES,
} from '../model/movementSeries'
import { pluralize } from '../model/pluralize'
import {
  BELOW_MIN_PAGE_SIZE,
  useBelowMinProducts,
} from '../model/useBelowMinProducts'
import { useWarehouseMovements } from '../model/useWarehouseMovements'

import { MovementsChart } from './MovementsChart'

import styles from './analyticsPage.module.css'

const API_DATE_FORMAT = 'YYYY-MM-DD'
const DEFAULT_PERIOD_DAYS = 14
/** Дольше месяца столбики по дням становятся нечитаемыми */
const MAX_PERIOD_DAYS = 31

type TPeriod = [Dayjs, Dayjs]
type TMovementsView = 'chart' | 'table'

function lastDays(count: number): TPeriod {
  const today = dayjs().startOf('day')

  return [today.subtract(count - 1, 'day'), today]
}

const PERIOD_PRESETS: { label: string; value: TPeriod }[] = [
  { label: 'Последние 7 дней', value: lastDays(7) },
  { label: 'Последние 14 дней', value: lastDays(14) },
  { label: 'Последние 30 дней', value: lastDays(30) },
  {
    label: 'Этот месяц',
    value: [dayjs().startOf('month'), dayjs().startOf('day')],
  },
  {
    label: 'Прошлый месяц',
    value: [
      dayjs().subtract(1, 'month').startOf('month'),
      dayjs().subtract(1, 'month').endOf('month').startOf('day'),
    ],
  },
]

const dayFormatter = new Intl.DateTimeFormat('ru-RU', {
  day: 'numeric',
  month: 'long',
  weekday: 'short',
})

const dayColumns: TableColumnsType<TMovementDay> = [
  {
    title: 'День',
    dataIndex: 'date',
    render: (date: string) => dayFormatter.format(dayjs(date).toDate()),
  },
  {
    title: 'Поступило, шт.',
    dataIndex: 'receivedQuantity',
    align: 'right',
    render: (value: number, day) =>
      value > 0
        ? `${value} (${day.suppliesCount} ${pluralize(day.suppliesCount, ['поставка', 'поставки', 'поставок'])})`
        : '—',
  },
  {
    title: 'Отправлено, шт.',
    dataIndex: 'shippedQuantity',
    align: 'right',
    render: (value: number, day) =>
      value > 0
        ? `${value} (${day.ordersCount} ${pluralize(day.ordersCount, ['заказ', 'заказа', 'заказов'])})`
        : '—',
  },
  {
    title: 'Списано, шт.',
    dataIndex: 'writtenOffQuantity',
    align: 'right',
    render: (value: number, day) =>
      value > 0
        ? `${value} (${day.writeOffsCount} ${pluralize(day.writeOffsCount, ['заявка', 'заявки', 'заявок'])})`
        : '—',
  },
]

const belowMinColumns: TableColumnsType<TProductListItem> = [
  {
    title: 'Артикул',
    dataIndex: 'sku',
    width: 120,
  },
  {
    title: 'Товар',
    dataIndex: 'name',
    render: (name: string, product) => (
      <Link to={APP_ROUTES.productDetail(product.id)}>{name}</Link>
    ),
  },
  {
    title: 'Доступно',
    dataIndex: 'available',
    align: 'right',
    width: 110,
    render: (available: number) => (
      <Typography.Text strong>{available}</Typography.Text>
    ),
  },
  {
    title: 'Минимум',
    dataIndex: 'min',
    align: 'right',
    width: 110,
  },
  {
    title: 'Не хватает',
    key: 'shortage',
    align: 'right',
    width: 120,
    render: (_, product) => Math.max(product.min - product.available, 0),
  },
  {
    title: 'Статус',
    dataIndex: 'stockStatus',
    width: 160,
    render: (status: TStockStatus) => <StockStatusTag status={status} />,
  },
]

export function AnalyticsPage() {
  const [period, setPeriod] = useState<TPeriod>(lastDays(DEFAULT_PERIOD_DAYS))
  const [view, setView] = useState<TMovementsView>('chart')
  const navigate = useNavigate()

  const { movements, isLoading, error } = useWarehouseMovements({
    dateFrom: period[0].format(API_DATE_FORMAT),
    dateTo: period[1].format(API_DATE_FORMAT),
  })
  const belowMin = useBelowMinProducts()

  const totals = movements?.totals
  const tiles = [
    {
      series: RECEIVED_SERIES,
      title: 'Поступило',
      value: totals?.receivedQuantity,
      hint: totals
        ? `${totals.suppliesCount} ${pluralize(totals.suppliesCount, ['поставка', 'поставки', 'поставок'])}`
        : '',
    },
    {
      series: SHIPPED_SERIES,
      title: 'Отправлено',
      value: totals?.shippedQuantity,
      hint: totals
        ? `${totals.ordersCount} ${pluralize(totals.ordersCount, ['заказ', 'заказа', 'заказов'])}`
        : '',
    },
    {
      series: WRITTEN_OFF_SERIES,
      title: 'Списано',
      value: totals?.writtenOffQuantity,
      hint: totals
        ? `${totals.writeOffsCount} ${pluralize(totals.writeOffsCount, ['заявка', 'заявки', 'заявок'])}`
        : '',
    },
  ]

  const hasMovements = movements?.days.some(
    (day) =>
      day.receivedQuantity > 0 ||
      day.shippedQuantity > 0 ||
      day.writtenOffQuantity > 0,
  )

  return (
    <section className={styles['analytics-page']}>
      <Typography.Title level={2} className={styles['analytics-page__title']}>
        Аналитика склада
      </Typography.Title>

      <Flex
        gap="middle"
        align="center"
        wrap
        className={styles['analytics-page__toolbar']}
      >
        <span>Период:</span>
        <DatePicker.RangePicker
          value={period}
          format="DD.MM.YYYY"
          allowClear={false}
          presets={PERIOD_PRESETS}
          disabledDate={(current, { from }) =>
            current.isAfter(dayjs(), 'day') ||
            (from !== undefined &&
              Math.abs(current.diff(from, 'day')) >= MAX_PERIOD_DAYS)
          }
          onChange={(dates) => {
            if (dates?.[0] && dates[1]) setPeriod([dates[0], dates[1]])
          }}
        />
        <Typography.Text type="secondary">
          не больше {MAX_PERIOD_DAYS} дня
        </Typography.Text>
      </Flex>

      {error && (
        <Alert
          type="error"
          message={error}
          showIcon
          className={styles['analytics-page__error']}
        />
      )}

      <Row gutter={[16, 16]} className={styles['analytics-page__tiles']}>
        {tiles.map((tile) => (
          <Col key={tile.series.key} xs={24} sm={12} lg={6}>
            <Card size="small" loading={!movements}>
              <Statistic
                title={
                  <>
                    <span
                      className={styles['analytics-page__swatch']}
                      style={{ background: tile.series.colorVar }}
                    />
                    {tile.title}
                  </>
                }
                value={tile.value}
                suffix="шт."
              />
              <div className={styles['analytics-page__tile-hint']}>
                {tile.hint}
              </div>
            </Card>
          </Col>
        ))}
        <Col xs={24} sm={12} lg={6}>
          <Card size="small" loading={belowMin.totalCount === undefined}>
            <Statistic
              title="Ниже минимума сейчас"
              value={belowMin.totalCount}
              suffix={pluralize(belowMin.totalCount ?? 0, [
                'товар',
                'товара',
                'товаров',
              ])}
            />
            <div className={styles['analytics-page__tile-hint']}>
              не зависит от периода
            </div>
          </Card>
        </Col>
      </Row>

      <Card
        title="Движение товаров по дням"
        className={styles['analytics-page__section']}
        extra={
          <Segmented<TMovementsView>
            value={view}
            onChange={setView}
            options={[
              { label: 'График', value: 'chart' },
              { label: 'Таблица', value: 'table' },
            ]}
          />
        }
      >
        {!movements && <Skeleton active paragraph={{ rows: 6 }} />}

        {movements && view === 'chart' && (
          <Skeleton loading={isLoading} active paragraph={{ rows: 6 }}>
            {hasMovements ? (
              <MovementsChart days={movements.days} />
            ) : (
              <Typography.Paragraph type="secondary">
                За выбранный период движений не было.
              </Typography.Paragraph>
            )}
          </Skeleton>
        )}

        {movements && view === 'table' && (
          <Table<TMovementDay>
            rowKey="date"
            size="small"
            columns={dayColumns}
            dataSource={[...movements.days].reverse()}
            loading={isLoading}
            pagination={false}
            scroll={{ y: 420 }}
          />
        )}
      </Card>

      <Card
        title="Товары ниже минимального остатка"
        className={styles['analytics-page__section']}
        extra={
          <Button
            type="primary"
            onClick={() => navigate(APP_ROUTES.supplyCreate)}
          >
            Оформить поставку
          </Button>
        }
      >
        {belowMin.error && (
          <Alert
            type="error"
            message={belowMin.error}
            showIcon
            className={styles['analytics-page__error']}
          />
        )}

        <Table<TProductListItem>
          rowKey="id"
          columns={belowMinColumns}
          dataSource={belowMin.products}
          loading={belowMin.isLoading}
          scroll={{ x: 760 }}
          rowClassName={(product) =>
            product.stockStatus === 'OutOfStock'
              ? (styles['analytics-page__row_out'] ?? '')
              : ''
          }
          locale={{ emptyText: 'Все товары выше минимального остатка' }}
          pagination={{
            current: belowMin.page,
            pageSize: BELOW_MIN_PAGE_SIZE,
            total: belowMin.totalCount,
            hideOnSinglePage: true,
            showTotal: (total) => `Всего: ${total}`,
            onChange: belowMin.changePage,
          }}
        />
      </Card>
    </section>
  )
}
