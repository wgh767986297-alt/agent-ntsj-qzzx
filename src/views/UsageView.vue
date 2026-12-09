<template>
  <main class="usage-page">
    <div class="usage-ambient-grid" aria-hidden="true"></div>

    <div class="usage-container">
      <!-- 顶部导航与时间筛选栏 -->
      <header class="usage-topbar">
        <div class="usage-topbar__left">
          <button
            type="button"
            class="usage-back-btn"
            @click="router.push('/')"
          >
            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
              <path d="M19 12H5M12 19l-7-7 7-7" />
            </svg>
            <span>返回问答</span>
          </button>

          <div class="usage-title-wrap">
            <div class="usage-title-row">
              <h1>我的用量</h1>
            </div>
            <p class="usage-subtitle">
              统计周期 {{ range.start_date }} 至 {{ range.end_date }} · 个人 Token 消耗与模型分布
            </p>
          </div>
        </div>

        <div class="usage-topbar__right">
          <div class="usage-period-group" role="tablist" aria-label="时间范围">
            <button
              v-for="item in periodOptions"
              :key="item.value"
              type="button"
              role="tab"
              class="usage-period-btn"
              :class="{ 'usage-period-btn--active': period === item.value }"
              :aria-selected="period === item.value"
              @click="period = item.value"
            >
              {{ item.label }}
            </button>
          </div>

          <el-date-picker
            v-if="period === 'custom'"
            v-model="customRange"
            class="usage-date-picker"
            type="daterange"
            value-format="YYYY-MM-DD"
            range-separator="至"
            start-placeholder="开始日期"
            end-placeholder="结束日期"
          />

        </div>
      </header>

      <!-- 错误提示 -->
      <div v-if="error" class="usage-error-banner" role="alert">
        <div class="usage-error-banner__text">
          <strong>数据加载失败</strong>
          <span>{{ error }}</span>
        </div>
        <button type="button" class="usage-error-banner__retry" @click="reload">
          重试
        </button>
      </div>

      <!-- 初次加载骨架屏 -->
      <div v-if="loading && !data" class="usage-skeleton" aria-busy="true" aria-label="正在加载用量数据">
        <div class="usage-skeleton-kpis">
          <div v-for="idx in 4" :key="idx" class="usage-skeleton-card"></div>
        </div>
        <div class="usage-skeleton-charts">
          <div class="usage-skeleton-panel usage-skeleton-panel--wide"></div>
          <div class="usage-skeleton-panel"></div>
        </div>
      </div>

      <!-- 主内容区 -->
      <div v-else-if="data" class="usage-content" :class="{ 'usage-content--refreshing': loading }">
        <!-- KPI 指标卡组 -->
        <section class="usage-kpi-grid" aria-label="核心用量概览">
          <article class="usage-kpi-card usage-kpi-card--primary">
            <div class="usage-kpi-card__head">
              <span class="usage-kpi-card__label">总 Token 消耗</span>
            </div>
            <div class="usage-kpi-card__value">{{ formatInt(data.totals.total_tokens) }}</div>
            <div class="usage-split-bar" aria-hidden="true">
              <span class="usage-split-bar__input" :style="{ width: `${inputRatio}%` }"></span>
              <span class="usage-split-bar__output" :style="{ width: `${outputRatio}%` }"></span>
            </div>
            <div class="usage-kpi-card__foot">
              <span>输入 {{ formatCompact(data.totals.prompt_tokens) }} ({{ formatPercent(data.totals.prompt_tokens, data.totals.total_tokens) }})</span>
              <span>输出 {{ formatCompact(data.totals.completion_tokens) }}</span>
            </div>
          </article>

          <article class="usage-kpi-card">
            <div class="usage-kpi-card__head">
              <span class="usage-kpi-card__label">提问次数</span>
            </div>
            <div class="usage-kpi-card__value">{{ formatInt(data.totals.requests) }}</div>
            <div class="usage-kpi-chips">
              <span class="usage-chip">模型轮次 {{ formatInt(data.totals.llm_calls) }}</span>
              <span class="usage-chip">工具调用 {{ formatInt(data.totals.tool_calls) }}</span>
            </div>
          </article>

          <article class="usage-kpi-card">
            <div class="usage-kpi-card__head">
              <span class="usage-kpi-card__label">单次平均 Token</span>
            </div>
            <div class="usage-kpi-card__value">{{ formatInt(data.totals.avg_tokens_per_request) }}</div>
            <div class="usage-kpi-card__foot">
              <span>平均耗时 {{ avgElapsedText }}</span>
              <span v-if="data.totals.cached_tokens > 0">缓存 {{ formatCompact(data.totals.cached_tokens) }}</span>
            </div>
          </article>

          <article class="usage-kpi-card">
            <div class="usage-kpi-card__head">
              <span class="usage-kpi-card__label">全站用量排名</span>
            </div>
            <div class="usage-kpi-card__value">
              {{ data.rank ? `第 ${data.rank.rank} 名` : '暂无排名' }}
            </div>
            <template v-if="data.rank">
              <div class="usage-rank-track" aria-hidden="true">
                <span class="usage-rank-track__fill" :style="{ width: `${Math.min(100, Math.max(4, data.rank.percentile))}%` }"></span>
              </div>
              <div class="usage-kpi-card__foot">
                <span>超过 {{ data.rank.percentile }}% 用户</span>
                <span>共 {{ data.rank.total_users }} 人</span>
              </div>
            </template>
            <div v-else class="usage-kpi-card__foot">
              <span>{{ data.totals.last_active_at ? `最近活跃 ${data.totals.last_active_at}` : '所选区间暂无调用' }}</span>
            </div>
          </article>
        </section>

        <!-- Bento 图表区：每日趋势 + 模型分布 -->
        <section class="usage-bento-grid">
          <UsageTrendChart
            class="usage-bento-trend"
            :days="days"
            title="每日用量趋势"
            subtitle="悬停任意日期查看输入/输出 Token 与提问详情"
          />
          <UsageModelBreakdown
            class="usage-bento-model"
            :models="data.by_model"
            title="模型用量分布"
            subtitle="按模型统计 Token 消耗占比"
          />
        </section>

        <!-- AI 活跃热力图（BoardUI 风格矩阵） -->
        <UsageActivityHeatmap
          title="个人活跃热力图"
          :loader="loadHeatmapDays"
          :refresh-trigger="heatmapRefreshKey"
        />

        <!-- 每日消耗明细表 -->
        <section class="usage-card usage-table-card">
          <header class="usage-table-card__head">
            <div>
              <h2>每日用量明细</h2>
              <p>共 {{ visibleDays.length }} 天记录 · 展示输入/输出 Token 结构与提问频次</p>
            </div>

            <label class="usage-active-filter">
              <input v-model="hideZeroDays" type="checkbox" />
              <span>仅显示有调用日期</span>
            </label>
          </header>

          <el-table
            :data="visibleDays"
            class="usage-table"
            empty-text="所选时间暂无记录"
            max-height="380"
          >
            <el-table-column prop="day" label="日期" min-width="125">
              <template #default="{ row }">
                <span class="usage-mono">{{ row.day }}</span>
              </template>
            </el-table-column>
            <el-table-column label="提问次数" width="110" align="right">
              <template #default="{ row }">
                <span class="usage-num">{{ formatInt(row.requests) }}</span>
              </template>
            </el-table-column>
            <el-table-column label="输入 Token" min-width="130" align="right">
              <template #default="{ row }">
                <span class="usage-num usage-num--muted">{{ formatInt(row.prompt_tokens) }}</span>
              </template>
            </el-table-column>
            <el-table-column label="输出 Token" min-width="130" align="right">
              <template #default="{ row }">
                <span class="usage-num usage-num--muted">{{ formatInt(row.completion_tokens) }}</span>
              </template>
            </el-table-column>
            <el-table-column label="输入 / 输出占比" min-width="170">
              <template #default="{ row }">
                <div class="usage-row-bar" :title="`输入 ${formatPercent(row.prompt_tokens, row.total_tokens)}`">
                  <span
                    class="usage-row-bar__in"
                    :style="{ width: row.total_tokens ? `${(row.prompt_tokens / row.total_tokens) * 100}%` : '0%' }"
                  ></span>
                  <span
                    class="usage-row-bar__out"
                    :style="{ width: row.total_tokens ? `${(row.completion_tokens / row.total_tokens) * 100}%` : '0%' }"
                  ></span>
                </div>
              </template>
            </el-table-column>
            <el-table-column label="总 Token" min-width="140" align="right">
              <template #default="{ row }">
                <strong class="usage-num usage-num--strong">{{ formatInt(row.total_tokens) }}</strong>
              </template>
            </el-table-column>
          </el-table>
        </section>
      </div>
    </div>
  </main>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { usageApi, type UsageDay, type UsageMe, type UsageRange } from '@/api/usage'
