<template>
  <div class="admin-usage">
    <!-- 顶部栏 -->
    <header class="admin-usage-header">
      <div class="admin-usage-header__left">
        <div class="admin-usage-title-row">
          <span class="admin-usage-title-icon" aria-hidden="true">
            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.85" stroke-linecap="round" stroke-linejoin="round">
              <path d="M3 3v18h18" />
              <rect x="7" y="10" width="3" height="7" rx="1" />
              <rect x="12" y="6" width="3" height="11" rx="1" />
              <rect x="17" y="13" width="3" height="4" rx="1" />
            </svg>
          </span>
          <div>
            <div class="admin-usage-title-line">
              <h1>用量统计</h1>
              <span v-if="demoMode" class="admin-usage-demo-pill">演示数据</span>
              <button
                v-if="isAdmin && demoEnabled"
                type="button"
                class="admin-usage-mode-btn"
                @click="toggleDemo"
              >
                {{ demoMode ? '切换真实用量' : '查看演示数据' }}
              </button>
            </div>
            <p class="admin-usage-subtitle">
              全平台 Token 消耗、模型负载与用户活跃分析 · {{ dates[0] }} 至 {{ dates[1] }}
            </p>
          </div>
        </div>
      </div>

      <div class="admin-usage-filters">
        <div class="admin-usage-presets" role="group" aria-label="快捷时间范围">
          <button
            v-for="preset in datePresets"
            :key="preset.key"
            type="button"
            class="admin-usage-preset-btn"
            :class="{ 'admin-usage-preset-btn--active': activePreset === preset.key }"
            @click="applyDatePreset(preset.days)"
          >
            {{ preset.label }}
          </button>
        </div>

        <el-date-picker
          v-model="dates"
          class="admin-usage-date-picker"
          type="daterange"
          value-format="YYYY-MM-DD"
          range-separator="至"
          start-placeholder="开始日期"
          end-placeholder="结束日期"
          @change="reload"
        />

        <button
          type="button"
          class="admin-usage-refresh-btn"
          :disabled="loading"
          @click="reload"
        >
          <svg
            viewBox="0 0 24 24"
            fill="none"
            stroke="currentColor"
            stroke-width="2"
            stroke-linecap="round"
            stroke-linejoin="round"
            :class="{ 'is-spinning': loading }"
            aria-hidden="true"
          >
            <path d="M21 12a9 9 0 1 1-2.64-6.36" />
            <path d="M21 3v6h-6" />
          </svg>
          <span>刷新</span>
        </button>

        <UsageThemeToggle />
      </div>
    </header>

    <!-- 错误横幅 -->
    <div v-if="error" class="admin-usage-error" role="alert">
      <div class="admin-usage-error__body">
        <strong>统计加载失败</strong>
        <span>{{ error }}</span>
      </div>
      <button type="button" class="admin-usage-error__btn" @click="reload">重试</button>
    </div>

    <!-- 骨架屏 -->
    <div v-if="loading && !overview" class="admin-usage-skeleton" aria-busy="true">
      <div class="admin-usage-skeleton__kpis">
        <div v-for="idx in 5" :key="idx" class="admin-usage-skeleton__card"></div>
      </div>
      <div class="admin-usage-skeleton__charts">
        <div class="admin-usage-skeleton__panel admin-usage-skeleton__panel--wide"></div>
        <div class="admin-usage-skeleton__panel"></div>
      </div>
    </div>

    <!-- 主仪表盘 -->
    <div v-else class="admin-usage-body" :class="{ 'admin-usage-body--refreshing': loading }">
      <template v-if="overview">
        <!-- 5 项平台 KPI 卡片 -->
        <section class="admin-usage-metrics" aria-label="平台用量总览">
          <article class="admin-kpi-card admin-kpi-card--accent">
            <div class="admin-kpi-card__top">
              <span>总 Token</span>
              <span class="admin-kpi-card__icon" aria-hidden="true">
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.85" stroke-linecap="round" stroke-linejoin="round">
                  <path d="M13 2L3 14h9l-1 8 10-12h-9l1-8z" />
                </svg>
              </span>
            </div>
            <strong>{{ formatInt(overview.totals.total_tokens) }}</strong>
            <div class="admin-kpi-split" aria-hidden="true">
              <span class="admin-kpi-split__in" :style="{ width: `${platformInputPct}%` }"></span>
              <span class="admin-kpi-split__out" :style="{ width: `${100 - platformInputPct}%` }"></span>
            </div>
            <div class="admin-kpi-card__sub">
              <span>输入 {{ formatCompact(overview.totals.prompt_tokens) }} ({{ platformInputPct }}%)</span>
              <span>输出 {{ formatCompact(overview.totals.completion_tokens) }}</span>
            </div>
          </article>

          <article class="admin-kpi-card">
            <div class="admin-kpi-card__top">
              <span>提问次数</span>
              <span class="admin-kpi-card__icon" aria-hidden="true">
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.85" stroke-linecap="round" stroke-linejoin="round">
                  <path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z" />
                </svg>
              </span>
            </div>
            <strong>{{ formatInt(overview.totals.requests) }}</strong>
            <div class="admin-kpi-card__sub">
              <span>单次平均 {{ formatInt(overview.totals.avg_tokens_per_request) }} Token</span>
            </div>
          </article>

          <article class="admin-kpi-card">
            <div class="admin-kpi-card__top">
              <span>活跃用户</span>
              <span class="admin-kpi-card__icon" aria-hidden="true">
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.85" stroke-linecap="round" stroke-linejoin="round">
                  <path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2" />
                  <circle cx="9" cy="7" r="4" />
                  <path d="M22 21v-2a4 4 0 0 0-3-3.87" />
                  <path d="M16 3.13a4 4 0 0 1 0 7.75" />
                </svg>
              </span>
            </div>
            <strong>{{ formatInt(overview.totals.users) }}</strong>
            <div class="admin-kpi-card__sub">
              <span>人均提问 {{ avgRequestsPerUser }} 次</span>
            </div>
          </article>

          <article class="admin-kpi-card">
            <div class="admin-kpi-card__top">
              <span>大模型轮次</span>
              <span class="admin-kpi-card__icon" aria-hidden="true">
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.85" stroke-linecap="round" stroke-linejoin="round">
                  <rect x="4" y="4" width="16" height="16" rx="2" />
                  <rect x="9" y="9" width="6" height="6" />
                  <path d="M9 1v3M15 1v3M9 20v3M15 20v3M20 9h3M20 14h3M1 9h3M1 14h3" />
                </svg>
              </span>
            </div>
            <strong>{{ formatInt(overview.totals.llm_calls) }}</strong>
            <div class="admin-kpi-card__sub">
              <span>平均 {{ callsPerRequest }} 轮 / 次提问</span>
            </div>
          </article>

          <article class="admin-kpi-card">
            <div class="admin-kpi-card__top">
              <span>工具调用</span>
              <span class="admin-kpi-card__icon" aria-hidden="true">
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.85" stroke-linecap="round" stroke-linejoin="round">
                  <path d="M14.7 6.3a1 1 0 0 0 0 1.4l1.6 1.6a1 1 0 0 0 1.4 0l3.77-3.77a6 6 0 0 1-7.94 7.94l-6.91 6.91a2.12 2.12 0 0 1-3-3l6.91-6.91a6 6 0 0 1 7.94-7.94l-3.76 3.76z" />
                </svg>
              </span>
            </div>
            <strong>{{ formatInt(overview.totals.tool_calls) }}</strong>
            <div class="admin-kpi-card__sub">
              <span>累计耗时 {{ formatDuration(overview.totals.elapsed_ms) }}</span>
            </div>
          </article>
        </section>

        <!-- Bento 图表行：每日趋势 + 模型分布 -->
        <section class="admin-usage-bento">
          <UsageTrendChart
            class="admin-usage-bento__trend"
            :days="filledOverviewDays"
            title="全平台每日趋势"
            subtitle="支持切换总 Token、输入/输出柱状对比与提问次数"
          />
          <UsageModelBreakdown
            class="admin-usage-bento__model"
            :models="overview.by_model"
            title="模型用量分布"
            subtitle="平台各模型 Token 消耗占比"
          />
        </section>

        <!-- 全平台活跃热力图（BoardUI 风格矩阵） -->
        <UsageActivityHeatmap
          title="全平台活跃热力图"
          :loader="loadHeatmapDays"
          :refresh-trigger="heatmapRefreshKey"
        />

        <!-- Top 用户占比 + 全维度排行榜 -->
        <section class="admin-usage-bento admin-usage-bento--equal">
          <section class="admin-glass-panel admin-usage-bento__top">
            <header class="admin-panel-head">
              <div>
                <h2>Top 活跃用户</h2>
                <p>消耗占全平台比例 · 点击用户查看调用明细</p>
              </div>
              <span class="admin-pill-badge">Top {{ overview.top_users.length }}</span>
            </header>

            <div v-if="!overview.top_users.length" class="admin-empty-block">暂无用户消耗记录</div>
            <ul v-else class="admin-rank-list">
              <li
                v-for="user in overview.top_users"
                :key="`top-${user.usr}`"
                class="admin-rank-item"
                role="button"
                tabindex="0"
                @click="openDetail(user.usr, user.username)"
                @keyup.enter="openDetail(user.usr, user.username)"
              >
                <div class="admin-rank-item__left">
                  <span class="admin-rank-medal" :class="`admin-rank-medal--${user.rank}`">
                    {{ user.rank }}
                  </span>
                  <div class="admin-rank-user">
                    <strong>{{ user.username || '未命名用户' }}</strong>
                    <span>{{ formatInt(user.requests) }} 次提问 · 占全平台 {{ formatPercent(user.total_tokens, overview.totals.total_tokens) }}</span>
                  </div>
                </div>
                <div class="admin-rank-item__right">
                  <strong>{{ formatInt(user.total_tokens) }}</strong>
                  <span>Token</span>
                </div>
                <div class="admin-rank-item__bar" aria-hidden="true">
                  <span :style="{ width: `${topUserBarWidth(user.total_tokens)}%` }"></span>
                </div>
              </li>
            </ul>
          </section>

          <section class="admin-glass-panel admin-usage-bento__board">
            <header class="admin-panel-head">
              <div>
                <h2>多维度排行榜</h2>
                <p>按选定指标展示前 20 名用户 · 点击可下钻明细</p>
              </div>
              <el-select
                v-model="rankBy"
                aria-label="排行指标"
                style="width: 146px"
                @change="loadRanking"
              >
                <el-option
                  v-for="option in sortOptions"
                  :key="option.value"
                  :label="option.label"
                  :value="option.value"
                />
              </el-select>
            </header>

            <div v-if="!ranking.length" class="admin-empty-block">暂无排行数据</div>
            <ul v-else class="admin-board-list">
              <li
                v-for="row in ranking"
                :key="`rank-${row.usr}-${row.rank}`"
                class="admin-board-row"
                role="button"
                tabindex="0"
                @click="openDetail(row.usr, row.username)"
                @keyup.enter="openDetail(row.usr, row.username)"
              >
                <span class="admin-rank-medal admin-rank-medal--sm" :class="`admin-rank-medal--${row.rank}`">
                  {{ row.rank }}
                </span>
                <div class="admin-board-row__info">
                  <div class="admin-board-row__name">
                    <strong>{{ row.username || '未命名' }}</strong>
                    <code>{{ row.usr }}</code>
                  </div>
                  <div class="admin-board-row__track" aria-hidden="true">
                    <span :style="{ width: `${rankingBarWidth(row.value)}%` }"></span>
                  </div>
                </div>
                <div class="admin-board-row__val">
                  {{ rankBy === 'elapsed_ms' ? formatDuration(row.value) : formatInt(row.value) }}
                </div>
              </li>
            </ul>
          </section>
        </section>
      </template>

      <!-- 用户用量明细检索表 -->
      <section class="admin-glass-panel admin-usage-table-panel">
        <header class="admin-table-toolbar">
          <div class="admin-table-toolbar__title">
            <h2>用户用量明细</h2>
            <p v-if="summary">
              筛选汇总：<strong>{{ formatInt(summary.totals.users) }}</strong> 人 ·
              <strong>{{ formatInt(summary.totals.requests) }}</strong> 次提问 ·
              <strong>{{ formatInt(summary.totals.total_tokens) }}</strong> Token
            </p>
          </div>

          <div class="admin-table-toolbar__controls">
            <el-input
              v-model="keyword"
              placeholder="搜索姓名或身份证号"
              clearable
              style="width: 230px"
              @keyup.enter="search"
              @clear="search"
            />
            <el-select
              v-model="sortBy"
              aria-label="排序指标"
              style="width: 146px"
              @change="search"
            >
              <el-option
                v-for="option in sortOptions"
                :key="option.value"
                :label="option.label"
                :value="option.value"
              />
            </el-select>
            <el-button type="primary" @click="search">查询</el-button>
          </div>
        </header>

        <el-table
          :data="summary?.items || []"
          class="admin-usage-table"
          empty-text="暂无匹配用户记录"
          max-height="440"
        >
          <el-table-column label="用户" min-width="130" fixed="left">
            <template #default="{ row }">
              <div class="admin-user-cell">
                <span class="admin-user-cell__avatar" aria-hidden="true">
                  {{ (row.username || row.usr || '?').slice(0, 1) }}
                </span>
                <strong>{{ row.username || '未命名' }}</strong>
              </div>
            </template>
          </el-table-column>
          <el-table-column label="身份证号" min-width="185">
            <template #default="{ row }">
              <code class="admin-mono">{{ row.usr }}</code>
            </template>
          </el-table-column>
          <el-table-column label="提问" width="84" align="right">
            <template #default="{ row }">
              <span class="admin-num">{{ formatInt(row.requests) }}</span>
            </template>
          </el-table-column>
          <el-table-column label="输入 / 输出结构" min-width="190">
            <template #default="{ row }">
              <div class="admin-io-cell">
                <div class="admin-io-cell__nums">
                  <span>{{ formatCompact(row.prompt_tokens) }}</span>
                  <span>{{ formatCompact(row.completion_tokens) }}</span>
                </div>
                <div class="admin-io-cell__bar" aria-hidden="true">
                  <span
                    class="in"
                    :style="{ width: row.total_tokens ? `${(row.prompt_tokens / row.total_tokens) * 100}%` : '0%' }"
                  ></span>
                  <span
                    class="out"
                    :style="{ width: row.total_tokens ? `${(row.completion_tokens / row.total_tokens) * 100}%` : '0%' }"
                  ></span>
                </div>
              </div>
            </template>
          </el-table-column>
          <el-table-column label="总 Token" min-width="120" align="right">
            <template #default="{ row }">
              <strong class="admin-num admin-num--strong">{{ formatInt(row.total_tokens) }}</strong>
            </template>
          </el-table-column>
          <el-table-column label="模型轮次" width="96" align="right">
            <template #default="{ row }">
              <span class="admin-num">{{ formatInt(row.llm_calls) }}</span>
            </template>
          </el-table-column>
          <el-table-column label="工具调用" width="96" align="right">
            <template #default="{ row }">
              <span class="admin-num">{{ formatInt(row.tool_calls) }}</span>
            </template>
          </el-table-column>
          <el-table-column label="累计耗时" width="106" align="right">
            <template #default="{ row }">
              <span class="admin-num admin-num--muted">{{ formatDuration(row.elapsed_ms) }}</span>
            </template>
          </el-table-column>
          <el-table-column label="最近使用" min-width="165">
            <template #default="{ row }">
              <span class="admin-mono admin-mono--muted">{{ row.last_active_at || '-' }}</span>
            </template>
          </el-table-column>
          <el-table-column label="操作" fixed="right" width="88" align="center">
            <template #default="{ row }">
              <el-button link type="primary" @click="openDetail(row.usr, row.username)">
                明细
              </el-button>
            </template>
          </el-table-column>
        </el-table>

        <div v-if="summary && summary.totals.users > pageSize" class="admin-pagination-wrap">
          <el-pagination
            v-model:current-page="page"
            :page-size="pageSize"
            :total="summary.totals.users"
            layout="total, prev, pager, next"
            @current-change="loadSummary"
          />
        </div>
      </section>
    </div>

    <!-- 用户调用明细抽屉 -->
    <el-drawer
      v-model="detailVisible"
      size="min(960px, 95vw)"
      class="admin-detail-drawer"
      :show-close="true"
    >
      <template #header>
        <div class="admin-drawer-header">
          <span class="admin-drawer-avatar" aria-hidden="true">
            {{ (detailName || detailUsr || '?').slice(0, 1) }}
          </span>
          <div>
            <h3>{{ detailName }} 的调用明细</h3>
            <p>{{ detailUsr }} · 统计区间 {{ dates[0] }} 至 {{ dates[1] }}</p>
          </div>
        </div>
      </template>

      <div v-if="detail" class="admin-drawer-summary">
        <div class="admin-drawer-stat">
          <span>总记录数</span>
          <strong>{{ formatInt(detail.total) }}</strong>
        </div>
        <div class="admin-drawer-stat">
          <span>当前页 Token</span>
          <strong>{{ formatInt(detailPageTokens) }}</strong>
        </div>
        <div class="admin-drawer-stat">
          <span>当前页平均耗时</span>
          <strong>{{ formatDuration(detailPageAvgElapsed) }}</strong>
        </div>
      </div>

      <el-table
        v-loading="detailLoading"
        :data="detail?.items || []"
        class="admin-usage-table"
        empty-text="该用户所选区间暂无调用记录"
      >
        <el-table-column label="时间" width="168">
          <template #default="{ row }">
            <span class="admin-mono">{{ row.created_at }}</span>
          </template>
        </el-table-column>
        <el-table-column label="会话 ID" min-width="150" show-overflow-tooltip>
          <template #default="{ row }">
            <code class="admin-mono admin-mono--muted">{{ row.session_id }}</code>
          </template>
        </el-table-column>
        <el-table-column label="模型" min-width="175" show-overflow-tooltip>
          <template #default="{ row }">
            <span class="admin-model-pill">{{ row.model }}</span>
          </template>
        </el-table-column>
        <el-table-column label="输入" width="88" align="right">
          <template #default="{ row }">
            <span class="admin-num admin-num--muted">{{ formatInt(row.prompt_tokens) }}</span>
          </template>
        </el-table-column>
        <el-table-column label="输出" width="88" align="right">
          <template #default="{ row }">
            <span class="admin-num admin-num--muted">{{ formatInt(row.completion_tokens) }}</span>
          </template>
        </el-table-column>
        <el-table-column label="总 Token" width="104" align="right">
          <template #default="{ row }">
            <strong class="admin-num">{{ formatInt(row.total_tokens) }}</strong>
          </template>
        </el-table-column>
        <el-table-column label="耗时" width="90" align="right">
          <template #default="{ row }">
            <span class="admin-num">{{ formatDuration(row.elapsed_ms) }}</span>
          </template>
        </el-table-column>
      </el-table>

      <div v-if="detail && detail.total > 20" class="admin-pagination-wrap">
        <el-pagination
          v-model:current-page="detailPage"
          :page-size="20"
          :total="detail.total"
          layout="total, prev, pager, next"
          @current-change="loadDetail"
        />
      </div>
    </el-drawer>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { isAdminAccount } from '@/utils/auth'
