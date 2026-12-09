<script setup lang="ts">
import { ref, computed, watch, nextTick, onMounted, onBeforeUnmount } from 'vue'
import { ElMessage, ElMessageBox, ElScrollbar } from 'element-plus'
import DOMPurify from 'dompurify'
import {
  View,
  Link,
  Delete,
  Loading,
  Document,
  Download,
  WarningFilled,
  Search,
  Close,
  Refresh,
  FolderOpened,
} from '@element-plus/icons-vue'
import {
  getAppendixList,
  deleteAppendix,
  getGeneratedHistoryList,
  deleteGeneratedHistory,
  resolveAppendixFileUrl,
} from '@/api/appendixHistory'
import { useTheme } from '@/composables/useTheme'
import { getFileIcon } from '@/utils/fileUtils'
import {
  attachGenieHoverPill,
  createGenieCardController,
  type GenieCardHandle,
  type GenieDirection,
} from '@/utils/genieMenu'
import openCardIcon from '@/assets/icons/files/icon-file-opencard.png'

// 定义接口类型
interface AppendixItem {
  file_id: string
  file_name: string
  file_url: string
  create_time?: string
}

const appendixDemoEnabled = import.meta.env.DEV && new URLSearchParams(window.location.search).has('appendix-demo')
const appendixDemoItems: AppendixItem[] = [
  { file_id: 'demo-appendix-1', file_name: '周末巡查情况汇总.pdf', file_url: '', create_time: '今天 09:42' },
  { file_id: 'demo-appendix-2', file_name: '值班交接记录.docx', file_url: '', create_time: '今天 08:15' },
  { file_id: 'demo-appendix-3', file_name: '重点点位台账.xlsx', file_url: '', create_time: '昨天 16:38' },
  { file_id: 'demo-appendix-4', file_name: '现场照片-东区.png', file_url: '', create_time: '昨天 14:06' },
  { file_id: 'demo-appendix-5', file_name: '回访说明.md', file_url: '', create_time: '11月27日 10:20' },
  { file_id: 'demo-appendix-6', file_name: '巡查数据导出.csv', file_url: '', create_time: '11月25日 17:12' },
]
const generatedDemoItems: AppendixItem[] = [
  { file_id: 'demo-generated-1', file_name: '本周工作简报.pdf', file_url: '', create_time: '今天 10:05' },
  { file_id: 'demo-generated-2', file_name: '走访记录汇编.docx', file_url: '', create_time: '昨天 18:24' },
  { file_id: 'demo-generated-3', file_name: '巡查统计结果.xlsx', file_url: '', create_time: '11月27日 15:30' },
  { file_id: 'demo-generated-4', file_name: '分析结果.json', file_url: '', create_time: '11月26日 11:42' },
]

interface AppendixListResponse {
  items: AppendixItem[]
  page: number
  total: number
  total_pages?: number
  totalPages?: number
}

type DrawerFileFilter = 'all' | 'doc' | 'xlsx' | 'pdf' | 'image' | 'code'

// ✅ 使用defineModel实现双向绑定
const visible = defineModel<boolean>('visible', { required: true })

const props = withDefaults(defineProps<{ mode?: 'panel' | 'dialog' | 'drawer' }>(), {
  mode: 'panel',
})

const drawerRef = ref<HTMLElement | null>(null)
const drawerWidth = ref(350)
const isResizingDrawer = ref(false)
const drawerTypeFilter = ref<DrawerFileFilter>('all')
const activeDrawerMenuId = ref<string | null>(null)
const drawerMenuPosition = ref<{ left: number; top: number }>({ left: 0, top: 0 })
const drawerMenuDirection = ref<GenieDirection>('bottom')
const fileMenuCardRef = ref<HTMLElement | null>(null)
const fileMenuContentRef = ref<HTMLElement | null>(null)
let fileMenuController: GenieCardHandle | null = null
let fileMenuPillCleanup: (() => void) | null = null
let dragStartX = 0
let dragStartWidth = 350
const supportsPointer = typeof window !== 'undefined' && typeof window.PointerEvent === 'function'
const drawerDownEvent = supportsPointer ? 'pointerdown' : 'mousedown'
const drawerMoveEvent = supportsPointer ? 'pointermove' : 'mousemove'
const drawerUpEvent = supportsPointer ? 'pointerup' : 'mouseup'
const drawerHoverEvent = supportsPointer ? 'pointerover' : 'mouseover'
const drawerLeaveEvent = supportsPointer ? 'pointerleave' : 'mouseleave'

const getDrawerFileKind = (filename: string): 'pdf' | 'xlsx' | 'doc' | 'image' | 'code' => {
  const lower = String(filename || '').toLowerCase()
  if (lower.endsWith('.pdf')) return 'pdf'
  if (/\.(xlsx?|csv)$/.test(lower)) return 'xlsx'
  if (/\.(png|jpe?g|gif|webp|bmp|svg)$/.test(lower)) return 'image'
  if (/\.(js|ts|jsx|tsx|py|json|html|css|md|txt|sql|sh)$/.test(lower)) return 'code'
  return 'doc'
}

const getDrawerFileExt = (filename: string): string => {
  const clean = String(filename || '').trim()
  const dotIdx = clean.lastIndexOf('.')
  if (dotIdx <= 0 || dotIdx === clean.length - 1) return ''
  const ext = clean.slice(dotIdx + 1).toUpperCase()
  return ext.length <= 6 ? ext : ext.slice(0, 6)
}

const drawerFilteredList = computed(() => {
  if (drawerTypeFilter.value === 'all') return filteredList.value
  return filteredList.value.filter((item) => {
    const kind = getDrawerFileKind(item.file_name)
    return kind === drawerTypeFilter.value
  })
})

const activeDrawerMenuItem = computed(() => {
  if (!activeDrawerMenuId.value) return null
  return (
    drawerFilteredList.value.find((item) => item.file_id === activeDrawerMenuId.value) ??
    appendixList.value.find((item) => item.file_id === activeDrawerMenuId.value) ??
    null
  )
})

const cleanupFileMenuRuntime = () => {
  fileMenuPillCleanup?.()
  fileMenuPillCleanup = null
  fileMenuController?.destroy()
  fileMenuController = null
}

const closeDrawerActionMenu = (immediate = false) => {
  if (!activeDrawerMenuId.value) return
  if (immediate || !fileMenuController) {
    cleanupFileMenuRuntime()
    activeDrawerMenuId.value = null
    return
  }
  fileMenuController.close(drawerMenuDirection.value, () => {
    cleanupFileMenuRuntime()
    activeDrawerMenuId.value = null
  })
}

const openDrawerActionMenu = (event: MouseEvent, item: AppendixItem) => {
  if (activeDrawerMenuId.value === item.file_id) {
    closeDrawerActionMenu()
    return
  }
  const trigger = event.currentTarget as HTMLElement | null
  const rect = trigger?.getBoundingClientRect()
  if (!rect) return
  const popoverWidth = 156
  let left = rect.right - popoverWidth
  let top = rect.bottom + 6
  let direction: GenieDirection = 'bottom'
  if (left < 10) left = 10
  if (top + 168 > window.innerHeight) {
    top = rect.top - 168
    direction = 'top'
  }
  cleanupFileMenuRuntime()
  drawerMenuPosition.value = { left, top }
  drawerMenuDirection.value = direction
  activeDrawerMenuId.value = item.file_id
  nextTick(() => {
    if (!fileMenuCardRef.value || !fileMenuContentRef.value) return
    fileMenuController = createGenieCardController({
      card: fileMenuCardRef.value,
      content: fileMenuContentRef.value,
    })
    fileMenuPillCleanup = attachGenieHoverPill(fileMenuContentRef.value, '.file-menu-item')
    fileMenuController.open(direction)
  })
}

const handleDrawerPointerMove = (event: MouseEvent) => {
  if (!isResizingDrawer.value) return
  const delta = dragStartX - event.clientX
  drawerWidth.value = Math.min(560, Math.max(280, Math.round(dragStartWidth + delta)))
  window.dispatchEvent(new Event('resize'))
}

const stopDrawerResize = () => {
  if (!isResizingDrawer.value) return
  isResizingDrawer.value = false
  document.body.classList.remove('resizing-drawer')
  document.body.style.cursor = ''
  window.removeEventListener(drawerMoveEvent, handleDrawerPointerMove)
  window.removeEventListener(drawerUpEvent, stopDrawerResize)
  window.removeEventListener('pointercancel', stopDrawerResize)
  window.dispatchEvent(new Event('resize'))
}

const startDrawerResize = (event: MouseEvent) => {
  if (event.button !== 0) return
  isResizingDrawer.value = true
  dragStartX = event.clientX
  dragStartWidth = drawerRef.value?.getBoundingClientRect().width || drawerWidth.value
  document.body.classList.add('resizing-drawer')
  document.body.style.cursor = 'col-resize'
  window.addEventListener(drawerMoveEvent, handleDrawerPointerMove)
  window.addEventListener(drawerUpEvent, stopDrawerResize)
  if (supportsPointer) window.addEventListener('pointercancel', stopDrawerResize)
}

const resetDrawerWidth = () => {
  drawerWidth.value = 350
  window.dispatchEvent(new Event('resize'))
  ElMessage.info('已恢复默认面板宽度 (350px)')
}

// 与旗舰版一致：点击抽屉外部区域自动平滑收起（忽略预览弹窗、确认框与侧边栏开关按钮）
const handleDocumentPointerDown = (event: MouseEvent) => {
  const target = event.target as HTMLElement | null
  if (!target) return

  if (
    activeDrawerMenuId.value &&
    !target.closest('.file-action-popover') &&
    !target.closest('.ios-row-more-btn')
  ) {
    closeDrawerActionMenu()
  }

  if (props.mode !== 'drawer' || !visible.value || isResizingDrawer.value || previewVisible.value) {
    return
  }

  if (
    drawerRef.value?.contains(target) ||
    target.closest('.my-space-drawer-btn') ||
    target.closest('.file-action-popover') ||
    target.closest('.el-overlay') ||
    target.closest('.el-message-box') ||
    target.closest('.el-dialog')
  ) {
    return
  }

  visible.value = false
}

const handleDrawerKeydown = (event: KeyboardEvent) => {
  if (event.key !== 'Escape') return
  if (activeDrawerMenuId.value) {
    closeDrawerActionMenu()
    return
  }
  if (props.mode === 'drawer' && visible.value && !previewVisible.value) {
    visible.value = false
  }
}

const { resolvedThemeMode } = useTheme()

const gnStageRef = ref<HTMLElement | null>(null)
const gnCanvasRef = ref<HTMLCanvasElement | null>(null)
const gnListRef = ref<HTMLUListElement | null>(null)
const gnOverlayRef = ref<HTMLUListElement | null>(null)
const gnFallbackRef = ref<HTMLSpanElement | null>(null)

// ==================== ReactBits GooeyNav 液态粘滞导航引擎 ====================
const GN_MAX_DROPS = 32
const GN_MAX_PILLS = 4
const GN_MARGIN = 36

const GN_VERTEX_SHADER = `#version 300 es
in vec2 aPosition;
void main() {
  gl_Position = vec4(aPosition, 0.0, 1.0);
}
`

const GN_FRAGMENT_SHADER = `#version 300 es
precision highp float;

uniform vec2 uSize;
uniform float uRatio;
uniform vec4 uPills[${GN_MAX_PILLS}];
uniform vec4 uHover;
uniform vec4 uDrops[${GN_MAX_DROPS}];
uniform vec2 uTails[${GN_MAX_DROPS}];
uniform vec3 uTints[${GN_MAX_DROPS}];
uniform int uCount;
uniform float uSmooth;
uniform vec3 uPill;
uniform vec4 uHoverColor;
uniform float uShadow;

out vec4 outColor;

float sdPill(vec2 p, vec4 box) {
  vec2 extent = max(box.zw, vec2(0.0));
  float r = min(extent.x, extent.y);
  vec2 q = abs(p - box.xy) - extent + r;
  return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
}

float sdCapsule(vec2 p, vec2 a, vec2 b, float r) {
  vec2 pa = p - a;
  vec2 ba = b - a;
  float h = clamp(dot(pa, ba) / max(dot(ba, ba), 0.0001), 0.0, 1.0);
  return length(pa - ba * h) - r;
}

vec4 blend(vec4 a, vec4 b, float k) {
  float h = clamp(0.5 + 0.5 * (b.w - a.w) / k, 0.0, 1.0);
  return vec4(mix(b.rgb, a.rgb, h), mix(b.w, a.w, h) - k * h * (1.0 - h));
}

vec4 field(vec2 p) {
  vec4 shape = vec4(uPill, 1e5);
  for (int i = 0; i < ${GN_MAX_PILLS}; i++) {
    vec4 pill = uPills[i];
    if (pill.z <= 0.0) continue;
    shape = blend(shape, vec4(uPill, sdPill(p, pill)), uSmooth);
  }
  for (int i = 0; i < ${GN_MAX_DROPS}; i++) {
    if (i >= uCount) break;
    vec4 drop = uDrops[i];
    if (drop.z <= 0.0) continue;
    float d = sdCapsule(p, drop.xy, drop.xy - uTails[i], drop.z);
    if (d > shape.w + uSmooth) continue;
    shape = blend(shape, vec4(uTints[i], d), uSmooth);
  }
  return shape;
}

void main() {
  vec2 p = vec2(gl_FragCoord.x, uSize.y * uRatio - gl_FragCoord.y) / uRatio;
  vec4 shape = field(p);
  float d = shape.w;
  float aa = max(fwidth(d), 0.35);
  float body = clamp(0.5 - d / aa, 0.0, 1.0);

  vec2 grad = vec2(dFdx(d), -dFdy(d));
  vec2 n = length(grad) > 0.0001 ? normalize(grad) : vec2(0.0, 1.0);
  float rim = (1.0 - smoothstep(0.0, 1.6, -d)) * max(0.0, -n.y) * 0.3;
  vec3 fill = mix(shape.rgb, vec3(1.0), rim) * (1.0 - 0.06 * max(0.0, n.y) * (1.0 - smoothstep(0.0, 6.0, -d)));

  float lifted = field(p - vec2(0.0, 3.0)).w;
  float shadow = (1.0 - smoothstep(-3.0, 9.0, lifted)) * uShadow * (1.0 - body);

  float hover = clamp(0.5 - sdPill(p, uHover) / aa, 0.0, 1.0) * uHoverColor.a;

  vec4 color = vec4(0.0, 0.0, 0.0, shadow);
  color = vec4(uHoverColor.rgb * hover, hover) + color * (1.0 - hover);
  color = vec4(fill * body, body) + color * (1.0 - body);
  outColor = color;
}
`

type RgbaTuple = [number, number, number, number]

const gnParseRgba = (value: string): RgbaTuple => {
  const match = /^#?([0-9a-f]{3}|[0-9a-f]{6})$/i.exec(value.trim())
  if (match) {
    const raw = match[1]
    const hex = raw.length === 3 ? raw.replace(/./g, (d) => d + d) : raw
    return [
      parseInt(hex.slice(0, 2), 16) / 255,
      parseInt(hex.slice(2, 4), 16) / 255,
      parseInt(hex.slice(4, 6), 16) / 255,
      1,
    ]
  }
  const rgba = /rgba?\(([^)]+)\)/i.exec(value)
  if (rgba) {
    const parts = rgba[1].split(',').map((p) => parseFloat(p))
    return [parts[0] / 255, parts[1] / 255, parts[2] / 255, parts[3] ?? 1]
  }
  return [1, 1, 1, 1]
}

const gnClamp01 = (v: number) => Math.min(1, Math.max(0, v))
const gnTravelEase = (t: number) => {
  const x = gnClamp01(t)
  return x < 0.5 ? 4 * x * x * x : 1 - (-2 * x + 2) ** 3 / 2
}
const gnBezier = (a: number, b: number, c: number, d: number, t: number) => {
  const u = 1 - t
  return u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d
}
const gnPillPath = (x: number, y: number, w: number, h: number) => {
  if (w <= 0.5 || h <= 0.5) return ''
  const r = Math.min(w, h) / 2
  return `M${x + r},${y}H${x + w - r}A${r},${r} 0 0 1 ${x + w},${y + r}V${y + h - r}A${r},${r} 0 0 1 ${x + w - r},${y + h}H${x + r}A${r},${r} 0 0 1 ${x},${y + h - r}V${y + r}A${r},${r} 0 0 1 ${x + r},${y}Z`
}

const GN_UNIFORM_NAMES = [
  'uSize',
  'uRatio',
  'uPills',
  'uHover',
  'uDrops',
  'uTails',
  'uTints',
  'uCount',
  'uSmooth',
  'uPill',
  'uHoverColor',
  'uShadow',
] as const

type GnUniformName = (typeof GN_UNIFORM_NAMES)[number]

