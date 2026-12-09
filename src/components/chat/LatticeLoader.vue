<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch, type CSSProperties } from 'vue'

export type LatticeStatus = 'working' | 'done' | 'error'
export type LatticePatternName =
  | 'arrow'
  | 'dots'
  | 'orbit'
  | 'ripple'
  | 'snake'
  | 'spiral'
  | 'sweep'
  | 'spin'
  | 'rain'
  | 'pulse'
export type LatticeGrid = 3 | 4

export interface LatticePattern {
  cells: (number | null)[]
  loop?: number
  scale?: number
  lit?: 0.25 | 0.35 | 0.45 | 0.62
}

interface LatticeLoaderProps {
  label?: string
  doneLabel?: string
  errorLabel?: string
  status?: LatticeStatus
  pattern?: LatticePatternName | LatticePattern
  grid?: LatticeGrid
  shape?: 'square' | 'round'
  color?: string
  doneColor?: string
  errorColor?: string
  cellSize?: number
  gap?: number
  fontSize?: number
  timerFontSize?: number
  step?: number
  idleOpacity?: number
  glow?: boolean
  glowColor?: string
  showTimer?: boolean
  elapsed?: number
  className?: string
}

type ResolvedPattern = { cells: (number | null)[]; loop: number; scale: number; lit?: number }

const PATTERNS: Record<LatticePatternName, Partial<Record<LatticeGrid, ResolvedPattern>>> = {
  arrow: { 3: { cells: [1, 2, 3, 0, 1, 2, 1, 2, 3], loop: 7.2, scale: 1 } },
  dots: { 3: { cells: [0, 1, 2, 0, 1, 2, 0, 1, 2], loop: 3, scale: 2.4 } },
  ripple: { 3: { cells: [2, 1, 2, 1, 0, 1, 2, 1, 2], loop: 4.8, scale: 1.5 } },
  spiral: { 3: { cells: [0, 1, 2, 7, 8, 3, 6, 5, 4], loop: 9, scale: 1.2, lit: 0.35 } },
  orbit: {
    3: { cells: [0, 1, 2, 7, null, 3, 6, 5, 4], loop: 8, scale: 1.2 },
    4: {
      cells: [0, 1, 2, 3, 11, null, null, 4, 10, null, null, 5, 9, 8, 7, 6],
      loop: 6,
      scale: 1.2,
      lit: 0.45,
    },
  },
  snake: {
    3: { cells: [0, 1, 2, 5, 4, 3, 6, 7, 8], loop: 9, scale: 1, lit: 0.35 },
    4: {
      cells: [0, 1, 2, 3, 7, 6, 5, 4, 8, 9, 10, 11, 15, 14, 13, 12],
      loop: 16,
      scale: 1,
      lit: 0.25,
    },
  },
  sweep: {
    4: { cells: [0, 1, 2, 3, 1, 2, 3, 4, 2, 3, 4, 5, 3, 4, 5, 6], loop: 5, scale: 1, lit: 0.45 },
  },
  spin: {
    4: { cells: [0, 0, 1, 1, 0, 0, 1, 1, 3, 3, 2, 2, 3, 3, 2, 2], loop: 4, scale: 1.6, lit: 0.35 },
  },
  rain: {
    4: { cells: [0, 2, 1, 3, 1, 3, 2, 4, 2, 4, 3, 5, 3, 5, 4, 6], loop: 4, scale: 1.2, lit: 0.35 },
  },
  pulse: {
    4: {
      cells: [2, 1, 1, 2, 1, 0, 0, 1, 1, 0, 0, 1, 2, 1, 1, 2],
      loop: 2.4,
      scale: 2.5,
      lit: 0.45,
    },
  },
}

const DEFAULT_PATTERN: Record<LatticeGrid, LatticePatternName> = { 3: 'orbit', 4: 'sweep' }

const MARKS: Record<LatticeGrid, Record<'done' | 'error', number[]>> = {
  3: { done: [2, 3, 5, 7], error: [0, 2, 4, 6, 8] },
  4: { done: [7, 8, 10, 13], error: [0, 3, 5, 6, 9, 10, 12, 15] },
}

