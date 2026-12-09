import dayjs from 'dayjs'
import { useLayoutEffect, useRef, useState } from 'react'

import type { TMovementDay } from '@/entities/analytics'

import { getSeriesValue, MOVEMENT_SERIES } from '../model/movementSeries'

import styles from './movementsChart.module.css'

const HEIGHT = 260
const MARGIN = { top: 8, right: 8, bottom: 24, left: 40 }
const BAR_GAP = 2
const BAR_RADIUS = 4
const GROUP_PADDING = 0.25
const MIN_LABEL_SPACING = 48
const TOOLTIP_OFFSET = 12

const tooltipDateFormatter = new Intl.DateTimeFormat('ru-RU', {
  day: 'numeric',
  month: 'long',
  weekday: 'short',
})

type TMovementsChartProps = {
  days: TMovementDay[]
}

/** Верхняя граница оси и шаг сетки: 1, 2 или 5 × 10ⁿ. */
function getNiceScale(maxValue: number): { max: number; step: number } {
  if (maxValue <= 0) return { max: 4, step: 1 }

  const rawStep = maxValue / 4
  const magnitude = 10 ** Math.floor(Math.log10(rawStep))
  const step =
    [1, 2, 5, 10]
      .map((factor) => factor * magnitude)
      .find((value) => value >= rawStep) ?? 10 * magnitude

  return { max: Math.ceil(maxValue / step) * step, step: Math.max(step, 1) }
}

/** Столбик со скруглённым верхом, прижатый к оси. */
function barPath(x: number, y: number, width: number, height: number): string {
  const radius = Math.min(BAR_RADIUS, width / 2, height)
  const bottom = y + height

  return [
    `M${x},${bottom}`,
    `V${y + radius}`,
    `Q${x},${y} ${x + radius},${y}`,
    `H${x + width - radius}`,
    `Q${x + width},${y} ${x + width},${y + radius}`,
    `V${bottom}`,
    'Z',
  ].join(' ')
}

