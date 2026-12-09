<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import type { UsageDay, UsageRange } from '@/api/usage'
import { formatCompact, formatInt, formatShortDate } from './usageFormat'

type HeatmapSpan = 'threeDays' | 'week' | 'month'

interface Props {
  title?: string
  loader: (range: UsageRange) => Promise<UsageDay[]>
  refreshTrigger?: string | number | boolean
}

const props = withDefaults(defineProps<Props>(), {
  title: '活动贡献',
  refreshTrigger: 0,
})

const span = ref<HeatmapSpan>('month')
const metricMode = ref<'total_tokens' | 'requests'>('total_tokens')
const rawDays = ref<UsageDay[]>([])
const loading = ref(false)
const waving = ref(false)
const hoveredDay = ref<HeatmapCell | null>(null)
const tooltipPos = ref({ x: 0, y: 0 })
const stageRef = ref<HTMLElement | null>(null)

let waveTimer: number | null = null

onBeforeUnmount(() => {
  if (waveTimer !== null) {
    window.clearTimeout(waveTimer)
    waveTimer = null
  }
})

const spanOptions: { value: HeatmapSpan; label: string; days: number }[] = [
  { value: 'threeDays', label: '近三天', days: 3 },
  { value: 'week', label: '近一周', days: 7 },
  { value: 'month', label: '近一个月', days: 30 },
]
const TOTAL_WEEKS = 53

const dateString = (date: Date) =>
  [
    date.getFullYear(),
    String(date.getMonth() + 1).padStart(2, '0'),
    String(date.getDate()).padStart(2, '0'),
  ].join('-')

const gridRange = computed(() => {
  const end = new Date()
  end.setHours(12, 0, 0, 0)
  const start = new Date(end)
  const dayOfWeek = (end.getDay() + 6) % 7
  start.setDate(start.getDate() - ((TOTAL_WEEKS - 1) * 7 + dayOfWeek))
  return {
    start_date: dateString(start),
    end_date: dateString(end),
    startObj: start,
    endObj: end,
  }
})

const activeCutoffDate = computed(() => {
  const days = spanOptions.find((item) => item.value === span.value)!.days
  const cutoff = new Date(gridRange.value.endObj)
  cutoff.setDate(cutoff.getDate() - (days - 1))
  return dateString(cutoff)
})

let requestSeq = 0

const loadHeatmap = async () => {
  const seq = ++requestSeq
  loading.value = true
  try {
    const result = await props.loader({
      start_date: activeCutoffDate.value,
      end_date: gridRange.value.end_date,
    })
    if (seq === requestSeq) {
      rawDays.value = result
    }
  } catch {
    if (seq === requestSeq) {
      rawDays.value = []
    }
  } finally {
    if (seq === requestSeq) {
      loading.value = false
    }
  }
}

watch(
  [span, () => props.refreshTrigger],
  () => {
    void loadHeatmap()
  },
  { immediate: true },
)

const selectSpan = (nextSpan: HeatmapSpan) => {
  if (span.value === nextSpan) return
  span.value = nextSpan
  waving.value = false
  if (waveTimer !== null) window.clearTimeout(waveTimer)
  requestAnimationFrame(() => {
    waving.value = true
    waveTimer = window.setTimeout(() => {
      waving.value = false
      waveTimer = null
    }, 680)
  })
}

interface HeatmapCell {
  day: string
  weekday: string
  requests: number
  prompt_tokens: number
  completion_tokens: number
  total_tokens: number
  value: number
  inRange: boolean
  level: 0 | 1 | 2 | 3 | 4
  colIndex: number
  rowIndex: number
}

const weekdayNames = ['周一', '周二', '周三', '周四', '周五', '周六', '周日']

