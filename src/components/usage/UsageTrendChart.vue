<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, useId } from 'vue'
import type { UsageDay } from '@/api/usage'
import { formatCompact, formatInt, formatPercent, formatShortDate } from './usageFormat'

type ChartMetric = 'total_tokens' | 'split' | 'requests'

interface Props {
  days: UsageDay[]
  title?: string
  subtitle?: string
}

const props = withDefaults(defineProps<Props>(), {
  title: '每日消耗趋势',
  subtitle: '支持悬浮查看每日输入/输出 Token 与提问频次',
})

const chartUid = useId().replace(/[^a-zA-Z0-9_-]/g, '')
const areaGradientId = `usage-area-${chartUid}`
const lineGradientId = `usage-line-${chartUid}`

const metric = ref<ChartMetric>('total_tokens')
const hoveredIndex = ref<number | null>(null)
const wrapRef = ref<HTMLElement | null>(null)
const containerWidth = ref(680)

let resizeObserver: ResizeObserver | null = null

onMounted(() => {
  if (!wrapRef.value) return
  containerWidth.value = Math.max(300, wrapRef.value.clientWidth || 680)
  if (typeof ResizeObserver !== 'undefined') {
    resizeObserver = new ResizeObserver((entries) => {
      const width = entries[0]?.contentRect.width
      if (width && width > 120) {
        containerWidth.value = Math.round(width)
      }
    })
    resizeObserver.observe(wrapRef.value)
  }
})

onBeforeUnmount(() => {
  resizeObserver?.disconnect()
  resizeObserver = null
})

const metricOptions: { value: ChartMetric; label: string }[] = [
  { value: 'total_tokens', label: '总 Token' },
  { value: 'split', label: '输入 vs 输出' },
  { value: 'requests', label: '提问次数' },
]

const chartHeight = 236
const pad = { top: 18, right: 18, bottom: 32, left: 52 }

const plotWidth = computed(() => Math.max(180, containerWidth.value - pad.left - pad.right))
const plotHeight = chartHeight - pad.top - pad.bottom

const seriesValues = computed(() =>
  props.days.map((day) => {
    if (metric.value === 'requests') return day.requests
    if (metric.value === 'split') return day.prompt_tokens + day.completion_tokens
    return day.total_tokens
  }),
)

const totalInRange = computed(() => seriesValues.value.reduce((acc, val) => acc + val, 0))
const avgInRange = computed(() =>
  props.days.length ? Math.round(totalInRange.value / props.days.length) : 0,
)
const peakDay = computed(() => {
  if (!props.days.length) return null
  let bestIdx = 0
  let bestVal = -1
  seriesValues.value.forEach((val, idx) => {
    if (val > bestVal) {
      bestVal = val
      bestIdx = idx
    }
  })
  return {
    day: props.days[bestIdx]?.day || '',
    value: Math.max(0, bestVal),
  }
})

const hasNonZero = computed(() => seriesValues.value.some((v) => v > 0))

const maxVal = computed(() => {
  const rawMax = Math.max(...seriesValues.value, 0)
  if (rawMax <= 0) return 10
  const magnitude = Math.pow(10, Math.floor(Math.log10(rawMax)))
  const normalized = rawMax / magnitude
  const niceNorm = normalized <= 1.2 ? 1.2 : normalized <= 2 ? 2 : normalized <= 5 ? 5 : 10
  return Math.ceil(niceNorm * magnitude)
})

const yTicks = computed(() => {
  const steps = 4
  return Array.from({ length: steps + 1 }, (_, index) => {
    const ratio = index / steps
    const val = Math.round(maxVal.value * (1 - ratio))
    const y = pad.top + plotHeight * ratio
    return { val, y }
  })
})

interface ChartPoint {
  x: number
  y: number
  value: number
  day: UsageDay
  promptH: number
  completionH: number
}