import {
  usageApi,
  type UsageDay,
  type UsageDetail,
  type UsageOverview,
  type UsageRange,
  type UsageRank,
  type UsageSort,
  type UsageSummary,
} from '@/api/usage'
import UsageActivityHeatmap from '@/components/usage/UsageActivityHeatmap.vue'
import UsageModelBreakdown from '@/components/usage/UsageModelBreakdown.vue'
import UsageThemeToggle from '@/components/usage/UsageThemeToggle.vue'
import UsageTrendChart from '@/components/usage/UsageTrendChart.vue'
import {
  formatCompact,
  formatDuration,
  formatInt,
  formatPercent,
} from '@/components/usage/usageFormat'

const route = useRoute()
const router = useRouter()
const isAdmin = isAdminAccount()
const demoEnabled = import.meta.env.DEV
const demoMode = computed(() => demoEnabled && route.query.demo === '1')
const getSource = async () =>
  import.meta.env.DEV && demoMode.value
    ? (await import('@/api/usageDemo')).usageDemoApi
    : usageApi

const toggleDemo = () =>
  router.replace({
    path: '/admin-management',
    query: { section: 'usage', ...(demoMode.value ? {} : { demo: '1' }) },
  })

const dateString = (date: Date) =>
  [
    date.getFullYear(),
    String(date.getMonth() + 1).padStart(2, '0'),
    String(date.getDate()).padStart(2, '0'),
  ].join('-')