const cells = computed<HeatmapCell[]>(() => {
  const byDate = new Map(rawDays.value.map((d) => [d.day, d]))
  const cutoff = activeCutoffDate.value
  const list: Omit<HeatmapCell, 'level'>[] = []
  const cursor = new Date(gridRange.value.startObj)
  const end = gridRange.value.endObj

  let idx = 0
  for (; cursor <= end; cursor.setDate(cursor.getDate() + 1)) {
    const day = dateString(cursor)
    const found = byDate.get(day)
    const inRange = day >= cutoff
    const requests = found?.requests ?? 0
    const prompt_tokens = found?.prompt_tokens ?? 0
    const completion_tokens = found?.completion_tokens ?? 0
    const total_tokens = found?.total_tokens ?? 0
    const value = metricMode.value === 'requests' ? requests : total_tokens
    const rowIndex = idx % 7
    const colIndex = Math.floor(idx / 7)
    list.push({
      day,
      weekday: weekdayNames[(cursor.getDay() + 6) % 7]!,
      requests,
      prompt_tokens,
      completion_tokens,
      total_tokens,
      value,
      inRange,
      colIndex,
      rowIndex,
    })
    idx++
  }

  // Normalize color scale within the active range using 95th percentile
  const activeVals = list
    .filter((c) => c.inRange && c.value > 0)
    .map((c) => c.value)
    .sort((a, b) => a - b)

  if (!activeVals.length) {
    return list.map((c) => ({ ...c, level: 0 }))
  }

  const p95Idx = Math.min(activeVals.length - 1, Math.floor(activeVals.length * 0.95))
  const refMax = Math.max(activeVals[p95Idx]!, 1)

  return list.map((c) => {
    if (!c.inRange || c.value <= 0) return { ...c, level: 0 }
    const ratio = c.value / refMax
    const level: 1 | 2 | 3 | 4 =
      ratio <= 0.22 ? 1 : ratio <= 0.48 ? 2 : ratio <= 0.76 ? 3 : 4
    return { ...c, level }
  })
})

const inRangeCells = computed(() => cells.value.filter((c) => c.inRange))

const activeDayCount = computed(() =>
  inRangeCells.value.filter((c) => c.requests > 0 || c.total_tokens > 0).length,
)

const totalMetricInSpan = computed(() =>
  inRangeCells.value.reduce((acc, c) => acc + c.value, 0),
)

const currentStreak = computed(() => {
  const arr = inRangeCells.value
  if (!arr.length) return 0
  let streak = 0
  let i = arr.length - 1
  if (i >= 0 && arr[i]!.value === 0) i--
  for (; i >= 0; i--) {
    if (arr[i]!.value > 0) streak++
    else break
  }
  return streak
})

const longestStreak = computed(() => {
  let best = 0
  let run = 0
  for (const cell of inRangeCells.value) {
    if (cell.value > 0) {
      run++
      if (run > best) best = run
    } else {
      run = 0
    }
  }
  return best
})

const peakCell = computed(() => {
  let best: HeatmapCell | null = null
  for (const cell of inRangeCells.value) {
    if (!best || cell.value > best.value) {
      best = cell
    }
  }
  return best && best.value > 0 ? best : null
})

const monthLabels = computed(() => {
  const labels: { label: string; colIndex: number }[] = []
  let lastMonth = ''
  let lastCol = -99
  for (const cell of cells.value) {
    if (cell.rowIndex !== 0) continue
    const ym = cell.day.slice(0, 7)
    if (ym !== lastMonth) {
      if (cell.colIndex - lastCol >= 2) {
        const m = Number(cell.day.slice(5, 7))
        labels.push({ label: `${m}月`, colIndex: cell.colIndex })
        lastCol = cell.colIndex
      }
      lastMonth = ym
    }
  }
  return labels
})

const handleCellEnter = (cell: HeatmapCell, event: MouseEvent) => {
  hoveredDay.value = cell
  const target = event.currentTarget as HTMLElement | null
  const stage = stageRef.value
  if (!target || !stage) return
  const cellRect = target.getBoundingClientRect()
  const stageRect = stage.getBoundingClientRect()
  tooltipPos.value = {
    x: cellRect.left - stageRect.left + cellRect.width / 2,
    y: cellRect.top - stageRect.top,
  }
}

