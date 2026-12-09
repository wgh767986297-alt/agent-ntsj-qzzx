<template>
  <canvas v-show="renderer === 'webgl'" ref="canvas" class="login-silk-bg" aria-hidden="true"></canvas>
  <canvas v-show="renderer === '2d'" ref="fallbackCanvas" class="login-silk-bg" aria-hidden="true"></canvas>
  <div v-if="renderer === 'css'" class="login-silk-bg login-silk-bg--css" aria-hidden="true"></div>
</template>

<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref } from 'vue'

const canvas = ref<HTMLCanvasElement | null>(null)
const fallbackCanvas = ref<HTMLCanvasElement | null>(null)
const renderer = ref<'webgl' | '2d' | 'css'>('css')
const motion =
  typeof window !== 'undefined' && typeof window.matchMedia === 'function'
    ? window.matchMedia('(prefers-reduced-motion: reduce)')
    : null

let gl: WebGLRenderingContext | null = null
let program: WebGLProgram | null = null
let vertexBuffer: WebGLBuffer | null = null
let ctx2d: CanvasRenderingContext2D | null = null

let uTimeLoc: WebGLUniformLocation | null = null
let uResLoc: WebGLUniformLocation | null = null
let uMouseLoc: WebGLUniformLocation | null = null
let uMouseStrengthLoc: WebGLUniformLocation | null = null

let frame = 0
let lastTime = 0
let elapsed = 0
let width = 0
let height = 0

let targetMouse = { x: 0.5, y: 0.5 }
let pointerActive = false
const smoothMouse = { x: 0.5, y: 0.5, strength: 0 }

const VERTEX_SHADER = `
  attribute vec2 aPosition;
  varying vec2 vUv;
  void main() {
    vUv = aPosition * 0.5 + 0.5;
    gl_Position = vec4(aPosition, 0.0, 1.0);
  }
`

const FRAGMENT_SHADER = `
  #ifdef GL_FRAGMENT_PRECISION_HIGH
    precision highp float;
  #else
    precision mediump float;
  #endif

  varying vec2 vUv;
  uniform float uTime;
  uniform vec2 uResolution;
  uniform vec2 uMouse;
  uniform float uMouseStrength;

  float hash(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453123);
  }

  float noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);
    float a = hash(i);
    float b = hash(i + vec2(1.0, 0.0));
    float c = hash(i + vec2(0.0, 1.0));
    float d = hash(i + vec2(1.0, 1.0));
    return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
  }

  float fbm(vec2 p) {
    float v = 0.0;
    float a = 0.5;
    mat2 rot = mat2(0.80, 0.60, -0.60, 0.80);
    for (int i = 0; i < 4; i++) {
      v += a * noise(p);
      p = rot * p * 2.02;
      a *= 0.5;
    }
    return v;
  }

  void main() {
    vec2 aspect = vec2(uResolution.x / max(uResolution.y, 1.0), 1.0);
    vec2 uv = vUv;
    vec2 p = (uv - 0.5) * aspect;

    vec2 m = (uMouse - 0.5) * aspect;
    vec2 diff = p - m;
    float dist = length(diff);
    float pull = exp(-dist * 2.4) * uMouseStrength;
    p -= diff * pull * 0.12;

    float ribCount = clamp(uResolution.x * 0.032, 24.0, 52.0);
    float ribPhase = uv.x * ribCount * 6.2831853;
    float ribWave = sin(ribPhase);
    float ribSlope = cos(ribPhase);

    vec2 refracted = p + vec2(ribWave * 0.014, ribSlope * 0.006);

    float t = uTime * 0.2;
    vec2 flowUv = mat2(0.90, -0.43, 0.43, 0.90) * refracted * 1.35;
    float n1 = fbm(flowUv + vec2(t * 0.42, -t * 0.28));
    float n2 = fbm(flowUv * 1.48 - vec2(t * 0.25, t * 0.34) + n1 * 0.8);

    float fold = sin((flowUv.x * 2.1 + flowUv.y * 1.25) + n2 * 4.0 - t * 0.95);
    float silk = smoothstep(-0.6, 0.95, fold) * 0.58 + n2 * 0.42;

    vec3 cMistWhite = vec3(0.965, 0.976, 0.996);
    vec3 cIceBlue   = vec3(0.867, 0.922, 0.996);
    vec3 cSkyTint   = vec3(0.663, 0.812, 0.992);
    vec3 cCobaltFog = vec3(0.376, 0.627, 0.980);

    vec3 col = mix(cMistWhite, cIceBlue, smoothstep(0.12, 0.64, silk));
    col = mix(col, cSkyTint, smoothstep(0.38, 0.86, silk) * 0.82);

    float rightAura = exp(-length((uv - vec2(0.68, 0.48)) * vec2(0.95, 1.25)) * 1.65);
    col = mix(col, cCobaltFog, rightAura * (0.34 + 0.34 * silk));

    float leftClean = exp(-length((uv - vec2(0.22, 0.52)) * vec2(1.1, 1.2)) * 1.65);
    col = mix(col, vec3(0.980, 0.986, 0.998), leftClean * 0.64);

    float ribGloss = pow(max(0.0, ribSlope * 0.5 + 0.5), 3.0) * 0.042;
    float ribDepth = smoothstep(-1.0, 0.4, ribWave) * 0.028;
    col += vec3(1.0) * ribGloss;
    col -= vec3(0.06, 0.14, 0.28) * ribDepth;

    col = mix(col, vec3(0.99, 0.995, 1.0), pull * 0.24);
    col += vec3(0.14, 0.38, 0.78) * pull * 0.04;

    float grain = (hash(gl_FragCoord.xy) - 0.5) * 0.006;
    col += grain;

    gl_FragColor = vec4(clamp(col, 0.0, 1.0), 1.0);
  }
`