const points = computed<ChartPoint[]>(() => {
  const count = props.days.length
  if (!count) return []
  const max = maxVal.value
  return props.days.map((day, idx) => {
    const x =
      metric.value === 'split'
        ? pad.left + ((idx + 0.5) / count) * plotWidth.value
        : count === 1
          ? pad.left + plotWidth.value / 2
          : pad.left + (idx / (count - 1)) * plotWidth.value
    const value = seriesValues.value[idx] ?? 0
    const y = pad.top + plotHeight - (value / max) * plotHeight
    const totalSplit = day.prompt_tokens + day.completion_tokens
    const promptH = (day.prompt_tokens / max) * plotHeight
    const completionH = (day.completion_tokens / max) * plotHeight
    return {
      x,
      y,
      value: metric.value === 'split' ? totalSplit : value,
      day,
      promptH,
      completionH,
    }
  })
})

const barWidth = computed(() => {
  const count = Math.max(props.days.length, 1)
  const slot = plotWidth.value / count
  return Math.max(6, Math.min(28, slot * 0.58))
})

// Monotone cubic Hermite spline path to prevent overshoot below zero baseline
const linePath = computed(() => {
  const pts = points.value
  if (pts.length === 0) return ''
  if (pts.length === 1) return `M ${pts[0]!.x} ${pts[0]!.y}`
  if (pts.length === 2) return `M ${pts[0]!.x} ${pts[0]!.y} L ${pts[1]!.x} ${pts[1]!.y}`

  const n = pts.length
  const dxs: number[] = []
  const dys: number[] = []
  const ms: number[] = []
  for (let i = 0; i < n - 1; i++) {
    const dx = pts[i + 1]!.x - pts[i]!.x
    const dy = pts[i + 1]!.y - pts[i]!.y
    dxs.push(dx)
    dys.push(dy)
    ms.push(dx !== 0 ? dy / dx : 0)
  }

  const tangents: number[] = [ms[0]!]
  for (let i = 1; i < n - 1; i++) {
    const m0 = ms[i - 1]!
    const m1 = ms[i]!
    if (m0 * m1 <= 0) {
      tangents.push(0)
    } else {
      const dx0 = dxs[i - 1]!
      const dx1 = dxs[i]!
      const common = dx0 + dx1
      tangents.push((3 * common) / ((common + dx1) / m0 + (common + dx0) / m1))
    }
  }
  tangents.push(ms[n - 2]!)

  let d = `M ${pts[0]!.x.toFixed(2)} ${pts[0]!.y.toFixed(2)}`
  const baseY = pad.top + plotHeight
  for (let i = 0; i < n - 1; i++) {
    const p0 = pts[i]!
    const p1 = pts[i + 1]!
    const dx = dxs[i]! / 3
    const cp1x = p0.x + dx
    const cp1y = Math.min(baseY, Math.max(pad.top, p0.y + tangents[i]! * dx))
    const cp2x = p1.x - dx
    const cp2y = Math.min(baseY, Math.max(pad.top, p1.y - tangents[i + 1]! * dx))
    d += ` C ${cp1x.toFixed(2)} ${cp1y.toFixed(2)}, ${cp2x.toFixed(2)} ${cp2y.toFixed(2)}, ${p1.x.toFixed(2)} ${p1.y.toFixed(2)}`
  }
  return d
})

const areaPath = computed(() => {
  const pts = points.value
  if (pts.length === 0) return ''
  const baseY = (pad.top + plotHeight).toFixed(2)
  const firstX = pts[0]!.x.toFixed(2)
  const lastX = pts[pts.length - 1]!.x.toFixed(2)
  return `${linePath.value} L ${lastX} ${baseY} L ${firstX} ${baseY} Z`
})

const xTickIndices = computed(() => {
  const n = props.days.length
  if (n <= 7) return props.days.map((_, idx) => idx)
  const maxTicks = containerWidth.value < 520 ? 5 : 8
  const step = Math.ceil((n - 1) / (maxTicks - 1))
  const indices: number[] = []
  for (let i = 0; i < n; i += step) {
    indices.push(i)
  }
  if (indices[indices.length - 1] !== n - 1) {
    indices.push(n - 1)
  }
  return indices
})

const activePoint = computed(() =>
  hoveredIndex.value !== null ? points.value[hoveredIndex.value] ?? null : null,
)