const handleCellLeave = () => {
  hoveredDay.value = null
}
</script>

<template>
  <section
    class="contrib-card"
    :class="{ 'contrib-card--loading': loading, 'contrib-card--waving': waving }"
  >
    <!-- 顶部栏：标题 + 状态胶囊 与 筛选控制区严格同一行 -->
    <header class="contrib-card__head">
      <div class="contrib-card__title-group">
        <h2>{{ title }}</h2>
        <div class="contrib-card__status-pill" aria-live="polite">
          <template v-if="hoveredDay">
            <span
              class="pill-dot"
              :class="[hoveredDay.inRange ? `level-${hoveredDay.level}` : 'is-outside']"
            ></span>
            <span class="pill-text">
              <strong>{{ hoveredDay.day }} ({{ hoveredDay.weekday }})</strong>
              <template v-if="hoveredDay.inRange">
                {{ formatInt(hoveredDay.requests) }} 次 · {{ formatInt(hoveredDay.total_tokens) }} Token
              </template>
              <template v-else>
                当前范围外
              </template>
            </span>
          </template>
          <template v-else>
            <span class="pill-text">
              {{ metricMode === 'requests' ? `累计 ${formatInt(totalMetricInSpan)} 次提问` : `累计 ${formatCompact(totalMetricInSpan)} Token` }}
              · 活跃 {{ activeDayCount }}/{{ inRangeCells.length }} 天
            </span>
          </template>
        </div>
      </div>

      <div class="contrib-card__controls">
        <div class="contrib-metric-switch" role="group" aria-label="热力图统计维度">
          <button
            type="button"
            :class="{ 'is-active': metricMode === 'total_tokens' }"
            @click="metricMode = 'total_tokens'"
          >
            Token
          </button>
          <button
            type="button"
            :class="{ 'is-active': metricMode === 'requests' }"
            @click="metricMode = 'requests'"
          >
            次数
          </button>
        </div>

        <nav
          class="contrib-span-tabs"
          aria-label="时间跨度切换"
        >
          <button
            v-for="item in spanOptions"
            :key="item.value"
            type="button"
            class="contrib-span-tab"
            :class="{ 'contrib-span-tab--active': span === item.value }"
            @click="selectSpan(item.value)"
          >
            {{ item.label }}
          </button>
        </nav>
      </div>
    </header>

    <!-- 全年网格中高亮所选时间范围 -->
    <div ref="stageRef" class="contrib-stage" @mouseleave="handleCellLeave">
      <div class="contrib-scroll">
        <div class="contrib-matrix-wrap" :style="{ '--cols': TOTAL_WEEKS }">
          <div class="contrib-grid" role="grid" :aria-label="`${title}网格`">
            <button
              v-for="cell in cells"
              :key="cell.day"
              type="button"
              class="contrib-cell"
              :class="[
                cell.inRange ? `level-${cell.level}` : 'is-outside',
                {
                  'is-in-range': cell.inRange,
                  'is-hovered': hoveredDay?.day === cell.day,
                },
              ]"
              :style="{ '--cell-delay': `${cell.colIndex * 5}ms` }"
              :aria-label="`${cell.day} ${cell.weekday}: ${cell.inRange ? `${cell.requests} 次提问, ${formatInt(cell.total_tokens)} Token` : '所选范围外'}`"
              @mouseenter="handleCellEnter(cell, $event)"
              @focus="handleCellEnter(cell, $event as unknown as MouseEvent)"
            ></button>
          </div>

          <!-- 底部月份刻度（对齐截图风格） -->
          <div class="contrib-months" aria-hidden="true">
            <span
              v-for="m in monthLabels"
              :key="`${m.label}-${m.colIndex}`"
              :style="{ gridColumnStart: m.colIndex + 1 }"
            >
              {{ m.label }}
            </span>
          </div>
        </div>
      </div>

      <!-- 悬浮毛玻璃提示 -->
      <Transition name="contrib-tip">
        <div
          v-if="hoveredDay"
          class="contrib-tooltip"
          :style="{
            left: `${Math.min(Math.max(tooltipPos.x, 96), (stageRef?.clientWidth || 420) - 96)}px`,
            top: `${Math.max(tooltipPos.y - 10, 4)}px`,
          }"
        >
          <template v-if="hoveredDay.inRange">
            <strong>
              {{ metricMode === 'requests' ? `${formatInt(hoveredDay.requests)} 次提问` : `${formatInt(hoveredDay.total_tokens)} Token` }}
            </strong>
            <span>
              {{ hoveredDay.day }} · {{ hoveredDay.weekday }}
              <template v-if="metricMode === 'total_tokens' && hoveredDay.requests > 0">
                · {{ formatInt(hoveredDay.requests) }} 次
              </template>
            </span>
          </template>
          <template v-else>
            <strong>所选时间范围外</strong>
            <span>{{ hoveredDay.day }} · {{ hoveredDay.weekday }}</span>
          </template>
        </div>
      </Transition>
    </div>

    <!-- Streak Tiles + 图例底部栏 -->
    <footer class="contrib-footer">
      <div class="contrib-streaks">
        <div class="contrib-streak-tile">
          <span>当前连续</span>
          <strong>{{ currentStreak }} 天</strong>
        </div>
        <div class="contrib-streak-tile">
          <span>最长连续</span>
          <strong>{{ longestStreak }} 天</strong>
        </div>
        <div class="contrib-streak-tile">
          <span>单日峰值</span>
          <strong v-if="peakCell">
            {{ metricMode === 'requests' ? `${formatInt(peakCell.requests)} 次` : formatCompact(peakCell.total_tokens) }}
            <small>{{ formatShortDate(peakCell.day) }}</small>
          </strong>
          <strong v-else>0</strong>
        </div>
      </div>

      <div class="contrib-legend" aria-label="活跃强度图例">
        <span>少</span>
        <i class="contrib-cell level-0" aria-hidden="true"></i>
        <i class="contrib-cell level-1" aria-hidden="true"></i>
        <i class="contrib-cell level-2" aria-hidden="true"></i>
        <i class="contrib-cell level-3" aria-hidden="true"></i>
        <i class="contrib-cell level-4" aria-hidden="true"></i>
        <span>多</span>
      </div>
    </footer>
  </section>
