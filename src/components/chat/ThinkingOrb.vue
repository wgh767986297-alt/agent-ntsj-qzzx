<template>
  <span v-if="iconOnly" class="thinking-orb-inline" aria-hidden="true">
    <span
      v-if="canvasUnavailable"
      class="thinking-orb-fallback"
      :class="{ 'is-active': active }"
      :style="{ width: `${orbSize}px`, height: `${orbSize}px` }"
    ></span>
    <canvas
      v-show="!canvasUnavailable"
      ref="canvasRef"
      class="thinking-orb-canvas"
      :data-orb-state="state"
      :style="{ width: `${orbSize}px`, height: `${orbSize}px` }"
    ></canvas>
  </span>
  <div v-else-if="active" class="stream-orb-footer" role="status" aria-live="polite">
    <div class="thinking-orb-wrap" aria-hidden="true">
      <span v-if="canvasUnavailable" class="thinking-orb-fallback is-active"></span>
      <canvas
        v-show="!canvasUnavailable"
        ref="canvasRef"
        class="thinking-orb-canvas"
        :data-orb-state="state"
        :style="{ width: `${orbSize}px`, height: `${orbSize}px` }"
      ></canvas>
    </div>
    <span class="stream-orb-label">
      <span class="stream-orb-state">{{ label }}</span>
    </span>
  </div>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useTheme } from '@/composables/useTheme'

export type ThinkingOrbState =
  | 'composing'
  | 'working'
  | 'searching'
  | 'solving'
  | 'breathing'
  | 'shaping'

interface Props {
  active?: boolean
  label?: string
  state?: ThinkingOrbState
  size?: number
  iconOnly?: boolean
}

interface ComposingPoint {
  kind: 'band' | 'pole'
  lat0: number
  lon0: number
  phase: number
  weight: number
}

interface SpherePoint {
  lat0: number
  lon0: number
  idx: number
  weight: number
}

interface RingPoint {
  angle0: number
  rx: number
  rz: number
  speed: number
  weight: number
}

interface ProjectedPoint {
  x: number
  y: number
  z: number
  emphasis: number
  weight: number
}

interface RibbonDot {
  x: number
  y: number
  z: number
  r: number
  white: number
  a: number
}

type PathSampler = (f: number) => [number, number]

const props = withDefaults(defineProps<Props>(), {
  active: true,
  label: '正在思考',
  state: 'composing',
  size: 26,
  iconOnly: false,
})

const canvasRef = ref<HTMLCanvasElement | null>(null)
const canvasUnavailable = ref(false)
const { resolvedThemeMode } = useTheme()

const orbSize = computed(() => Math.max(12, props.size))

const TAU = Math.PI * 2
const TILT_X = 0.34
const PERSP = 3.2
const DEFAULT_PHASE = 0.85

// 还原 thinking-orbs (libraries.dev/orbs) ring / breathing 预设参数
const RING_PRESETS = {
  20: { speed: 3.78, count: 0.028, size: 1.622, bandMul: 3.968, wobMul: 0.565 },
  32: { speed: 3.5517, count: 0.0678, size: 1.31, bandMul: 3.8265, wobMul: 0.4751 },
  64: { speed: 3.24, count: 0.25, size: 0.956, bandMul: 3.627, wobMul: 0.368 },
} as const

// 还原 thinking-orbs (libraries.dev/orbs) morph / shaping 参数与路径
const MORPH_SAMPLES = 160
const MORPH_HOLD = 1.4
const MORPH_TRANSITION = 0.9
const MORPH_SEG = MORPH_HOLD + MORPH_TRANSITION
const MORPH_PRESET_20 = {
  speed: 2.08,
  countScale: 0.53,
  sizeScale: 1.011,
  spread: 1.45,
  rDot: 0.021,
}

function resolveRingPreset(size: number) {
  if (size <= 24) return RING_PRESETS[20]
  if (size <= 44) return RING_PRESETS[32]
  return RING_PRESETS[64]
}

function smoothE(x: number): number {
  const c = Math.max(0, Math.min(1, x))
  return c * c * (3 - 2 * c)
}

