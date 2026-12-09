<script setup lang="ts">
import { computed, ref } from 'vue'
import type { UsageModel } from '@/api/usage'
import { formatCompact, formatInt, formatPercent, getModelColor } from './usageFormat'

interface Props {
  models: UsageModel[]
  title?: string
  subtitle?: string
}

const props = withDefaults(defineProps<Props>(), {
  title: '模型消耗分布',
  subtitle: '各模型 Token 占比与输入输出结构',
})

const hoveredModel = ref<string | null>(null)

const sortedModels = computed(() =>
  [...props.models].sort((a, b) => b.total_tokens - a.total_tokens),
)

const totalTokens = computed(() =>
  sortedModels.value.reduce((acc, item) => acc + item.total_tokens, 0),
)

const totalRequests = computed(() =>
  sortedModels.value.reduce((acc, item) => acc + item.requests, 0),
)

const radius = 58
const circumference = 2 * Math.PI * radius

interface DonutSegment {
  model: string
  requests: number
  total_tokens: number
  prompt_tokens: number
  completion_tokens: number
  share: number
  color: string
  dashArray: string
  dashOffset: number
}

const segments = computed<DonutSegment[]>(() => {
  const total = totalTokens.value
  if (!total || !sortedModels.value.length) return []

  const gap = sortedModels.value.length > 1 ? 3 : 0
  let cumulative = 0

  return sortedModels.value.map((item, idx) => {
    const share = item.total_tokens / total
    const rawLength = share * circumference
    const visibleLength = Math.max(0, rawLength - gap)
    const segment: DonutSegment = {
      ...item,
      share,
      color: getModelColor(idx),
      dashArray: `${visibleLength.toFixed(2)} ${(circumference - visibleLength).toFixed(2)}`,
      dashOffset: -cumulative,
    }
    cumulative += rawLength
    return segment
  })
})

const activeSegment = computed(() =>
  hoveredModel.value
    ? segments.value.find((seg) => seg.model === hoveredModel.value) ?? null
    : null,
)
</script>

<template>
  <section class="usage-card usage-model-card">
    <header class="usage-model-card__head">
      <div>
        <h2>{{ title }}</h2>
        <p>{{ subtitle }}</p>
      </div>
      <span v-if="sortedModels.length" class="usage-model-badge">
        {{ sortedModels.length }} 个模型
      </span>
    </header>

    <div v-if="!sortedModels.length || totalTokens <= 0" class="usage-model-empty">
      所选时间范围内暂无模型调用记录
    </div>

    <div v-else class="usage-model-body">
      <div class="usage-donut-wrap">
        <svg class="usage-donut-svg" viewBox="0 0 156 156" role="img" aria-label="模型消耗占比环形图">
          <circle
            cx="78"
            cy="78"
            :r="radius"
            fill="none"
            stroke="var(--fg-card-border)"
            stroke-width="14"
            opacity="0.45"
          />
          <g transform="rotate(-90 78 78)">
            <circle
              v-for="seg in segments"
              :key="seg.model"
              cx="78"
              cy="78"
              :r="radius"
              fill="none"
              :stroke="seg.color"
              :stroke-width="hoveredModel === seg.model ? 17 : 14"
              stroke-linecap="round"
              :stroke-dasharray="seg.dashArray"
              :stroke-dashoffset="seg.dashOffset"
              class="usage-donut-arc"
              :class="{ 'usage-donut-arc--dim': hoveredModel && hoveredModel !== seg.model }"
              @mouseenter="hoveredModel = seg.model"
              @mouseleave="hoveredModel = null"
            />
          </g>
        </svg>

        <div class="usage-donut-center">
          <template v-if="activeSegment">
            <span class="usage-donut-center__label">{{ formatPercent(activeSegment.total_tokens, totalTokens) }}</span>
            <strong class="usage-donut-center__val">{{ formatCompact(activeSegment.total_tokens) }}</strong>
            <small class="usage-donut-center__sub">{{ formatInt(activeSegment.requests) }} 次提问</small>
          </template>
          <template v-else>
            <span class="usage-donut-center__label">总 Token</span>
            <strong class="usage-donut-center__val">{{ formatCompact(totalTokens) }}</strong>
            <small class="usage-donut-center__sub">{{ formatInt(totalRequests) }} 次提问</small>
          </template>
        </div>
      </div>

      <ul class="usage-model-list">
        <li
          v-for="seg in segments"
          :key="`item-${seg.model}`"
          class="usage-model-item"
          :class="{ 'usage-model-item--active': hoveredModel === seg.model }"
          @mouseenter="hoveredModel = seg.model"
          @mouseleave="hoveredModel = null"
        >
          <div class="usage-model-item__top">
            <span class="usage-model-item__dot" :style="{ backgroundColor: seg.color }"></span>
            <span class="usage-model-item__name" :title="seg.model">{{ seg.model }}</span>
            <span class="usage-model-item__pct">{{ formatPercent(seg.total_tokens, totalTokens) }}</span>
          </div>

          <div class="usage-model-item__bar" aria-hidden="true">
            <span
              class="usage-model-item__bar-fill"
              :style="{
                width: `${Math.max(seg.share * 100, 3)}%`,
                backgroundColor: seg.color,
              }"
            ></span>
          </div>

          <div class="usage-model-item__meta">
            <span>{{ formatInt(seg.requests) }} 次 · 输入 {{ formatCompact(seg.prompt_tokens) }} / 输出 {{ formatCompact(seg.completion_tokens) }}</span>
            <strong>{{ formatInt(seg.total_tokens) }}</strong>
          </div>
        </li>
      </ul>
    </div>
  </section>