const tooltipStyle = computed(() => {
  if (!activePoint.value) return {}
  const x = activePoint.value.x
  const isRightSide = x > containerWidth.value * 0.62
  return {
    left: isRightSide ? 'auto' : `${Math.min(x + 14, containerWidth.value - 224)}px`,
    right: isRightSide ? `${Math.max(containerWidth.value - x + 14, 12)}px` : 'auto',
    top: '12px',
  }
})

const handlePointerMove = (event: MouseEvent) => {
  if (!props.days.length || !wrapRef.value) return
  const rect = wrapRef.value.getBoundingClientRect()
  const relX = event.clientX - rect.left
  if (relX < pad.left - 8 || relX > containerWidth.value - pad.right + 8) {
    hoveredIndex.value = null
    return
  }
  let closest = 0
  let minDist = Infinity
  points.value.forEach((pt, idx) => {
    const dist = Math.abs(pt.x - relX)
    if (dist < minDist) {
      minDist = dist
      closest = idx
    }
  })
  hoveredIndex.value = closest
}

const handlePointerLeave = () => {
  hoveredIndex.value = null
}
</script>

<template>
  <section class="usage-card usage-trend-card">
    <header class="usage-card__head">
      <div class="usage-card__title-block">
        <div class="usage-card__title-row">
          <h2>{{ title }}</h2>
          <span v-if="metric === 'split'" class="usage-legend-inline">
            <span class="usage-legend-dot usage-legend-dot--input">输入</span>
            <span class="usage-legend-dot usage-legend-dot--output">输出</span>
          </span>
        </div>
        <p class="usage-card__subtitle">{{ subtitle }}</p>
      </div>

      <div class="usage-segmented" role="tablist" aria-label="趋势指标切换">
        <button
          v-for="item in metricOptions"
          :key="item.value"
          type="button"
          role="tab"
          class="usage-segmented__btn"
          :class="{ 'usage-segmented__btn--active': metric === item.value }"
          :aria-selected="metric === item.value"
          @click="metric = item.value"
        >
          {{ item.label }}
        </button>
      </div>
    </header>

    <div class="usage-trend-summary">
      <div class="usage-trend-stat">
        <span>区间总计</span>
        <strong>{{ formatInt(totalInRange) }}</strong>
      </div>
      <div class="usage-trend-stat">
        <span>日均</span>
        <strong>{{ formatInt(avgInRange) }}</strong>
      </div>
      <div class="usage-trend-stat">
        <span>单日峰值</span>
        <strong v-if="peakDay && peakDay.value > 0">
          {{ formatInt(peakDay.value) }}
          <small>{{ formatShortDate(peakDay.day) }}</small>
        </strong>
        <strong v-else>0</strong>
      </div>
    </div>

    <div
      ref="wrapRef"
      class="usage-chart-wrap"
      @mousemove="handlePointerMove"
      @mouseleave="handlePointerLeave"
    >
      <div v-if="!days.length" class="usage-chart-empty">
        所选时间范围内暂无趋势数据
      </div>

      <template v-else>
        <svg
          class="usage-chart-svg"
          :width="containerWidth"
          :height="chartHeight"
          :viewBox="`0 0 ${containerWidth} ${chartHeight}`"
          role="img"
          :aria-label="`${title}图表`"
        >
          <defs>
            <linearGradient :id="areaGradientId" x1="0" y1="0" x2="0" y2="1">
              <stop offset="0%" stop-color="var(--fg-accent)" stop-opacity="0.28" />
              <stop offset="78%" stop-color="var(--fg-accent-2)" stop-opacity="0.06" />
              <stop offset="100%" stop-color="var(--fg-accent-2)" stop-opacity="0" />
            </linearGradient>
            <linearGradient :id="lineGradientId" x1="0" y1="0" x2="1" y2="0">
              <stop offset="0%" stop-color="var(--fg-accent)" />
              <stop offset="100%" stop-color="var(--fg-accent-2)" />
            </linearGradient>
          </defs>

          <!-- 水平参考线 & Y 轴刻度 -->
          <g v-for="(tick, idx) in yTicks" :key="`y-${idx}`">
            <line
              :x1="pad.left"
              :y1="tick.y"
              :x2="containerWidth - pad.right"
              :y2="tick.y"
              class="usage-chart-grid"
              :class="{ 'usage-chart-grid--base': idx === yTicks.length - 1 }"
            />
            <text
              :x="pad.left - 10"
              :y="tick.y + 4"
              text-anchor="end"
              class="usage-chart-axis-text"
            >
              {{ formatCompact(tick.val) }}
            </text>
          </g>

          <!-- 模式 A：平滑面积折线图（总 Token / 提问次数） -->
          <g v-if="metric !== 'split'">
            <path v-if="hasNonZero" :d="areaPath" :fill="`url(#${areaGradientId})`" />
            <path
              :d="linePath"
              fill="none"
              :stroke="`url(#${lineGradientId})`"
              stroke-width="2.5"
              stroke-linecap="round"
              stroke-linejoin="round"
              class="usage-chart-line"
            />
            <g v-for="(pt, idx) in points" :key="pt.day.day">
              <circle
                v-if="days.length <= 16 || hoveredIndex === idx"
                :cx="pt.x"
                :cy="pt.y"
                :r="hoveredIndex === idx ? 5.5 : 3"
                class="usage-chart-dot"
                :class="{ 'usage-chart-dot--active': hoveredIndex === idx }"
              />
            </g>
          </g>

          <!-- 模式 B：堆叠柱状图（输入 vs 输出 Token） -->
          <g v-else>
            <g v-for="(pt, idx) in points" :key="`bar-${pt.day.day}`">
              <rect
                v-if="hoveredIndex === idx"
                :x="pt.x - barWidth / 2 - 4"
                :y="pad.top"
                :width="barWidth + 8"
                :height="plotHeight"
                rx="6"
                class="usage-chart-bar-hover"
              />
              <!-- 输入 Token（底层） -->
              <rect
                v-if="pt.promptH > 0"
                :x="pt.x - barWidth / 2"
                :y="pad.top + plotHeight - pt.promptH"
                :width="barWidth"
                :height="Math.max(pt.promptH, 2)"
                :rx="pt.completionH > 0 ? 2 : 4"
                class="usage-chart-bar-input"
              />
              <!-- 输出 Token（顶层） -->
              <rect
                v-if="pt.completionH > 0"
                :x="pt.x - barWidth / 2"
                :y="pad.top + plotHeight - pt.promptH - pt.completionH"
                :width="barWidth"
                :height="Math.max(pt.completionH, 2)"
                rx="4"
                class="usage-chart-bar-output"
              />
            </g>
          </g>

          <!-- 悬停准星线 -->
          <g v-if="activePoint && metric !== 'split'">
            <line
              :x1="activePoint.x"
              :y1="pad.top"
              :x2="activePoint.x"
              :y2="pad.top + plotHeight"
              class="usage-chart-crosshair"
            />
            <circle
              :cx="activePoint.x"
              :cy="activePoint.y"
              r="10"
              class="usage-chart-halo"
            />
          </g>

          <!-- X 轴日期刻度 -->
          <text
            v-for="idx in xTickIndices"
            :key="`x-${idx}`"
            :x="points[idx]?.x ?? 0"
            :y="chartHeight - 8"
            text-anchor="middle"
            class="usage-chart-axis-text"
            :class="{ 'usage-chart-axis-text--active': hoveredIndex === idx }"
          >
            {{ formatShortDate(days[idx]?.day || '') }}
          </text>
        </svg>

        <!-- 玻璃态悬浮数据提示 -->
        <Transition name="usage-tip">
          <div v-if="activePoint" class="usage-chart-tooltip" :style="tooltipStyle">
            <div class="usage-chart-tooltip__date">{{ activePoint.day.day }}</div>
            <div class="usage-chart-tooltip__row">
              <span class="dot dot--total"></span>
              <span>总 Token</span>
              <strong>{{ formatInt(activePoint.day.total_tokens) }}</strong>
            </div>
            <div class="usage-chart-tooltip__row">
              <span class="dot dot--input"></span>
              <span>输入 Token</span>
              <strong>{{ formatInt(activePoint.day.prompt_tokens) }}</strong>
            </div>
            <div class="usage-chart-tooltip__row">
              <span class="dot dot--output"></span>
              <span>输出 Token</span>
              <strong>{{ formatInt(activePoint.day.completion_tokens) }}</strong>
            </div>
            <div class="usage-chart-tooltip__foot">
              <span>提问 {{ formatInt(activePoint.day.requests) }} 次</span>
              <span>输入占比 {{ formatPercent(activePoint.day.prompt_tokens, activePoint.day.total_tokens) }}</span>
            </div>
          </div>
        </Transition>
      </template>
    </div>
  </section>