function polyPath(verts: Array<[number, number]>): PathSampler {
  const count = verts.length
  const lengths: number[] = []
  let total = 0
  for (let i = 0; i < count; i++) {
    const a = verts[i]!
    const b = verts[(i + 1) % count]!
    const len = Math.hypot(b[0] - a[0], b[1] - a[1])
    lengths.push(len)
    total += len
  }
  return (f: number) => {
    let target = f * total
    let i = 0
    while (target > (lengths[i] ?? 0) && i < count - 1) {
      target -= lengths[i] ?? 0
      i++
    }
    const a = verts[i]!
    const b = verts[(i + 1) % count]!
    const segLen = lengths[i] ?? 0
    const ff = segLen ? Math.min(1, target / segLen) : 0
    return [a[0] + (b[0] - a[0]) * ff, a[1] + (b[1] - a[1]) * ff]
  }
}

const MORPH_CIRCLE: PathSampler = (f: number) => {
  const a = -Math.PI / 2 + f * TAU
  return [Math.cos(a) * 0.24, Math.sin(a) * 0.24]
}

const MORPH_TRIANGLE = polyPath([
  [0, -0.26],
  [0.24, 0.16],
  [-0.24, 0.16],
])

const MORPH_SQUARE = polyPath([
  [0, -0.2],
  [0.2, -0.2],
  [0.2, 0.2],
  [-0.2, 0.2],
  [-0.2, -0.2],
])

const MORPH_CYCLE: PathSampler[] = [MORPH_CIRCLE, MORPH_TRIANGLE, MORPH_SQUARE]

function buildComposingLattice(): ComposingPoint[] {
  const pts: ComposingPoint[] = []
  const bands = [
    { lat: 0, count: 14, phase: 0, weight: 1.08 },
    { lat: 0.48, count: 10, phase: 0.9, weight: 0.92 },
    { lat: -0.48, count: 10, phase: 1.8, weight: 0.92 },
  ]
  bands.forEach((b, bi) => {
    for (let i = 0; i < b.count; i++) {
      pts.push({
        kind: 'band',
        lat0: b.lat,
        lon0: (i / b.count) * TAU + bi * 0.22,
        phase: b.phase,
        weight: b.weight,
      })
    }
  })
  pts.push({ kind: 'pole', lat0: 1.15, lon0: 0.4, phase: 0.5, weight: 0.78 })
  pts.push({ kind: 'pole', lat0: -1.15, lon0: 3.54, phase: 2.1, weight: 0.78 })
  return pts
}

function buildFibonacciSphere(count = 36): SpherePoint[] {
  const pts: SpherePoint[] = []
  const goldenAngle = Math.PI * (3 - Math.sqrt(5))
  for (let i = 0; i < count; i++) {
    const y = 1 - (i / (count - 1)) * 2
    const lat = Math.asin(Math.max(-1, Math.min(1, y)))
    const lon = (goldenAngle * i) % TAU
    pts.push({ lat0: lat, lon0: lon, idx: i, weight: 1 })
  }
  return pts
}

function buildOrbitalRings(): RingPoint[] {
  const pts: RingPoint[] = []
  const tilts = [
    { rx: 0.45, rz: 0.15, speed: 1.0 },
    { rx: -0.62, rz: 1.05, speed: -0.82 },
    { rx: 0.88, rz: -0.78, speed: 1.24 },
  ]
  tilts.forEach((ring) => {
    for (let i = 0; i < 11; i++) {
      pts.push({
        angle0: (i / 11) * TAU,
        rx: ring.rx,
        rz: ring.rz,
        speed: ring.speed,
        weight: 0.95,
      })
    }
  })
  return pts
}

const composingLattice = buildComposingLattice()
const searchingSphere = buildFibonacciSphere(36)
const solvingSphere = buildFibonacciSphere(32)
const orbitalRings = buildOrbitalRings()

function rotateXY(x: number, y: number, z: number, tiltX: number, rotY: number) {
  const cosY = Math.cos(rotY)
  const sinY = Math.sin(rotY)
  const x1 = x * cosY + z * sinY
  const z1 = -x * sinY + z * cosY
  const cosX = Math.cos(tiltX)
  const sinX = Math.sin(tiltX)
  const y2 = y * cosX - z1 * sinX
  const z2 = y * sinX + z1 * cosX
  return { x: x1, y: y2, z: z2 }
}