function compileShader(glCtx: WebGLRenderingContext, type: number, source: string): WebGLShader | null {
  const shader = glCtx.createShader(type)
  if (!shader) return null
  glCtx.shaderSource(shader, source)
  glCtx.compileShader(shader)
  if (!glCtx.getShaderParameter(shader, glCtx.COMPILE_STATUS)) {
    glCtx.deleteShader(shader)
    return null
  }
  return shader
}

function initWebGL(): boolean {
  if (!canvas.value) return false
  const attrs: WebGLContextAttributes = {
    alpha: false,
    antialias: false,
    depth: false,
    failIfMajorPerformanceCaveat: true,
  }
  const glCtx =
    (canvas.value.getContext('webgl', attrs) as WebGLRenderingContext | null) ||
    (canvas.value.getContext('experimental-webgl', attrs) as WebGLRenderingContext | null)
  if (!glCtx || glCtx.isContextLost()) return false

  const vs = compileShader(glCtx, glCtx.VERTEX_SHADER, VERTEX_SHADER)
  const fs = compileShader(glCtx, glCtx.FRAGMENT_SHADER, FRAGMENT_SHADER)
  if (!vs || !fs) {
    if (vs) glCtx.deleteShader(vs)
    if (fs) glCtx.deleteShader(fs)
    return false
  }

  const prog = glCtx.createProgram()
  if (!prog) {
    glCtx.deleteShader(vs)
    glCtx.deleteShader(fs)
    return false
  }
  glCtx.attachShader(prog, vs)
  glCtx.attachShader(prog, fs)
  glCtx.linkProgram(prog)
  glCtx.deleteShader(vs)
  glCtx.deleteShader(fs)

  if (!glCtx.getProgramParameter(prog, glCtx.LINK_STATUS)) {
    glCtx.deleteProgram(prog)
    return false
  }

  const buf = glCtx.createBuffer()
  if (!buf) {
    glCtx.deleteProgram(prog)
    return false
  }

  glCtx.bindBuffer(glCtx.ARRAY_BUFFER, buf)
  glCtx.bufferData(
    glCtx.ARRAY_BUFFER,
    new Float32Array([-1, -1, 1, -1, -1, 1, -1, 1, 1, -1, 1, 1]),
    glCtx.STATIC_DRAW,
  )

  const posLoc = glCtx.getAttribLocation(prog, 'aPosition')
  glCtx.enableVertexAttribArray(posLoc)
  glCtx.vertexAttribPointer(posLoc, 2, glCtx.FLOAT, false, 0, 0)

  glCtx.useProgram(prog)
  uTimeLoc = glCtx.getUniformLocation(prog, 'uTime')
  uResLoc = glCtx.getUniformLocation(prog, 'uResolution')
  uMouseLoc = glCtx.getUniformLocation(prog, 'uMouse')
  uMouseStrengthLoc = glCtx.getUniformLocation(prog, 'uMouseStrength')

  gl = glCtx
  program = prog
  vertexBuffer = buf
  return true
}