</template>

<style scoped>
.usage-card {
  position: relative;
  padding: 22px 24px;
  border-radius: 20px;
  border: 1px solid var(--fg-glass-border);
  background: var(--fg-glass-bg);
  box-shadow: var(--fg-glass-shadow);
  backdrop-filter: blur(20px) saturate(140%);
  -webkit-backdrop-filter: blur(20px) saturate(140%);
  display: flex;
  flex-direction: column;
  gap: 16px;
}

.usage-card__head {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 14px;
  flex-wrap: wrap;
}

.usage-card__title-row {
  display: flex;
  align-items: center;
  gap: 12px;
  flex-wrap: wrap;
}

.usage-card__title-block h2 {
  margin: 0;
  font-size: 16px;
  font-weight: 700;
  color: var(--fg-text-main);
  letter-spacing: -0.01em;
}

.usage-card__subtitle {
  margin: 4px 0 0;
  font-size: 12.5px;
  color: var(--fg-text-muted);
}

.usage-legend-inline {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  font-size: 12px;
  color: var(--fg-text-muted);
}

.usage-legend-dot {
  display: inline-flex;
  align-items: center;
  gap: 5px;
}

.usage-legend-dot::before {
  content: '';
  width: 8px;
  height: 8px;
  border-radius: 3px;
}