function projectPoints(mode: ThinkingOrbState, t: number): ProjectedPoint[] {
  const out: ProjectedPoint[] = []

  if (mode === 'working') {
    for (let i = 0; i < orbitalRings.length; i++) {
      const p = orbitalRings[i]!
      const a = p.angle0 + t * 1.45 * p.speed
      const x0 = Math.cos(a) * 0.94
      const y0 = Math.sin(a) * 0.94
      const y1 = y0 * Math.cos(p.rx)
      const z1 = y0 * Math.sin(p.rx)
      const x2 = x0 * Math.cos(p.rz) - y1 * Math.sin(p.rz)
      const y2 = x0 * Math.sin(p.rz) + y1 * Math.cos(p.rz)
      const r = rotateXY(x2, y2, z1, 0.25, t * 0.45)
      out.push({ x: r.x, y: r.y, z: r.z, emphasis: 0.25, weight: p.weight })
    }
    return out
  }

  if (mode === 'searching') {
    const scanAngle = (t * 2.3) % TAU
    for (let i = 0; i < searchingSphere.length; i++) {
      const p = searchingSphere[i]!
      const lon = p.lon0 + t * 0.72
      const diff = Math.cos(lon - scanAngle)
      const scanGlow = Math.pow(Math.max(0, diff), 5)
      const rad = 0.95 + 0.08 * scanGlow
      const cosLat = Math.cos(p.lat0)
      const x0 = rad * cosLat * Math.sin(lon)
      const y0 = rad * Math.sin(p.lat0)
      const z0 = rad * cosLat * Math.cos(lon)
      const r = rotateXY(x0, y0, z0, 0.36, 0)
      out.push({ x: r.x, y: r.y, z: r.z, emphasis: scanGlow * 0.85, weight: 0.9 + 0.28 * scanGlow })
    }
    return out
  }

  if (mode === 'solving') {
    const pulse = 0.5 + 0.5 * Math.sin(t * 2.4)
    for (let i = 0; i < solvingSphere.length; i++) {
      const p = solvingSphere[i]!
      const lon = p.lon0 + t * (0.9 + (p.idx % 2) * 0.35)
      const shell = p.idx % 2 === 0 ? 0.98 - 0.14 * pulse : 0.62 + 0.16 * pulse
      const cosLat = Math.cos(p.lat0)
      const x0 = shell * cosLat * Math.sin(lon)
      const y0 = shell * Math.sin(p.lat0)
      const z0 = shell * cosLat * Math.cos(lon)
      const r = rotateXY(x0, y0, z0, TILT_X + 0.15 * Math.sin(t * 1.1), 0)
      out.push({ x: r.x, y: r.y, z: r.z, emphasis: (1 - Math.abs(shell - 0.8)) * 0.45, weight: 0.96 })
    }
    return out
  }

  for (let i = 0; i < composingLattice.length; i++) {
    const p = composingLattice[i]!
    const waveArg = p.lon0 * 2.0 - t * 2.85 + p.phase
    const wave = Math.sin(waveArg)
    const lat = p.kind === 'band' ? p.lat0 + wave * 0.19 : p.lat0
    const rad = p.kind === 'band' ? 0.96 + 0.07 * Math.cos(waveArg) : 0.92
    const lon = p.lon0 + t * 1.05
    const cosLat = Math.cos(lat)
    const x0 = rad * cosLat * Math.sin(lon)
    const y0 = rad * Math.sin(lat)
    const z0 = rad * cosLat * Math.cos(lon)
    const r = rotateXY(x0, y0, z0, TILT_X, 0)
    const crest = p.kind === 'band' ? Math.max(0, wave) : 0.15
    out.push({ x: r.x, y: r.y, z: r.z, emphasis: crest * 0.58, weight: p.weight })
  }
  return out
}

let rafId: number | null = null
let phaseTime = DEFAULT_PHASE
let stateTime = 0
let stateBlend = props.active ? 1 : 0
let lastTs = 0

const stopLoop = () => {
  if (rafId !== null) {
    window.cancelAnimationFrame(rafId)
    rafId = null
  }
  lastTs = 0
}