const LIT_CLASS_BY_RATIO: Record<number, string> = {
  62: 'll-cell--lit-62',
  45: 'll-cell--lit-45',
  35: 'll-cell--lit-35',
  25: 'll-cell--lit-25',
}

const resolvePattern = (
  pattern: LatticePatternName | LatticePattern,
  grid: LatticeGrid,
): ResolvedPattern => {
  if (typeof pattern === 'string') {
    const named = PATTERNS[pattern]
    return (named && named[grid]) || (PATTERNS[DEFAULT_PATTERN[grid]][grid] as ResolvedPattern)
  }
  const cells = Array.from({ length: grid * grid }, (_, i) => pattern.cells[i] ?? null)
  const max = Math.max(0, ...cells.filter((v): v is number => v != null))
  return {
    cells,
    loop: pattern.loop ?? max + 4.2,
    scale: pattern.scale ?? 1,
    lit: pattern.lit ?? 0.62,
  }
}

const fmt = (ds: number) =>
  ds < 600 ? `${(ds / 10).toFixed(1)}s` : `${Math.floor(ds / 600)}m ${((ds % 600) / 10).toFixed(1)}s`

const spoken = (ds: number) =>
  ds < 600
    ? `${(ds / 10).toFixed(1)} seconds`
    : `${Math.floor(ds / 600)} minutes ${((ds % 600) / 10).toFixed(1)} seconds`

const props = withDefaults(defineProps<LatticeLoaderProps>(), {
  label: 'Thinking',
  doneLabel: 'Done in',
  errorLabel: 'Failed after',
  status: 'working',
  pattern: 'orbit',
  grid: 3,
  shape: 'round',
  color: 'currentColor',
  doneColor: '#22c55e',
  errorColor: '#ef4444',
  cellSize: 6,
  gap: 2,
  fontSize: 14,
  timerFontSize: undefined,
  step: 90,
  idleOpacity: 0.15,
  glow: false,
  glowColor: '',
  showTimer: true,
  elapsed: undefined,
  className: '',
})

const n = computed<LatticeGrid>(() => (props.grid === 4 ? 4 : 3))
const pat = computed(() => resolvePattern(props.pattern, n.value))
const marks = computed(() => MARKS[n.value])
const d = computed(() => props.step * pat.value.scale)
const cycle = computed(() => Math.round(pat.value.loop * d.value))

let lastMark: 'done' | 'error' = 'done'
const mark = computed(() => {
  if (props.status !== 'working') lastMark = props.status
  return lastMark
})

const timerRef = ref<HTMLSpanElement | null>(null)
let ds = 0
let clock: ReturnType<typeof setInterval> | undefined
const announce = ref(`${props.label}, in progress`)

const paint = (next: number) => {
  ds = next
  if (timerRef.value) timerRef.value.textContent = fmt(next)
}

const syncClock = () => {
  clearInterval(clock)
  if (props.elapsed != null) {
    paint(Math.round(props.elapsed * 10))
    return
  }
  if (props.status !== 'working') return
  const startedAt = performance.now()
  paint(0)
  clock = setInterval(() => paint(Math.floor((performance.now() - startedAt) / 100)), 100)
}

const syncAnnounce = () => {
  announce.value =
    props.status === 'working'
      ? `${props.label}, in progress`
      : `${props.status === 'done' ? props.doneLabel : props.errorLabel}${props.showTimer ? ` ${spoken(ds)}` : ''}`
}

onMounted(() => {
  syncClock()
  syncAnnounce()
})

watch(
  () => [props.status, props.elapsed],
  () => {
    syncClock()
    syncAnnounce()
  },
  { flush: 'post' },
)

onUnmounted(() => clearInterval(clock))

const cellClass = (unit: number | null) => {
  if (unit == null) return 'll-cell ll-cell--hole'
  const ratioClass = LIT_CLASS_BY_RATIO[Math.round((pat.value.lit ?? 0.62) * 100)] || 'll-cell--lit-62'
  return `ll-cell ll-cell--lit ${ratioClass}`
}