</template>

<style scoped>
.usage-card {
  padding: 22px 24px;
  border-radius: 20px;
  border: 1px solid var(--fg-glass-border);
  background: var(--fg-glass-bg);
  box-shadow: var(--fg-glass-shadow);
  backdrop-filter: blur(20px) saturate(140%);
  -webkit-backdrop-filter: blur(20px) saturate(140%);
  display: flex;
  flex-direction: column;
  gap: 18px;
}

.usage-model-card__head {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
}

.usage-model-card__head h2 {
  margin: 0;
  font-size: 16px;
  font-weight: 700;
  color: var(--fg-text-main);
}

.usage-model-card__head p {
  margin: 4px 0 0;
  font-size: 12.5px;
  color: var(--fg-text-muted);
}

.usage-model-badge {
  flex-shrink: 0;
  padding: 4px 10px;
  border-radius: 999px;
  font-size: 12px;
  font-weight: 600;
  color: var(--fg-accent);
  background: var(--fg-accent-soft);
}

.usage-model-empty {
  min-height: 220px;
  display: grid;
  place-items: center;
  color: var(--fg-text-muted);
  font-size: 13.5px;
  border: 1px dashed var(--fg-card-border);
  border-radius: 14px;
}

.usage-model-body {
  display: flex;
  flex-direction: column;
  gap: 18px;
  align-items: center;
}

.usage-donut-wrap {
  position: relative;
  width: 156px;
  height: 156px;
  flex-shrink: 0;
}

.usage-donut-svg {
  width: 100%;
  height: 100%;
  overflow: visible;
}

.usage-donut-arc {
  cursor: pointer;
  transition:
    stroke-width 180ms cubic-bezier(0.22, 1, 0.36, 1),
    opacity 180ms ease;
}

.usage-donut-arc--dim {
  opacity: 0.32;
}

.usage-donut-center {
  position: absolute;
  inset: 0;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  text-align: center;
  pointer-events: none;
  padding: 0 22px;
}

.usage-donut-center__label {
  font-size: 11.5px;
  font-weight: 600;
  color: var(--fg-text-muted);
}

.usage-donut-center__val {
  font-size: 20px;
  font-weight: 800;
  line-height: 1.2;
  color: var(--fg-text-main);
  font-variant-numeric: tabular-nums;
}

.usage-donut-center__sub {
  margin-top: 2px;
  font-size: 11px;
  color: var(--fg-text-muted);
  font-variant-numeric: tabular-nums;
}

.usage-model-list {
  list-style: none;
  margin: 0;
  padding: 0;
  width: 100%;
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.usage-model-item {
  padding: 10px 12px;
  border-radius: 12px;
  border: 1px solid var(--fg-card-border);
  background: var(--fg-card-bg);
  cursor: pointer;
  transition:
    border-color 160ms ease,
    background-color 160ms ease,
    transform 160ms ease;
}

.usage-model-item:hover,
.usage-model-item--active {
  border-color: var(--fg-glass-border-strong);
  background: var(--fg-card-hover);
}

.usage-model-item__top {
  display: flex;
  align-items: center;
  gap: 8px;
}

.usage-model-item__dot {
  width: 8px;
  height: 8px;
  border-radius: 999px;
  flex-shrink: 0;
}

.usage-model-item__name {
  min-width: 0;
  flex: 1;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-size: 13px;
  font-weight: 650;
  color: var(--fg-text-main);
}

.usage-model-item__pct {
  font-size: 12px;
  font-weight: 700;
  color: var(--fg-accent);
  font-variant-numeric: tabular-nums;
}

.usage-model-item__bar {
  margin: 7px 0 6px;
  height: 5px;
  border-radius: 999px;
  background: var(--fg-accent-soft);
  overflow: hidden;
}

.usage-model-item__bar-fill {
  display: block;
  height: 100%;
  border-radius: 999px;
  transition: width 360ms cubic-bezier(0.22, 1, 0.36, 1);
}

.usage-model-item__meta {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  font-size: 11.5px;
  color: var(--fg-text-muted);
  font-variant-numeric: tabular-nums;
}

.usage-model-item__meta strong {
  color: var(--fg-text-sub);
  font-weight: 700;
}

@media (prefers-reduced-motion: reduce) {
  .usage-donut-arc,
  .usage-model-item,
  .usage-model-item__bar-fill {
    transition: none;
  }
}
</style>