interface GnPipeline {
  program: WebGLProgram
  uniforms: Record<GnUniformName, WebGLUniformLocation | null>
  buffer: WebGLBuffer
  position: number
}

interface GnRect {
  x: number
  y: number
  w: number
  h: number
}

interface GnPillState {
  mass: number
  scale: number
  velocity: number
  outgoing: number
}

interface GnDrop {
  x: number
  y: number
  vx: number
  vy: number
  mass: number
  size: number
  given: number
  source: number
  index: number
  leave: number
  emerged: number
  absorbed: number
  state: 'waiting' | 'flying' | 'absorbing'
  tint: RgbaTuple | null
  start?: number
  duration?: number
  path?: [number, number, number, number, number, number, number, number]
}

interface GnBox {
  cx: number
  cy: number
  hw: number
  hh: number
}

interface GnBlob {
  x: number
  y: number
  r: number
  tx: number
  ty: number
  tint: RgbaTuple | null
}

function gnCompileShader(gl: WebGL2RenderingContext, type: number, src: string): WebGLShader | null {
  const shader = gl.createShader(type)
  if (!shader) return null
  gl.shaderSource(shader, src)
  gl.compileShader(shader)
  if (!gl.getShaderParameter(shader, gl.COMPILE_STATUS)) {
    gl.deleteShader(shader)
    return null
  }
  return shader
}

function gnBuildPipeline(gl: WebGL2RenderingContext): GnPipeline | null {
  const vs = gnCompileShader(gl, gl.VERTEX_SHADER, GN_VERTEX_SHADER)
  const fs = gnCompileShader(gl, gl.FRAGMENT_SHADER, GN_FRAGMENT_SHADER)
  if (!vs || !fs) {
    if (vs) gl.deleteShader(vs)
    if (fs) gl.deleteShader(fs)
    return null
  }

  const program = gl.createProgram()
  if (!program) {
    gl.deleteShader(vs)
    gl.deleteShader(fs)
    return null
  }

  gl.attachShader(program, vs)
  gl.attachShader(program, fs)
  gl.linkProgram(program)
  gl.deleteShader(vs)
  gl.deleteShader(fs)

  if (!gl.getProgramParameter(program, gl.LINK_STATUS)) {
    gl.deleteProgram(program)
    return null
  }

  const uniforms = {} as Record<GnUniformName, WebGLUniformLocation | null>
  for (const name of GN_UNIFORM_NAMES) {
    uniforms[name] = gl.getUniformLocation(program, name)
  }

  const buffer = gl.createBuffer()
  if (!buffer) {
    gl.deleteProgram(program)
    return null
  }

  gl.bindBuffer(gl.ARRAY_BUFFER, buffer)
  gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 1, -1, -1, 1, 1, 1]), gl.STATIC_DRAW)

  return {
    program,
    uniforms,
    buffer,
    position: gl.getAttribLocation(program, 'aPosition'),
  }
}

class GooeyNavEngine {
  private stage: HTMLElement
  private canvas: HTMLCanvasElement
  private list: HTMLElement
  private overlay: HTMLElement
  private fallback: HTMLElement | null

  private gl: WebGL2RenderingContext | null = null
  private pipeline: GnPipeline | null = null

  private target: number
  private animationTime = 550
  private particleCount = 12
  private timeVariance = 220
  private spread = 34
  private gooeyness = 0.5
  private wobble = 0.45

  private pills = new Map<number, GnPillState>()
  private drops: GnDrop[] = []
  private hover = { x: 0, y: 0, w: 0, h: 0, alpha: 0, index: -1 }

  private pillData = new Float32Array(GN_MAX_PILLS * 4)
  private dropData = new Float32Array(GN_MAX_DROPS * 4)
  private tailData = new Float32Array(GN_MAX_DROPS * 2)
  private tintData = new Float32Array(GN_MAX_DROPS * 3)

  private pillRgb: RgbaTuple = [0.15, 0.15, 0.16, 1]
  private hoverRgb: RgbaTuple = [0.09, 0.09, 0.11, 0.06]
  private shadow = 0.18

  private view = { width: 0, height: 0 }
  private rects: GnRect[] = []
  private raf = 0
  private last = 0
  private resizeObserver: ResizeObserver | null = null
  private disposed = false

  constructor(options: {
    stage: HTMLElement
    canvas: HTMLCanvasElement
    list: HTMLElement
    overlay: HTMLElement
    fallback: HTMLElement | null
    initialIndex: number
    isDark: boolean
  }) {
    this.stage = options.stage
    this.canvas = options.canvas
    this.list = options.list
    this.overlay = options.overlay
    this.fallback = options.fallback
    this.target = options.initialIndex

    this.initGL()
    this.bindEvents()
    this.updateTheme(options.isDark)
    this.measure()
    this.settle(this.target)
  }

  private initGL() {
    this.gl = this.canvas.getContext('webgl2', {
      alpha: true,
      premultipliedAlpha: true,
      antialias: false,
    })
    this.pipeline = this.gl ? gnBuildPipeline(this.gl) : null
    if (this.fallback) this.fallback.style.display = this.pipeline ? 'none' : 'block'
    this.canvas.style.display = this.pipeline ? 'block' : 'none'
  }

  updateTheme(isDark: boolean) {
    const pillColor = isDark ? '#3b82f6' : '#2563eb'
    this.pillRgb = gnParseRgba(pillColor)
    this.hoverRgb = isDark
      ? gnParseRgba('rgba(96, 165, 250, 0.16)')
      : gnParseRgba('rgba(37, 99, 235, 0.1)')
    this.shadow = isDark ? 0.35 : 0.2
    this.render()
  }

  measure() {
    const box = this.stage.getBoundingClientRect()
    if (box.width === 0 || box.height === 0) return

    const ratio = Math.min(window.devicePixelRatio || 1, 2)
    this.view.width = box.width
    this.view.height = box.height
    const outerWidth = box.width + GN_MARGIN * 2
    const outerHeight = box.height + GN_MARGIN * 2

    Object.assign(this.canvas.style, {
      left: `${-GN_MARGIN}px`,
      top: `${-GN_MARGIN}px`,
      width: `${outerWidth}px`,
      height: `${outerHeight}px`,
    })

    const width = Math.max(1, Math.round(outerWidth * ratio))
    const height = Math.max(1, Math.round(outerHeight * ratio))
    if (this.canvas.width !== width || this.canvas.height !== height) {
      this.canvas.width = width
      this.canvas.height = height
    }

    this.rects = Array.from(this.list.children).map((item) => {
      const rect = item.getBoundingClientRect()
      return {
        x: rect.left - box.left,
        y: rect.top - box.top,
        w: rect.width,
        h: rect.height,
      }
    })
  }

  settle(index: number) {
    this.pills.clear()
    this.drops.length = 0
    this.target = index
    const state = this.pill(index)
    state.mass = 1
    state.scale = 1
    state.velocity = 0
    this.render()
  }

  go(index: number) {
    if (index === this.target) return
    const reduced = window.matchMedia?.('(prefers-reduced-motion: reduce)').matches
    if (reduced || !this.rects[index] || this.target < 0) {
      this.settle(index)
      return
    }

    const now = performance.now()
    this.target = index
    this.pill(index)

    for (const drop of this.drops) {
      drop.index = index
      if (drop.state === 'flying') this.plan(drop, index, now, false)
      if (drop.state === 'absorbing') {
        drop.state = 'flying'
        drop.mass *= 1 - drop.absorbed
        drop.absorbed = 0
        this.plan(drop, index, now, false)
      }
    }

    for (const f of this.pills.keys()) {
      if (f !== index) this.emit(f, index, now)
    }

    this.wake()
  }

  syncLayout() {
    this.measure()
    if (!this.drops.length) {
      this.settle(this.target)
    } else {
      this.render()
    }
  }

  destroy() {
    this.disposed = true
    if (this.raf) {
      cancelAnimationFrame(this.raf)
      this.raf = 0
    }
    this.resizeObserver?.disconnect()
    this.resizeObserver = null
    this.list.removeEventListener(drawerHoverEvent, this.onPointerOver)
    this.list.removeEventListener(drawerLeaveEvent, this.onPointerLeave)
    window.removeEventListener('resize', this.onWindowResize)
    if (this.gl && this.pipeline) {
      this.gl.deleteBuffer(this.pipeline.buffer)
      this.gl.deleteProgram(this.pipeline.program)
    }
    this.pipeline = null
    this.gl = null
  }

  private pill(index: number): GnPillState {
    if (!this.pills.has(index)) {
      this.pills.set(index, { mass: 0, scale: 0, velocity: 0, outgoing: 0 })
    }
    return this.pills.get(index)!
  }

  private shape(index: number, amount: number): GnRect | null {
    const rect = this.rects[index]
    if (!rect || amount <= 0.002) return null
    const h = rect.h * Math.min(1.08, 0.42 + 0.58 * Math.sqrt(Math.max(0, amount)))
    const w = Math.max(h, rect.w * Math.max(0, amount) ** 0.75)
    return { x: rect.x + rect.w / 2 - w / 2, y: rect.y + rect.h / 2 - h / 2, w, h }
  }

  private plan(drop: GnDrop, index: number, now: number, fresh: boolean) {
    const rect = this.rects[index]
    if (!rect) return
    const reach = Math.max(0, this.spread)
    const ex = rect.x + rect.w / 2 + (Math.random() - 0.5) * rect.w * 0.45
    const ey = rect.y + rect.h / 2 + (Math.random() - 0.5) * rect.h * 0.2
    const base = Math.max(0.15, this.animationTime / 1000)
    const variance = (Math.random() - 0.5) * (Math.max(0, this.timeVariance) / 1000)
    const duration = Math.max(0.15, base * (0.62 + Math.random() * 0.32) + variance * 0.6)
    const out = Math.random() * Math.PI * 2
    const into = Math.random() * Math.PI * 2
    const burst = reach * (0.7 + Math.random() * 0.6)
    const swing = reach * (0.55 + Math.random() * 0.55)
    const carry = Math.min(duration / 3, 0.12)

    drop.index = index
    drop.start = now
    drop.duration = duration
    drop.path = [
      drop.x,
      drop.y,
      fresh ? drop.x + Math.cos(out) * burst * 1.6 : drop.x + drop.vx * carry,
      fresh ? drop.y + Math.sin(out) * burst * 1.6 : drop.y + drop.vy * carry,
      ex + Math.cos(into) * swing * 1.5,
      ey + Math.sin(into) * swing * 1.5,
      ex,
      ey,
    ]
  }

  private emit(from: number, to: number, now: number) {
    const source = this.pills.get(from)
    const rect = this.rects[from]
    if (!source || !rect || !this.rects[to]) return
    const available = source.mass - source.outgoing
    if (available <= 0.002) return
    const room = GN_MAX_DROPS - this.drops.length
    const count = Math.min(room, Math.max(1, Math.round(Math.max(1, this.particleCount) * available)))
    if (count <= 0) return
    const windowTime = Math.max(0.15, this.animationTime / 1000) * 0.16

    for (let i = 0; i < count; i++) {
      const mass = available / count
      source.outgoing += mass
      this.drops.push({
        x: rect.x + rect.w / 2 + (Math.random() - 0.5) * rect.w * 0.6,
        y: rect.y + rect.h / 2 + (Math.random() - 0.5) * rect.h * 0.3,
        vx: 0,
        vy: 0,
        mass,
        size: 0.8 + Math.random() * 0.4,
        given: 0,
        source: from,
        index: to,
        leave: now + Math.random() * windowTime * 1000,
        emerged: 0,
        absorbed: 0,
        state: 'waiting',
        tint: null,
      })
    }
  }

  private trace(boxes: GnBox[], blobs: GnBlob[], smooth: number): string {
    const field = (x: number, y: number) => {
      let d = 1e5
      const merge = (value: number) => {
        const h = gnClamp01(0.5 + (0.5 * (value - d)) / smooth)
        d = value + (d - value) * h - smooth * h * (1 - h)
      }
      for (const box of boxes) {
        const r = Math.min(box.hw, box.hh)
        const qx = Math.abs(x - box.cx) - box.hw + r
        const qy = Math.abs(y - box.cy) - box.hh + r
        merge(Math.hypot(Math.max(qx, 0), Math.max(qy, 0)) + Math.min(Math.max(qx, qy), 0) - r)
      }
      for (const blob of blobs) {
        const px = x - blob.x
        const py = y - blob.y
        const bx = -blob.tx
        const by = -blob.ty
        const span = bx * bx + by * by
        const h = span > 0.0001 ? gnClamp01((px * bx + py * by) / span) : 0
        const value = Math.hypot(px - bx * h, py - by * h) - blob.r
        if (value > d + smooth) continue
        merge(value)
      }
      return d
    }

    const step = 2
    const parts: string[] = []
    for (let y = 0; y < this.view.height; y += 1) {
      const cy = y + 0.5
      let previous = field(0, cy)
      let start: number | null = previous < 0 ? 0 : null
      for (let x = step; x <= this.view.width + step; x += step) {
        const value = field(Math.min(x, this.view.width), cy)
        if (previous < 0 !== value < 0) {
          const cross = x - step + (step * previous) / (previous - value)
          if (value < 0) {
            start = cross
          } else if (start !== null) {
            parts.push(`M${start.toFixed(1)},${y}H${cross.toFixed(1)}V${y + 1}H${start.toFixed(1)}Z`)
            start = null
          }
        }
        previous = value
      }
      if (start !== null) {
        parts.push(
          `M${start.toFixed(1)},${y}H${this.view.width}V${y + 1}H${start.toFixed(1)}Z`,
        )
      }
    }
    return parts.join('')
  }