// 还原 thinking-orbs 的 Breathing (ring) 动画；active 结束后波动收敛为 0 形成标准圆环
const renderBreathingCanvas = (
  ctx: CanvasRenderingContext2D,
  size: number,
  tSec: number,
  wobScale: number,
) => {
  const preset = resolveRingPreset(size)
  const t = tSec * preset.speed
  const cx = size / 2
  const cy = size / 2
  const R = (size / 2) * 0.78
  const camTilt = 0.3
  const rs = Math.pow(size / 300, 0.6)

  const rt = Math.sqrt(preset.count)
  const baseLanes = Math.max(2, Math.round(5 * rt))
  const segs = Math.max(2, Math.round(88 * rt))
  const lanes = Math.max(1, Math.round(baseLanes * preset.bandMul))

  const rBase = 1.1 * preset.size
  const rDepth = 1.7 * preset.size
  const wobMul = preset.wobMul * wobScale
  const wobAmp = 0.23 * wobMul
  const baseR = R / (1 + 0.85 * wobAmp)

  const ta = -camTilt
  const cosTa = Math.cos(ta)
  const sinTa = Math.sin(ta)
  const cosCam = Math.cos(camTilt)
  const sinCam = Math.sin(camTilt)

  const dots: RibbonDot[] = []

  for (let w = 0; w < lanes; w++) {
    const laneOff = (w - (lanes - 1) / 2) * 0.075
    const edge = Math.abs(w - (lanes - 1) / 2) / Math.max(1, (lanes - 1) / 2)

    for (let k = 0; k < segs; k++) {
      const a = (k / segs) * TAU
      const cosA = Math.cos(a)
      const sinA = Math.sin(a)

      const wob =
        (0.16 * Math.sin(a * 3 - t * 1.7 + w * 0.22) + 0.07 * Math.sin(a * 5 + t * 1.1)) * wobMul
      const radial = 1 + wob

      const x = cosA
      const y = cosTa * sinA - sinTa * laneOff
      const z = sinTa * sinA + cosTa * laneOff
      const len = Math.sqrt(x * x + y * y + z * z)
      const rr = baseR * radial

      const rx = (x / len) * rr
      const ry = (y / len) * rr
      const rz = (z / len) * rr

      const py1 = ry * cosCam - rz * sinCam
      const pz2 = ry * sinCam + rz * cosCam

      const depth = (pz2 / R + 1) / 2
      const dotR = Math.max(0.3, (rBase + rDepth * depth) * (1 - 0.25 * edge) * rs)
      const white = 0.52 - 0.44 * depth + 0.18 * edge
      const alpha = 0.4 + 0.6 * depth

      if (alpha >= 0.02) {
        dots.push({
          x: cx + rx,
          y: cy - py1,
          z: pz2,
          r: dotR,
          white,
          a: alpha,
        })
      }
    }
  }

  dots.sort((a, b) => a.z - b.z)

  const isDark = resolvedThemeMode.value === 'dark'
  for (let i = 0; i < dots.length; i++) {
    const d = dots[i]!
    const wClamped = Math.min(1, Math.max(0, d.white))
    const g = Math.round((isDark ? 1 - wClamped : wClamped) * 255)
    ctx.fillStyle = `rgba(${g},${g},${g},${d.a.toFixed(3)})`
    ctx.beginPath()
    ctx.arc(d.x, d.y, d.r, 0, TAU)
    ctx.fill()
  }
}

const renderShapingCanvas = (
  ctx: CanvasRenderingContext2D,
  size: number,
  tSec: number,
  morphStrength: number,
) => {
  const t = tSec * MORPH_PRESET_20.speed
  const cycleCount = MORPH_CYCLE.length
  const tc = t % (MORPH_SEG * cycleCount)
  const k = Math.floor(tc / MORPH_SEG)
  const local = tc - k * MORPH_SEG
  const m = local > MORPH_HOLD ? smoothE((local - MORPH_HOLD) / MORPH_TRANSITION) : 0

  const pA = MORPH_CYCLE[k]!
  const pB = MORPH_CYCLE[(k + 1) % cycleCount]!
  const spread = MORPH_PRESET_20.spread

  const pts: Array<[number, number]> = []
  for (let i = 0; i < MORPH_SAMPLES; i++) {
    const f = i / MORPH_SAMPLES
    const a = pA(f)
    const b = pB(f)
    const morphX = a[0] + (b[0] - a[0]) * m
    const morphY = a[1] + (b[1] - a[1]) * m
    const circlePt = MORPH_CIRCLE(f)
    const x = (circlePt[0] + (morphX - circlePt[0]) * morphStrength) * spread
    const y = (circlePt[1] + (morphY - circlePt[1]) * morphStrength) * spread
    pts.push([x, y])
  }

  const segLengths: number[] = []
  let total = 0
  for (let i = 0; i < MORPH_SAMPLES; i++) {
    const a = pts[i]!
    const b = pts[(i + 1) % MORPH_SAMPLES]!
    const len = Math.hypot(b[0] - a[0], b[1] - a[1])
    segLengths.push(len)
    total += len
  }

  const dotCount = Math.max(6, Math.round(34 * MORPH_PRESET_20.countScale))
  const rDot = MORPH_PRESET_20.rDot * MORPH_PRESET_20.sizeScale
  const dotRadius = Math.max(0.35, rDot * 1.35 * spread * size)
  const pulse = 1 + 0.02 * Math.sin(local * 3.1) * morphStrength
  const center = size / 2

  const isDark = resolvedThemeMode.value === 'dark'
  const gray = isDark ? 176 : 46
  ctx.fillStyle = `rgb(${gray},${gray},${gray})`

  let seg = 0
  let acc = 0
  for (let idx = 0; idx < dotCount; idx++) {
    const target = (idx / dotCount) * total
    while (acc + (segLengths[seg] ?? 0) < target && seg < MORPH_SAMPLES - 1) {
      acc += segLengths[seg] ?? 0
      seg++
    }
    const a = pts[seg]!
    const b = pts[(seg + 1) % MORPH_SAMPLES]!
    const segLen = segLengths[seg] ?? 0
    const frac = segLen ? Math.min(1, (target - acc) / segLen) : 0
    const x = (a[0] + (b[0] - a[0]) * frac) * pulse
    const y = (a[1] + (b[1] - a[1]) * frac) * pulse

    ctx.beginPath()
    ctx.arc(center + x * size, center + y * size, dotRadius, 0, TAU)
    ctx.fill()
  }
}