const rootStyle = computed(
  () =>
    ({
      '--ll-n': n.value,
      '--ll-cell': `${props.cellSize}px`,
      '--ll-gap': `${props.gap}px`,
      '--ll-font': `${props.fontSize}px`,
      '--ll-timer-font':
        props.timerFontSize != null ? `${props.timerFontSize}px` : 'calc(var(--ll-font) * 1)',
      '--ll-color': props.color,
      '--ll-mark': props.status === 'error' ? props.errorColor : props.doneColor,
      '--ll-idle': props.idleOpacity,
      '--ll-glow': props.glowColor || props.color,
      '--ll-mark-glow':
        props.glowColor || (props.status === 'error' ? props.errorColor : props.doneColor),
      '--ll-cycle': `${cycle.value}ms`,
      '--ll-peak': 1,
      '--ll-ease-out': 'cubic-bezier(0.23, 1, 0.32, 1)',
      '--ll-ease-in-out': 'cubic-bezier(0.77, 0, 0.175, 1)',
    }) as CSSProperties,
)
</script>

<template>
  <span
    role="status"
    class="ll-root"
    :class="className"
    :data-status="status"
    :data-shape="shape"
    :data-glow="glow ? '' : undefined"
    :style="rootStyle"
  >
    <span class="ll-grid-stack" aria-hidden="true">
      <span class="ll-run">
        <span
          v-for="(unit, i) in pat.cells"
          :key="i"
          :class="cellClass(unit)"
          :data-hole="unit == null ? '' : undefined"
          :data-lit="pat.lit && pat.lit !== 0.62 ? Math.round(pat.lit * 100) : undefined"
          :style="unit == null ? undefined : { animationDelay: `${Math.round(unit * d)}ms` }"
        />
      </span>
      <span class="ll-mark">
        <span
          v-for="(_, i) in pat.cells"
          :key="i"
          class="ll-cell ll-cell--mark"
          :data-on="marks[mark].includes(i) ? '' : undefined"
        />
      </span>
    </span>
    <span class="ll-text-wrap" aria-hidden="true">
      <span class="ll-text" :data-active="status === 'working' ? '' : undefined">{{ label }}</span>
      <span class="ll-text" :data-active="status === 'done' ? '' : undefined">{{ doneLabel }}</span>
      <span class="ll-text" :data-active="status === 'error' ? '' : undefined">{{ errorLabel }}</span>
    </span>
    <span v-if="showTimer" ref="timerRef" class="ll-timer" aria-hidden="true">0.0s</span>
    <span class="ll-sr-only">{{ announce }}</span>
  </span>
</template>

<style scoped>
.ll-root {
  position: relative;
  display: inline-flex;
  align-items: center;
  line-height: 1;
  font-family: inherit;
  gap: calc(var(--ll-font) * 0.625);
  font-size: var(--ll-font);
  user-select: none;
}

.ll-grid-stack {
  display: grid;
  flex-shrink: 0;
}

.ll-run,
.ll-mark {
  grid-area: 1 / 1;
  display: grid;
  grid-template-columns: repeat(var(--ll-n), var(--ll-cell));
  gap: var(--ll-gap);
}

.ll-run {
  transition: opacity 200ms ease;
}

.ll-root[data-status='done'] .ll-run,
.ll-root[data-status='error'] .ll-run {
  opacity: 0;
}

.ll-root[data-status='done'] .ll-run > .ll-cell,
.ll-root[data-status='error'] .ll-run > .ll-cell {
  animation-play-state: paused;
}

.ll-mark {
  transform-origin: center;
  opacity: 0;
  transform: scale(0.9);
  transition:
    opacity 160ms var(--ll-ease-out),
    transform 160ms var(--ll-ease-out);
}

.ll-root[data-status='done'] .ll-mark,
.ll-root[data-status='error'] .ll-mark {
  opacity: 1;
  transform: none;
  transition:
    opacity 200ms ease,
    transform 200ms var(--ll-ease-out);
}