.usage-legend-dot--input::before {
  background: #3b82f6;
}

.usage-legend-dot--output::before {
  background: #06b6d4;
}

.usage-segmented {
  display: inline-flex;
  align-items: center;
  flex-shrink: 0;
  padding: 3px;
  border-radius: 12px;
  border: 1px solid var(--fg-card-border);
  background: var(--fg-card-bg);
}

.usage-segmented__btn {
  flex-shrink: 0;
  white-space: nowrap;
  border: 0;
  padding: 6px 12px;
  border-radius: 9px;
  background: transparent;
  color: var(--fg-text-muted);
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  transition:
    color 160ms ease,
    background-color 160ms ease,
    box-shadow 160ms ease;
}

.usage-segmented__btn:hover {
  color: var(--fg-text-main);
}

.usage-segmented__btn--active {
  color: var(--fg-accent);
  background: var(--fg-accent-soft);
  box-shadow: inset 0 0 0 1px var(--fg-glass-border-strong);
}

.usage-trend-summary {
  display: flex;
  align-items: center;
  gap: 24px;
  flex-wrap: wrap;
  padding: 10px 14px;
  border-radius: 12px;
  border: 1px solid var(--fg-card-border);
  background: var(--fg-card-bg);
}

.usage-trend-stat {
  display: flex;
  align-items: baseline;
  gap: 8px;
}

.usage-trend-stat span {
  font-size: 12px;
  color: var(--fg-text-muted);
}

.usage-trend-stat strong {
  font-size: 15px;
  font-weight: 700;
  color: var(--fg-text-main);
  font-variant-numeric: tabular-nums;
}

.usage-trend-stat small {
  margin-left: 5px;
  font-size: 11.5px;
  font-weight: 500;
  color: var(--fg-accent);
}

.usage-chart-wrap {
  position: relative;
  width: 100%;
  min-height: 236px;
  user-select: none;
}

.usage-chart-svg {
  display: block;
  width: 100%;
  overflow: visible;
}