export function MovementsChart({ days }: TMovementsChartProps) {
  const containerRef = useRef<HTMLDivElement>(null)
  const [width, setWidth] = useState(0)
  const [hoveredIndex, setHoveredIndex] = useState<number | null>(null)

  useLayoutEffect(() => {
    const element = containerRef.current
    if (!element) return

    const observer = new ResizeObserver((entries) => {
      const entry = entries[0]
      if (entry) setWidth(Math.floor(entry.contentRect.width))
    })
    observer.observe(element)

    return () => observer.disconnect()
  }, [])

  const plotWidth = Math.max(width - MARGIN.left - MARGIN.right, 0)
  const plotHeight = HEIGHT - MARGIN.top - MARGIN.bottom
  const maxValue = Math.max(
    0,
    ...days.flatMap((day) =>
      MOVEMENT_SERIES.map((series) => getSeriesValue(day, series.key)),
    ),
  )
  const { max, step } = getNiceScale(maxValue)
  const ticks = Array.from(
    { length: Math.round(max / step) + 1 },
    (_, index) => index * step,
  )

  const bandWidth = days.length > 0 ? plotWidth / days.length : 0
  const groupWidth = bandWidth * (1 - GROUP_PADDING)
  const barWidth = Math.max(
    (groupWidth - BAR_GAP * (MOVEMENT_SERIES.length - 1)) /
      MOVEMENT_SERIES.length,
    1,
  )
  const labelEvery = Math.max(
    1,
    Math.ceil(MIN_LABEL_SPACING / Math.max(bandWidth, 1)),
  )

  const toY = (value: number) =>
    MARGIN.top + plotHeight - (value / max) * plotHeight
  const bandX = (index: number) => MARGIN.left + index * bandWidth

  const hoveredDay = hoveredIndex === null ? undefined : days[hoveredIndex]
  const hoveredCenter =
    hoveredIndex === null ? 0 : bandX(hoveredIndex) + bandWidth / 2
  const isTooltipOnLeft = hoveredCenter > width / 2

  return (
    <div className={styles['movements-chart']}>
      <div className={styles['movements-chart__legend']}>
        {MOVEMENT_SERIES.map((series) => (
          <span
            key={series.key}
            className={styles['movements-chart__legend-item']}
          >
            <span
              className={styles['movements-chart__swatch']}
              style={{ background: series.colorVar }}
            />
            {series.label}, шт.
          </span>
        ))}
      </div>

      <div ref={containerRef} onMouseLeave={() => setHoveredIndex(null)}>
        {width > 0 && (
          <svg
            className={styles['movements-chart__svg']}
            width={width}
            height={HEIGHT}
            role="img"
            aria-label="Поступления, отправки и списания товаров по дням, в штуках"
          >
            {ticks.map((tick) => (
              <g key={tick}>
                <line
                  className={styles['movements-chart__grid']}
                  x1={MARGIN.left}
                  x2={MARGIN.left + plotWidth}
                  y1={toY(tick)}
                  y2={toY(tick)}
                />
                <text
                  className={styles['movements-chart__axis-text']}
                  x={MARGIN.left - 8}
                  y={toY(tick)}
                  textAnchor="end"
                  dominantBaseline="middle"
                >
                  {tick}
                </text>
              </g>
            ))}

            {hoveredIndex !== null && (
              <rect
                className={styles['movements-chart__hover-band']}
                x={bandX(hoveredIndex)}
                y={MARGIN.top}
                width={bandWidth}
                height={plotHeight}
              />
            )}

            {days.map((day, dayIndex) => {
              const groupX = bandX(dayIndex) + (bandWidth - groupWidth) / 2

              return (
                <g key={day.date}>
                  {MOVEMENT_SERIES.map((series, seriesIndex) => {
                    const value = getSeriesValue(day, series.key)
                    if (value <= 0) return null

                    const y = toY(value)

                    return (
                      <path
                        key={series.key}
                        d={barPath(
                          groupX + seriesIndex * (barWidth + BAR_GAP),
                          y,
                          barWidth,
                          MARGIN.top + plotHeight - y,
                        )}
                        fill={series.colorVar}
                      />
                    )
                  })}

                  {dayIndex % labelEvery === 0 && (
                    <text
                      className={styles['movements-chart__axis-text']}
                      x={bandX(dayIndex) + bandWidth / 2}
                      y={HEIGHT - 6}
                      textAnchor="middle"
                    >
                      {dayjs(day.date).format('DD.MM')}
                    </text>
                  )}

                  {/* Зона наведения шире столбиков: весь день целиком */}
                  <rect
                    x={bandX(dayIndex)}
                    y={MARGIN.top}
                    width={bandWidth}
                    height={plotHeight}
                    fill="transparent"
                    onMouseEnter={() => setHoveredIndex(dayIndex)}
                  />
                </g>
              )
            })}
          </svg>
        )}
      </div>

      {hoveredDay && (
        <div
          className={styles['movements-chart__tooltip']}
          style={{
            top: MARGIN.top + 32,
            left: isTooltipOnLeft
              ? undefined
              : hoveredCenter + bandWidth / 2 + TOOLTIP_OFFSET,
            right: isTooltipOnLeft
              ? width - hoveredCenter + bandWidth / 2 + TOOLTIP_OFFSET
              : undefined,
          }}
        >
          <div className={styles['movements-chart__tooltip-title']}>
            {tooltipDateFormatter.format(dayjs(hoveredDay.date).toDate())}
          </div>
          {MOVEMENT_SERIES.map((series) => (
            <div
              key={series.key}
              className={styles['movements-chart__tooltip-row']}
            >
              <span
                className={styles['movements-chart__swatch']}
                style={{ background: series.colorVar }}
              />
              {series.label}
              <span className={styles['movements-chart__tooltip-value']}>
                {getSeriesValue(hoveredDay, series.key)} шт.
              </span>
            </div>
          ))}
        </div>
      )}
    </div>
  )
}