const renderCanvas = (t: number, morphStrength = stateBlend) => {
  const canvas = canvasRef.value
  if (!canvas) return
  const ctx = canvas.getContext('2d')
  canvasUnavailable.value = !ctx
  if (!ctx) return

  const size = orbSize.value
  const dpr = Math.min(window.devicePixelRatio || 1, 2)
  const targetPx = Math.round(size * dpr)
  if (canvas.width !== targetPx || canvas.height !== targetPx) {
    canvas.width = targetPx
    canvas.height = targetPx
  }

  ctx.setTransform(dpr, 0, 0, dpr, 0, 0)
  ctx.clearRect(0, 0, size, size)

  if (props.state === 'breathing') {
    renderBreathingCanvas(ctx, size, stateTime, morphStrength)
    return
  }

  if (props.state === 'shaping') {
    renderShapingCanvas(ctx, size, stateTime, morphStrength)
    return
  }

  const cx = size * 0.5
  const cy = size * 0.5
  const radius = size * 0.37
  const points = projectPoints(props.state, t)
  points.sort((a, b) => a.z - b.z)

  const isDark = resolvedThemeMode.value === 'dark'
  const baseRgb: [number, number, number] = isDark ? [226, 232, 240] : [15, 23, 42]
  const accentRgb: [number, number, number] = isDark ? [96, 165, 250] : [37, 99, 235]

  for (let i = 0; i < points.length; i++) {
    const p = points[i]!
    const scale = PERSP / (PERSP - p.z)
    const px = cx + p.x * radius * scale
    const py = cy - p.y * radius * scale
    const depth = Math.max(0, Math.min(1, (p.z + 1.08) / 2.16))
    const dotR = Math.max(
      0.42,
      size * 0.036 * p.weight * (0.48 + 0.66 * depth + 0.14 * p.emphasis * depth),
    )
    const alpha = Math.max(0.15, Math.min(0.98, 0.16 + 0.81 * Math.pow(depth, 1.35)))
    const mix = Math.max(0, Math.min(0.62, p.emphasis * depth))

    const r = Math.round(baseRgb[0] + (accentRgb[0] - baseRgb[0]) * mix)
    const g = Math.round(baseRgb[1] + (accentRgb[1] - baseRgb[1]) * mix)
    const b = Math.round(baseRgb[2] + (accentRgb[2] - baseRgb[2]) * mix)

    ctx.beginPath()
    ctx.arc(px, py, dotR, 0, TAU)
    ctx.fillStyle = `rgba(${r},${g},${b},${alpha.toFixed(3)})`
    ctx.fill()
  }
}

const isSettleState = (state: ThinkingOrbState) => state === 'breathing' || state === 'shaping'