function renderFallback2D(time: number) {
  if (!ctx2d || !width || !height) return
  const ctx = ctx2d
  ctx.clearRect(0, 0, width, height)

  const bg = ctx.createLinearGradient(0, 0, width, height)
  bg.addColorStop(0, '#f6f9fe')
  bg.addColorStop(0.55, '#e2eefc')
  bg.addColorStop(1, '#c8e0fd')
  ctx.fillStyle = bg
  ctx.fillRect(0, 0, width, height)

  // 2D 降级流体丝绸光带，保证无 WebGL 环境同样流畅动效
  const ribbons = [
    { ratio: 0.42, amp: 34, speed: 0.45, color: 'rgba(147, 197, 253, 0.34)' },
    { ratio: 0.58, amp: 42, speed: -0.36, color: 'rgba(96, 165, 250, 0.28)' },
    { ratio: 0.74, amp: 30, speed: 0.52, color: 'rgba(59, 130, 246, 0.2)' },
  ]
  const step = Math.max(24, Math.floor(width / 36))
  for (const r of ribbons) {
    ctx.beginPath()
    const baseY = height * r.ratio
    for (let x = 0; x <= width + step; x += step) {
      const t = x / Math.max(1, width)
      const y =
        baseY +
        (0.5 - t) * height * 0.12 +
        Math.sin(t * 5.2 + time * r.speed) * r.amp +
        Math.cos(t * 2.8 - time * r.speed * 0.7) * (r.amp * 0.45)
      if (x === 0) ctx.moveTo(x, y)
      else ctx.lineTo(x, y)
    }
    ctx.lineTo(width, height)
    ctx.lineTo(0, height)
    ctx.closePath()
    ctx.fillStyle = r.color
    ctx.fill()
  }

  // 垂直轻棱纹折射条
  const ribs = Math.max(24, Math.floor(width / 38))
  const ribW = width / ribs
  for (let i = 0; i < ribs; i++) {
    const wave = Math.sin(i * 0.5 + time * 0.6) * 0.5 + 0.5
    ctx.fillStyle = `rgba(255, 255, 255, ${(0.05 + wave * 0.08).toFixed(3)})`
    ctx.fillRect(i * ribW, 0, ribW * 0.38, height)
  }

  if (smoothMouse.strength > 0.02) {
    const mx = smoothMouse.x * width
    const my = (1 - smoothMouse.y) * height
    const aura = ctx.createRadialGradient(mx, my, 0, mx, my, 220)
    aura.addColorStop(0, `rgba(255, 255, 255, ${(0.25 * smoothMouse.strength).toFixed(3)})`)
    aura.addColorStop(1, 'rgba(255, 255, 255, 0)')
    ctx.fillStyle = aura
    ctx.fillRect(mx - 220, my - 220, 440, 440)
  }
}

function renderFrame(timeSec: number) {
  if (gl && program) {
    gl.uniform1f(uTimeLoc, timeSec)
    gl.uniform2f(uResLoc, width, height)
    gl.uniform2f(uMouseLoc, smoothMouse.x, smoothMouse.y)
    gl.uniform1f(uMouseStrengthLoc, smoothMouse.strength)
    gl.drawArrays(gl.TRIANGLES, 0, 6)
  } else if (ctx2d) {
    renderFallback2D(timeSec)
  }
}

function resize() {
  if (!canvas.value) return
  width = window.innerWidth
  height = window.innerHeight
  const dpr = gl ? Math.min(window.devicePixelRatio || 1, 1.5) : 1
  const surface = gl ? canvas.value : fallbackCanvas.value
  if (!surface) return
  surface.width = Math.max(1, Math.round(width * dpr))
  surface.height = Math.max(1, Math.round(height * dpr))

  if (gl) {
    gl.viewport(0, 0, surface.width, surface.height)
  } else if (ctx2d) {
    ctx2d.setTransform(dpr, 0, 0, dpr, 0, 0)
  }
  renderFrame(motion?.matches ? 0.8 : elapsed)
}