const today = new Date()
const start = new Date(today)
start.setDate(start.getDate() - 29)
const dates = ref<[string, string]>([dateString(start), dateString(today)])
const range = () => ({ start_date: dates.value[0], end_date: dates.value[1] })

const datePresets = [
  { key: '1', label: '今天', days: 0 },
  { key: '7', label: '近 7 天', days: 6 },
  { key: '30', label: '近 30 天', days: 29 },
] as const

const activePreset = computed(() => {
  const todayStr = dateString(new Date())
  if (dates.value[1] !== todayStr) return ''
  for (const preset of datePresets) {
    const s = new Date()
    s.setDate(s.getDate() - preset.days)
    if (dates.value[0] === dateString(s)) return preset.key
  }
  return ''
})

const applyDatePreset = (offsetDays: number) => {
  const end = new Date()
  const begin = new Date(end)
  begin.setDate(begin.getDate() - offsetDays)
  dates.value = [dateString(begin), dateString(end)]
  void reload()
}

const sortOptions: { label: string; value: UsageSort }[] = [
  { label: '总 Token', value: 'total_tokens' },
  { label: '输入 Token', value: 'prompt_tokens' },
  { label: '输出 Token', value: 'completion_tokens' },
  { label: '提问次数', value: 'requests' },
  { label: '模型轮次', value: 'llm_calls' },
  { label: '工具调用', value: 'tool_calls' },
  { label: '累计耗时', value: 'elapsed_ms' },
]