  private render() {
    if (this.view.width <= 0 || this.view.height <= 0) return

    const height = this.rects[this.target]?.h ?? this.rects[0]?.h ?? 30
    const smooth = height * (0.18 + 0.5 * gnClamp01(this.gooeyness))
    const boxes: GnBox[] = []
    const blobs: GnBlob[] = []

    for (const [index, state] of this.pills) {
      const box = this.shape(index, state.scale)
      if (box) {
        boxes.push({ cx: box.x + box.w / 2, cy: box.y + box.h / 2, hw: box.w / 2, hh: box.h / 2 })
      }
    }

    for (const drop of this.drops) {
      if (drop.state === 'waiting') continue
      const radius = 0.26 * height * drop.size * Math.min(drop.emerged, 1 - drop.absorbed)
      if (radius <= 0.05) continue
      const speed = Math.hypot(drop.vx, drop.vy)
      const length = Math.min(radius * 1.1, speed * 0.018)
      blobs.push({
        x: drop.x,
        y: drop.y,
        r: radius,
        tx: speed > 0.01 ? (drop.vx / speed) * length : 0,
        ty: speed > 0.01 ? (drop.vy / speed) * length : 0,
        tint: drop.tint,
      })
    }

    const settledPill = boxes.length === 1 && !blobs.length
    if (settledPill) {
      const box = boxes[0]
      this.overlay.style.clipPath = `path('${gnPillPath(box.cx - box.hw, box.cy - box.hh, box.hw * 2, box.hh * 2)}')`
    } else {
      this.overlay.style.clipPath = `path('${this.trace(boxes, blobs, smooth) || 'M0,0Z'}')`
    }
    this.overlay.style.visibility = 'visible'

    if (!this.pipeline || !this.gl) {
      const box = this.shape(this.target, 1)
      if (box && this.fallback) {
        this.fallback.style.transform = `translate(${box.x.toFixed(2)}px, ${box.y.toFixed(2)}px)`
        this.fallback.style.width = `${box.w}px`
        this.fallback.style.height = `${box.h}px`
        this.fallback.style.opacity = '1'
      }
      return
    }

    let slot = 0
    for (const box of boxes) {
      if (slot >= GN_MAX_PILLS) break
      this.pillData[slot * 4] = box.cx + GN_MARGIN
      this.pillData[slot * 4 + 1] = box.cy + GN_MARGIN
      this.pillData[slot * 4 + 2] = box.hw
      this.pillData[slot * 4 + 3] = box.hh
      slot += 1
    }
    this.pillData.fill(0, slot * 4)

    let count = 0
    for (const blob of blobs) {
      if (count >= GN_MAX_DROPS) break
      this.dropData[count * 4] = blob.x + GN_MARGIN
      this.dropData[count * 4 + 1] = blob.y + GN_MARGIN
      this.dropData[count * 4 + 2] = blob.r
      this.dropData[count * 4 + 3] = 0
      this.tailData[count * 2] = blob.tx
      this.tailData[count * 2 + 1] = blob.ty
      const tint = blob.tint || this.pillRgb
      this.tintData[count * 3] = tint[0]
      this.tintData[count * 3 + 1] = tint[1]
      this.tintData[count * 3 + 2] = tint[2]
      count += 1
    }

    const { gl, pipeline } = this
    const { program, uniforms, buffer, position } = pipeline
    gl.viewport(0, 0, this.canvas.width, this.canvas.height)
    gl.clearColor(0, 0, 0, 0)
    gl.clear(gl.COLOR_BUFFER_BIT)
    gl.useProgram(program)
    gl.bindBuffer(gl.ARRAY_BUFFER, buffer)
    gl.enableVertexAttribArray(position)
    gl.vertexAttribPointer(position, 2, gl.FLOAT, false, 0, 0)
    gl.uniform2f(uniforms.uSize, this.view.width + GN_MARGIN * 2, this.view.height + GN_MARGIN * 2)
    gl.uniform1f(
      uniforms.uRatio,
      this.canvas.width / Math.max(1, this.view.width + GN_MARGIN * 2),
    )
    gl.uniform4fv(uniforms.uPills, this.pillData)
    gl.uniform4f(
      uniforms.uHover,
      this.hover.x + GN_MARGIN,
      this.hover.y + GN_MARGIN,
      this.hover.w / 2,
      this.hover.h / 2,
    )
    gl.uniform4fv(uniforms.uDrops, this.dropData)
    gl.uniform2fv(uniforms.uTails, this.tailData)
    gl.uniform3fv(uniforms.uTints, this.tintData)
    gl.uniform1i(uniforms.uCount, count)
    gl.uniform1f(uniforms.uSmooth, smooth)
    gl.uniform3f(uniforms.uPill, this.pillRgb[0], this.pillRgb[1], this.pillRgb[2])
    gl.uniform4f(
      uniforms.uHoverColor,
      this.hoverRgb[0],
      this.hoverRgb[1],
      this.hoverRgb[2],
      this.hoverRgb[3] * this.hover.alpha,
    )
    gl.uniform1f(uniforms.uShadow, this.shadow)
    gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4)
  }

  private frame = (now: number) => {
    this.raf = 0
    if (this.disposed) return

    const dt = Math.min(0.05, (now - this.last) / 1000 || 0)
    this.last = now
    const emergeTime = 0.09
    const absorbTime = 0.12

    for (let i = this.drops.length - 1; i >= 0; i--) {
      const drop = this.drops[i]
      if (drop.state === 'waiting') {
        if (now < drop.leave) continue
        drop.state = 'flying'
        this.plan(drop, drop.index, now, true)
      }
      if (drop.state === 'flying') {
        drop.emerged = Math.min(1, drop.emerged + dt / emergeTime)
        const source = this.pills.get(drop.source)
        if (source && drop.given < drop.mass) {
          const step = Math.min(drop.mass * (dt / emergeTime), drop.mass - drop.given)
          source.mass = Math.max(0, source.mass - step)
          source.outgoing = Math.max(0, source.outgoing - step)
          drop.given += step
        }
        const t = gnClamp01((now - (drop.start ?? now)) / 1000 / (drop.duration ?? 1))
        const eased = gnTravelEase(t)
        const [x0, y0, x1, y1, x2, y2, x3, y3] = drop.path || [
          drop.x,
          drop.y,
          drop.x,
          drop.y,
          drop.x,
          drop.y,
          drop.x,
          drop.y,
        ]
        const x = gnBezier(x0, x1, x2, x3, eased)
        const y = gnBezier(y0, y1, y2, y3, eased)
        if (dt > 0) {
          drop.vx = (x - drop.x) / dt
          drop.vy = (y - drop.y) / dt
        }
        drop.x = x
        drop.y = y
        if (t >= 1) drop.state = 'absorbing'
      }
      if (drop.state === 'absorbing') {
        const step = Math.min(1 - drop.absorbed, dt / absorbTime)
        drop.absorbed += step
        drop.vx *= 0.8
        drop.vy *= 0.8
        const host = this.pill(drop.index)
        host.mass = Math.min(1, host.mass + drop.mass * step)
        if (drop.absorbed >= 1) this.drops.splice(i, 1)
      }
    }

    const zeta = 1 - 0.72 * gnClamp01(this.wobble)
    const omega = 26
    const steps = Math.max(1, Math.ceil(dt / (1 / 240)))
    const h = dt / steps

    for (const [index, state] of this.pills) {
      for (let n = 0; n < steps; n++) {
        state.velocity +=
          (omega * omega * (state.mass - state.scale) - 2 * zeta * omega * state.velocity) * h
        state.scale += state.velocity * h
      }
      if (
        index !== this.target &&
        state.mass <= 0.002 &&
        state.outgoing <= 0.002 &&
        Math.abs(state.scale) < 0.004
      ) {
        this.pills.delete(index)
      }
    }

    if (this.hover.index >= 0 && this.rects[this.hover.index]) {
      const rect = this.rects[this.hover.index]
      const k = 1 - Math.exp(-dt / 0.06)
      this.hover.x += (rect.x + rect.w / 2 - this.hover.x) * k
      this.hover.y += (rect.y + rect.h / 2 - this.hover.y) * k
      this.hover.w += (rect.w - this.hover.w) * k
      this.hover.h += (rect.h - this.hover.h) * k
    }

    const hoverGoal = this.hover.index >= 0 && this.hover.index !== this.target ? 1 : 0
    this.hover.alpha += (hoverGoal - this.hover.alpha) * (1 - Math.exp(-dt / 0.08))

    this.render()

    const host = this.pills.get(this.target)
    const resting =
      this.drops.length === 0 &&
      this.pills.size === 1 &&
      host &&
      Math.abs(host.mass - host.scale) < 0.0008 &&
      Math.abs(host.velocity) < 0.004
    const hoverRect = this.rects[this.hover.index]
    const hovering =
      Math.abs(hoverGoal - this.hover.alpha) > 0.003 ||
      (hoverRect &&
        Math.abs(hoverRect.x + hoverRect.w / 2 - this.hover.x) +
          Math.abs(hoverRect.w - this.hover.w) >
          0.1)

    if (!resting || hovering) {
      this.raf = requestAnimationFrame(this.frame)
    } else if (host) {
      host.mass = 1
      host.scale = 1
      host.velocity = 0
      this.hover.alpha = hoverGoal
      this.render()
    }
  }

  private wake() {
    if (this.raf || this.disposed) return
    this.last = performance.now()
    this.raf = requestAnimationFrame(this.frame)
  }

  private onPointerOver = (e: MouseEvent) => {
    const target = e.target as HTMLElement | null
    const item = target?.closest<HTMLElement>('[data-gooey-index]')
    if (!item || !this.list.contains(item)) return
    const index = Number(item.dataset.gooeyIndex)
    const rect = this.rects[index]
    if (!rect) return
    if (this.hover.alpha < 0.01) {
      this.hover.x = rect.x + rect.w / 2
      this.hover.y = rect.y + rect.h / 2
      this.hover.w = rect.w
      this.hover.h = rect.h
    }
    this.hover.index = index
    this.wake()
  }

  private onPointerLeave = () => {
    this.hover.index = -1
    this.wake()
  }

  private onWindowResize = () => {
    this.syncLayout()
  }

  private bindEvents() {
    this.list.addEventListener(drawerHoverEvent, this.onPointerOver)
    this.list.addEventListener(drawerLeaveEvent, this.onPointerLeave)
    window.addEventListener('resize', this.onWindowResize)
    if (typeof ResizeObserver !== 'undefined') {
      this.resizeObserver = new ResizeObserver(() => {
        this.syncLayout()
      })
      this.resizeObserver.observe(this.stage)
    }
  }
}

let drawerGooeyNav: GooeyNavEngine | null = null

const initOrSyncDrawerGooeyNav = () => {
  if (props.mode !== 'drawer') return
  if (!gnStageRef.value || !gnCanvasRef.value || !gnListRef.value || !gnOverlayRef.value) return
  const targetIdx = activeTab.value === 'generated' ? 1 : 0
  if (!drawerGooeyNav) {
    drawerGooeyNav = new GooeyNavEngine({
      stage: gnStageRef.value,
      canvas: gnCanvasRef.value,
      list: gnListRef.value,
      overlay: gnOverlayRef.value,
      fallback: gnFallbackRef.value,
      initialIndex: targetIdx,
      isDark: resolvedThemeMode.value === 'dark',
    })
  } else {
    drawerGooeyNav.measure()
    drawerGooeyNav.settle(targetIdx)
  }
}

onMounted(() => {
  document.addEventListener(drawerDownEvent, handleDocumentPointerDown)
  window.addEventListener('keydown', handleDrawerKeydown)
  nextTick(() => {
    initOrSyncDrawerGooeyNav()
  })
})

onBeforeUnmount(() => {
  cleanupFileMenuRuntime()
  stopDrawerResize()
  drawerGooeyNav?.destroy()
  drawerGooeyNav = null
  document.removeEventListener(drawerDownEvent, handleDocumentPointerDown)
  window.removeEventListener('keydown', handleDrawerKeydown)
})

// Emits
const emit = defineEmits<{
  (e: 'quote', item: AppendixItem): void // ✅ 修改：传递整个文件对象，而不是URL
}>()

// 状态
const loading = ref(false)
const appendixList = ref<AppendixItem[]>([])
const currentPage = ref(1)
const pageSize = ref(10)
const total = ref(0)
const totalPages = ref(0)

// ✅ Tab切换状态：'appendix' - 历史附件, 'generated' - 生成历史
const activeTab = ref<'appendix' | 'generated'>('appendix')

// ✅ 搜索关键词
const searchKeyword = ref('')

// 计算属性：是否有数据
const hasData = computed(() => appendixList.value.length > 0)
const showPagination = computed(() => total.value > pageSize.value)

// ✅ 过滤后的列表（根据搜索关键词）
const filteredList = computed(() => {
  if (!searchKeyword.value.trim()) {
    return appendixList.value
  }
  const keyword = searchKeyword.value.toLowerCase().trim()
  return appendixList.value.filter((item) => item.file_name.toLowerCase().includes(keyword))
})

const normalizeListResponse = (response: any): AppendixListResponse => {
  const source = response?.data ?? response
  const rawItems = Array.isArray(source?.items)
    ? source.items
    : Array.isArray(source?.data)
      ? source.data
      : Array.isArray(source)
        ? source
        : []

  return {
    items: rawItems.map((item: any) => ({
      file_id: item.file_id || item.fileId || item.id,
      file_name: item.file_name || item.fileName || item.name || item.title || '',
      file_url: resolveAppendixFileUrl(item.file_url || item.fileUrl || item.url || item.download_url || ''),
      create_time: item.create_time || item.upload_time || item.createTime || item.uploadTime || '',
    })),
    page: source?.page ?? currentPage.value,
    total: source?.total ?? rawItems.length,
    total_pages: source?.total_pages ?? source?.totalPages,
  }
}

const applyListResponse = (response: AppendixListResponse) => {
  appendixList.value = response.items
  currentPage.value = response.page
  total.value = response.total
  totalPages.value =
    response.total_pages ?? response.totalPages ?? Math.ceil(response.total / pageSize.value)
}

const formatCreateTime = (value?: string): string => {
  return String(value || '').trim()
}

/**
 * 加载附件列表
 */
const loadAppendixList = async (page: number = 1) => {
  if (appendixDemoEnabled) {
    applyListResponse({ items: appendixDemoItems, page: 1, total: appendixDemoItems.length })
    return
  }
  try {
    loading.value = true
    const response = normalizeListResponse(await getAppendixList(page, pageSize.value))

    if (response && response.items) {
      applyListResponse(response)
    }
  } catch (error) {

    ElMessage.error('加载附件列表失败')
    applyListResponse({
      items: [],
      page: 1,
      total: 0,
      total_pages: 1,
    })
  } finally {
    loading.value = false
  }
}

const loadGeneratedHistoryList = async (page: number = 1) => {
  if (appendixDemoEnabled) {
    applyListResponse({ items: generatedDemoItems, page: 1, total: generatedDemoItems.length })
    return
  }
  try {
    loading.value = true
    const response = normalizeListResponse(await getGeneratedHistoryList(page, pageSize.value))

    if (response && response.items) {
      applyListResponse(response)
    }
  } catch (error) {

    ElMessage.error('加载生成历史列表失败')
    applyListResponse({
      items: [],
      page: 1,
      total: 0,
      total_pages: 1,
    })
  } finally {
    loading.value = false
  }
}

const loadCurrentList = (page: number = 1) => {
  if (activeTab.value === 'appendix') {
    loadAppendixList(page)
  } else {
    loadGeneratedHistoryList(page)
  }
}

/**
 * 切换附件分页
 */
const handlePageChange = (page: number) => {
  if (page === currentPage.value || loading.value) return
  loadCurrentList(page)
}

/**
 * 查看文件（新标签页打开）
 */
const handleView = (item: AppendixItem) => {
  if (appendixDemoEnabled) {
    ElMessage.info('演示附件仅用于查看列表样式')
    return
  }
  window.open(item.file_url, '_blank')
}

/**
 * 预览文件（在当前页面弹出窗口）
 */
const previewVisible = ref(false)
const previewItem = ref<AppendixItem | null>(null)

const handlePreview = (item: AppendixItem) => {
  if (appendixDemoEnabled) {
    ElMessage.info('演示附件仅用于查看列表样式')
    return
  }
  previewItem.value = item
  previewVisible.value = true
}

const closePreview = () => {
  previewVisible.value = false
  previewItem.value = null
}

/**
 * 获取文件类型
 */
const getFileType = (fileName: string): string => {
  const ext = fileName.split('.').pop()?.toLowerCase() || ''
  const imageTypes = ['png', 'jpg', 'jpeg', 'gif', 'webp', 'svg']
  const pdfTypes = ['pdf']
  const videoTypes = ['mp4', 'webm', 'ogg']
  const audioTypes = ['mp3', 'wav', 'ogg']
  const markdownTypes = ['txt', 'md', 'markdown', 'html', 'htm', 'xhtml']
  const officeTypes = ['doc', 'xls', 'xlsx', 'csv']

  if (imageTypes.includes(ext)) return 'image'
  if (pdfTypes.includes(ext)) return 'pdf'
  if (videoTypes.includes(ext)) return 'video'
  if (audioTypes.includes(ext)) return 'audio'
  if (markdownTypes.includes(ext)) return 'markdown'
  if (ext === 'docx') return 'docx'
  if (officeTypes.includes(ext)) return 'office'
  return 'other'
}

/**
 * 加载并渲染 Markdown 内容
 */
const markdownContent = ref('')
const markdownLoading = ref(false)
const markdownError = ref('')
const docxContainerRef = ref<HTMLElement | null>(null)
const docxLoading = ref(false)
const docxError = ref('')
let docxRequestId = 0

const loadDocxContent = async (url: string) => {
  const requestId = ++docxRequestId
  docxLoading.value = true
  docxError.value = ''
  docxContainerRef.value?.replaceChildren()
  try {
    const response = await fetch(url)
    if (!response.ok) throw new Error(`文件获取失败（${response.status}）`)
    if (response.headers.get('content-type')?.includes('text/html')) {
      throw new Error('文件地址返回了网页，请检查附件服务的代理路径')
    }
    const buffer = await response.arrayBuffer()
    if (requestId !== docxRequestId) return
    const { renderAsync } = await import('docx-preview')
    const rendered = document.createElement('div')
    await renderAsync(buffer, rendered, rendered, {
      className: 'appendix-docx',
      renderAltChunks: false,
    })
    if (requestId === docxRequestId) {
      docxContainerRef.value?.replaceChildren(...Array.from(rendered.childNodes))
    }
  } catch (error) {
    if (requestId === docxRequestId) {
      docxError.value = error instanceof Error ? error.message : 'DOCX 加载失败'
    }
  } finally {
    if (requestId === docxRequestId) docxLoading.value = false
  }
}

const countTextDecodeIssues = (text: string) => {
  const replacementCount = (text.match(/\uFFFD/g) || []).length
  const mojibakeCount = (text.match(/[ÃÂ�]|锟斤拷|æ|è|é|å|ç|œ|€|™/g) || []).length
  return replacementCount * 8 + mojibakeCount * 2
}

const decodePreviewText = (buffer: ArrayBuffer, contentType: string | null) => {
  const charset = contentType?.match(/charset=([^;]+)/i)?.[1]?.trim()
  const labels = [charset, 'utf-8', 'gb18030', 'gbk', 'gb2312']
    .filter((label): label is string => Boolean(label))
    .map((label) => label.toLowerCase())
  const uniqueLabels = Array.from(new Set(labels))

  const candidates = uniqueLabels.flatMap((label) => {
    try {
      return [{ label, text: new TextDecoder(label).decode(buffer) }]
    } catch {
      return []
    }
  })

  if (candidates.length === 0) {
    return new TextDecoder().decode(buffer)
  }

  return candidates.sort(
    (left, right) => countTextDecodeIssues(left.text) - countTextDecodeIssues(right.text),
  )[0].text
}