.ll-cell {
  width: var(--ll-cell);
  height: var(--ll-cell);
  border-radius: max(1px, calc(var(--ll-cell) * 0.25));
  background: var(--ll-color);
}

.ll-root[data-shape='round'] .ll-cell {
  border-radius: 9999px;
}

.ll-cell--hole {
  opacity: calc(var(--ll-idle) * 0.47);
}

.ll-cell--lit {
  opacity: var(--ll-idle);
  animation-timing-function: var(--ll-ease-in-out);
  animation-duration: var(--ll-cycle);
  animation-iteration-count: infinite;
}

.ll-cell--lit-62 {
  animation-name: lattice-on;
}

.ll-cell--lit-45 {
  animation-name: lattice-on-45;
}

.ll-cell--lit-35 {
  animation-name: lattice-on-35;
}

.ll-cell--lit-25 {
  animation-name: lattice-on-25;
}

.ll-root[data-glow] .ll-cell--lit {
  box-shadow: 0 0 calc(var(--ll-cell) * 1.2) calc(var(--ll-cell) * 0.12) var(--ll-glow);
}

.ll-cell--mark {
  opacity: var(--ll-idle);
  transition:
    opacity 200ms ease,
    background-color 200ms ease;
}

.ll-cell--mark[data-on] {
  background: var(--ll-mark);
  opacity: var(--ll-peak);
}

.ll-root[data-glow] .ll-cell--mark[data-on] {
  box-shadow: 0 0 calc(var(--ll-cell) * 1.2) calc(var(--ll-cell) * 0.12) var(--ll-mark-glow);
}

.ll-text-wrap {
  position: relative;
  display: inline-block;
  font-weight: 500;
  color: var(--fg-text-sub, #334155);
}

.ll-text {
  position: absolute;
  top: 0;
  left: 0;
  white-space: nowrap;
  opacity: 0;
  filter: blur(2px);
  transition:
    opacity 200ms ease,
    filter 200ms ease;
}

.ll-text[data-active] {
  position: static;
  opacity: 1;
  filter: blur(0);
}

.ll-timer {
  opacity: 0.76;
  font-family: ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, monospace;
  font-variant-numeric: tabular-nums;
  font-size: var(--ll-timer-font, calc(var(--ll-font) * 1));
  color: var(--fg-text-muted, #64748b);
}

.ll-sr-only {
  position: absolute;
  width: 1px;
  height: 1px;
  padding: 0;
  margin: -1px;
  overflow: hidden;
  clip: rect(0, 0, 0, 0);
  white-space: nowrap;
  border: 0;
}

:global(html[data-theme='dark'] .ll-text-wrap) {
  color: #e2e8f0;
}

@keyframes lattice-on {
  0%,
  100% {
    opacity: var(--ll-idle);
  }
  18%,
  42% {
    opacity: var(--ll-peak);
  }
  62% {
    opacity: var(--ll-idle);
  }
}

@keyframes lattice-on-45 {
  0%,
  100% {
    opacity: var(--ll-idle);
  }
  13%,
  31% {
    opacity: var(--ll-peak);
  }
  45% {
    opacity: var(--ll-idle);
  }
}

@keyframes lattice-on-35 {
  0%,
  100% {
    opacity: var(--ll-idle);
  }
  10%,
  24% {
    opacity: var(--ll-peak);
  }
  35% {
    opacity: var(--ll-idle);
  }
}

@keyframes lattice-on-25 {
  0%,
  100% {
    opacity: var(--ll-idle);
  }
  7%,
  17% {
    opacity: var(--ll-peak);
  }
  25% {
    opacity: var(--ll-idle);
  }
}

@media (prefers-reduced-motion: reduce) {
  .ll-run {
    --ll-peak: 0.7;
  }
  .ll-run > .ll-cell {
    animation-delay: 0ms !important;
    animation-duration: 1400ms !important;
  }
  .ll-mark {
    transform: none !important;
  }
  .ll-text {
    filter: none !important;
  }
}
</style>