const syncOrb = () => {
  stopLoop()
  if (typeof window === 'undefined') return
  if (!props.active && !props.iconOnly) return

  const reduced =
    typeof window.matchMedia === 'function' &&
    window.matchMedia('(prefers-reduced-motion: reduce)').matches

  if (reduced || document.hidden) {
    stateBlend = 0
    renderCanvas(DEFAULT_PHASE, 0)
    return
  }

  if (!props.active && isSettleState(props.state) && stateBlend <= 0.01) {
    stateBlend = 0
    renderCanvas(phaseTime, 0)
    return
  }

  renderCanvas(phaseTime, stateBlend)
  if (canvasUnavailable.value) return
  lastTs = performance.now()
  const tick = (now: number) => {
    if (document.hidden) {
      stopLoop()
      return
    }
    const dt = Math.min(0.05, Math.max(0, (now - lastTs) / 1000))
    lastTs = now
    phaseTime += dt

    if (isSettleState(props.state)) {
      if (props.active) {
        stateTime += dt
        stateBlend = Math.min(1, stateBlend + dt * 4)
      } else {
        stateBlend = Math.max(0, stateBlend - dt * 2.5)
      }
      renderCanvas(phaseTime, stateBlend)
      if (!props.active && stateBlend <= 0) {
        stopLoop()
        return
      }
    } else {
      if (!props.active) {
        stopLoop()
        return
      }
      renderCanvas(phaseTime, 1)
    }

    rafId = window.requestAnimationFrame(tick)
  }
  rafId = window.requestAnimationFrame(tick)
}

const handleVisibilityChange = () => {
  if (props.active || props.iconOnly) syncOrb()
}

watch(
  () => [props.active, props.state, props.size, props.iconOnly],
  () => {
    syncOrb()
  },
  { flush: 'post' },
)

watch(resolvedThemeMode, () => {
  if (props.active || props.iconOnly) {
    renderCanvas(phaseTime, stateBlend)
  }
})

onMounted(() => {
  document.addEventListener('visibilitychange', handleVisibilityChange)
  syncOrb()
})

onBeforeUnmount(() => {
  document.removeEventListener('visibilitychange', handleVisibilityChange)
  stopLoop()
})
</script>

<style scoped>
.thinking-orb-inline {
  position: relative;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
}

.stream-orb-footer {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  margin-top: 8px;
  animation: orbReveal 260ms cubic-bezier(0.16, 1, 0.3, 1) forwards;
  user-select: none;
}

.stream-orb-footer:only-child {
  margin-top: 0;
}

@keyframes orbReveal {
  from {
    opacity: 0;
    transform: translateY(4px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}

.thinking-orb-wrap {
  position: relative;
  width: 26px;
  height: 26px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
  border-radius: 50%;
}

.thinking-orb-canvas {
  display: block;
}

.thinking-orb-fallback {
  display: block;
  width: 20px;
  height: 20px;
  border: 2px dotted var(--fg-accent, #2563eb);
  border-radius: 50%;
}

.thinking-orb-fallback.is-active {
  animation: orb-fallback-spin 1.6s linear infinite;
}

@keyframes orb-fallback-spin {
  to { transform: rotate(360deg); }
}

@media (prefers-reduced-motion: reduce) {
  .thinking-orb-fallback.is-active { animation: none; }
}

.stream-orb-label {
  font-size: 12px;
  font-weight: 500;
  letter-spacing: 0.02em;
  color: var(--fg-text-muted, #64748b);
  display: inline-flex;
  align-items: center;
  gap: 6px;
}

.stream-orb-state {
  display: inline-block;
  color: var(--fg-text-sub, #475569);
  background: linear-gradient(
    110deg,
    var(--fg-text-muted, #64748b) 18%,
    var(--fg-text-main, #0f172a) 42%,
    var(--fg-accent, #2563eb) 50%,
    var(--fg-text-main, #0f172a) 58%,
    var(--fg-text-muted, #64748b) 82%
  );
  background-size: 220% 100%;
  -webkit-background-clip: text;
  background-clip: text;
  -webkit-text-fill-color: transparent;
  animation: traceShimmer 1.9s linear infinite;
}

@keyframes traceShimmer {
  0% {
    background-position: 120% 0;
  }
  100% {
    background-position: -120% 0;
  }
}

:global(html[data-theme='dark'] .stream-orb-state) {
  background: linear-gradient(
    110deg,
    #64748b 18%,
    #e2e8f0 42%,
    #60a5fa 50%,
    #e2e8f0 58%,
    #64748b 82%
  );
  background-size: 220% 100%;
  -webkit-background-clip: text;
  background-clip: text;
  -webkit-text-fill-color: transparent;
}

@media (prefers-reduced-motion: reduce) {
  .stream-orb-footer {
    animation: none;
  }

  .stream-orb-state {
    background: none;
    -webkit-text-fill-color: currentColor;
    animation: none;
  }
}
</style>