const loadMarkdownContent = async (url: string) => {
  try {
    markdownLoading.value = true
    markdownError.value = ''

    // ✅ 使用 fetch 获取 Markdown 内容，指定 UTF-8 编码
    const response = await fetch(url)
    if (!response.ok) {
      throw new Error(`HTTP error! status: ${response.status}`)
    }

    const buffer = await response.arrayBuffer()
    const text = decodePreviewText(buffer, response.headers.get('content-type'))

    // ✅ 动态导入 marked 库
    const { marked } = await import('marked')

    // ✅ 配置 marked 选项
    marked.setOptions({
      breaks: true, // 支持 GitHub 风格的换行
      gfm: true, // 启用 GitHub Flavored Markdown
    })

    // ✅ 渲染 Markdown 为 HTML
    markdownContent.value = DOMPurify.sanitize(marked.parse(text) as string, {
      FORBID_ATTR: ['style', 'color', 'bgcolor'],
    })
  } catch (error: any) {

    markdownError.value = error.message || '加载失败'
    markdownContent.value = ''
  } finally {
    markdownLoading.value = false
  }
}

/**
 * 引用文件（将文件添加到文件展示区）
 */
const handleQuote = (item: AppendixItem) => {
  if (appendixDemoEnabled) {
    ElMessage.info('演示附件仅用于查看列表样式')
    return
  }
  emit('quote', item) // ✅ 传递整个文件对象
  visible.value = false
}

/**
 * 删除文件
 */
const handleDelete = async (item: AppendixItem) => {
  if (appendixDemoEnabled) {
    ElMessage.info('演示附件仅用于查看列表样式')
    return
  }
  try {
    await ElMessageBox.confirm(`确定要删除文件 "${item.file_name}" 吗？`, '删除确认', {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning',
    })

    const response: any =
      activeTab.value === 'appendix'
        ? await deleteAppendix(item.file_id)
        : await deleteGeneratedHistory(item.file_id)

    if (
      response &&
      (response.status === 'deleted' || response.code === '200' || response.success)
    ) {
      // 重新加载列表
      const nextPage =
        appendixList.value.length === 1 && currentPage.value > 1
          ? currentPage.value - 1
          : currentPage.value
      await loadCurrentList(nextPage)
    } else {
      ElMessage.error('删除失败')
    }
  } catch (error: any) {
    if (error !== 'cancel') {


      // 检查是否是"未找到"的错误
      if (
        error.response?.data?.detail === 'appendix not found' ||
        error.response?.data?.detail === 'file not found' ||
        error.response?.data?.detail === 'generate not found'
      ) {
        ElMessage.warning('文件不存在或已被删除')
        // 刷新列表以移除不存在的项目
        await loadCurrentList(currentPage.value)
      } else {
        ElMessage.error('删除失败')
      }
    }
  }
}

/**
 * 切换Tab
 */
const handleTabChange = (tab: 'appendix' | 'generated') => {
  activeTab.value = tab
  searchKeyword.value = ''
  currentPage.value = 1
  if (props.mode === 'drawer') {
    nextTick(() => {
      drawerGooeyNav?.measure()
      drawerGooeyNav?.go(tab === 'generated' ? 1 : 0)
    })
  }
  loadCurrentList(1)
}

/**
 * ✅ 监听预览弹窗状态，当打开且是 Markdown 文件时自动加载内容
 */
watch([previewVisible, previewItem], ([isVisible, item]) => {
  if (isVisible && item) {
    const type = getFileType(item.file_name)
    if (type === 'markdown') loadMarkdownContent(item.file_url)
    if (type === 'docx') loadDocxContent(item.file_url)
  } else if (!isVisible) {
    markdownContent.value = ''
    markdownError.value = ''
    docxRequestId += 1
    docxContainerRef.value?.replaceChildren()
    docxError.value = ''
    docxLoading.value = false
  }
})

/**
 * 关闭面板
 */
const handleClose = () => {
  visible.value = false
}

/**
 * 切换面板显示状态
 */
const handleToggle = () => {
  if (visible.value) {
    handleClose()
  } else {
    // 打开面板
    visible.value = true
    // 加载数据
    loadAppendixList()
    activeTab.value = 'appendix'
  }
}

// 监听visible变化，当面板显示时加载数据并同步 GooeyNav 液态指示器
watch(
  () => visible.value,
  (newVal, oldVal) => {
    if (newVal && !oldVal) {
      activeTab.value = 'appendix' // 重置为默认Tab
      loadAppendixList()
      if (props.mode === 'drawer') {
        nextTick(() => {
          initOrSyncDrawerGooeyNav()
          window.setTimeout(() => {
            drawerGooeyNav?.syncLayout()
          }, 60)
        })
      }
    }
  },
)

watch(resolvedThemeMode, (mode) => {
  drawerGooeyNav?.updateTheme(mode === 'dark')
})

watch(total, () => {
  if (props.mode === 'drawer' && visible.value) {
    nextTick(() => {
      drawerGooeyNav?.syncLayout()
    })
  }
})

defineExpose({
  loadAppendixList,
})
</script>