import { getStoredUserProfile } from '@/utils/auth'
import UsageActivityHeatmap from '@/components/usage/UsageActivityHeatmap.vue'
import UsageModelBreakdown from '@/components/usage/UsageModelBreakdown.vue'
import UsageTrendChart from '@/components/usage/UsageTrendChart.vue'
import { formatCompact, formatDuration, formatInt, formatPercent } from '@/components/usage/usageFormat'

type PeriodType = 'today' | 'week' | 'month' | 'custom'

const router = useRouter()
const profile = getStoredUserProfile()
const usr = profile?.idCard || localStorage.getItem('login_id_card') || ''

const period = ref<PeriodType>('week')
const customRange = ref<[string, string] | null>(null)
const data = ref<UsageMe | null>(null)
const loading = ref(false)
const error = ref('')
const hideZeroDays = ref(false)

const periodOptions: { value: PeriodType; label: string }[] = [
  { value: 'today', label: '今天' },
  { value: 'week', label: '近 7 天' },
  { value: 'month', label: '近 30 天' },
  { value: 'custom', label: '自定义' },
]

const dateString = (date: Date) =>
  [
    date.getFullYear(),
    String(date.getMonth() + 1).padStart(2, '0'),
    String(date.getDate()).padStart(2, '0'),
  ].join('-')