</template>

<style scoped>
.contrib-card {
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
  transition: opacity 180ms ease;
}

.contrib-card--loading {
  opacity: 0.72;
}

.contrib-card__head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
  flex-wrap: wrap;
}

.contrib-card__title-group {
  display: flex;
  align-items: center;
  gap: 10px;
  flex: 1 1 0;
  min-width: 0;
  flex-wrap: nowrap;
}

.contrib-card__title-group h2 {
  margin: 0;
  font-size: 16px;
  font-weight: 700;
  color: var(--fg-text-main);
  white-space: nowrap;
  flex-shrink: 0;
}

.contrib-card__status-pill {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  min-width: 0;
  max-width: 100%;
  padding: 4px 12px;
  border-radius: 999px;
  border: 1px solid var(--fg-card-border);
  background: var(--fg-card-bg);
  font-size: 12px;
  color: var(--fg-text-muted);
  font-variant-numeric: tabular-nums;
  backdrop-filter: blur(12px);
}

.pill-text {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.pill-text strong {
  color: var(--fg-text-main);
  font-weight: 650;
  margin-right: 4px;
}

.pill-dot {
  width: 8px;
  height: 8px;
  border-radius: 3px;
  flex-shrink: 0;
}

.contrib-card__controls {
  display: flex;
  align-items: center;
  gap: 8px;
  min-width: 0;
  max-width: 100%;
  flex-wrap: nowrap;
}

.contrib-metric-switch {
  display: inline-flex;
  flex-shrink: 0;
  padding: 4px;
  border-radius: 999px;
  border: 1px solid var(--fg-glass-border);
  background: var(--fg-glass-strong);
}

.contrib-metric-switch button {
  flex-shrink: 0;
  white-space: nowrap;
  border: 0;
  padding: 6px 8px;
  border-radius: 999px;
  background: transparent;
  color: var(--fg-text-muted);
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  line-height: 1.4;
  cursor: pointer;
  transition: color 160ms ease, background-color 160ms ease;
}

.contrib-metric-switch button.is-active {
  color: #ffffff;
  background: var(--fg-accent);
  box-shadow: 0 6px 16px var(--fg-accent-glow);
}

.contrib-span-tabs {
  display: inline-flex;
  align-items: center;
  flex-shrink: 0;
  width: max-content;
  padding: 4px;
  border-radius: 999px;
  border: 1px solid var(--fg-glass-border);
  background: var(--fg-glass-strong);
}

.contrib-span-tab {
  flex-shrink: 0;
  white-space: nowrap;
  border: 0;
  padding: 6px 8px;
  border-radius: 999px;
  background: transparent;
  color: var(--fg-text-muted);
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  line-height: 1.4;
  text-align: center;
  cursor: pointer;
  transition: color 180ms ease;
}

.contrib-span-tab:hover {
  color: var(--fg-text-main);
}

.contrib-span-tab--active {
  color: #ffffff;
  background: var(--fg-accent);
  box-shadow: 0 6px 16px var(--fg-accent-glow);
}

.contrib-stage {
  position: relative;
}

.contrib-scroll {
  overflow-x: auto;
  padding: 2px 2px 4px;
}

.contrib-matrix-wrap {
  width: 100%;
  min-width: 720px;
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.contrib-grid,
.contrib-months {
  display: grid;
  grid-template-columns: repeat(var(--cols), minmax(0, 1fr));
  gap: 4px;
}

.contrib-grid {
  grid-template-rows: repeat(7, 1fr);
  grid-auto-flow: column;
}

.contrib-months {
  font-size: 11.5px;
  color: var(--fg-text-muted);
  line-height: 16px;
}

.contrib-months span {
  white-space: nowrap;
}

.contrib-cell {
  width: 100%;
  aspect-ratio: 1;
  min-width: 10px;
  border: 0;
  padding: 0;
  border-radius: 4px;
  cursor: pointer;
  transition:
    background-color 300ms cubic-bezier(0.22, 1, 0.36, 1) var(--cell-delay, 0ms),
    opacity 300ms ease var(--cell-delay, 0ms),
    transform 140ms cubic-bezier(0.22, 1, 0.36, 1),
    box-shadow 140ms ease;
}

/* 切换范围时激活区域细胞产生柔和波浪微缩放 */
.contrib-card--waving .contrib-cell.is-in-range {
  animation: contribCellWave 380ms cubic-bezier(0.22, 1, 0.36, 1) var(--cell-delay, 0ms) both;
}

@keyframes contribCellWave {
  0% {
    transform: scale(0.84);
  }
  55% {
    transform: scale(1.08);
  }
  100% {
    transform: scale(1);
  }
}

.contrib-cell:hover,
.contrib-cell.is-hovered {
  transform: scale(1.2);
  z-index: 2;
  transition-delay: 0ms;
  box-shadow: 0 0 0 2px var(--fg-glass-strong), 0 0 0 3.5px var(--fg-accent);
}

/* 范围外置灰（对齐截图左侧淡灰矩阵） */
.is-outside {
  background: rgba(148, 163, 184, 0.16);
  opacity: 0.65;
}

/* 范围内 5 级强度色阶（参考截图青钴蓝序列） */
.level-0 {
  background: rgba(148, 163, 184, 0.24);
}
.level-1 {
  background: #cbe6ff;
}
.level-2 {
  background: #78c2ff;
}
.level-3 {
  background: #1e88ff;
}
.level-4 {
  background: #004b99;
}

:global(:root[data-theme='dark'] .contrib-card .contrib-cell.is-outside) {
  background: rgba(148, 163, 184, 0.09);
  opacity: 0.55;
}
:global(:root[data-theme='dark'] .contrib-card .contrib-cell.level-0) {
  background: rgba(148, 163, 184, 0.16);
}
:global(:root[data-theme='dark'] .contrib-card .contrib-cell.level-1) {
  background: rgba(56, 189, 248, 0.24);
}
:global(:root[data-theme='dark'] .contrib-card .contrib-cell.level-2) {
  background: rgba(59, 130, 246, 0.52);
}
:global(:root[data-theme='dark'] .contrib-card .contrib-cell.level-3) {
  background: #2563eb;
}
:global(:root[data-theme='dark'] .contrib-card .contrib-cell.level-4) {
  background: #38bdf8;
}

.contrib-tooltip {
  position: absolute;
  z-index: 15;
  transform: translate(-50%, -100%);
  padding: 6px 11px;
  border-radius: 10px;
  border: 1px solid var(--fg-popover-border);
  background: var(--fg-popover-bg);
  box-shadow: 0 10px 26px rgba(15, 23, 42, 0.18);
  backdrop-filter: blur(18px);
  -webkit-backdrop-filter: blur(18px);
  pointer-events: none;
  white-space: nowrap;
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 1px;
}

.contrib-tooltip strong {
  font-size: 12px;
  font-weight: 700;
  color: var(--fg-text-main);
  font-variant-numeric: tabular-nums;
}

.contrib-tooltip span {
  font-size: 11px;
  color: var(--fg-text-muted);
  font-variant-numeric: tabular-nums;
}

.contrib-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
  flex-wrap: wrap;
  padding-top: 6px;
  border-top: 1px solid var(--fg-card-border);
}

.contrib-streaks {
  display: flex;
  align-items: center;
  gap: 10px;
  flex-wrap: wrap;
}

.contrib-streak-tile {
  display: inline-flex;
  align-items: baseline;
  gap: 7px;
  padding: 6px 12px;
  border-radius: 10px;
  border: 1px solid var(--fg-card-border);
  background: var(--fg-card-bg);
}

.contrib-streak-tile span {
  font-size: 12px;
  color: var(--fg-text-muted);
}

.contrib-streak-tile strong {
  font-size: 13.5px;
  font-weight: 750;
  color: var(--fg-text-main);
  font-variant-numeric: tabular-nums;
}

.contrib-streak-tile small {
  margin-left: 4px;
  font-size: 11px;
  font-weight: 500;
  color: var(--fg-accent);
}

.contrib-legend {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  font-size: 11.5px;
  color: var(--fg-text-muted);
}

.contrib-legend .contrib-cell {
  width: 12px;
  height: 12px;
  min-width: 12px;
  border-radius: 3px;
  cursor: default;
}

.contrib-legend .contrib-cell:hover {
  transform: none;
  box-shadow: none;
}

.contrib-tip-enter-active,
.contrib-tip-leave-active {
  transition: opacity 110ms ease, transform 110ms ease;
}

.contrib-tip-enter-from,
.contrib-tip-leave-to {
  opacity: 0;
  transform: translate(-50%, calc(-100% + 4px));
}

@media (max-width: 720px) {
  .contrib-card__head {
    flex-wrap: wrap;
  }

  .contrib-card__title-group {
    flex: 1 1 100%;
  }

  .contrib-span-tabs {
    flex: 0 0 auto;
  }

  .contrib-span-tab {
    padding-inline: 4px;
  }
}

@media (prefers-reduced-motion: reduce) {
  .contrib-cell,
  .contrib-card,
  .contrib-tip-enter-active,
  .contrib-tip-leave-active {
    transition: none;
    animation: none;
  }
}
</style>