.usage-chart-grid {
  stroke: var(--fg-card-border);
  stroke-width: 1;
  stroke-dasharray: 4 4;
}

.usage-chart-grid--base {
  stroke-dasharray: none;
  opacity: 0.9;
}

.usage-chart-axis-text {
  fill: var(--fg-text-muted);
  font-size: 11px;
  font-variant-numeric: tabular-nums;
  transition: fill 150ms ease;
}

.usage-chart-axis-text--active {
  fill: var(--fg-accent);
  font-weight: 700;
}

.usage-chart-line {
  transition: d 260ms ease;
}

.usage-chart-dot {
  fill: var(--fg-glass-strong);
  stroke: var(--fg-accent);
  stroke-width: 2;
  transition: r 150ms ease, fill 150ms ease;
}

.usage-chart-dot--active {
  fill: var(--fg-accent);
  stroke: #ffffff;
  stroke-width: 2.5;
}

.usage-chart-halo {
  fill: var(--fg-accent-soft);
  pointer-events: none;
}

.usage-chart-crosshair {
  stroke: var(--fg-accent);
  stroke-width: 1;
  stroke-dasharray: 3 3;
  opacity: 0.75;
  pointer-events: none;
}

.usage-chart-bar-hover {
  fill: var(--fg-accent-soft);
  opacity: 0.5;
}

.usage-chart-bar-input {
  fill: #3b82f6;
  transition: opacity 150ms ease;
}

.usage-chart-bar-output {
  fill: #06b6d4;
  transition: opacity 150ms ease;
}

.usage-chart-tooltip {
  position: absolute;
  z-index: 12;
  width: 212px;
  padding: 12px 14px;
  border-radius: 14px;
  border: 1px solid var(--fg-popover-border);
  background: var(--fg-popover-bg);
  box-shadow: 0 14px 36px rgba(15, 23, 42, 0.18);
  backdrop-filter: blur(18px);
  -webkit-backdrop-filter: blur(18px);
  pointer-events: none;
}

.usage-chart-tooltip__date {
  font-size: 12px;
  font-weight: 700;
  color: var(--fg-text-main);
  margin-bottom: 8px;
  padding-bottom: 6px;
  border-bottom: 1px solid var(--fg-card-border);
  font-variant-numeric: tabular-nums;
}

.usage-chart-tooltip__row {
  display: flex;
  align-items: center;
  gap: 7px;
  font-size: 12px;
  color: var(--fg-text-sub);
  margin: 4px 0;
}

.usage-chart-tooltip__row strong {
  margin-left: auto;
  font-weight: 700;
  color: var(--fg-text-main);
  font-variant-numeric: tabular-nums;
}

.usage-chart-tooltip__row .dot {
  width: 7px;
  height: 7px;
  border-radius: 999px;
  flex-shrink: 0;
}

.usage-chart-tooltip__row .dot--total {
  background: var(--fg-accent);
}

.usage-chart-tooltip__row .dot--input {
  background: #3b82f6;
}

.usage-chart-tooltip__row .dot--output {
  background: #06b6d4;
}

.usage-chart-tooltip__foot {
  margin-top: 8px;
  padding-top: 6px;
  border-top: 1px solid var(--fg-card-border);
  display: flex;
  justify-content: space-between;
  font-size: 11px;
  color: var(--fg-text-muted);
  font-variant-numeric: tabular-nums;
}

.usage-chart-empty {
  height: 236px;
  display: grid;
  place-items: center;
  color: var(--fg-text-muted);
  font-size: 13.5px;
  border: 1px dashed var(--fg-card-border);
  border-radius: 14px;
}

.usage-tip-enter-active,
.usage-tip-leave-active {
  transition: opacity 120ms ease, transform 120ms ease;
}

.usage-tip-enter-from,
.usage-tip-leave-to {
  opacity: 0;
  transform: translateY(4px);
}

@media (prefers-reduced-motion: reduce) {
  .usage-chart-line,
  .usage-chart-dot,
  .usage-tip-enter-active,
  .usage-tip-leave-active {
    transition: none;
  }
}
</style>