const range = computed(() => {
  if (period.value === 'custom' && customRange.value) {
    return { start_date: customRange.value[0], end_date: customRange.value[1] }
  }
  const end = new Date()
  const start = new Date(end)
  start.setDate(start.getDate() - (period.value === 'month' ? 29 : period.value === 'week' ? 6 : 0))
  return { start_date: dateString(start), end_date: dateString(end) }
})

const days = computed<UsageDay[]>(() => {
  if (!data.value) return []
  const byDate = new Map(data.value.by_day.map((day) => [day.day, day]))
  const result: UsageDay[] = []
  const cursor = new Date(`${range.value.start_date}T12:00:00`)
  const end = new Date(`${range.value.end_date}T12:00:00`)
  for (; cursor <= end; cursor.setDate(cursor.getDate() + 1)) {
    const day = dateString(cursor)
    result.push(
      byDate.get(day) || {
        day,
        requests: 0,
        prompt_tokens: 0,
        completion_tokens: 0,
        total_tokens: 0,
      },
    )
  }
  return result
})

const visibleDays = computed(() => {
  const list = hideZeroDays.value
    ? days.value.filter((d) => d.total_tokens > 0 || d.requests > 0)
    : days.value
  return [...list].reverse()
})

const inputRatio = computed(() => {
  const total = data.value?.totals.total_tokens || 0
  if (!total) return 0
  return Math.round(((data.value?.totals.prompt_tokens || 0) / total) * 100)
})

const outputRatio = computed(() => {
  const total = data.value?.totals.total_tokens || 0
  if (!total) return 0
  return Math.max(0, 100 - inputRatio.value)
})

const avgElapsedText = computed(() => {
  const totals = data.value?.totals
  if (!totals || !totals.requests) return '0ms'
  return formatDuration(totals.elapsed_ms / totals.requests)
})

let requestId = 0
const heatmapRefreshKey = ref(0)

const loadHeatmapDays = async (heatmapRange: UsageRange): Promise<UsageDay[]> => {
  if (!usr) return []
  const result = await usageApi.me({
    ...heatmapRange,
    usr,
    username: profile?.name,
  })
  return result.by_day
}

const fetchUsage = async (dates: { start_date: string; end_date: string }) => {
  const current = ++requestId
  if (!usr) {
    data.value = null
    error.value = '当前账号缺少身份证号，无法查询个人用量'
    loading.value = false
    return
  }
  loading.value = true
  error.value = ''
  try {
    const result = await usageApi.me({
      ...dates,
      usr,
      username: profile?.name,
    })
    if (current === requestId) data.value = result
  } catch (reason) {
    if (current === requestId) {
      data.value = null
      error.value = reason instanceof Error ? reason.message : '用量查询失败'
    }
  } finally {
    if (current === requestId) loading.value = false
  }
}