<template>
  <!-- ===== 面板模式（ChatView 右侧滑出） ===== -->
  <div
    v-if="mode === 'panel'"
    class="appendix-panel-container"
    :class="{ 'appendix-panel-container--expanded': visible }"
  >
    <!-- ✅ 触发按钮（在容器内，跟随面板移动） -->

    <button
      class="appendix-toggle-btn"
      :class="{ 'appendix-toggle-btn--active': visible }"
      type="button"
      aria-label="历史附件"
      @click="handleToggle"
    >
      <span class="toggle-icon-shell">
        <img :src="openCardIcon" alt="" class="toggle-icon" />
      </span>
      <span class="toggle-text"></span>
    </button>
    <!-- ✅ 面板（条件渲染） -->
    <Transition name="slide-right">
      <div v-if="visible" class="appendix-panel">
        <!-- 头部：Tab切换 -->
        <div class="panel-header">
          <div class="panel-title-block">
            <div class="panel-title">文件柜</div>
            <div class="panel-subtitle">引用、预览与管理历史文件</div>
          </div>
          <div class="tab-container">
            <button
              class="tab-btn"
              :class="{ 'tab-btn--active': activeTab === 'appendix' }"
              @click="handleTabChange('appendix')"
            >
              上传附件
            </button>
            <button
              class="tab-btn"
              :class="{ 'tab-btn--active': activeTab === 'generated' }"
              @click="handleTabChange('generated')"
            >
              生成附件
            </button>
          </div>
        </div>

        <!-- ✅ 搜索框 -->
        <div class="search-container">
          <el-input
            v-model="searchKeyword"
            placeholder="搜索文件名..."
            clearable
            prefix-icon="Search"
            class="search-input"
          />
        </div>

        <!-- 内容区域 -->
        <div class="panel-content">
          <el-scrollbar class="appendix-scroll">
            <!-- 加载中状态 -->
            <div v-if="loading" class="appendix-loading-shell" aria-busy="true">
              <div class="appendix-loading-skeleton">
                <div v-for="index in 5" :key="index" class="appendix-loading-card">
                  <div class="appendix-loading-icon"></div>
                  <div class="appendix-loading-copy">
                    <div class="appendix-loading-line appendix-loading-line--title"></div>
                    <div class="appendix-loading-actions">
                      <span></span>
                      <span></span>
                      <span></span>
                    </div>
                  </div>
                </div>
              </div>
            </div>

            <!-- 空状态 -->
            <div v-else-if="!hasData" class="empty-state">
              <el-icon :size="48" color="#d0d7e2"><Document /></el-icon>
              <p>{{ activeTab === 'appendix' ? '暂无历史附件' : '暂无生成历史' }}</p>
            </div>

            <!-- ✅ 无搜索结果 -->
            <div v-else-if="filteredList.length === 0 && searchKeyword" class="empty-state">
              <el-icon :size="48" color="#d0d7e2"><Document /></el-icon>
              <p>未找到匹配的文件</p>
            </div>

            <!-- 附件列表 -->
            <div v-else class="appendix-list">
              <div v-for="item in filteredList" :key="item.file_id" class="appendix-item">
                <!-- 左侧：文件图标 -->
                <div class="item-icon">
                  <img
                    :src="getFileIcon(item.file_name)"
                    :alt="item.file_name"
                    class="file-type-icon"
                  />
                </div>

                <!-- 右侧：信息和操作 -->
                <div class="item-content">
                  <!-- 上方：文件名 -->
                  <div class="item-title" :title="item.file_name">
                    {{ item.file_name }}
                  </div>
                  <div v-if="formatCreateTime(item.create_time)" class="item-create-time">
                    {{ formatCreateTime(item.create_time) }}
                  </div>

                  <!-- 下方：操作按钮 -->
                  <div class="item-actions">
                    <el-tooltip content="查看" placement="top">
                      <el-button
                        size="small"
                        type="text"
                        class="action-btn view-btn"
                        @click="handlePreview(item)"
                      >
                        <el-icon><View /></el-icon>
                      </el-button>
                    </el-tooltip>

                    <el-tooltip content="引用" placement="top">
                      <el-button
                        size="small"
                        type="text"
                        class="action-btn quote-btn"
                        @click="handleQuote(item)"
                      >
                        <el-icon><Link /></el-icon>
                      </el-button>
                    </el-tooltip>

                    <el-tooltip content="删除" placement="top">
                      <el-button
                        size="small"
                        type="text"
                        class="action-btn delete-btn"
                        @click="handleDelete(item)"
                      >
                        <el-icon><Delete /></el-icon>
                      </el-button>
                    </el-tooltip>
                  </div>
                </div>
              </div>
            </div>
          </el-scrollbar>

          <div v-if="showPagination" class="pagination-footer">
            <el-pagination
              :current-page="currentPage"
              :page-size="pageSize"
              :total="total"
              :pager-count="5"
              :disabled="loading"
              small
              layout="prev, pager, next"
              @current-change="handlePageChange"
            />
            <div class="pagination-total">共 {{ total }} 条</div>
          </div>
        </div>
      </div>
    </Transition>
  </div>

  <!-- ===== 弹窗模式（侧边栏触发，居中弹窗） ===== -->
  <el-dialog
    v-if="mode === 'dialog'"
    v-model="visible"
    title="文件柜"
    width="720px"
    top="5vh"
    class="appendix-center-dialog"
    append-to-body
    :close-on-click-modal="false"
    @open="loadAppendixList()"
  >
    <div class="appendix-dialog-body">
      <!-- Tab 切换 -->
      <div class="dialog-tabs">
        <button
          class="dialog-tab"
          :class="{ 'dialog-tab--active': activeTab === 'appendix' }"
          @click="handleTabChange('appendix')"
        >
          上传附件
        </button>
        <button
          class="dialog-tab"
          :class="{ 'dialog-tab--active': activeTab === 'generated' }"
          @click="handleTabChange('generated')"
        >
          生成附件
        </button>
      </div>

      <!-- 搜索框 -->
      <div class="dialog-search">
        <el-input
          v-model="searchKeyword"
          placeholder="搜索文件名..."
          clearable
          :prefix-icon="Search"
        />
      </div>

      <!-- 内容区域 -->
      <div class="dialog-content-area">
        <el-scrollbar class="dialog-scroll">
          <!-- 加载中 -->
          <div v-if="loading" class="appendix-loading-shell" aria-busy="true">
            <div class="appendix-loading-skeleton">
              <div v-for="index in 5" :key="index" class="appendix-loading-card">
                <div class="appendix-loading-icon"></div>
                <div class="appendix-loading-copy">
                  <div class="appendix-loading-line appendix-loading-line--title"></div>
                  <div class="appendix-loading-actions">
                    <span></span><span></span><span></span>
                  </div>
                </div>
              </div>
            </div>
          </div>

          <!-- 空状态 -->
          <div v-else-if="!hasData" class="empty-state">
            <el-icon :size="48" color="var(--app-text-muted, #94a3b8)"><Document /></el-icon>
            <p>{{ activeTab === 'appendix' ? '暂无历史附件' : '暂无生成历史' }}</p>
          </div>

          <!-- 无搜索结果 -->
          <div v-else-if="filteredList.length === 0 && searchKeyword" class="empty-state">
            <el-icon :size="48" color="var(--app-text-muted, #94a3b8)"><Document /></el-icon>
            <p>未找到匹配的文件</p>
          </div>

          <!-- 文件列表 -->
          <div v-else class="appendix-list">
            <div v-for="item in filteredList" :key="item.file_id" class="appendix-item">
              <div class="item-icon">
                <img
                  :src="getFileIcon(item.file_name)"
                  :alt="item.file_name"
                  class="file-type-icon"
                />
              </div>
              <div class="item-content">
                <div class="item-title" :title="item.file_name">{{ item.file_name }}</div>
                <div v-if="formatCreateTime(item.create_time)" class="item-create-time">
                  {{ formatCreateTime(item.create_time) }}
                </div>
                <div class="item-actions">
                  <el-tooltip content="查看" placement="top">
                    <el-button
                      size="small"
                      class="action-btn view-btn"
                      @click="handlePreview(item)"
                    >
                      <el-icon><View /></el-icon>
                    </el-button>
                  </el-tooltip>
                  <el-tooltip content="引用" placement="top">
                    <el-button size="small" class="action-btn quote-btn" @click="handleQuote(item)">
                      <el-icon><Link /></el-icon>
                    </el-button>
                  </el-tooltip>
                  <el-tooltip content="删除" placement="top">
                    <el-button
                      size="small"
                      class="action-btn delete-btn"
                      @click="handleDelete(item)"
                    >
                      <el-icon><Delete /></el-icon>
                    </el-button>
                  </el-tooltip>
                </div>
              </div>
            </div>
          </div>
        </el-scrollbar>

        <div v-if="showPagination" class="pagination-footer">
          <el-pagination
            :current-page="currentPage"
            :page-size="pageSize"
            :total="total"
            :pager-count="5"
            :disabled="loading"
            small
            layout="prev, pager, next"
            @current-change="handlePageChange"
          />
          <div class="pagination-total">共 {{ total }} 条</div>
        </div>
      </div>
    </div>
  </el-dialog>

  <!-- ==================== 旗舰右侧挤压式玻璃抽屉（mode="drawer"） ==================== -->
  <aside
    v-if="mode === 'drawer'"
    ref="drawerRef"
    class="space-attachment-drawer"
    :class="{ 'is-open': visible, 'is-resizing': isResizingDrawer }"
    :style="{ '--space-drawer-width': `${drawerWidth}px` }"
    aria-label="文件柜"
    :aria-hidden="!visible"
  >
    <div class="ios-drawer-inner">
      <div
        class="drawer-resize-handle"
        title="按住拖拽调整面板宽度 · 双击恢复默认"
        @[drawerDownEvent].prevent="startDrawerResize"
        @dblclick.stop="resetDrawerWidth"
      >
        <span class="drawer-resize-pill"></span>
      </div>

      <header class="ios-drawer-header">
      <div class="ios-header-left">
        <span class="ios-header-icon-box">
          <el-icon><FolderOpened /></el-icon>
        </span>
        <h3 class="ios-header-title">文件柜</h3>
        <span class="ios-badge-count">{{ total }}</span>
      </div>

      <div class="ios-header-actions">
        <button
          type="button"
          class="ios-header-action-btn symboolic-action tip-bottom"
          aria-label="刷新附件列表"
          @click="loadCurrentList(currentPage)"
        >
          <el-icon :class="{ 'is-loading': loading }"><Refresh /></el-icon>
          <span class="symboolic-tip">刷新附件列表</span>
        </button>
        <button
          type="button"
          class="ios-circle-close-btn symboolic-action tip-right tip-bottom"
          aria-label="关闭文件柜"
          @click="handleClose"
        >
          <el-icon><Close /></el-icon>
          <span class="symboolic-tip">收起文件柜 (Esc)</span>
        </button>
      </div>
    </header>

    <!-- ReactBits GooeyNav 液态粘滞分类切换 -->
    <nav class="gn-root gn-framed" aria-label="附件分类切换">
      <span class="gn-rim" aria-hidden="true"></span>
      <div ref="gnStageRef" class="gn-stage">
        <canvas ref="gnCanvasRef" class="gn-canvas" aria-hidden="true"></canvas>
        <span ref="gnFallbackRef" class="gn-fallback" aria-hidden="true"></span>
        <ul ref="gnListRef" class="gn-list" role="tablist">
          <li
            class="gn-item"
            data-gooey-index="0"
            :data-active="activeTab === 'appendix' ? 'true' : 'false'"
          >
            <button
              type="button"
              role="tab"
              :aria-selected="activeTab === 'appendix'"
              class="gn-link"
              @click="handleTabChange('appendix')"
            >
              <span>上传附件</span>
              <span v-if="activeTab === 'appendix'" class="gn-badge">{{ total }}</span>
            </button>
          </li>
          <li
            class="gn-item"
            data-gooey-index="1"
            :data-active="activeTab === 'generated' ? 'true' : 'false'"
          >
            <button
              type="button"
              role="tab"
              :aria-selected="activeTab === 'generated'"
              class="gn-link"
              @click="handleTabChange('generated')"
            >
              <span>生成附件</span>
              <span v-if="activeTab === 'generated'" class="gn-badge">{{ total }}</span>
            </button>
          </li>
        </ul>
        <ul ref="gnOverlayRef" class="gn-overlay" aria-hidden="true">
          <li class="gn-item">
            <span class="gn-ghost">
              <span>上传附件</span>
              <span v-if="activeTab === 'appendix'" class="gn-badge">{{ total }}</span>
            </span>
          </li>
          <li class="gn-item">
            <span class="gn-ghost">
              <span>生成附件</span>
              <span v-if="activeTab === 'generated'" class="gn-badge">{{ total }}</span>
            </span>
          </li>
        </ul>
      </div>
    </nav>

    <div class="ios-toolbar-area">
      <div class="ios-search-bar">
        <el-icon><Search /></el-icon>
        <input
          v-model="searchKeyword"
          type="text"
          placeholder="搜索历史或生成文件名..."
          aria-label="搜索附件文件名"
        />
        <button
          v-if="searchKeyword"
          type="button"
          class="ios-search-clear"
          aria-label="清空搜索"
          @click="searchKeyword = ''"
        >
          <el-icon><Close /></el-icon>
        </button>
      </div>

      <div v-if="false" class="ios-filter-pills">
        <button
          type="button"
          class="ios-pill-btn"
          :class="{ active: drawerTypeFilter === 'all' }"
          @click="drawerTypeFilter = 'all'"
        >
          全部
        </button>
        <button
          type="button"
          class="ios-pill-btn"
          :class="{ active: drawerTypeFilter === 'doc' }"
          @click="drawerTypeFilter = 'doc'"
        >
          文档
        </button>
        <button
          type="button"
          class="ios-pill-btn"
          :class="{ active: drawerTypeFilter === 'xlsx' }"
          @click="drawerTypeFilter = 'xlsx'"
        >
          表格
        </button>
        <button
          type="button"
          class="ios-pill-btn"
          :class="{ active: drawerTypeFilter === 'pdf' }"
          @click="drawerTypeFilter = 'pdf'"
        >
          PDF
        </button>
        <button
          type="button"
          class="ios-pill-btn"
          :class="{ active: drawerTypeFilter === 'image' }"
          @click="drawerTypeFilter = 'image'"
        >
          图片
        </button>
        <button
          type="button"
          class="ios-pill-btn"
          :class="{ active: drawerTypeFilter === 'code' }"
          @click="drawerTypeFilter = 'code'"
        >
          代码
        </button>
      </div>
    </div>

    <div class="ios-files-scroll">
      <div v-if="loading && !hasData" class="appendix-loading-skeleton">
        <div v-for="index in 5" :key="index" class="appendix-loading-card">
          <div class="appendix-loading-icon"></div>
          <div class="appendix-loading-copy">
            <div class="appendix-loading-line appendix-loading-line--title"></div>
            <div class="appendix-loading-line appendix-loading-line--meta"></div>
          </div>
        </div>
      </div>

      <div
        v-else-if="drawerFilteredList.length === 0 && (searchKeyword || drawerTypeFilter !== 'all')"
        class="empty-state"
      >
        <el-icon :size="36" color="#94a3b8"><Document /></el-icon>
        <p>暂无匹配附件</p>
      </div>

      <div v-else-if="drawerFilteredList.length === 0" class="empty-state">
        <el-icon :size="36" color="#94a3b8"><Document /></el-icon>
        <p>{{ activeTab === 'appendix' ? '暂无上传附件' : '暂无生成附件' }}</p>
      </div>

      <template v-else>
        <div
          v-for="(item, index) in drawerFilteredList"
          :key="`${activeTab}-${drawerTypeFilter}-${item.file_id}`"
          class="ios-file-row"
          :class="{ 'is-menu-active': activeDrawerMenuId === item.file_id }"
          :style="{ '--row-index': Math.min(index, 12) }"
          @click="handlePreview(item)"
        >
          <div class="ios-file-icon" :class="`icon-style-${getDrawerFileKind(item.file_name)}`">
            <svg
              v-if="getDrawerFileKind(item.file_name) === 'pdf'"
              width="17"
              height="17"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              stroke-width="2"
              stroke-linecap="round"
              stroke-linejoin="round"
              aria-hidden="true"
            >
              <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
              <polyline points="14 2 14 8 20 8" />
              <line x1="9" y1="15" x2="15" y2="15" />
            </svg>
            <svg
              v-else-if="getDrawerFileKind(item.file_name) === 'xlsx'"
              width="17"
              height="17"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              stroke-width="2"
              stroke-linecap="round"
              stroke-linejoin="round"
              aria-hidden="true"
            >
              <rect x="3" y="3" width="18" height="18" rx="2" ry="2" />
              <line x1="3" y1="9" x2="21" y2="9" />
              <line x1="3" y1="15" x2="21" y2="15" />
              <line x1="9" y1="3" x2="9" y2="21" />
              <line x1="15" y1="3" x2="15" y2="21" />
            </svg>
            <svg
              v-else-if="getDrawerFileKind(item.file_name) === 'image'"
              width="17"
              height="17"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              stroke-width="2"
              stroke-linecap="round"
              stroke-linejoin="round"
              aria-hidden="true"
            >
              <rect x="3" y="3" width="18" height="18" rx="2" ry="2" />
              <circle cx="8.5" cy="8.5" r="1.5" />
              <polyline points="21 15 16 10 5 21" />
            </svg>
            <svg
              v-else-if="getDrawerFileKind(item.file_name) === 'code'"
              width="17"
              height="17"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              stroke-width="2"
              stroke-linecap="round"
              stroke-linejoin="round"
              aria-hidden="true"
            >
              <polyline points="16 18 22 12 16 6" />
              <polyline points="8 6 2 12 8 18" />
            </svg>
            <svg
              v-else
              width="17"
              height="17"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              stroke-width="2"
              stroke-linecap="round"
              stroke-linejoin="round"
              aria-hidden="true"
            >
              <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
              <polyline points="14 2 14 8 20 8" />
              <line x1="16" y1="13" x2="8" y2="13" />
              <line x1="16" y1="17" x2="8" y2="17" />
              <polyline points="10 9 9 9 8 9" />
            </svg>
          </div>

          <div class="ios-file-info">
            <div class="ios-file-name" :title="item.file_name">{{ item.file_name }}</div>
            <div class="ios-file-meta">
              <span
                v-if="getDrawerFileExt(item.file_name)"
                class="ios-file-ext"
                :class="`ext-style-${getDrawerFileKind(item.file_name)}`"
              >
                {{ getDrawerFileExt(item.file_name) }}
              </span>
              <span v-if="activeTab === 'generated'">生成文档</span>
              <span v-if="activeTab === 'generated' && formatCreateTime(item.create_time)" class="meta-dot">·</span>
              <span v-if="formatCreateTime(item.create_time)" class="meta-time">
                {{ formatCreateTime(item.create_time) }}
              </span>
            </div>
          </div>

          <div class="ios-file-actions" @click.stop>
            <button
              type="button"
              class="ios-action-pill-btn"
              title="引用至当前提问"
              aria-label="引用至当前提问"
              @click="handleQuote(item)"
            >
              <svg
                width="13"
                height="13"
                viewBox="0 0 24 24"
                fill="none"
                stroke="currentColor"
                stroke-width="2.2"
                stroke-linecap="round"
                stroke-linejoin="round"
                aria-hidden="true"
              >
                <path
                  d="M21.44 11.05l-9.19 9.19a6 6 0 0 1-8.49-8.49l9.19-9.19a4 4 0 0 1 5.66 5.66l-9.2 9.19a2 2 0 0 1-2.83-2.83l8.49-8.48"
                />
              </svg>
            </button>

            <button
              type="button"
              class="ios-row-more-btn"
              title="更多操作"
              aria-label="更多操作"
              @click.stop="openDrawerActionMenu($event, item)"
            >
              <svg width="13" height="13" viewBox="0 0 24 24" fill="currentColor" aria-hidden="true">
                <circle cx="12" cy="12" r="2.2" />
                <circle cx="19" cy="12" r="2.2" />
                <circle cx="5" cy="12" r="2.2" />
              </svg>
            </button>
          </div>
        </div>
      </template>
    </div>

    <footer class="ios-drawer-footer">
      <span class="ios-footer-file-count">共 {{ total }} 项文件</span>
      <div v-if="showPagination" class="ios-footer-pager">
        <button
          type="button"
          class="ios-pager-btn"
          :disabled="currentPage <= 1 || loading"
          @click="handlePageChange(currentPage - 1)"
        >
          上一页
        </button>
        <span class="ios-pager-num">{{ currentPage }} / {{ Math.max(1, totalPages) }}</span>
        <button
          type="button"
          class="ios-pager-btn"
          :disabled="currentPage >= totalPages || loading"
          @click="handlePageChange(currentPage + 1)"
        >
          下一页
        </button>
      </div>
    </footer>
    </div>

    <!-- Liquid Genie Pull-out 弹出菜单 -->
    <Teleport to="body">
      <div
        v-if="activeDrawerMenuItem"
        ref="fileMenuCardRef"
        class="file-action-popover genie-menu-surface"
        :style="{ left: `${drawerMenuPosition.left}px`, top: `${drawerMenuPosition.top}px` }"
        role="menu"
        @click.stop
      >
        <div ref="fileMenuContentRef" class="file-menu-content genie-menu-content">
          <button
            type="button"
            class="file-menu-item"
            role="menuitem"
            @click="closeDrawerActionMenu(); handlePreview(activeDrawerMenuItem)"
          >
            <el-icon><View /></el-icon>
            <span>预览文件</span>
          </button>
          <button
            type="button"
            class="file-menu-item"
            role="menuitem"
            @click="closeDrawerActionMenu(); handleQuote(activeDrawerMenuItem)"
          >
            <el-icon><Link /></el-icon>
            <span>引用到输入</span>
          </button>
          <button
            type="button"
            class="file-menu-item"
            role="menuitem"
            @click="closeDrawerActionMenu(); handleView(activeDrawerMenuItem)"
          >
            <el-icon><Download /></el-icon>
            <span>新窗口打开</span>
          </button>
          <div class="file-menu-divider"></div>
          <button
            type="button"
            class="file-menu-item danger"
            role="menuitem"
            @click="closeDrawerActionMenu(); handleDelete(activeDrawerMenuItem)"
          >
            <el-icon><Delete /></el-icon>
            <span>删除附件</span>
          </button>
        </div>
      </div>
    </Teleport>
  </aside>

  <!-- ✅ 文件预览弹窗（全模式共享） -->
  <el-dialog
    v-model="previewVisible"
    :title="previewItem?.file_name || '文件预览'"
    width="80%"
    top="5vh"
    class="appendix-preview-dialog"
    append-to-body
    :close-on-click-modal="true"
    @close="closePreview"
  >
    <div class="preview-container">
      <!-- 图片预览 -->
      <div
        v-if="previewItem && getFileType(previewItem.file_name) === 'image'"
        class="image-preview"
      >
        <img :src="previewItem.file_url" :alt="previewItem.file_name" class="preview-image" />
      </div>

      <!-- PDF预览 -->
      <div
        v-else-if="previewItem && getFileType(previewItem.file_name) === 'pdf'"
        class="pdf-preview"
      >
        <iframe :src="previewItem.file_url" class="preview-iframe" frameborder="0"></iframe>
      </div>

      <!-- 视频预览 -->
      <div
        v-else-if="previewItem && getFileType(previewItem.file_name) === 'video'"
        class="video-preview"
      >
        <video :src="previewItem.file_url" controls class="preview-video">
          您的浏览器不支持视频播放
        </video>
      </div>

      <!-- 音频预览 -->
      <div
        v-else-if="previewItem && getFileType(previewItem.file_name) === 'audio'"
        class="audio-preview"
      >
        <audio :src="previewItem.file_url" controls class="preview-audio">
          您的浏览器不支持音频播放
        </audio>
      </div>

      <!-- Markdown 预览 -->
      <div
        v-else-if="previewItem && getFileType(previewItem.file_name) === 'markdown'"
        class="other-preview markdown-preview-wrapper"
      >
        <div v-if="markdownLoading" class="loading-state">
          <el-icon class="is-loading"><Loading /></el-icon>
          <span>加载 Markdown 内容...</span>
        </div>
        <div v-else-if="markdownError" class="error-state">
          <el-icon :size="48" color="#f56c6c"><WarningFilled /></el-icon>
          <p class="error-message">{{ markdownError }}</p>
          <el-button type="primary" @click="handleView(previewItem!)">
            <el-icon><Download /></el-icon>
            下载文件
          </el-button>
        </div>
        <div v-else class="markdown-content" v-html="markdownContent"></div>
      </div>

      <!-- DOCX 预览 -->
      <div
        v-else-if="previewItem && getFileType(previewItem.file_name) === 'docx'"
        class="other-preview markdown-preview-wrapper"
      >
        <div v-if="docxLoading" class="loading-state">
          <el-icon class="is-loading"><Loading /></el-icon>
          <span>加载 DOCX 内容...</span>
        </div>
        <div v-else-if="docxError" class="error-state">
          <el-icon :size="48" color="#f56c6c"><WarningFilled /></el-icon>
          <p class="error-message">{{ docxError }}</p>
          <el-button type="primary" @click="handleView(previewItem!)">
            <el-icon><Download /></el-icon>
            下载文件
          </el-button>
        </div>
        <div
          ref="docxContainerRef"
          class="docx-content"
          :class="{ 'docx-content--hidden': docxLoading || docxError }"
        ></div>
      </div>

      <!-- 其他类型 -->
      <div v-else class="other-preview">
        <el-icon :size="64" color="#909399"><Document /></el-icon>
        <p class="preview-tip">该文件类型暂不支持在线预览</p>
        <el-button type="primary" @click="handleView(previewItem!)">
          <el-icon><Download /></el-icon>
          下载文件
        </el-button>
      </div>
    </div>

    <template #footer>
      <el-button @click="closePreview">关闭</el-button>
      <el-button type="primary" @click="handleView(previewItem!)">
        <el-icon><Link /></el-icon>
        在新窗口打开
      </el-button>
    </template>
  </el-dialog>
</template>

<style scoped>
/* ==================== 容器（绝对定位，不占用文档流空间） ==================== */
.appendix-panel-container {
  position: absolute; /* ✅ 绝对定位，完全脱离文档流 */
  top: 0;
  right: 0;
  width: 0; /* ✅ 默认宽度为0 */
  height: 100%;
  transition: width 0.3s cubic-bezier(0.4, 0, 0.2, 1); /* ✅ 平滑过渡 */
  pointer-events: none; /* ✅ 默认不拦截鼠标事件 */
}

/* 当面板展开时，容器宽度变为300px */
.appendix-panel-container--expanded {
  width: 365px; /* ✅ 展开时占据420px宽度 */
  pointer-events: auto; /* ✅ 展开时恢复交互 */
}

/* ==================== 触发按钮（绝对定位，跟随容器移动） ==================== */
.appendix-toggle-btn {
  position: absolute; /* ✅ 相对于容器定位 */
  right: 2px; /* ✅ 默认贴在容器右侧 */
  top: 18px;
  min-height: 40px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  padding: 8px;
  border: 1px solid rgba(79, 124, 255, 0.18);
  border-radius: 16px;
  color: var(--app-text);
  /* background:
    linear-gradient(135deg, rgba(255, 255, 255, 0.96), rgba(248, 250, 252, 0.92)),
    var(--app-panel); */
  box-shadow:
    0 10px 28px rgba(24, 39, 75, 0.12),
    0 0 0 1px rgba(255, 255, 255, 0.52) inset;
  cursor: pointer;
  transition: all 0.3s cubic-bezier(0.4, 0, 0.2, 1);
  margin: 0;
  z-index: 100;
  pointer-events: auto; /* ✅ 按钮始终可以交互 */
  font: inherit;
}