const overview = ref<UsageOverview | null>(null)
const summary = ref<UsageSummary | null>(null)
const ranking = ref<UsageRank[]>([])
const keyword = ref('')
const appliedKeyword = ref('')
const sortBy = ref<UsageSort>('total_tokens')
const rankBy = ref<UsageSort>('total_tokens')
const page = ref(1)
const pageSize = 50
const loading = ref(false)
const error = ref('')

const detailVisible = ref(false)
const detailName = ref('')
const detailUsr = ref('')
const detailPage = ref(1)
const detail = ref<UsageDetail | null>(null)
const detailLoading = ref(false)

let generation = 0
let summaryRequest = 0
let rankingRequest = 0
let detailRequest = 0
const heatmapRefreshKey = ref(0)

const loadHeatmapDays = async (heatmapRange: UsageRange): Promise<UsageDay[]> => {
  const result = await (await getSource()).overview(heatmapRange)
  return result.by_day
}

const filledOverviewDays = computed<UsageDay[]>(() => {
  if (!overview.value) return []
  const byDate = new Map(overview.value.by_day.map((d) => [d.day, d]))
  const result: UsageDay[] = []
  const cursor = new Date(`${dates.value[0]}T12:00:00`)
  const end = new Date(`${dates.value[1]}T12:00:00`)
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

const platformInputPct = computed(() => {
  const totals = overview.value?.totals
  if (!totals || !totals.total_tokens) return 0
  return Math.round((totals.prompt_tokens / totals.total_tokens) * 100)
})

const avgRequestsPerUser = computed(() => {
  const totals = overview.value?.totals
  if (!totals || !totals.users) return '0'
  return (totals.requests / totals.users).toFixed(1).replace(/\.0$/, '')
})

const callsPerRequest = computed(() => {
  const totals = overview.value?.totals
  if (!totals || !totals.requests) return '0'
  return (totals.llm_calls / totals.requests).toFixed(1).replace(/\.0$/, '')
})

const topUserMaxTokens = computed(() =>
  Math.max(...(overview.value?.top_users.map((u) => u.total_tokens) || [0]), 1),
)

const topUserBarWidth = (tokens: number) =>
  Math.max(4, Math.round((tokens / topUserMaxTokens.value) * 100))

const rankingMaxValue = computed(() =>
  Math.max(...ranking.value.map((r) => r.value), 1),
)

const rankingBarWidth = (val: number) =>
  Math.max(4, Math.round((val / rankingMaxValue.value) * 100))

const detailPageTokens = computed(() =>
  detail.value?.items.reduce((acc, item) => acc + item.total_tokens, 0) ?? 0,
)

const detailPageAvgElapsed = computed(() => {
  const items = detail.value?.items || []
  if (!items.length) return 0
  return items.reduce((acc, item) => acc + item.elapsed_ms, 0) / items.length
})

const loadSummary = async () => {
  const current = generation
  const request = ++summaryRequest
  try {
    const result = await (await getSource()).summary({
      ...range(),
      keyword: appliedKeyword.value || undefined,
      by: sortBy.value,
      limit: pageSize,
      offset: (page.value - 1) * pageSize,
    })
    if (current === generation && request === summaryRequest) summary.value = result
  } catch (reason) {
    if (current === generation && request === summaryRequest) {
      error.value = reason instanceof Error ? reason.message : '用户用量查询失败'
    }
  }
}

const loadRanking = async () => {
  const current = generation
  const request = ++rankingRequest
  try {
    const result = await (await getSource()).ranking({ ...range(), by: rankBy.value, limit: 20 })
    if (current === generation && request === rankingRequest) ranking.value = result.items
  } catch (reason) {
    if (current === generation && request === rankingRequest) {
      error.value = reason instanceof Error ? reason.message : '排行榜查询失败'
    }
  }
}

const search = () => {
  appliedKeyword.value = keyword.value.trim()
  page.value = 1
  void loadSummary()
}

const reload = async () => {
  if (!dates.value?.[0] || !dates.value?.[1]) return
  heatmapRefreshKey.value++
  const current = ++generation
  loading.value = true
  error.value = ''
  page.value = 1
  try {
    const result = await (await getSource()).overview(range())
    if (current === generation) overview.value = result
  } catch (reason) {
    if (current === generation) {
      overview.value = null
      error.value = reason instanceof Error ? reason.message : '用量总览查询失败'
    }
  } finally {
    if (current === generation) loading.value = false
  }
  void loadSummary()
  void loadRanking()
}

const loadDetail = async () => {
  const request = ++detailRequest
  detailLoading.value = true
  try {
    const result = await (await getSource()).detail({
      ...range(),
      usr: detailUsr.value,
      page: detailPage.value,
      page_size: 20,
    })
    if (request === detailRequest) detail.value = result
  } catch (reason) {
    if (request === detailRequest) {
      error.value = reason instanceof Error ? reason.message : '明细查询失败'
    }
  } finally {
    if (request === detailRequest) detailLoading.value = false
  }
}

const openDetail = (usr: string, name: string) => {
  detailUsr.value = usr
  detailName.value = name || usr
  detailPage.value = 1
  detail.value = null
  detailVisible.value = true
  void loadDetail()
}

onMounted(reload)
watch(demoMode, reload)
</script>

<style scoped>
.admin-usage {
  height: 100%;
  overflow-y: auto;
  overflow-x: hidden;
  padding: 24px 28px 44px;
  color: var(--fg-text-main, var(--app-text));
}

.admin-usage-header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 16px;
  flex-wrap: wrap;
  margin-bottom: 20px;
}

.admin-usage-title-row {
  display: flex;
  align-items: center;
  gap: 14px;
}

.admin-usage-title-icon {
  width: 44px;
  height: 44px;
  border-radius: 14px;
  display: grid;
  place-items: center;
  flex-shrink: 0;
  color: var(--fg-accent);
  background: var(--fg-accent-soft);
  border: 1px solid var(--fg-glass-border);
}

.admin-usage-title-icon svg {
  width: 21px;
  height: 21px;
}

.admin-usage-title-line {
  display: flex;
  align-items: center;
  gap: 10px;
  flex-wrap: wrap;
}

.admin-usage-title-line h1 {
  margin: 0;
  font-size: 24px;
  font-weight: 800;
  letter-spacing: -0.02em;
  line-height: 1.2;
  color: var(--fg-text-main);
}

.admin-usage-demo-pill {
  padding: 3px 10px;
  border-radius: 999px;
  font-size: 12px;
  font-weight: 600;
  color: #d97706;
  background: rgba(245, 158, 11, 0.14);
  border: 1px solid rgba(245, 158, 11, 0.28);
}

.admin-usage-mode-btn {
  border: 0;
  background: transparent;
  padding: 4px 10px;
  border-radius: 8px;
  color: var(--fg-accent);
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  transition: background-color 150ms ease;
}

.admin-usage-mode-btn:hover {
  background: var(--fg-accent-soft);
}

.admin-usage-subtitle {
  margin: 4px 0 0;
  font-size: 13px;
  color: var(--fg-text-muted);
  font-variant-numeric: tabular-nums;
}

.admin-usage-filters {
  display: flex;
  align-items: center;
  gap: 10px;
  flex-wrap: wrap;
  min-width: 0;
  max-width: 100%;
}

.admin-usage-presets {
  display: inline-flex;
  align-items: center;
  flex-shrink: 0;
  padding: 3px;
  border-radius: 999px;
  border: 1px solid var(--fg-glass-border);
  background: var(--fg-glass-strong);
}

.admin-usage-preset-btn {
  flex-shrink: 0;
  white-space: nowrap;
  border: 0;
  padding: 6px 12px;
  border-radius: 999px;
  background: transparent;
  color: var(--fg-text-muted);
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  transition: color 150ms ease, background-color 150ms ease;
}

.admin-usage-preset-btn:hover {
  color: var(--fg-text-main);
}

.admin-usage-preset-btn--active {
  color: #ffffff;
  background: var(--fg-accent);
}

.admin-usage-date-picker {
  width: min(260px, 100%);
  max-width: 100%;
}

.admin-usage-refresh-btn {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  height: 36px;
  padding: 0 14px;
  border-radius: 999px;
  border: 1px solid var(--fg-glass-border);
  background: var(--fg-glass-strong);
  color: var(--fg-text-sub);
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  transition: border-color 160ms ease, color 160ms ease, transform 160ms ease;
}

.admin-usage-refresh-btn:hover:not(:disabled) {
  color: var(--fg-accent);
  border-color: var(--fg-glass-border-strong);
}

.admin-usage-refresh-btn:active:not(:disabled) {
  transform: scale(0.97);
}

.admin-usage-refresh-btn svg {
  width: 14px;
  height: 14px;
}

.admin-usage-refresh-btn svg.is-spinning {
  animation: adminSpin 0.9s linear infinite;
}

.admin-usage-error {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  margin-bottom: 18px;
  padding: 14px 18px;
  border-radius: 14px;
  border: 1px solid rgba(239, 68, 68, 0.35);
  background: rgba(239, 68, 68, 0.08);
  color: var(--app-danger);
}

.admin-usage-error__body {
  display: flex;
  flex-direction: column;
  gap: 2px;
  font-size: 13px;
}

.admin-usage-error__btn {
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

.admin-usage-body {
  display: flex;
  flex-direction: column;
  gap: 18px;
  transition: opacity 180ms ease;
}

.admin-usage-body--refreshing {
  opacity: 0.68;
}

.admin-usage-metrics {
  display: grid;
  grid-template-columns: repeat(5, minmax(0, 1fr));
  gap: 14px;
}

.admin-kpi-card {
  position: relative;
  padding: 18px 20px;
  border-radius: 18px;
  border: 1px solid var(--fg-glass-border);
  background: var(--fg-glass-bg);
  box-shadow: var(--fg-glass-shadow);
  backdrop-filter: blur(18px) saturate(140%);
  -webkit-backdrop-filter: blur(18px) saturate(140%);
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  gap: 10px;
  transition: transform 180ms cubic-bezier(0.22, 1, 0.36, 1), border-color 180ms ease;
}

.admin-kpi-card:hover {
  transform: translateY(-2px);
  border-color: var(--fg-glass-border-strong);
}

.admin-kpi-card--accent::after {
  content: '';
  position: absolute;
  inset: 0;
  border-radius: inherit;
  pointer-events: none;
  background: linear-gradient(135deg, var(--fg-accent-soft) 0%, transparent 60%);
}

.admin-kpi-card__top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  font-size: 12.5px;
  font-weight: 600;
  color: var(--fg-text-muted);
}

.admin-kpi-card__icon {
  width: 30px;
  height: 30px;
  border-radius: 9px;
  display: grid;
  place-items: center;
  color: var(--fg-accent);
  background: var(--fg-accent-soft);
}

.admin-kpi-card__icon svg {
  width: 15px;
  height: 15px;
}

.admin-kpi-card strong {
  font-size: 25px;
  font-weight: 800;
  line-height: 1.15;
  letter-spacing: -0.02em;
  color: var(--fg-text-main);
  font-variant-numeric: tabular-nums;
}

.admin-kpi-split {
  display: flex;
  gap: 2px;
  height: 5px;
  border-radius: 999px;
  overflow: hidden;
  background: var(--fg-accent-soft);
}

.admin-kpi-split__in {
  background: #3b82f6;
}

.admin-kpi-split__out {
  background: #06b6d4;
}

.admin-kpi-card__sub {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 6px;
  font-size: 11.5px;
  color: var(--fg-text-muted);
  font-variant-numeric: tabular-nums;
}

.admin-usage-bento {
  display: grid;
  grid-template-columns: repeat(12, minmax(0, 1fr));
  gap: 16px;
  align-items: stretch;
}

.admin-usage-bento__trend {
  grid-column: span 8;
}

.admin-usage-bento__model {
  grid-column: span 4;
}

.admin-usage-bento__top {
  grid-column: span 5;
}

.admin-usage-bento__board {
  grid-column: span 7;
}

.admin-glass-panel {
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

.admin-panel-head {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
  flex-wrap: wrap;
}

.admin-panel-head h2 {
  margin: 0;
  font-size: 16px;
  font-weight: 700;
  color: var(--fg-text-main);
}

.admin-panel-head p {
  margin: 4px 0 0;
  font-size: 12.5px;
  color: var(--fg-text-muted);
}

.admin-pill-badge {
  padding: 4px 10px;
  border-radius: 999px;
  font-size: 12px;
  font-weight: 600;
  color: var(--fg-accent);
  background: var(--fg-accent-soft);
}

.admin-empty-block {
  min-height: 180px;
  display: grid;
  place-items: center;
  color: var(--fg-text-muted);
  font-size: 13.5px;
  border: 1px dashed var(--fg-card-border);
  border-radius: 14px;
}

.admin-rank-list {
  list-style: none;
  margin: 0;
  padding: 0;
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.admin-rank-item {
  position: relative;
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  gap: 8px 12px;
  padding: 12px 14px;
  border-radius: 14px;
  border: 1px solid var(--fg-card-border);
  background: var(--fg-card-bg);
  cursor: pointer;
  transition: border-color 160ms ease, background-color 160ms ease, transform 160ms ease;
}

.admin-rank-item:hover {
  border-color: var(--fg-glass-border-strong);
  background: var(--fg-card-hover);
  transform: translateX(2px);
}

.admin-rank-item__left {
  display: flex;
  align-items: center;
  gap: 11px;
  min-width: 0;
}

.admin-rank-medal {
  width: 28px;
  height: 28px;
  border-radius: 9px;
  display: grid;
  place-items: center;
  flex-shrink: 0;
  font-size: 12.5px;
  font-weight: 800;
  color: var(--fg-text-muted);
  background: var(--fg-accent-soft);
  font-variant-numeric: tabular-nums;
}

.admin-rank-medal--sm {
  width: 24px;
  height: 24px;
  border-radius: 7px;
  font-size: 11.5px;
}

.admin-rank-medal--1 {
  color: #b45309;
  background: rgba(245, 158, 11, 0.22);
}

.admin-rank-medal--2 {
  color: #475569;
  background: rgba(148, 163, 184, 0.26);
}

.admin-rank-medal--3 {
  color: #9a3412;
  background: rgba(234, 88, 12, 0.18);
}

.admin-rank-user {
  min-width: 0;
  display: flex;
  flex-direction: column;
}

.admin-rank-user strong {
  font-size: 13.5px;
  font-weight: 700;
  color: var(--fg-text-main);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.admin-rank-user span {
  font-size: 11.5px;
  color: var(--fg-text-muted);
  font-variant-numeric: tabular-nums;
}

.admin-rank-item__right {
  display: flex;
  flex-direction: column;
  align-items: flex-end;
  justify-content: center;
}

.admin-rank-item__right strong {
  font-size: 14px;
  font-weight: 800;
  color: var(--fg-text-main);
  font-variant-numeric: tabular-nums;
}

.admin-rank-item__right span {
  font-size: 11px;
  color: var(--fg-text-muted);
}

.admin-rank-item__bar {
  grid-column: 1 / -1;
  height: 4px;
  border-radius: 999px;
  background: var(--fg-accent-soft);
  overflow: hidden;
}

.admin-rank-item__bar span {
  display: block;
  height: 100%;
  border-radius: 999px;
  background: linear-gradient(90deg, var(--fg-accent) 0%, var(--fg-accent-2) 100%);
}

.admin-board-list {
  list-style: none;
  margin: 0;
  padding: 0;
  max-height: 356px;
  overflow-y: auto;
  display: flex;
  flex-direction: column;
  gap: 8px;
  padding-right: 4px;
}

.admin-board-row {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 9px 12px;
  border-radius: 12px;
  border: 1px solid var(--fg-card-border);
  background: var(--fg-card-bg);
  cursor: pointer;
  transition: border-color 150ms ease, background-color 150ms ease;
}

.admin-board-row:hover {
  border-color: var(--fg-glass-border-strong);
  background: var(--fg-card-hover);
}

.admin-board-row__info {
  min-width: 0;
  flex: 1;
  display: flex;
  flex-direction: column;
  gap: 5px;
}

.admin-board-row__name {
  display: flex;
  align-items: center;
  gap: 8px;
  min-width: 0;
}

.admin-board-row__name strong {
  font-size: 13px;
  font-weight: 700;
  color: var(--fg-text-main);
  white-space: nowrap;
}

.admin-board-row__name code {
  font-size: 11.5px;
  color: var(--fg-text-muted);
  font-family: ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, monospace;
  overflow: hidden;
  text-overflow: ellipsis;
}

.admin-board-row__track {
  height: 4px;
  border-radius: 999px;
  background: var(--fg-accent-soft);
  overflow: hidden;
}

.admin-board-row__track span {
  display: block;
  height: 100%;
  border-radius: 999px;
  background: linear-gradient(90deg, #3b82f6 0%, #06b6d4 100%);
}

.admin-board-row__val {
  flex-shrink: 0;
  font-size: 13.5px;
  font-weight: 750;
  color: var(--fg-text-main);
  font-variant-numeric: tabular-nums;
}

.admin-table-toolbar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
  flex-wrap: wrap;
}

.admin-table-toolbar__title h2 {
  margin: 0;
  font-size: 16px;
  font-weight: 700;
  color: var(--fg-text-main);
}

.admin-table-toolbar__title p {
  margin: 4px 0 0;
  font-size: 12.5px;
  color: var(--fg-text-muted);
  font-variant-numeric: tabular-nums;
}

.admin-table-toolbar__title strong {
  color: var(--fg-accent);
  font-weight: 700;
}

.admin-table-toolbar__controls {
  display: flex;
  align-items: center;
  gap: 10px;
  flex-wrap: wrap;
}

.admin-usage-table {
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

.admin-usage-table :deep(th.el-table__cell) {
  background: var(--fg-card-bg);
  font-weight: 650;
  font-size: 12.5px;
}

.admin-usage-table :deep(.el-table-fixed-column--left),
.admin-usage-table :deep(.el-table-fixed-column--right) {
  background: var(--el-bg-color) !important;
}

.admin-usage-table :deep(tr.hover-row > td.el-table-fixed-column--left),
.admin-usage-table :deep(tr.hover-row > td.el-table-fixed-column--right) {
  background: var(--el-bg-color) !important;
}

.admin-user-cell {
  display: flex;
  align-items: center;
  gap: 9px;
}

.admin-user-cell__avatar {
  width: 26px;
  height: 26px;
  border-radius: 8px;
  display: grid;
  place-items: center;
  flex-shrink: 0;
  font-size: 12px;
  font-weight: 700;
  color: var(--fg-accent);
  background: var(--fg-accent-soft);
}

.admin-mono {
  font-family: ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, monospace;
  font-size: 12px;
  color: var(--fg-text-sub);
}

.admin-mono--muted {
  color: var(--fg-text-muted);
}

.admin-num {
  font-variant-numeric: tabular-nums;
}

.admin-num--muted {
  color: var(--fg-text-muted);
}

.admin-num--strong {
  font-weight: 750;
  color: var(--fg-text-main);
}

.admin-io-cell {
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.admin-io-cell__nums {
  display: flex;
  justify-content: space-between;
  font-size: 11px;
  color: var(--fg-text-muted);
  font-variant-numeric: tabular-nums;
}

.admin-io-cell__bar {
  display: flex;
  gap: 2px;
  height: 5px;
  border-radius: 999px;
  overflow: hidden;
  background: var(--fg-accent-soft);
}

.admin-io-cell__bar .in {
  background: #3b82f6;
}

.admin-io-cell__bar .out {
  background: #06b6d4;
}

.admin-pagination-wrap {
  display: flex;
  justify-content: flex-end;
  margin-top: 4px;
}

/* 抽屉样式 */
.admin-drawer-header {
  display: flex;
  align-items: center;
  gap: 12px;
}

.admin-drawer-avatar {
  width: 40px;
  height: 40px;
  border-radius: 12px;
  display: grid;
  place-items: center;
  font-size: 16px;
  font-weight: 800;
  color: var(--fg-accent);
  background: var(--fg-accent-soft);
}

.admin-drawer-header h3 {
  margin: 0;
  font-size: 17px;
  font-weight: 750;
  color: var(--fg-text-main);
}

.admin-drawer-header p {
  margin: 3px 0 0;
  font-size: 12px;
  color: var(--fg-text-muted);
  font-family: ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, monospace;
}

.admin-drawer-summary {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
  margin-bottom: 16px;
}

.admin-drawer-stat {
  padding: 12px 14px;
  border-radius: 12px;
  border: 1px solid var(--fg-card-border);
  background: var(--fg-card-bg);
}

.admin-drawer-stat span {
  display: block;
  font-size: 12px;
  color: var(--fg-text-muted);
}

.admin-drawer-stat strong {
  display: block;
  margin-top: 4px;
  font-size: 18px;
  font-weight: 800;
  color: var(--fg-text-main);
  font-variant-numeric: tabular-nums;
}

.admin-model-pill {
  display: inline-block;
  padding: 2px 8px;
  border-radius: 6px;
  font-size: 12px;
  font-weight: 600;
  color: var(--fg-accent);
  background: var(--fg-accent-soft);
}

/* 骨架屏 */
.admin-usage-skeleton {
  display: flex;
  flex-direction: column;
  gap: 16px;
}

.admin-usage-skeleton__kpis {
  display: grid;
  grid-template-columns: repeat(5, minmax(0, 1fr));
  gap: 14px;
}

.admin-usage-skeleton__charts {
  display: grid;
  grid-template-columns: repeat(12, minmax(0, 1fr));
  gap: 16px;
}

.admin-usage-skeleton__card,
.admin-usage-skeleton__panel {
  border-radius: 18px;
  border: 1px solid var(--fg-glass-border);
  background: var(--fg-glass-bg);
  position: relative;
  overflow: hidden;
}

.admin-usage-skeleton__card {
  height: 122px;
}

.admin-usage-skeleton__panel {
  grid-column: span 4;
  height: 360px;
}

.admin-usage-skeleton__panel--wide {
  grid-column: span 8;
}

.admin-usage-skeleton__card::after,
.admin-usage-skeleton__panel::after {
  content: '';
  position: absolute;
  inset: 0;
  background: linear-gradient(90deg, transparent, var(--app-skeleton-shimmer, rgba(255, 255, 255, 0.35)), transparent);
  animation: adminShimmer 1.4s infinite;
}

@keyframes adminShimmer {
  from { transform: translateX(-100%); }
  to { transform: translateX(100%); }
}

@keyframes adminSpin {
  from { transform: rotate(0deg); }
  to { transform: rotate(360deg); }
}

@media (max-width: 1220px) {
  .admin-usage-metrics,
  .admin-usage-skeleton__kpis {
    grid-template-columns: repeat(3, minmax(0, 1fr));
  }
}

@media (max-width: 1080px) {
  .admin-usage-bento__trend,
  .admin-usage-bento__model,
  .admin-usage-bento__top,
  .admin-usage-bento__board,
  .admin-usage-skeleton__panel,
  .admin-usage-skeleton__panel--wide {
    grid-column: span 12;
  }
}

@media (max-width: 720px) {
  .admin-usage {
    padding: 16px 14px 36px;
  }

  .admin-usage-metrics,
  .admin-usage-skeleton__kpis {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .admin-glass-panel {
    padding: 16px;
  }

  .admin-drawer-summary {
    grid-template-columns: 1fr;
  }
}

@media (prefers-reduced-motion: reduce) {
  .admin-kpi-card,
  .admin-rank-item,
  .admin-usage-refresh-btn svg.is-spinning,
  .admin-usage-skeleton__card::after,
  .admin-usage-skeleton__panel::after {
    animation: none;
    transition: none;
  }
}
</style>

<style>
.admin-usage .admin-usage-date-picker.el-range-editor.el-input__wrapper {
  height: 36px;
  border-radius: 999px;
  background: var(--fg-card-bg);
  box-shadow: 0 0 0 1px var(--fg-card-border) inset;
  transition: box-shadow 180ms ease, background-color 180ms ease;
}

.admin-usage .admin-usage-date-picker.el-range-editor.el-input__wrapper.is-active {
  background: var(--fg-glass-strong);
  box-shadow:
    0 0 0 1px var(--fg-accent) inset,
    0 0 0 3px var(--fg-accent-soft);
}

.el-drawer.admin-detail-drawer {
  background: var(--el-bg-color);
  color: var(--fg-text-main);
  border-left: 1px solid var(--fg-glass-border);
}

.el-drawer.admin-detail-drawer .el-drawer__header {
  margin-bottom: 12px;
  padding-bottom: 16px;
  border-bottom: 1px solid var(--fg-card-border);
}

.el-drawer.admin-detail-drawer .el-drawer__body {
  padding-top: 8px;
}
</style>