const reload = () => {
  if (period.value === 'custom' && !customRange.value) return
  heatmapRefreshKey.value++
  void fetchUsage(range.value)
}

watch(
  range,
  (dates) => {
    if (period.value === 'custom' && !customRange.value) return
    void fetchUsage(dates)
  },
  { immediate: true },
)
</script>

<style scoped>
.usage-page {
  position: relative;
  height: 100%;
  overflow-y: auto;
  overflow-x: hidden;
  padding: 28px 28px 48px;
  background: var(--fg-bg-ambient, var(--app-bg-gradient));
  color: var(--fg-text-main);
}

.usage-ambient-grid {
  position: fixed;
  inset: 0;
  pointer-events: none;
  z-index: 0;
  background-image: radial-gradient(var(--fg-bg-dot, rgba(37, 99, 235, 0.07)) 1px, transparent 1px);
  background-size: 26px 26px;
  mask-image: radial-gradient(ellipse 86% 84% at 50% 35%, #000 35%, transparent 100%);
  -webkit-mask-image: radial-gradient(ellipse 86% 84% at 50% 35%, #000 35%, transparent 100%);
}

.usage-container {
  position: relative;
  z-index: 1;
  max-width: 1280px;
  margin: 0 auto;
  display: flex;
  flex-direction: column;
  gap: 20px;
}

.usage-topbar {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 16px;
  flex-wrap: wrap;
}

.usage-topbar__left {
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.usage-back-btn {
  align-self: flex-start;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 6px 12px 6px 10px;
  border-radius: 999px;
  border: 1px solid var(--fg-glass-border);
  background: var(--fg-glass-strong);
  color: var(--fg-text-sub);
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  backdrop-filter: blur(12px);
  transition:
    color 160ms ease,
    border-color 160ms ease,
    transform 160ms ease;
}

.usage-back-btn svg {
  width: 15px;
  height: 15px;
}

.usage-back-btn:hover {
  color: var(--fg-accent);
  border-color: var(--fg-glass-border-strong);
  transform: translateX(-2px);
}

.usage-title-row {
  display: flex;
  align-items: center;
  gap: 10px;
  flex-wrap: wrap;
}

.usage-title-row h1 {
  margin: 0;
  font-size: 28px;
  font-weight: 800;
  letter-spacing: -0.02em;
  color: var(--fg-text-main);
  line-height: 1.2;
}

.usage-subtitle {
  margin: 4px 0 0;
  font-size: 13px;
  color: var(--fg-text-muted);
  font-variant-numeric: tabular-nums;
}

.usage-topbar__right {
  display: flex;
  align-items: center;
  gap: 10px;
  flex-wrap: wrap;
  min-width: 0;
  max-width: 100%;
}

.usage-period-group {
  display: inline-flex;
  align-items: center;
  flex-shrink: 0;
  padding: 4px;
  border-radius: 999px;
  border: 1px solid var(--fg-glass-border);
  background: var(--fg-glass-strong);
  backdrop-filter: blur(14px);
}

.usage-period-btn {
  flex-shrink: 0;
  white-space: nowrap;
  border: 0;
  padding: 6px 14px;
  border-radius: 999px;
  background: transparent;
  color: var(--fg-text-muted);
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  transition:
    color 160ms ease,
    background-color 160ms ease,
    box-shadow 160ms ease;
}

.usage-period-btn:hover {
  color: var(--fg-text-main);
}

.usage-period-btn--active {
  color: #ffffff;
  background: var(--fg-accent);
  box-shadow: 0 6px 16px var(--fg-accent-glow);
}

.usage-date-picker {
  width: min(260px, 100%);
  max-width: 100%;
}

.usage-error-banner {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
  padding: 14px 18px;
  border-radius: 14px;
  border: 1px solid rgba(239, 68, 68, 0.35);
  background: rgba(239, 68, 68, 0.08);
  color: var(--app-danger);
}

.usage-error-banner__text {
  display: flex;
  flex-direction: column;
  gap: 2px;
  font-size: 13px;
}

.usage-error-banner__retry {
  border: 1px solid rgba(239, 68, 68, 0.4);
  background: var(--fg-glass-strong);
  color: var(--app-danger);
  padding: 6px 14px;
  border-radius: 999px;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
}

.usage-content {
  display: flex;
  flex-direction: column;
  gap: 18px;
  transition: opacity 180ms ease;
}

.usage-content--refreshing {
  opacity: 0.65;
  pointer-events: none;
}

.usage-kpi-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 16px;
}

.usage-kpi-card {
  position: relative;
  padding: 20px 22px;
  border-radius: 20px;
  border: 1px solid var(--fg-glass-border);
  background: var(--fg-glass-bg);
  box-shadow: var(--fg-glass-shadow);
  backdrop-filter: blur(20px) saturate(140%);
  -webkit-backdrop-filter: blur(20px) saturate(140%);
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  gap: 10px;
  animation: usageCardIn 380ms cubic-bezier(0.22, 1, 0.36, 1) both;
  transition:
    transform 180ms cubic-bezier(0.22, 1, 0.36, 1),
    border-color 180ms ease;
}

.usage-kpi-card:nth-child(2) { animation-delay: 45ms; }
.usage-kpi-card:nth-child(3) { animation-delay: 90ms; }
.usage-kpi-card:nth-child(4) { animation-delay: 135ms; }

.usage-kpi-card:hover {
  transform: translateY(-2px);
  border-color: var(--fg-glass-border-strong);
}

.usage-kpi-card--primary::after {
  content: '';
  position: absolute;
  inset: 0;
  border-radius: inherit;
  pointer-events: none;
  background: linear-gradient(135deg, var(--fg-accent-soft) 0%, transparent 55%);
}

.usage-kpi-card__head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.usage-kpi-card__label {
  font-size: 13px;
  font-weight: 600;
  color: var(--fg-text-muted);
}

.usage-kpi-card__value {
  font-size: 29px;
  font-weight: 800;
  letter-spacing: -0.025em;
  line-height: 1.15;
  color: var(--fg-text-main);
  font-variant-numeric: tabular-nums;
}

.usage-split-bar {
  display: flex;
  gap: 3px;
  height: 6px;
  border-radius: 999px;
  overflow: hidden;
  background: var(--fg-accent-soft);
}

.usage-split-bar__input {
  background: #3b82f6;
  border-radius: 999px;
  transition: width 320ms ease;
}

.usage-split-bar__output {
  background: #06b6d4;
  border-radius: 999px;
  transition: width 320ms ease;
}

.usage-rank-track {
  height: 6px;
  border-radius: 999px;
  background: var(--fg-accent-soft);
  overflow: hidden;
}

.usage-rank-track__fill {
  display: block;
  height: 100%;
  border-radius: 999px;
  background: linear-gradient(90deg, var(--fg-accent) 0%, var(--fg-accent-2) 100%);
  transition: width 360ms cubic-bezier(0.22, 1, 0.36, 1);
}

.usage-kpi-card__foot {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  font-size: 12px;
  color: var(--fg-text-muted);
  font-variant-numeric: tabular-nums;
}

.usage-kpi-chips {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}

.usage-chip {
  padding: 4px 10px;
  border-radius: 999px;
  border: 1px solid var(--fg-card-border);
  background: var(--fg-card-bg);
  font-size: 12px;
  font-weight: 600;
  color: var(--fg-text-sub);
  font-variant-numeric: tabular-nums;
}

.usage-bento-grid {
  display: grid;
  grid-template-columns: repeat(12, minmax(0, 1fr));
  gap: 16px;
  align-items: stretch;
}

.usage-bento-trend {
  grid-column: span 8;
}

.usage-bento-model {
  grid-column: span 4;
}

.usage-card {
  padding: 22px 24px;
  border-radius: 20px;
  border: 1px solid var(--fg-glass-border);
  background: var(--fg-glass-bg);
  box-shadow: var(--fg-glass-shadow);
  backdrop-filter: blur(20px) saturate(140%);
  -webkit-backdrop-filter: blur(20px) saturate(140%);
}

.usage-table-card__head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  flex-wrap: wrap;
  margin-bottom: 14px;
}

.usage-table-card__head h2 {
  margin: 0;
  font-size: 16px;
  font-weight: 700;
  color: var(--fg-text-main);
}

.usage-table-card__head p {
  margin: 4px 0 0;
  font-size: 12.5px;
  color: var(--fg-text-muted);
}

.usage-active-filter {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  padding: 6px 12px;
  border-radius: 999px;
  border: 1px solid var(--fg-card-border);
  background: var(--fg-card-bg);
  font-size: 12.5px;
  font-weight: 600;
  color: var(--fg-text-sub);
  cursor: pointer;
  user-select: none;
}

.usage-active-filter input {
  accent-color: var(--fg-accent);
  cursor: pointer;
}

.usage-table {
  --el-table-bg-color: transparent;
  --el-table-tr-bg-color: transparent;
  --el-table-header-bg-color: var(--fg-card-bg);
  --el-table-row-hover-bg-color: var(--fg-accent-soft);
  --el-table-border-color: var(--fg-card-border);
  --el-table-text-color: var(--fg-text-sub);
  --el-table-header-text-color: var(--fg-text-muted);
  border-radius: 14px;
  overflow: hidden;
}

.usage-table :deep(th.el-table__cell) {
  background: var(--fg-card-bg);
  font-weight: 650;
  font-size: 12.5px;
}

.usage-mono {
  font-family: ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, monospace;
  font-size: 12.5px;
  color: var(--fg-text-main);
}

.usage-num {
  font-variant-numeric: tabular-nums;
}

.usage-num--muted {
  color: var(--fg-text-muted);
}

.usage-num--strong {
  font-weight: 700;
  color: var(--fg-text-main);
}

.usage-row-bar {
  display: flex;
  gap: 2px;
  height: 6px;
  width: 100%;
  border-radius: 999px;
  background: var(--fg-accent-soft);
  overflow: hidden;
}

.usage-row-bar__in {
  background: #3b82f6;
}

.usage-row-bar__out {
  background: #06b6d4;
}

/* 骨架屏 */
.usage-skeleton {
  display: flex;
  flex-direction: column;
  gap: 16px;
}

.usage-skeleton-kpis {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 16px;
}

.usage-skeleton-charts {
  display: grid;
  grid-template-columns: repeat(12, minmax(0, 1fr));
  gap: 16px;
}

.usage-skeleton-card,
.usage-skeleton-panel {
  border-radius: 20px;
  border: 1px solid var(--fg-glass-border);
  background: var(--fg-glass-bg);
  position: relative;
  overflow: hidden;
}

.usage-skeleton-card {
  height: 132px;
}

.usage-skeleton-panel {
  grid-column: span 4;
  height: 360px;
}

.usage-skeleton-panel--wide {
  grid-column: span 8;
}

.usage-skeleton-card::after,
.usage-skeleton-panel::after {
  content: '';
  position: absolute;
  inset: 0;
  background: linear-gradient(90deg, transparent, var(--app-skeleton-shimmer, rgba(255, 255, 255, 0.35)), transparent);
  animation: usageShimmer 1.4s infinite;
}

@keyframes usageShimmer {
  from { transform: translateX(-100%); }
  to { transform: translateX(100%); }
}

@keyframes usageCardIn {
  from {
    opacity: 0;
    transform: translateY(10px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}

@media (max-width: 1080px) {
  .usage-kpi-grid,
  .usage-skeleton-kpis {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .usage-bento-trend,
  .usage-bento-model,
  .usage-skeleton-panel,
  .usage-skeleton-panel--wide {
    grid-column: span 12;
  }
}

@media (max-width: 640px) {
  .usage-page {
    padding: 16px 14px 36px;
  }

  .usage-kpi-grid,
  .usage-skeleton-kpis {
    grid-template-columns: 1fr;
  }

  .usage-card {
    padding: 16px;
  }

  .usage-period-group {
    width: 100%;
    justify-content: space-between;
  }

  .usage-period-btn {
    flex: 1;
    padding: 6px 8px;
    font-size: 12px;
  }
}

@media (prefers-reduced-motion: reduce) {
  .usage-kpi-card,
  .usage-skeleton-card::after,
  .usage-skeleton-panel::after {
    animation: none;
  }
  .usage-kpi-card,
  .usage-back-btn {
    transition: none;
  }
}
</style>