.appendix-toggle-btn:hover {
  border-color: rgba(79, 124, 255, 0.4);
  color: var(--app-primary-strong, #2563eb);
  background:
    linear-gradient(135deg, rgba(235, 245, 255, 0.98), rgba(255, 255, 255, 0.96)), var(--app-panel);
  box-shadow:
    0 14px 32px rgba(37, 99, 235, 0.16),
    0 0 0 3px var(--app-primary-softer, rgba(79, 124, 255, 0.08));
  transform: translateX(-2px);
}

.appendix-toggle-btn--active {
  right: 365px; /* ✅ 面板展开时，按钮移动到左侧（相对于容器） */
  color: #ffffff;
  border-color: transparent;
  background: linear-gradient(135deg, #2563eb 0%, #06b6d4 100%);
  box-shadow: 0 14px 32px rgba(37, 99, 235, 0.22);
}

.appendix-toggle-btn--active:hover {
  color: #ffffff;
  border-color: transparent;
  background: linear-gradient(135deg, #1d4ed8 0%, #0891b2 100%);
  box-shadow: 0 18px 38px rgba(37, 99, 235, 0.26);
}

.toggle-icon-shell {
  width: 24px;
  height: 24px;
  flex: 0 0 24px;
  display: grid;
  place-items: center;
  border-radius: 8px;
  background: var(--app-primary-soft, rgba(79, 124, 255, 0.12));
}

.toggle-icon {
  width: 16px;
  height: 16px;
  object-fit: contain;
  transform: rotate(180deg); /* ✅ 默认折叠状态旋转180度 */
  transition: transform 0.3s cubic-bezier(0.4, 0, 0.2, 1); /* ✅ 平滑旋转过渡 */
}

/* ✅ 面板展开时，图标转回正常方向 */
.appendix-toggle-btn--active .toggle-icon {
  filter: brightness(0) invert(1);
  transform: rotate(0deg);
}

.appendix-toggle-btn--active .toggle-icon-shell {
  background: rgba(255, 255, 255, 0.18);
}

:global(:root[data-theme='dark'] .appendix-toggle-btn) {
  color: var(--app-text);
  border-color: var(--app-border-hover);
  background: var(--app-panel-elevated);
  box-shadow:
    0 12px 30px rgba(0, 0, 0, 0.28),
    0 0 0 1px var(--app-border) inset;
}

:global(:root[data-theme='dark'] .appendix-toggle-btn:hover) {
  color: var(--app-accent);
  border-color: var(--app-border-hover);
  background: var(--app-panel);
  box-shadow:
    0 16px 34px rgba(0, 0, 0, 0.34),
    0 0 0 3px var(--app-primary-softer);
}

:global(:root[data-theme='dark'] .appendix-toggle-btn--active),
:global(:root[data-theme='dark'] .appendix-toggle-btn--active:hover) {
  color: #ffffff;
  border-color: transparent;
  background: linear-gradient(135deg, #0088dd 0%, #00aaff 100%);
  box-shadow: 0 18px 38px rgba(0, 170, 255, 0.22);
}

:global(:root[data-theme='dark'] .appendix-toggle-btn.appendix-toggle-btn--active),
:global(:root[data-theme='dark'] .appendix-toggle-btn.appendix-toggle-btn--active:hover) {
  color: #ffffff !important;
  border-color: transparent !important;
  background: linear-gradient(135deg, #0088dd 0%, #00aaff 100%) !important;
  box-shadow: 0 18px 38px rgba(0, 170, 255, 0.22) !important;
}

.appendix-toggle-btn--active .toggle-icon-shell,
:global(:root[data-theme='dark'] .appendix-toggle-btn--active .toggle-icon-shell) {
  background: rgba(255, 255, 255, 0.18);
}

:global(
  :root[data-theme='dark'] .appendix-toggle-btn.appendix-toggle-btn--active .toggle-icon-shell
) {
  background: rgba(255, 255, 255, 0.18) !important;
}

.toggle-text {
  color: currentColor;
  font-size: 13px;
  font-weight: 700;
  line-height: 1;
  white-space: nowrap;
  letter-spacing: 0;
}

/* ==================== 文件预览弹窗样式 ==================== */
:global(.appendix-preview-dialog.el-dialog) {
  height: 88vh;
  max-height: 88vh;
  display: flex;
  flex-direction: column;
  overflow: hidden;
  border-radius: 20px;
  border: 1px solid var(--fg-glass-border, rgba(148, 163, 184, 0.28));
  background: var(--fg-popover-bg, rgba(255, 255, 255, 0.96));
  box-shadow: 0 24px 64px rgba(15, 23, 42, 0.22);
}

:global(html[data-theme='dark'] .appendix-preview-dialog.el-dialog) {
  background: #0f1b36;
  border-color: rgba(96, 165, 250, 0.22);
  box-shadow: 0 28px 72px rgba(0, 0, 0, 0.55);
}

:global(.appendix-preview-dialog .el-dialog__header) {
  padding: 16px 22px 14px;
  margin-right: 0;
  border-bottom: 1px solid var(--app-border, rgba(15, 23, 42, 0.08));
}

:global(.appendix-preview-dialog .el-dialog__title) {
  font-size: 15.5px;
  font-weight: 650;
  color: var(--fg-text-main, #0f172a);
}

:global(.appendix-preview-dialog .el-dialog__body) {
  flex: 1;
  min-height: 0;
  padding: 16px 20px;
  overflow: auto !important;
}

:global(.appendix-preview-dialog .el-dialog__footer) {
  flex: 0 0 auto;
  padding: 12px 22px 16px;
  border-top: 1px solid var(--app-border, rgba(15, 23, 42, 0.08));
}

.preview-container {
  width: 100%;
  height: 100%;
  min-height: 0;
  display: flex;
  align-items: flex-start;
  justify-content: flex-start;
  background: var(--app-panel-muted, #f5f7fa);
  border: 1px solid var(--app-border, rgba(15, 23, 42, 0.06));
  border-radius: 12px;
  overflow: auto;
  overscroll-behavior: contain;
}

.image-preview {
  width: 100%;
  min-height: 100%;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 16px;
}

.preview-image {
  max-width: 100%;
  max-height: none;
  object-fit: contain;
  border-radius: 4px;
}

.pdf-preview {
  width: 100%;
  min-height: 520px;
  height: 100%;
}

.preview-iframe {
  width: 100%;
  height: 100%;
  border: none;
}

.video-preview {
  width: 100%;
  min-height: 100%;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 16px;
}

.preview-video {
  max-width: 100%;
  max-height: 70vh;
  border-radius: 4px;
}

.audio-preview {
  width: 100%;
  min-height: 100%;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 40px 0;
}

.preview-audio {
  width: 80%;
  max-width: 600px;
}

.other-preview {
  width: 100%;
  min-height: 100%;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 20px;
  padding: 60px 20px;
}

.markdown-preview-wrapper {
  width: 100%;
  min-height: 100%;
  display: block;
  align-items: stretch;
  justify-content: flex-start;
  padding: 24px;
  overflow: visible;
}

.docx-content {
  width: 100%;
  min-width: 0;
  overflow-x: auto;
}

.docx-content--hidden {
  position: absolute;
  visibility: hidden;
  pointer-events: none;
}

.docx-content :deep(.appendix-docx-wrapper > section.appendix-docx) {
  color: #1f2937;
}

.preview-tip {
  font-size: 16px;
  color: var(--app-text-muted, #64748b);
  margin: 0;
}

.error-state {
  display: flex;
  min-height: 200px;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 12px;
  color: var(--app-text, #1f2937);
  text-align: center;
}

.error-message {
  max-width: 100%;
  margin: 0;
  overflow-wrap: anywhere;
}

/* ==================== Markdown 预览样式 ==================== */
.markdown-preview {
  width: 100%;
  height: 70vh;
  overflow-y: auto;
  padding: 24px;
  background: var(--app-panel, #ffffff);
  border-radius: 8px;
}

.markdown-content {
  width: 100%;
  max-width: 100%;
  font-family:
    -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif;
  line-height: 1.8;
  color: var(--app-text, #303133);
  font-size: 15px;
  overflow-wrap: anywhere;
}

/* Markdown 标题样式 */
.markdown-content :deep(h1) {
  font-size: 2em;
  margin: 0.67em 0;
  padding-bottom: 0.3em;
  border-bottom: 1px solid #eaecef;
  color: #24292e;
}

.markdown-content :deep(h2) {
  font-size: 1.5em;
  margin: 0.83em 0;
  padding-bottom: 0.3em;
  border-bottom: 1px solid #eaecef;
  color: #24292e;
}

.markdown-content :deep(h3) {
  font-size: 1.25em;
  margin: 1em 0;
  color: #24292e;
}

.markdown-content :deep(h4) {
  font-size: 1em;
  margin: 1.33em 0;
  color: #24292e;
}

/* 段落和文本 */
.markdown-content :deep(p) {
  margin: 1em 0;
}

.markdown-content :deep(strong) {
  font-weight: 600;
  color: #24292e;
}

.markdown-content :deep(em) {
  font-style: italic;
}

/* 链接 */
.markdown-content :deep(a) {
  color: #0366d6;
  text-decoration: none;
  transition: color 0.2s;
}

.markdown-content :deep(a:hover) {
  color: #0056b3;
  text-decoration: underline;
}

/* 代码块 */
.markdown-content :deep(code) {
  padding: 0.2em 0.4em;
  margin: 0;
  font-size: 85%;
  background-color: rgba(27, 31, 35, 0.05);
  border-radius: 3px;
  font-family: 'SFMono-Regular', Consolas, 'Liberation Mono', Menlo, monospace;
}

.markdown-content :deep(pre) {
  padding: 16px;
  overflow: auto;
  font-size: 85%;
  line-height: 1.45;
  background-color: #f6f8fa;
  border-radius: 6px;
  margin: 1em 0;
}

.markdown-content :deep(pre code) {
  padding: 0;
  margin: 0;
  font-size: 100%;
  background-color: transparent;
  border: 0;
}

/* 引用块 */
.markdown-content :deep(blockquote) {
  padding: 0 1em;
  color: #6a737d;
  border-left: 0.25em solid #dfe2e5;
  margin: 1em 0;
}

/* 列表 */
.markdown-content :deep(ul),
.markdown-content :deep(ol) {
  padding-left: 2em;
  margin: 1em 0;
}

.markdown-content :deep(li) {
  margin: 0.25em 0;
}

/* 表格 */
.markdown-content :deep(table) {
  border-spacing: 0;
  border-collapse: collapse;
  margin: 1em 0;
  width: 100%;
  display: block;
  overflow-x: auto;
}

.markdown-content :deep(table th),
.markdown-content :deep(table td) {
  padding: 6px 13px;
  border: 1px solid #dfe2e5;
}

.markdown-content :deep(table tr) {
  background-color: var(--app-panel, #fff);
  border-top: 1px solid var(--app-border, #c6cbd1);
}

.markdown-content :deep(table tr:nth-child(2n)) {
  background-color: var(--app-panel-muted, #f6f8fa);
}

.markdown-content :deep(table th) {
  font-weight: 600;
  background-color: var(--app-panel-muted, #f6f8fa);
}

/* 图片 */
.markdown-content :deep(img) {
  max-width: 100%;
  box-sizing: border-box;
  margin: 1em 0;
  border-radius: 4px;
}

/* 水平线 */
.markdown-content :deep(hr) {
  height: 0.25em;
  padding: 0;
  margin: 24px 0;
  background-color: #e1e4e8;
  border: 0;
}

/* 任务列表 */
.markdown-content :deep(input[type='checkbox']) {
  margin-right: 0.5em;
}

:global(html[data-theme='dark']) .markdown-content :deep(h1),
:global(html[data-theme='dark']) .markdown-content :deep(h2),
:global(html[data-theme='dark']) .markdown-content :deep(h3),
:global(html[data-theme='dark']) .markdown-content :deep(h4),
:global(html[data-theme='dark']) .markdown-content :deep(strong) {
  color: var(--app-text);
}

:global(html[data-theme='dark']) .markdown-content :deep(h1),
:global(html[data-theme='dark']) .markdown-content :deep(h2) {
  border-bottom-color: var(--app-border);
}

:global(html[data-theme='dark']) .markdown-content :deep(a) {
  color: #93c5fd;
}

:global(html[data-theme='dark']) .markdown-content :deep(a:hover) {
  color: #bfdbfe;
}

:global(html[data-theme='dark']) .markdown-content :deep(code) {
  color: #e4eaf5;
  background-color: rgba(148, 163, 184, 0.18);
}

:global(html[data-theme='dark']) .markdown-content :deep(pre) {
  color: #e4eaf5;
  background-color: #0b1529;
}

:global(html[data-theme='dark']) .markdown-content :deep(pre code) {
  background-color: transparent;
}

:global(html[data-theme='dark']) .markdown-content :deep(blockquote) {
  color: #b8c7db;
  border-left-color: #5b7398;
}

:global(html[data-theme='dark']) .markdown-content :deep(table th),
:global(html[data-theme='dark']) .markdown-content :deep(table td) {
  border-color: var(--app-border);
}

:global(html[data-theme='dark']) .markdown-content :deep(hr) {
  background-color: var(--app-border);
}

/* ==================== 面板容器 ==================== */
.appendix-panel {
  position: absolute;
  top: 0;
  right: 0;
  width: 365px;
  height: 100%;
  background: linear-gradient(180deg, var(--app-panel, #ffffff), var(--app-panel-muted, #f8fafc));
  border-left: 1px solid var(--app-border, #e8e8e8);
  box-shadow: -7px 0 10px rgba(24, 39, 75, 0.08);
  z-index: 99;
  display: flex;
  flex-direction: column;
}

/* ==================== 过渡动画 ==================== */
.slide-right-enter-active,
.slide-right-leave-active {
  transition: transform 0.3s cubic-bezier(0.4, 0, 0.2, 1);
}

.slide-right-enter-from,
.slide-right-leave-to {
  transform: translateX(100%);
}

/* ==================== 头部：Tab切换 ==================== */
.panel-header {
  padding: 18px 16px 14px;
  border-bottom: 1px solid var(--app-border, #e5e7eb);
  background:
    linear-gradient(135deg, rgba(79, 124, 255, 0.08), transparent 42%), var(--app-panel, #ffffff);
}

.panel-title-block {
  margin-bottom: 14px;
}

.panel-title {
  color: var(--app-text, #1f2937);
  font-size: 18px;
  font-weight: 780;
  line-height: 1.2;
  letter-spacing: 0;
}

.panel-subtitle {
  margin-top: 5px;
  color: var(--app-text-muted, #64748b);
  font-size: 12px;
  line-height: 1.35;
}

.tab-container {
  display: flex;
  align-items: center;
  gap: 6px;
  padding: 4px;
  border: 1px solid var(--app-border, #e5e7eb);
  border-radius: 12px;
  background: var(--app-panel-muted, #f8fafc);
}

.tab-btn {
  flex: 1;
  min-width: 0;
  min-height: 32px;
  padding: 7px 10px;
  font-size: 13px;
  font-weight: 700;
  color: var(--app-text-muted, #64748b);
  background: transparent;
  border: none;
  border-radius: 9px;
  cursor: pointer;
  transition: all 0.2s ease;
  position: relative;
  white-space: nowrap;
}

.tab-btn:hover {
  color: var(--app-text, #1e293b);
  background: var(--app-primary-softer, rgba(79, 124, 255, 0.08));
}

.tab-btn--active {
  color: var(--app-primary-strong, #2563eb);
  border-bottom-color: transparent;
  background: var(--app-panel, #ffffff);
  box-shadow:
    0 6px 16px rgba(24, 39, 75, 0.08),
    0 0 0 1px var(--app-primary-soft, rgba(79, 124, 255, 0.12));
}

.tab-btn--active:hover {
  background: var(--app-panel, #ffffff);
}

/* ==================== 搜索框 ==================== */
.search-container {
  padding: 14px 16px 12px;
}

.search-input {
  width: 100%;
}

.search-input :deep(.el-input__wrapper) {
  min-height: 38px;
  border-radius: 12px;
  background: var(--app-panel-muted, #f8fafc);
  box-shadow: 0 0 0 1px var(--app-border, #e2e8f0) inset;
  transition: all 0.2s ease;
}

.search-input :deep(.el-input__wrapper:hover) {
  box-shadow: 0 0 0 1px #cbd5e1 inset;
}

.search-input :deep(.el-input__wrapper.is-focus) {
  background: var(--app-panel, #ffffff);
  box-shadow:
    0 0 0 1px var(--app-primary, #4f7cff) inset,
    0 0 0 3px var(--app-primary-softer, rgba(79, 124, 255, 0.08));
}

.search-input :deep(.el-input__inner) {
  color: var(--app-text, #1f2937);
  font-size: 13px;
}

/* ==================== 内容区域 ==================== */
.panel-content {
  flex: 1;
  overflow: hidden;
  display: flex;
  flex-direction: column;
}

.appendix-scroll {
  flex: 1;
  min-height: 0;
}

.pagination-footer {
  flex-shrink: 0;
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 6px;
  padding: 10px 12px 12px;
  border-top: 1px solid var(--app-border, #e5e7eb);
  background: var(--app-panel, #ffffff);
}

.pagination-footer :deep(.el-pagination) {
  --el-pagination-button-width: 26px;
  --el-pagination-button-height: 26px;
  justify-content: center;
}

.pagination-total {
  font-size: 12px;
  line-height: 1;
  color: #94a3b8;
}

/* ==================== 加载和空状态 ==================== */
.loading-state,
.empty-state {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  height: 100%;
  min-height: 200px;
  gap: 12px;
  color: #94a3b8;
}

.loading-state .el-icon {
  font-size: 32px;
  color: #3b82f6;
}

.appendix-loading-shell {
  min-height: 260px;
  padding: 12px;
}

.appendix-loading-skeleton {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.appendix-loading-card {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 10px;
  border: 1px solid var(--app-border, #e8ecf1);
  border-radius: 8px;
  background: var(--app-panel, #ffffff);
}

.appendix-loading-icon,
.appendix-loading-line,
.appendix-loading-actions span {
  position: relative;
  overflow: hidden;
  background: var(--app-skeleton-line-bg);
}

.appendix-loading-icon::after,
.appendix-loading-line::after,
.appendix-loading-actions span::after {
  content: '';
  display: block;
  width: 45%;
  height: 100%;
  border-radius: inherit;
  background: linear-gradient(90deg, transparent, var(--app-skeleton-shimmer), transparent);
  animation: appendixShimmer 1.35s ease-in-out infinite;
}

.appendix-loading-icon {
  width: 42px;
  height: 42px;
  flex: 0 0 42px;
  border-radius: 10px;
}

.appendix-loading-copy {
  flex: 1;
  min-width: 0;
}

.appendix-loading-line {
  height: 11px;
  border-radius: 999px;
}

.appendix-loading-line--title {
  width: 78%;
}

.appendix-loading-actions {
  display: flex;
  gap: 6px;
  margin-top: 11px;
}

.appendix-loading-actions span {
  width: 26px;
  height: 26px;
  border-radius: 8px;
}

.appendix-loading-card:nth-child(2) .appendix-loading-line--title {
  width: 66%;
}

.appendix-loading-card:nth-child(3) .appendix-loading-line--title {
  width: 88%;
}

.appendix-loading-card:nth-child(4) .appendix-loading-line--title {
  width: 58%;
}

@keyframes appendixShimmer {
  0% {
    transform: translateX(-120%);
  }

  100% {
    transform: translateX(260%);
  }
}

.empty-state p {
  font-size: 14px;
  margin: 0;
}

/* ==================== 附件列表 ==================== */
.appendix-list {
  padding: 12px 12px 14px;
}

.appendix-item {
  display: flex;
  align-items: flex-start;
  gap: 10px;
  padding: 10px;
  margin-bottom: 8px;
  background: var(--app-panel, #ffffff);
  border-radius: 8px;
  border: 1px solid var(--app-border, #e2e8f0);
  transition: all 0.2s ease;
}

.appendix-item:hover {
  background: linear-gradient(
    135deg,
    var(--app-panel, #ffffff),
    var(--app-primary-softer, rgba(79, 124, 255, 0.08))
  );
  border-color: var(--app-border-hover, #cbd5e1);
  box-shadow: 0 10px 22px rgba(24, 39, 75, 0.08);
  transform: translateY(-1px);
}

/* ==================== 文件图标 ==================== */
.item-icon {
  flex-shrink: 0;
  width: 42px;
  height: 42px;
  display: flex;
  align-items: center;
  justify-content: center;
  background: var(--app-panel-muted, #f8fafc);
  border-radius: 10px;
  border: 1px solid var(--app-border, #e2e8f0);
}

.file-type-icon {
  max-width: 28px;
  max-height: 28px;
  object-fit: contain;
}

/* ==================== 内容区域 ==================== */
.item-content {
  flex: 1;
  min-width: 0;
  display: flex;
  flex-direction: column;
  gap: 7px;
}

.item-title {
  font-size: 13px;
  font-weight: 680;
  color: var(--app-text, #1e293b);
  line-height: 1.35;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  margin-top: 0;
}

.item-create-time {
  font-size: 12px;
  line-height: 1.2;
  color: var(--app-text-muted, #94a3b8);
}

/* ==================== 操作按钮 ==================== */
.item-actions {
  display: flex;
  align-items: center;
  gap: 4px;
  justify-content: start;
}

.action-btn {
  width: 26px;
  height: 26px;
  padding: 0;
  border-radius: 8px;
  color: var(--app-text-muted, #64748b);
  transition: all 0.2s ease;
  background: transparent;
  box-shadow: none !important;
}

.action-btn:hover {
  background: var(--app-primary-soft, rgba(79, 124, 255, 0.12));
  transform: translateY(-1px);
}

.view-btn:hover {
  color: #3b82f6;
}

.quote-btn:hover {
  color: #10b981;
}

.delete-btn:hover {
  color: #ef4444;
}

.action-btn .el-icon {
  font-size: 15px;
}

/* ==================== 滚动条样式 ==================== */
:deep(.el-scrollbar__bar) {
  opacity: 0.6;
  transition: opacity 0.3s;
}

:deep(.el-scrollbar__bar:hover) {
  opacity: 1;
}

/* ==================== 响应式适配 ==================== */
@media (max-width: 768px) {
  .appendix-panel-container--expanded {
    width: calc(100vw - 48px); /* ✅ 移动端容器宽度 */
  }

  .appendix-panel {
    width: calc(100vw - 48px);
  }

  .appendix-toggle-btn {
    width: 44px;
    min-height: 44px;
    top: 12px;
    right: 8px;
    padding: 10px;
  }

  .appendix-toggle-btn--active {
    right: calc(100vw - 40px); /* ✅ 移动端按钮跟随位置 */
  }

  .toggle-text {
    display: none;
  }

  .toggle-icon {
    width: 20px;
    height: 20px;
  }

  .tab-btn {
    padding: 14px 16px;
    font-size: 14px;
  }
}

/* ==================== 弹窗模式专属样式 ==================== */
:global(.appendix-center-dialog.el-dialog) {
  --el-dialog-bg-color: var(--app-panel);
  border: 1px solid var(--app-border);
  border-radius: 16px;
  background: var(--app-panel);
}

:global(.appendix-center-dialog .el-dialog__header) {
  padding: 14px 24px 8px;
  margin-right: 0;
}

:global(.appendix-center-dialog .el-dialog__title) {
  color: var(--app-text);
  font-size: 18px;
  font-weight: 780;
}

:global(.appendix-center-dialog .el-dialog__body) {
  padding: 0;
}

:global(.appendix-center-dialog .el-dialog__footer) {
  padding: 14px 24px 20px;
  border-top: 1px solid var(--app-border);
}

.appendix-dialog-body {
  display: flex;
  flex-direction: column;
  height: 520px;
}

/* 弹窗内 Tab */
.dialog-tabs {
  display: flex;
  align-items: center;
  gap: 0;
  padding: 16px 20px 8px;
}

.dialog-tab {
  flex: 1;
  min-height: 38px;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 9px 14px;
  font-size: 13px;
  font-weight: 700;
  color: var(--app-text-muted);
  background: transparent;
  border: none;
  border-bottom: 2px solid transparent;
  cursor: pointer;
  transition: all 0.2s ease;
  white-space: nowrap;
}

.dialog-tab:hover {
  color: var(--app-text);
  background: var(--app-primary-softer);
  border-radius: 8px 8px 0 0;
}

.dialog-tab--active {
  color: var(--app-primary);
  border-bottom-color: var(--app-primary);
}

.dialog-tab--active:hover {
  background: transparent;
  border-radius: 0;
}

/* 弹窗内搜索 */
.dialog-search {
  padding: 8px 20px 4px;
}

.dialog-search :deep(.el-input__wrapper) {
  min-height: 38px;
  border-radius: 10px;
  background: var(--app-panel-muted);
  box-shadow: 0 0 0 1px var(--app-border) inset;
  transition: all 0.2s ease;
}

.dialog-search :deep(.el-input__wrapper:hover) {
  box-shadow: 0 0 0 1px var(--app-border-hover) inset;
}

.dialog-search :deep(.el-input__wrapper.is-focus) {
  background: var(--app-panel);
  box-shadow:
    0 0 0 1px var(--app-primary) inset,
    0 0 0 3px var(--app-primary-softer);
}

.dialog-search :deep(.el-input__inner) {
  color: var(--app-text);
  font-size: 13px;
}

/* 弹窗内容区域 */
.dialog-content-area {
  flex: 1;
  min-height: 280px;
  display: flex;
  flex-direction: column;
  padding: 0 12px;
}

.dialog-scroll {
  flex: 1;
  min-height: 0;
}

/* 弹窗内分页 */
.dialog-content-area .pagination-footer {
  flex-shrink: 0;
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 4px;
  padding: 10px 0 4px;
  border-top: 1px solid var(--app-border);
}

/* 深色模式弹窗适配 */
:global(:root[data-theme='dark'] .appendix-center-dialog.el-dialog) {
  background: #122248;
  border-color: var(--app-border);
  box-shadow:
    0 18px 40px rgba(0, 0, 0, 0.34),
    0 4px 12px rgba(0, 0, 0, 0.2);
}

/* ==================== 旗舰右侧挤压式玻璃抽屉（对齐 Web_AI_智能问答平台_全新旗舰设计） ==================== */
.space-attachment-drawer {
  --gn-frame: rgba(239, 246, 255, 0.88);
  --gn-frame-edge: rgba(59, 130, 246, 0.16);
  --gn-frame-highlight: rgba(255, 255, 255, 0.96);
  --gn-frame-shadow: 0 10px 24px -10px rgba(37, 99, 235, 0.2);
  --gn-ink: #1e3a8a;
  --gn-muted: rgba(30, 64, 175, 0.65);
  --gn-pill: #2563eb;
  --gn-active-ink: #ffffff;

  position: relative;
  width: 0;
  min-width: 0;
  height: calc(100vh - 28px);
  margin: 0;
  flex-shrink: 0;
  z-index: 25;
  background: rgba(255, 255, 255, 0.9);
  backdrop-filter: blur(32px) saturate(190%);
  -webkit-backdrop-filter: blur(32px) saturate(190%);
  border: 0 solid rgba(0, 0, 0, 0.05);
  border-radius: 18px;
  box-shadow: none;
  display: flex;
  flex-direction: column;
  box-sizing: border-box;
  user-select: none;
  overflow: hidden;
  opacity: 0;
  pointer-events: none;
  transition:
    width 0.32s cubic-bezier(0.16, 1, 0.3, 1),
    margin 0.32s cubic-bezier(0.16, 1, 0.3, 1),
    opacity 0.22s ease,
    border-width 0.2s ease,
    box-shadow 0.2s ease;
}

.space-attachment-drawer.is-open {
  width: var(--space-drawer-width, 350px);
  margin: 14px 14px 14px 0;
  border-width: 1px;
  opacity: 1;
  pointer-events: auto;
  box-shadow:
    0 16px 40px rgba(15, 23, 42, 0.12),
    0 0 1px rgba(0, 0, 0, 0.05) inset;
}

.space-attachment-drawer.is-resizing {
  transition: none !important;
}

:global(html[data-theme='dark'] .space-attachment-drawer) {
  --gn-frame: rgba(15, 28, 56, 0.78);
  --gn-frame-edge: rgba(96, 165, 250, 0.2);
  --gn-frame-highlight: rgba(147, 197, 253, 0.1);
  --gn-frame-shadow: 0 14px 30px -12px rgba(0, 0, 0, 0.55);
  --gn-ink: #e0f2fe;
  --gn-muted: rgba(191, 219, 254, 0.68);
  --gn-pill: #3b82f6;
  --gn-active-ink: #ffffff;

  background: rgba(18, 22, 38, 0.85);
  border-color: rgba(255, 255, 255, 0.08);
}

.ios-drawer-inner {
  width: var(--space-drawer-width, 350px);
  min-width: var(--space-drawer-width, 350px);
  height: 100%;
  display: flex;
  flex-direction: column;
  position: relative;
  flex-shrink: 0;
  transform: translateX(24px);
  transition: transform 0.32s cubic-bezier(0.16, 1, 0.3, 1);
}

.space-attachment-drawer.is-open .ios-drawer-inner {
  transform: translateX(0);
}

.space-attachment-drawer.is-resizing .ios-drawer-inner {
  transition: none !important;
}

:global(html[data-theme='dark'] .space-attachment-drawer.is-open) {
  box-shadow:
    0 16px 48px rgba(0, 0, 0, 0.35),
    0 0 1px rgba(255, 255, 255, 0.1) inset;
}

.drawer-resize-handle {
  position: absolute;
  left: 0;
  top: 0;
  bottom: 0;
  width: 8px;
  cursor: ew-resize;
  z-index: 12;
  display: flex;
  align-items: center;
  justify-content: center;
  transition: background 0.18s ease;
  touch-action: none;
}

.drawer-resize-handle:hover,
.space-attachment-drawer.is-resizing .drawer-resize-handle {
  background: rgba(37, 99, 235, 0.12);
}

.drawer-resize-pill {
  width: 3px;
  height: 36px;
  border-radius: 3px;
  background: rgba(0, 0, 0, 0.12);
  transition:
    background 0.18s ease,
    height 0.18s ease;
}

:global(html[data-theme='dark'] .drawer-resize-pill) {
  background: rgba(255, 255, 255, 0.14);
}

.drawer-resize-handle:hover .drawer-resize-pill,
.space-attachment-drawer.is-resizing .drawer-resize-pill {
  background: #3b82f6;
  height: 48px;
}

/* 顶栏 */
.ios-drawer-header {
  height: 54px;
  min-height: 54px;
  padding: 0 16px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  border-bottom: 1px solid rgba(15, 23, 42, 0.06);
  flex-shrink: 0;
  border-top-left-radius: 18px;
  border-top-right-radius: 18px;
}

:global(html[data-theme='dark'] .ios-drawer-header) {
  border-bottom-color: rgba(255, 255, 255, 0.08);
}

.ios-header-left {
  display: flex;
  align-items: center;
  gap: 10px;
  min-width: 0;
}

.ios-header-icon-box {
  width: 30px;
  height: 30px;
  border-radius: 9px;
  background: rgba(37, 99, 235, 0.1);
  color: #2563eb;
  border: 1px solid rgba(37, 99, 235, 0.2);
  display: flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
}

:global(html[data-theme='dark'] .ios-header-icon-box) {
  background: rgba(59, 130, 246, 0.16);
  color: #60a5fa;
  border-color: rgba(96, 165, 250, 0.24);
}

.ios-header-title {
  margin: 0;
  font-size: 15px;
  font-weight: 650;
  color: var(--fg-text-main, #0f172a);
  letter-spacing: -0.01em;
  line-height: 1;
  white-space: nowrap;
}

.ios-badge-count {
  font-size: 11.5px;
  color: var(--fg-accent, #2563eb);
  background: var(--fg-accent-soft, rgba(37, 99, 235, 0.1));
  padding: 2px 8px;
  border-radius: 999px;
  margin-left: 2px;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
  vertical-align: middle;
}

.ios-header-actions {
  display: flex;
  align-items: center;
  gap: 6px;
}

.ios-header-action-btn,
.ios-circle-close-btn {
  width: 28px;
  height: 28px;
  border-radius: 7px;
  background: rgba(120, 120, 128, 0.12);
  border: 1px solid transparent;
  color: var(--fg-text-sub, #475569);
  display: flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
  transition: all 0.16s ease;
  outline: none;
}

.ios-header-action-btn:hover,
.ios-circle-close-btn:hover {
  background: rgba(120, 120, 128, 0.22);
  color: var(--fg-text-main, #0f172a);
  transform: scale(1.04);
}

/* ReactBits GooeyNav 液态粘滞导航栏 */
.gn-root {
  position: relative;
  display: flex;
  width: calc(100% - 28px);
  margin: 10px 14px 6px;
  box-sizing: border-box;
  font-size: 13px;
  line-height: 1.2;
  flex-shrink: 0;
}

.gn-framed {
  border-radius: 9999px;
  padding: 3px;
  backdrop-filter: blur(20px) saturate(160%);
  -webkit-backdrop-filter: blur(20px) saturate(160%);
  background: var(--gn-frame);
  box-shadow: var(--gn-frame-shadow);
  border: 1px solid var(--gn-frame-edge);
}

.gn-rim {
  pointer-events: none;
  position: absolute;
  inset: 0;
  border-radius: inherit;
  box-shadow:
    inset 0 0 0 1px var(--gn-frame-edge),
    inset 0 1px 0 var(--gn-frame-highlight);
}

.gn-stage {
  position: relative;
  width: 100%;
}

.gn-canvas {
  pointer-events: none;
  position: absolute;
  left: 0;
  top: 0;
  z-index: 1;
}

.gn-fallback {
  pointer-events: none;
  position: absolute;
  left: 0;
  top: 0;
  border-radius: 9999px;
  background: var(--gn-pill);
  display: none;
  z-index: 1;
  transition:
    transform 0.26s cubic-bezier(0.16, 1, 0.3, 1),
    width 0.26s cubic-bezier(0.16, 1, 0.3, 1);
}

.gn-list,
.gn-overlay {
  margin: 0;
  padding: 0;
  list-style: none;
  display: flex;
  gap: 3px;
  width: 100%;
  box-sizing: border-box;
}

.gn-list {
  position: relative;
  z-index: 2;
}

.gn-overlay {
  pointer-events: none;
  position: absolute;
  inset: 0;
  z-index: 3;
  color: var(--gn-active-ink);
  clip-path: inset(100%);
  -webkit-clip-path: inset(100%);
}

.gn-item {
  flex: 1;
  display: flex;
  min-width: 0;
}

.gn-link,
.gn-ghost {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  width: 100%;
  height: 30px;
  padding: 0 12px;
  border-radius: 9999px;
  font-family: inherit;
  font-size: 12.5px;
  font-weight: 500;
  box-sizing: border-box;
  white-space: nowrap;
  user-select: none;
}

.gn-link {
  background: transparent;
  border: none;
  color: var(--gn-muted);
  cursor: pointer;
  transition: color 0.2s ease;
  outline: none;
}

.gn-link:hover {
  color: var(--gn-ink);
}

.gn-item[data-active='true'] .gn-link {
  color: var(--gn-ink);
}

.gn-ghost {
  color: var(--gn-active-ink);
  font-weight: 600;
}

.gn-badge {
  font-size: 11px;
  padding: 1px 6px;
  border-radius: 8px;
  background: rgba(59, 130, 246, 0.16);
  color: inherit;
  font-weight: 500;
}

.gn-ghost .gn-badge {
  background: rgba(255, 255, 255, 0.22);
}

/* 搜索与类型筛选条 */
.ios-toolbar-area {
  padding: 6px 14px 8px;
  display: flex;
  flex-direction: column;
  gap: 6px;
  flex-shrink: 0;
}

.ios-search-bar {
  background: rgba(15, 23, 42, 0.04);
  border-radius: 10px;
  height: 34px;
  padding: 0 11px;
  display: flex;
  align-items: center;
  gap: 8px;
  border: 1px solid rgba(15, 23, 42, 0.06);
  color: var(--fg-text-muted, #94a3b8);
  transition:
    background 0.18s ease,
    border-color 0.18s ease,
    box-shadow 0.18s ease;
}

:global(html[data-theme='dark'] .ios-search-bar) {
  background: rgba(15, 28, 56, 0.56);
  border-color: rgba(148, 163, 184, 0.14);
}

.ios-search-bar:focus-within {
  background: #ffffff;
  border-color: var(--fg-accent, #2563eb);
  box-shadow: 0 0 0 3px var(--fg-accent-soft, rgba(37, 99, 235, 0.12));
}

:global(html[data-theme='dark'] .ios-search-bar:focus-within) {
  background: rgba(15, 28, 58, 0.9);
  border-color: var(--fg-accent, #60a5fa);
}

.ios-search-bar input {
  flex: 1;
  min-width: 0;
  border: none;
  background: transparent;
  outline: none;
  color: var(--fg-text-main, #0f172a);
  font-size: 12.5px;
}

.ios-search-bar input::placeholder {
  color: var(--fg-text-muted, #94a3b8);
  font-size: 12px;
}

.ios-search-clear {
  border: none;
  background: transparent;
  color: var(--fg-text-muted, #94a3b8);
  display: inline-flex;
  align-items: center;
  cursor: pointer;
  padding: 0;
}

.ios-filter-pills {
  display: flex;
  align-items: center;
  gap: 4px;
  overflow-x: auto;
  padding-bottom: 2px;
}

.ios-pill-btn {
  padding: 2px 8px;
  height: 22px;
  border-radius: 11px;
  font-size: 11px;
  color: var(--fg-text-muted, #94a3b8);
  background: transparent;
  border: 1px solid transparent;
  cursor: pointer;
  white-space: nowrap;
  transition: all 0.15s ease;
  outline: none;
  display: flex;
  align-items: center;
}

.ios-pill-btn:hover {
  color: var(--fg-text-main, #0f172a);
  background: rgba(120, 120, 128, 0.08);
}

.ios-pill-btn.active {
  background: rgba(0, 0, 0, 0.07);
  color: #0f172a;
  font-weight: 500;
}

:global(html[data-theme='dark'] .ios-pill-btn.active) {
  background: rgba(120, 120, 128, 0.18);
  color: #f8fafc;
}

/* 文件列表区 */
.ios-files-scroll {
  flex: 1;
  min-height: 0;
  overflow-y: auto;
  overflow-x: hidden;
  padding: 4px 14px 14px;
  display: flex;
  flex-direction: column;
  gap: 8px;
  border-bottom-left-radius: 18px;
  border-bottom-right-radius: 18px;
}

.ios-files-scroll .appendix-loading-card {
  padding: 10px 12px;
  border-radius: 12px;
  background: rgba(248, 250, 252, 0.8);
  border-color: rgba(15, 23, 42, 0.06);
}

:global(html[data-theme='dark'] .ios-files-scroll .appendix-loading-card) {
  background: rgba(22, 34, 62, 0.56);
  border-color: rgba(148, 163, 184, 0.12);
}

.ios-files-scroll .appendix-loading-icon {
  width: 38px;
  height: 38px;
  flex: 0 0 38px;
  border-radius: 10px;
}

.ios-files-scroll .appendix-loading-line--meta {
  width: 48%;
  margin-top: 8px;
}

.ios-files-scroll::-webkit-scrollbar {
  width: 4px;
}

.ios-files-scroll::-webkit-scrollbar-thumb {
  background: rgba(120, 120, 128, 0.22);
  border-radius: 4px;
}

.ios-file-row {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 10px 12px;
  border-radius: 12px;
  background: rgba(248, 250, 252, 0.85);
  border: 1px solid rgba(15, 23, 42, 0.06);
  cursor: pointer;
  position: relative;
  transition:
    background 0.18s ease,
    border-color 0.18s ease,
    box-shadow 0.18s ease,
    transform 0.18s cubic-bezier(0.16, 1, 0.3, 1);
}

:global(html[data-theme='dark'] .ios-file-row) {
  background: rgba(20, 32, 60, 0.58);
  border-color: rgba(148, 163, 184, 0.12);
}

.space-attachment-drawer.is-open .ios-file-row {
  animation: iosRowReveal 0.32s cubic-bezier(0.16, 1, 0.3, 1) calc(var(--row-index, 0) * 28ms) both;
}

@keyframes iosRowReveal {
  0% {
    opacity: 0;
    transform: translateY(8px) scale(0.985);
  }
  100% {
    opacity: 1;
    transform: translateY(0) scale(1);
  }
}

.ios-file-row:hover,
.ios-file-row.is-menu-active {
  background: #ffffff;
  border-color: rgba(37, 99, 235, 0.28);
  box-shadow: 0 6px 18px -6px rgba(30, 64, 175, 0.14);
  transform: translateY(-1px);
}

:global(html[data-theme='dark'] .ios-file-row:hover),
:global(html[data-theme='dark'] .ios-file-row.is-menu-active) {
  background: rgba(28, 44, 82, 0.86);
  border-color: rgba(96, 165, 250, 0.34);
  box-shadow: 0 8px 20px -6px rgba(0, 0, 0, 0.42);
}

.ios-file-icon {
  width: 38px;
  height: 38px;
  border-radius: 10px;
  display: flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
  position: relative;
}

.ios-file-icon.icon-style-pdf {
  background: rgba(239, 68, 68, 0.11);
  color: #ef4444;
  border: 1px solid rgba(239, 68, 68, 0.2);
}

.ios-file-icon.icon-style-xlsx {
  background: rgba(16, 185, 129, 0.11);
  color: #10b981;
  border: 1px solid rgba(16, 185, 129, 0.2);
}

.ios-file-icon.icon-style-doc {
  background: rgba(37, 99, 235, 0.1);
  color: #2563eb;
  border: 1px solid rgba(37, 99, 235, 0.2);
}

:global(html[data-theme='dark'] .ios-file-icon.icon-style-doc) {
  background: rgba(59, 130, 246, 0.16);
  color: #60a5fa;
  border-color: rgba(96, 165, 250, 0.26);
}

.ios-file-icon.icon-style-image {
  background: rgba(6, 182, 212, 0.11);
  color: #0891b2;
  border: 1px solid rgba(6, 182, 212, 0.22);
}

:global(html[data-theme='dark'] .ios-file-icon.icon-style-image) {
  color: #22d3ee;
}

.ios-file-icon.icon-style-code {
  background: rgba(245, 158, 11, 0.11);
  color: #d97706;
  border: 1px solid rgba(245, 158, 11, 0.22);
}

:global(html[data-theme='dark'] .ios-file-icon.icon-style-code) {
  color: #fbbf24;
}

.ios-file-info {
  flex: 1;
  min-width: 0;
  display: flex;
  flex-direction: column;
  gap: 5px;
}

.ios-file-name {
  font-size: 13.5px;
  font-weight: 600;
  color: var(--fg-text-main, #0f172a);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
  line-height: 1.35;
  letter-spacing: -0.01em;
  transition: color 0.16s ease;
}

.ios-file-row:hover .ios-file-name {
  color: var(--fg-accent, #2563eb);
}

:global(html[data-theme='dark'] .ios-file-row:hover .ios-file-name) {
  color: #93c5fd;
}

.ios-file-meta {
  display: flex;
  align-items: center;
  gap: 6px;
  min-width: 0;
  font-size: 11.5px;
  color: var(--fg-text-muted, #64748b);
  line-height: 1.2;
}

.ios-file-ext {
  display: inline-flex;
  align-items: center;
  padding: 1px 6px;
  border-radius: 5px;
  font-size: 10px;
  font-weight: 700;
  letter-spacing: 0.03em;
  flex-shrink: 0;
  background: rgba(37, 99, 235, 0.09);
  color: #2563eb;
}

.ios-file-ext.ext-style-pdf {
  background: rgba(239, 68, 68, 0.1);
  color: #dc2626;
}

.ios-file-ext.ext-style-xlsx {
  background: rgba(16, 185, 129, 0.1);
  color: #059669;
}

.ios-file-ext.ext-style-image {
  background: rgba(6, 182, 212, 0.1);
  color: #0891b2;
}

.ios-file-ext.ext-style-code {
  background: rgba(245, 158, 11, 0.12);
  color: #b45309;
}

:global(html[data-theme='dark'] .ios-file-ext) {
  background: rgba(59, 130, 246, 0.18);
  color: #93c5fd;
}

:global(html[data-theme='dark'] .ios-file-ext.ext-style-pdf) {
  background: rgba(239, 68, 68, 0.18);
  color: #fca5a5;
}

:global(html[data-theme='dark'] .ios-file-ext.ext-style-xlsx) {
  background: rgba(16, 185, 129, 0.18);
  color: #6ee7b7;
}

:global(html[data-theme='dark'] .ios-file-ext.ext-style-image) {
  background: rgba(6, 182, 212, 0.18);
  color: #67e8f9;
}

:global(html[data-theme='dark'] .ios-file-ext.ext-style-code) {
  background: rgba(245, 158, 11, 0.18);
  color: #fcd34d;
}

.meta-dot {
  opacity: 0.45;
  font-size: 10px;
}

.meta-time {
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.ios-file-actions {
  display: flex;
  align-items: center;
  gap: 5px;
  flex-shrink: 0;
}

.ios-action-pill-btn {
  width: 26px;
  height: 26px;
  padding: 0;
  border-radius: 7px;
  background: rgba(37, 99, 235, 0.08);
  color: #2563eb;
  border: 1px solid rgba(37, 99, 235, 0.18);
  display: inline-flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
  transition:
    background 0.16s ease,
    border-color 0.16s ease,
    color 0.16s ease;
  outline: none;
}

:global(html[data-theme='dark'] .ios-action-pill-btn) {
  background: rgba(59, 130, 246, 0.16);
  color: #93c5fd;
  border-color: rgba(96, 165, 250, 0.25);
}

.ios-action-pill-btn:hover {
  background: #2563eb;
  border-color: #2563eb;
  color: #ffffff;
}

:global(html[data-theme='dark'] .ios-action-pill-btn:hover) {
  background: #3b82f6;
  border-color: #3b82f6;
  color: #ffffff;
}

.ios-row-more-btn {
  width: 26px;
  height: 26px;
  border-radius: 7px;
  border: 1px solid transparent;
  background: transparent;
  color: var(--fg-text-muted, #64748b);
  display: flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
  opacity: 0.72;
  transition:
    background 0.16s ease,
    color 0.16s ease,
    opacity 0.16s ease;
  outline: none;
}

.ios-file-row:hover .ios-row-more-btn,
.ios-file-row.is-menu-active .ios-row-more-btn {
  opacity: 1;
}

.ios-row-more-btn:hover,
.ios-file-row.is-menu-active .ios-row-more-btn {
  background: rgba(15, 23, 42, 0.08);
  color: var(--fg-text-main, #0f172a);
}

:global(html[data-theme='dark'] .ios-row-more-btn:hover),
:global(html[data-theme='dark'] .ios-file-row.is-menu-active .ios-row-more-btn) {
  background: rgba(255, 255, 255, 0.12);
  color: #f8fafc;
}

/* Liquid Genie 文件操作弹出菜单（Teleport 至 body） */
:global(.file-action-popover) {
  position: fixed;
  z-index: 999999;
  width: 156px;
  box-sizing: border-box;
  border-radius: 18px;
  padding: 6px;
  background: var(--genie-surface-bg, rgba(255, 255, 255, 0.96));
  border: 1px solid var(--genie-surface-border, rgba(15, 23, 42, 0.08));
  box-shadow: var(--genie-surface-shadow, 0 18px 42px rgba(15, 23, 42, 0.12));
  backdrop-filter: blur(24px) saturate(165%);
  -webkit-backdrop-filter: blur(24px) saturate(165%);
  color: var(--fg-text-main, #0f172a);
  user-select: none;
  will-change: transform, opacity, border-radius, box-shadow;
}

:global(.file-action-popover .file-menu-content) {
  position: relative;
  display: flex;
  flex-direction: column;
  gap: 2px;
}

:global(.file-action-popover .file-menu-item) {
  position: relative;
  z-index: 1;
  width: 100%;
  height: 34px;
  border-radius: 11px;
  border: none;
  background: transparent;
  color: var(--fg-text-sub, #475569);
  display: flex;
  align-items: center;
  gap: 9px;
  padding: 0 10px;
  font-size: 12.5px;
  font-weight: 500;
  white-space: nowrap;
  cursor: pointer;
  transition: color 0.14s ease;
  outline: none;
  text-align: left;
}

:global(.file-action-popover .file-menu-item:hover) {
  background: transparent;
  color: #0f172a;
}

:global(html[data-theme='dark'] .file-action-popover .file-menu-item:hover) {
  background: transparent;
  color: #f8fafc;
}

:global(.file-action-popover .file-menu-item.danger) {
  color: #dc2626;
}

:global(html[data-theme='dark'] .file-action-popover .file-menu-item.danger) {
  color: #f87171;
}

:global(.file-action-popover .file-menu-item.danger:hover) {
  background: transparent;
  color: #ef4444;
}

:global(.file-action-popover .file-menu-divider) {
  height: 1px;
  background: rgba(0, 0, 0, 0.05);
  margin: 3px 4px;
}

:global(html[data-theme='dark'] .file-action-popover .file-menu-divider) {
  background: rgba(255, 255, 255, 0.08);
}

/* 抽屉底部栏 */
.ios-drawer-footer {
  height: 44px;
  min-height: 44px;
  padding: 0 16px;
  border-top: 1px solid rgba(0, 0, 0, 0.05);
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-shrink: 0;
}

:global(html[data-theme='dark'] .ios-drawer-footer) {
  border-top-color: rgba(255, 255, 255, 0.08);
}

.ios-footer-file-count {
  font-size: 11.5px;
  color: var(--fg-text-muted, #94a3b8);
}

.ios-footer-pager {
  display: flex;
  align-items: center;
  gap: 6px;
}

.ios-pager-btn {
  height: 26px;
  padding: 0 10px;
  border-radius: 6px;
  border: 1px solid rgba(0, 0, 0, 0.06);
  background: rgba(120, 120, 128, 0.08);
  color: var(--fg-text-sub, #475569);
  font-size: 11.5px;
  font-weight: 500;
  cursor: pointer;
  transition: all 0.16s ease;
}

.ios-pager-btn:hover:not(:disabled) {
  background: rgba(37, 99, 235, 0.1);
  color: #2563eb;
  border-color: rgba(37, 99, 235, 0.3);
}

.ios-pager-btn:disabled {
  opacity: 0.45;
  cursor: not-allowed;
}

.ios-pager-num {
  font-size: 11.5px;
  color: var(--fg-text-muted, #94a3b8);
}

@media (max-width: 900px) {
  .space-attachment-drawer.is-open {
    position: fixed;
    top: 10px;
    right: 10px;
    bottom: 10px;
    width: calc(100vw - 20px) !important;
    height: calc(100vh - 20px);
    margin: 0;
    z-index: 90;
  }

  .drawer-resize-handle {
    display: none;
  }

  .ios-drawer-inner {
    width: 100%;
    min-width: 0;
  }
}
</style>