function tick(now: number) {
  if (!lastTime) lastTime = now
  const dt = Math.min(0.05, Math.max(0, (now - lastTime) / 1000))
  lastTime = now
  elapsed += dt

  if (pointerActive) {
    smoothMouse.x += (targetMouse.x - smoothMouse.x) * 0.08
    smoothMouse.y += (targetMouse.y - smoothMouse.y) * 0.08
    smoothMouse.strength += (1 - smoothMouse.strength) * 0.06
  } else {
    smoothMouse.strength *= 0.94
  }

  renderFrame(elapsed)
  frame = window.requestAnimationFrame(tick)
}

function syncMotion() {
  if (frame) window.cancelAnimationFrame(frame)
  frame = 0
  lastTime = 0
  if (!gl && !ctx2d) return
  if (motion?.matches) {
    pointerActive = false
    smoothMouse.strength = 0
    renderFrame(0.8)
  } else if (!document.hidden) {
    frame = window.requestAnimationFrame(tick)
  }
}

function onMouseMove(event: MouseEvent) {
  if (!motion?.matches && width > 0 && height > 0) {
    targetMouse = {
      x: event.clientX / width,
      y: 1 - event.clientY / height,
    }
    if (!pointerActive) {
      smoothMouse.x = targetMouse.x
      smoothMouse.y = targetMouse.y
    }
    pointerActive = true
  }
}

function onMouseLeave() {
  pointerActive = false
}

function onContextLost() {
  if (renderer.value !== 'webgl') return
  gl = null
  program = null
  vertexBuffer = null
  initCanvasFallback()
  resize()
  syncMotion()
}

function initCanvasFallback() {
  try {
    ctx2d = fallbackCanvas.value?.getContext('2d') ?? null
  } catch {
    ctx2d = null
  }
  renderer.value = ctx2d ? '2d' : 'css'
}

onMounted(() => {
  if (
    typeof window.requestAnimationFrame !== 'function' ||
    typeof window.cancelAnimationFrame !== 'function'
  ) return

  canvas.value?.addEventListener('webglcontextlost', onContextLost)
  try {
    if (initWebGL()) renderer.value = 'webgl'
  } catch {
    // 部分浏览器或显卡驱动会在 WebGL 初始化时抛错。
  }
  if (renderer.value !== 'webgl') initCanvasFallback()

  resize()
  syncMotion()
  window.addEventListener('resize', resize)
  window.addEventListener('mousemove', onMouseMove, { passive: true })
  document.addEventListener('mouseleave', onMouseLeave)
  document.addEventListener('visibilitychange', syncMotion)
  if (motion) {
    if (motion.addEventListener) motion.addEventListener('change', syncMotion)
    else motion.addListener(syncMotion)
  }
})

onBeforeUnmount(() => {
  if (frame) window.cancelAnimationFrame(frame)
  canvas.value?.removeEventListener('webglcontextlost', onContextLost)
  window.removeEventListener('resize', resize)
  window.removeEventListener('mousemove', onMouseMove)
  document.removeEventListener('mouseleave', onMouseLeave)
  document.removeEventListener('visibilitychange', syncMotion)
  if (motion) {
    if (motion.removeEventListener) motion.removeEventListener('change', syncMotion)
    else motion.removeListener(syncMotion)
  }

  if (gl) {
    if (vertexBuffer) gl.deleteBuffer(vertexBuffer)
    if (program) gl.deleteProgram(program)
    gl = null
    program = null
    vertexBuffer = null
  }
})
</script>

<style scoped>
.login-silk-bg {
  position: fixed;
  top: 0;
  left: 0;
  display: block;
  z-index: 0;
  width: 100%;
  height: 100%;
  pointer-events: none;
}

.login-silk-bg--css {
  background: linear-gradient(135deg, #f6f9fe 15%, #d3e7fd 48%, #bcd9fb 66%, #edf5fe 91%);
  background-size: 180% 180%;
  animation: login-silk-flow 12s ease-in-out infinite alternate;
}

@keyframes login-silk-flow {
  from { background-position: 0% 35%; }
  to { background-position: 100% 65%; }
}

@media (prefers-reduced-motion: reduce) {
  .login-silk-bg { animation: ui-fade-in 220ms ease-out both; }
}
</style>
