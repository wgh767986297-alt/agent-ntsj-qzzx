<template>
  <div class="login-page">
    <!-- 粒子画布 -->
    <canvas ref="emberCanvas" class="ember-canvas" aria-hidden="true"></canvas>

    <!-- 底部辉光 -->
    <div class="ground-glow" aria-hidden="true"></div>
    <div class="vignette" aria-hidden="true"></div>
    <div class="deco-line deco-line-h1" aria-hidden="true"></div>
    <div class="deco-line deco-line-h2" aria-hidden="true"></div>

    <!-- 角落装饰 -->
    <div class="coord-deco tl">SEC-LAYER // 47.3N<br />CLEARANCE: PENDING</div>
    <div class="coord-deco tr">NODE-7 // 122.8W<br />STATUS: MONITORING</div>
    <div class="particle-counter" id="particleCounter">EMBERS: 000</div>

    <!-- Toast 通知 -->
    <div class="toast-container" id="toastContainer"></div>

    <!-- 主容器 -->
    <main class="auth-container">
      <div class="auth-card-border">
        <div class="auth-card">
          <div class="side-accent left" aria-hidden="true"></div>
          <div class="side-accent right" aria-hidden="true"></div>

          <!-- Logo 区域 -->
          <div class="logo-section">
            <div class="logo-mark">
              <img :src="iconLogo" alt="Logo" class="logo-mark-img" />
            </div>
            <div class="logo-name">南通市公安局</div>
            <div class="logo-sub">情指中心智能体</div>
          </div>

          <!-- 登录表单 -->
          <div class="form-area">
            <form class="form-panel visible" @submit.prevent="handleSubmit" novalidate>
              <div class="input-group">
                <label for="loginAccount">账号</label>
                <div class="input-wrapper">
                  <el-icon class="field-icon"><User /></el-icon>
                  <input
                    id="loginAccount"
                    v-model.trim="formData.idCard"
                    type="text"
                    placeholder="请输入身份证号"
                    autocomplete="username"
                    required
                    @input="clearFieldError('idCard')"
                  />
                </div>
                <div class="error-msg" :class="{ show: errors.idCard }">
                  <el-icon class="error-icon"><WarningFilled /></el-icon
                  ><span>{{ errors.idCard }}</span>
                </div>
              </div>

              <div class="input-group">
                <label for="loginPassword">密码</label>
                <div class="input-wrapper">
                  <el-icon class="field-icon"><Lock /></el-icon>
                  <input
                    id="loginPassword"
                    v-model="formData.password"
                    :type="showPassword ? 'text' : 'password'"
                    placeholder="请输入密码"
                    autocomplete="current-password"
                    required
                    @input="clearFieldError('password')"
                  />
                  <button
                    type="button"
                    class="pwd-toggle"
                    :aria-label="showPassword ? '隐藏密码' : '显示密码'"
                    @click="showPassword = !showPassword"
                  >
                    <component :is="showPassword ? Hide : View" :size="16" />
                  </button>
                </div>
                <div class="error-msg" :class="{ show: errors.password }">
                  <el-icon class="error-icon"><WarningFilled /></el-icon
                  ><span>{{ errors.password }}</span>
                </div>
              </div>

              <div class="options-row">
                <label class="check-label">
                  <input v-model="formData.remember" type="checkbox" />
                  <div class="check-box">
                    <el-icon class="check-icon"><CircleCheckFilled /></el-icon>
                  </div>
                  <span>记住账号</span>
                </label>
                <a class="reg-link" @click.prevent="goRegister">注册账号</a>
              </div>

              <button type="submit" class="submit-btn" :class="{ loading }" :disabled="loading">
                <span class="btn-text">登录</span>
                <span class="btn-spinner"
                  ><span class="spin-dot"></span><span class="spin-dot"></span
                  ><span class="spin-dot"></span
                ></span>
              </button>
            </form>
          </div>

          <!-- 底部状态 -->
          <div class="status-bar">
            <div class="status-dot"></div>
            <span class="status-text">南通公安</span>
          </div>
        </div>
      </div>
    </main>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted, onUnmounted, nextTick } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'
import { View, Hide, User, Lock, WarningFilled, CircleCheckFilled } from '@element-plus/icons-vue'
import { authApi, decodeJwtPayload } from '@/api/auth'
import { saveAuth } from '@/utils/auth'
import { getClientIp } from '@/utils/clientIp'
import iconLogo from '@/assets/icons/chat/icon-jh.png'

const router = useRouter()
const route = useRoute()

const loading = ref(false)
const showPassword = ref(false)

const formData = reactive({
  idCard: localStorage.getItem('login_id_card') || '',
  password: '',
  remember: !!localStorage.getItem('login_id_card'),
})

const errors = reactive({
  idCard: '',
  password: '',
})

const clearFieldError = (field: 'idCard' | 'password') => {
  errors[field] = ''
}

const handleSubmit = async () => {
  // 清除之前的错误
  errors.idCard = ''
  errors.password = ''

  // 验证
  if (!formData.idCard.trim()) {
    errors.idCard = '请输入账号'
    return
  }
  if (!formData.password) {
    errors.password = '请输入密码'
    return
  }

  loading.value = true

  try {
    const ip = await getClientIp()
    const loginResult = await authApi.login({
      idCard: formData.idCard,
      password: formData.password,
      ip,
    })
    const { token } = loginResult
    const tokenProfile = decodeJwtPayload(token)

    saveAuth(token, {
      ...tokenProfile,
      id: loginResult.id || tokenProfile.id,
      name: loginResult.name || loginResult.realName || tokenProfile.name,
      role: loginResult.role || tokenProfile.role,
      ip:
        loginResult.ip ||
        loginResult.clientIp ||
        loginResult.client_ip ||
        loginResult.loginIp ||
        loginResult.login_ip ||
        loginResult.userIp ||
        loginResult.user_ip ||
        ip,
      company: loginResult.company || loginResult.companyName || loginResult.unit,
      department:
        loginResult.department ||
        loginResult.departmentName ||
        loginResult.deptName ||
        loginResult.dept,
      idCard:
        loginResult.idCard ||
        loginResult.id_card ||
        loginResult.identityCard ||
        loginResult.cardNo ||
        tokenProfile.idCard ||
        formData.idCard,
    })

    if (formData.remember) {
      localStorage.setItem('login_id_card', formData.idCard)
    } else {
      localStorage.removeItem('login_id_card')
    }
    const redirect = typeof route.query.redirect === 'string' ? route.query.redirect : '/'
    await router.replace(redirect)
  } catch (error) {
    ElMessage.error(error instanceof Error ? error.message : '登录失败')
  } finally {
    loading.value = false
  }
}

const goRegister = () => {
  router.push('/register')
}

// ========== requestAnimationFrame 兼容垫片（兼容老旧内网浏览器） ==========
const raf: (cb: FrameRequestCallback) => number =
  window.requestAnimationFrame ||
  (window as any).webkitRequestAnimationFrame ||
  (window as any).mozRequestAnimationFrame ||
  (window as any).msRequestAnimationFrame ||
  function (cb: FrameRequestCallback) {
    return window.setTimeout(() => cb(Date.now()), 16)
  }

const caf: (id: number) => void =
  window.cancelAnimationFrame ||
  (window as any).webkitCancelAnimationFrame ||
  (window as any).mozCancelAnimationFrame ||
  (window as any).msCancelAnimationFrame ||
  function (id: number) {
    window.clearTimeout(id)
  }

// ========== 余烬粒子系统 ==========
const emberCanvas = ref<HTMLCanvasElement>()
let animationId = 0
let embers: Ember[] = []
let mouseX = -9999
let mouseY = -9999
let frameCount = 0
let ctx: CanvasRenderingContext2D | null = null
let canvasWidth = 0
let canvasHeight = 0
let lastFrameTime = 0
const TARGET_FRAME_MS = 1000 / 60 // 以 60fps 为基准，统一不同刷新率的动画速度
const EMBER_COUNT = 70

class Ember {
  x = 0
  y = 0
  vx = 0
  vy = 0
  size = 0
  life = 0
  maxLife = 0
  hue = 0
  wobblePhase = 0
  wobbleSpeed = 0
  wobbleAmp = 0

  reset(initial: boolean) {
    const edge = Math.random()
    if (edge < 0.7) {
      this.x = Math.random() * canvasWidth
      this.y = canvasHeight + Math.random() * 40
    } else if (edge < 0.85) {
      this.x = -10
      this.y = canvasHeight * (0.5 + Math.random() * 0.5)
    } else {
      this.x = canvasWidth + 10
      this.y = canvasHeight * (0.5 + Math.random() * 0.5)
    }

    this.vx = (Math.random() - 0.5) * 0.6
    this.vy = -(Math.random() * 1.2 + 0.3)
    this.size = Math.random() * 2.5 + 0.8
    this.life = initial ? Math.random() * 250 : 0
    this.maxLife = Math.random() * 250 + 120
    this.hue = 190 + Math.random() * 20
    this.wobblePhase = Math.random() * Math.PI * 2
    this.wobbleSpeed = Math.random() * 0.03 + 0.01
    this.wobbleAmp = Math.random() * 0.5 + 0.2
  }

  update(timeScale: number) {
    // 限制 timeScale 上限，防止浏览器切后台回来后的大幅跳跃
    const ts = Math.min(timeScale, 5)
    this.life += ts
    this.wobblePhase += this.wobbleSpeed * ts

    this.x += (this.vx + Math.sin(this.wobblePhase) * this.wobbleAmp) * ts
    this.y += this.vy * ts
    this.vy *= Math.pow(0.998, ts)
    this.vy -= 0.002 * ts

    const dx = this.x - mouseX
    const dy = this.y - mouseY
    const dist = Math.sqrt(dx * dx + dy * dy)
    if (dist < 120 && dist > 0) {
      const force = ((120 - dist) / 120) * 0.8 * ts
      this.x += (dx / dist) * force
      this.y += (dy / dist) * force
    }

    if (this.life >= this.maxLife) this.reset(false)
  }

  draw() {
    if (!ctx) return
    const progress = this.life / this.maxLife
    let alpha: number
    if (progress < 0.1) {
      alpha = progress / 0.1
    } else if (progress > 0.7) {
      alpha = (1 - progress) / 0.3
    } else {
      alpha = 1
    }
    alpha *= 0.7

    const size = Math.max(0.1, this.size * (1 - progress * 0.4))
    const lightness = 50 + (1 - progress) * 15

    if (size > 1.2) {
      ctx.beginPath()
      ctx.arc(this.x, this.y, size * 3, 0, Math.PI * 2)
      ctx.fillStyle = `hsla(${this.hue}, 90%, ${lightness}%, ${alpha * 0.08})`
      ctx.fill()
    }

    ctx.beginPath()
    ctx.arc(this.x, this.y, size, 0, Math.PI * 2)
    ctx.fillStyle = `hsla(${this.hue}, 90%, ${lightness}%, ${alpha})`
    ctx.fill()

    if (size > 1.5 && progress < 0.5) {
      ctx.beginPath()
      ctx.arc(this.x, this.y, size * 0.4, 0, Math.PI * 2)
      ctx.fillStyle = `hsla(${this.hue + 10}, 70%, 85%, ${alpha * 0.5})`
      ctx.fill()
    }
  }
}

const resizeCanvas = () => {
  if (!emberCanvas.value) return
  canvasWidth = window.innerWidth
  canvasHeight = window.innerHeight
  emberCanvas.value.width = canvasWidth
  emberCanvas.value.height = canvasHeight
}

const drawMouseGlow = () => {
  if (mouseX < 0 || mouseY < 0 || !ctx) return
  const gradient = ctx.createRadialGradient(mouseX, mouseY, 0, mouseX, mouseY, 180)
  gradient.addColorStop(0, 'rgba(0, 180, 216, 0.04)')
  gradient.addColorStop(0.5, 'rgba(0, 87, 146, 0.02)')
  gradient.addColorStop(1, 'rgba(0, 180, 216, 0)')
  ctx.fillStyle = gradient
  ctx.beginPath()
  ctx.arc(mouseX, mouseY, 180, 0, Math.PI * 2)
  ctx.fill()
}

const drawGroundLight = () => {
  if (!ctx) return
  const gradient = ctx.createRadialGradient(
    canvasWidth / 2,
    canvasHeight + 50,
    0,
    canvasWidth / 2,
    canvasHeight + 50,
    canvasHeight * 0.5,
  )
  gradient.addColorStop(0, 'rgba(0, 180, 216, 0.035)')
  gradient.addColorStop(0.5, 'rgba(0, 87, 146, 0.015)')
  gradient.addColorStop(1, 'rgba(0, 0, 0, 0)')
  ctx.fillStyle = gradient
  ctx.fillRect(0, canvasHeight * 0.5, canvasWidth, canvasHeight * 0.5)
}

const animateEmbers = (timestamp: number) => {
  if (!ctx) return

  // deltaTime 归一化：无论实际帧率（60Hz / 120Hz / 144Hz）如何，
  // 动画速度始终保持 60fps 基准一致
  if (lastFrameTime === 0) lastFrameTime = timestamp
  let dt = timestamp - lastFrameTime
  lastFrameTime = timestamp

  // 安全钳：防止异常帧间隔导致动画"飞起来"
  // dt 过小（< 5ms，即 > 200fps）→ 可能是浏览器 bug，钳制到 5ms
  // dt 过大（> 200ms）→ 可能是切后台回来，钳制到 200ms
  if (dt < 5) dt = 5
  if (dt > 200) dt = 200

  const timeScale = dt / TARGET_FRAME_MS

  ctx.clearRect(0, 0, canvasWidth, canvasHeight)

  drawGroundLight()
  drawMouseGlow()

  // reducedMotion 模式下降低粒子运动速度
  const scaledTime = timeScale * reducedMotionSpeedFactor

  embers.forEach((e) => {
    e.update(scaledTime)
    e.draw()
  })

  frameCount++
  if (frameCount % 15 === 0) {
    const counter = document.getElementById('particleCounter')
    if (counter) {
      counter.textContent = `EMBERS: ${String(embers.filter((e) => e.life < e.maxLife).length).padStart(3, '0')}`
    }
  }

  animationId = raf(animateEmbers)
}

const handleMouseMove = (e: MouseEvent) => {
  mouseX = e.clientX
  mouseY = e.clientY
}

const prefersReducedMotion = () => {
  return window.matchMedia('(prefers-reduced-motion: reduce)').matches
}

// 即使 reduced motion 也运行粒子，但降低数量和频率
const reducedMotion = prefersReducedMotion()
const actualEmberCount = reducedMotion ? Math.floor(EMBER_COUNT / 3) : EMBER_COUNT
// reduced motion 模式下的速度倍率（低于 1.0 = 减慢）
const reducedMotionSpeedFactor = reducedMotion ? 0.3 : 1.0

if (reducedMotion) {
}

onMounted(async () => {
  await nextTick()

  if (!emberCanvas.value) return

  const canvasCtx = emberCanvas.value.getContext('2d')
  if (!canvasCtx) {
    return
  }
  ctx = canvasCtx

  resizeCanvas()
  for (let i = 0; i < actualEmberCount; i++) {
    const e = new Ember()
    e.reset(true)
    embers.push(e)
  }

  // 始终启动动画；reduced motion 下通过 reducedMotionSpeedFactor 减速
  lastFrameTime = 0
  animationId = raf(animateEmbers)

  window.addEventListener('resize', resizeCanvas)
  document.addEventListener('mousemove', handleMouseMove)
})

onUnmounted(() => {
  caf(animationId)
  window.removeEventListener('resize', resizeCanvas)
  document.removeEventListener('mousemove', handleMouseMove)
  embers = []
})
</script>

<style lang="scss" scoped>
.login-page {
  --lp-bg: #06090f;
  --lp-card: rgba(10, 16, 26, 0.72);
  --lp-card-border: rgba(0, 180, 216, 0.12);
  --lp-accent: #00b4d8;
  --lp-accent-soft: #90e0ef;
  --lp-accent-glow: rgba(0, 180, 216, 0.3);
  --lp-accent2: #0077b6;
  --lp-fg: #e2f1f7;
  --lp-fg-dim: #a3c2cf;
  --lp-muted: #4e6e7d;
  --lp-input-bg: rgba(7, 12, 20, 0.85);
  --lp-input-border: rgba(0, 180, 216, 0.14);
  --lp-danger: #ff4466;

  position: fixed;
  inset: 0;
  display: flex;
  align-items: center;
  justify-content: center;
  background: var(--lp-bg);
  color: var(--lp-fg);
  font-family: 'Noto Sans SC', sans-serif;
  overflow: hidden;
}

/* ===== 画布层 ===== */
.ember-canvas {
  position: fixed;
  inset: 0;
  width: 100%;
  height: 100%;
  z-index: 0;
  /* 强制 GPU 合成层，提升老旧浏览器渲染性能 */
  transform: translateZ(0);
  will-change: transform;
}

/* ===== 底部辉光 ===== */
.ground-glow {
  position: fixed;
  bottom: -20%;
  left: -10%;
  width: 120%;
  height: 50%;
  background: radial-gradient(
    ellipse at 50% 100%,
    rgba(0, 180, 216, 0.07) 0%,
    rgba(0, 87, 146, 0.03) 40%,
    transparent 70%
  );
  z-index: 0;
  pointer-events: none;
  animation: groundPulse 6s ease-in-out infinite;
  transform: translateZ(0);
  will-change: opacity;
}

@keyframes groundPulse {
  0%,
  100% {
    opacity: 0.8;
  }
  50% {
    opacity: 1.2;
  }
}

/* ===== 暗角 ===== */
.vignette {
  position: fixed;
  inset: 0;
  background: radial-gradient(ellipse at center, transparent 50%, rgba(3, 5, 8, 0.6) 100%);
  z-index: 0;
  pointer-events: none;
}

/* ===== 横向装饰线 ===== */
.deco-line {
  position: fixed;
  z-index: 1;
  pointer-events: none;
}
.deco-line-h1 {
  top: 15%;
  left: 0;
  right: 0;
  height: 1px;
  background: linear-gradient(
    90deg,
    transparent,
    rgba(0, 180, 216, 0.08) 30%,
    rgba(0, 180, 216, 0.08) 70%,
    transparent
  );
}
.deco-line-h2 {
  bottom: 15%;
  left: 0;
  right: 0;
  height: 1px;
  background: linear-gradient(
    90deg,
    transparent,
    rgba(0, 87, 146, 0.06) 30%,
    rgba(0, 87, 146, 0.06) 70%,
    transparent
  );
}

/* ===== 角落装饰文字 ===== */
.coord-deco {
  position: fixed;
  font-family: 'Rajdhani', sans-serif;
  font-size: 9px;
  letter-spacing: 1px;
  color: rgba(78, 110, 125, 0.3);
  z-index: 5;
  pointer-events: none;
}
.coord-deco.tl {
  top: 20px;
  left: 24px;
}
.coord-deco.tr {
  top: 20px;
  right: 24px;
  text-align: right;
}

.particle-counter {
  position: fixed;
  bottom: 20px;
  left: 24px;
  font-family: 'Rajdhani', sans-serif;
  font-size: 10px;
  letter-spacing: 2px;
  color: rgba(78, 110, 125, 0.4);
  z-index: 5;
  pointer-events: none;
}

/* ===== Toast ===== */
.toast-container {
  position: fixed;
  top: 28px;
  right: 28px;
  z-index: 9999;
  display: flex;
  flex-direction: column;
  gap: 10px;
}

/* ===== 主容器 ===== */
.auth-container {
  position: relative;
  z-index: 10;
  width: 100%;
  max-width: 420px;
  padding: 0 20px;
}

/* ===== 卡片边框动画容器 ===== */
.auth-card-border {
  position: relative;
  border-radius: 12px;
  padding: 2px;
  overflow: hidden;
  transform: translateZ(0);
}

.auth-card-border::before {
  content: '';
  position: absolute;
  inset: -50%;
  width: 200%;
  height: 200%;
  /* 优先使用 conic-gradient，不支持时回退到 linear-gradient */
  background: conic-gradient(
    from 0deg,
    transparent 60%,
    rgba(0, 180, 216, 0.5),
    rgba(0, 180, 216, 0.8),
    rgba(0, 180, 216, 0.5),
    transparent 70%
  );
  animation: borderRotate 4s linear infinite;
}

/* 对不支持 conic-gradient 的浏览器提供回退方案 */
@supports not (background: conic-gradient(from 0deg, red, blue)) {
  .auth-card-border::before {
    background: linear-gradient(
      135deg,
      transparent 35%,
      rgba(0, 180, 216, 0.7) 50%,
      transparent 65%
    );
    animation: borderRotateFallback 3s linear infinite;
  }
}

@keyframes borderRotate {
  to {
    transform: rotate(360deg);
  }
}

@keyframes borderRotateFallback {
  to {
    transform: rotate(360deg);
  }
}

/* ===== 卡片 ===== */
.auth-card {
  position: relative;
  background: var(--lp-card);
  border: 1px solid var(--lp-card-border);
  border-radius: 10px;
  padding: 44px 36px 36px;
  backdrop-filter: blur(30px) saturate(1.3);
  -webkit-backdrop-filter: blur(30px) saturate(1.3);
  box-shadow:
    0 0 80px rgba(0, 180, 216, 0.04),
    0 30px 60px rgba(0, 0, 0, 0.5),
    inset 0 1px 0 rgba(0, 87, 146, 0.05);
  overflow: hidden;
  transition: box-shadow 0.5s ease;
}

.auth-card:hover {
  box-shadow:
    0 0 100px rgba(0, 180, 216, 0.06),
    0 30px 60px rgba(0, 0, 0, 0.5),
    inset 0 1px 0 rgba(0, 87, 146, 0.08);
}

/* 顶部发光线 */
.auth-card::before {
  content: '';
  position: absolute;
  top: 0;
  left: 0;
  right: 0;
  height: 2px;
  background: linear-gradient(90deg, transparent 5%, var(--lp-accent) 50%, transparent 95%);
  opacity: 0.7;
  animation: topLinePulse 3s ease-in-out infinite;
}

@keyframes topLinePulse {
  0%,
  100% {
    opacity: 0.5;
  }
  50% {
    opacity: 0.9;
  }
}

/* 底部微光 */
.auth-card::after {
  content: '';
  position: absolute;
  bottom: 0;
  left: 20%;
  right: 20%;
  height: 1px;
  background: linear-gradient(90deg, transparent, rgba(0, 87, 146, 0.2), transparent);
}

/* 侧边装饰条 */
.side-accent {
  position: absolute;
  top: 20%;
  bottom: 20%;
  width: 2px;
  background: linear-gradient(180deg, transparent, rgba(0, 180, 216, 0.15), transparent);
}
.side-accent.left {
  left: 0;
}
.side-accent.right {
  right: 0;
}

/* ===== Logo 区域 ===== */
.logo-section {
  text-align: center;
  margin-bottom: 36px;
}

.logo-mark {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 64px;
  height: 64px;
  margin-bottom: 16px;
  position: relative;
}

.logo-mark-img {
  width: 64px;
  height: 64px;
  border-radius: 50%;
  object-fit: contain;
  filter: drop-shadow(0 0 12px rgba(0, 180, 216, 0.3));
}

.logo-mark::after {
  content: '';
  position: absolute;
  inset: -6px;
  border: 1px solid rgba(0, 180, 216, 0.1);
  border-radius: 50%;
  animation: logoRing 4s ease-in-out infinite;
}

@keyframes logoRing {
  0%,
  100% {
    transform: scale(1);
    opacity: 0.3;
  }
  50% {
    transform: scale(1.15);
    opacity: 0;
  }
}

.logo-name {
  font-family: 'Rajdhani', sans-serif;
  font-size: 28px;
  font-weight: 700;
  letter-spacing: 8px;
  color: var(--lp-fg);
  margin-bottom: 4px;
}

.logo-name span {
  color: var(--lp-accent);
}

.logo-sub {
  font-family: 'Rajdhani', sans-serif;
  font-size: 15px;
  letter-spacing: 5px;
  color: var(--lp-muted);
  text-transform: uppercase;
}

/* ===== 表单区域 ===== */
.form-area {
  position: relative;
  overflow: hidden;
}

.form-panel {
  display: block;
}

/* ===== 输入组 ===== */
.input-group {
  margin-bottom: 22px;
  position: relative;
}

.input-group label {
  display: block;
  font-family: 'Rajdhani', sans-serif;
  font-size: 11px;
  font-weight: 600;
  letter-spacing: 3px;
  text-transform: uppercase;
  color: var(--lp-muted);
  margin-bottom: 8px;
}

.input-wrapper {
  position: relative;
}

/* 底部展开线条 */
.input-wrapper::after {
  content: '';
  position: absolute;
  bottom: 0;
  left: 50%;
  width: 0;
  height: 2px;
  background: linear-gradient(90deg, var(--lp-accent2), var(--lp-accent));
  transition: all 0.4s cubic-bezier(0.4, 0, 0.2, 1);
  border-radius: 1px;
  z-index: 2;
}

.input-wrapper:focus-within::after {
  left: 0;
  width: 100%;
}

.input-wrapper .field-icon {
  position: absolute;
  left: 14px;
  top: 50%;
  transform: translateY(-50%);
  color: var(--lp-muted);
  font-size: 16px;
  transition: color 0.3s;
  z-index: 2;
}

.input-wrapper:focus-within .field-icon {
  color: var(--lp-accent);
}

/* 错误图标 */
.error-icon {
  font-size: 14px;
  flex-shrink: 0;
}

/* 复选框勾选图标 */
.check-icon {
  font-size: 10px;
}

.input-wrapper input {
  width: 100%;
  padding: 13px 14px 13px 40px;
  background: var(--lp-input-bg);
  border: 1px solid var(--lp-input-border);
  border-bottom: 1px solid rgba(0, 180, 216, 0.2);
  border-radius: 8px;
  color: var(--lp-fg);
  font-size: 14px;
  font-family: 'Noto Sans SC', sans-serif;
  outline: none;
  transition: all 0.3s ease;
}

.input-wrapper input::placeholder {
  color: rgba(78, 110, 125, 0.5);
}

.input-wrapper input:focus {
  border-color: rgba(0, 180, 216, 0.35);
  background: rgba(7, 12, 20, 0.95);
  box-shadow: 0 0 0 3px rgba(0, 180, 216, 0.06);
}

/* 密码切换 */
.pwd-toggle {
  position: absolute;
  right: 12px;
  top: 50%;
  transform: translateY(-50%);
  background: none;
  border: none;
  color: var(--lp-muted);
  cursor: pointer;
  padding: 4px;
  transition: color 0.3s;
  z-index: 2;
  display: inline-flex;
  align-items: center;
  justify-content: center;
}
.pwd-toggle:hover {
  color: var(--lp-accent);
}

.pwd-toggle :deep(svg) {
  width: 16px;
  height: 16px;
}

/* 错误信息 */
.error-msg {
  font-size: 11px;
  color: var(--lp-danger);
  margin-top: 6px;
  display: none;
  align-items: center;
  gap: 5px;
}
.error-msg.show {
  display: flex;
}

/* ===== 选项栏 ===== */
.options-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 26px;
}

.check-label {
  display: flex;
  align-items: center;
  gap: 8px;
  cursor: pointer;
}

.check-label input {
  display: none;
}

.check-box {
  width: 16px;
  height: 16px;
  border: 1.5px solid var(--lp-input-border);
  border-radius: 3px;
  display: flex;
  align-items: center;
  justify-content: center;
  transition: all 0.25s;
  background: var(--lp-input-bg);
}

.check-box .check-icon {
  color: var(--lp-bg);
  opacity: 0;
  transform: scale(0);
  transition: all 0.25s;
}

.check-label input:checked + .check-box {
  background: var(--lp-accent);
  border-color: var(--lp-accent);
}
.check-label input:checked + .check-box .check-icon {
  opacity: 1;
  transform: scale(1);
}

.check-label span {
  font-size: 12px;
  color: var(--lp-muted);
}

.reg-link {
  font-size: 12px;
  color: var(--lp-accent-soft);
  text-decoration: none;
  transition:
    color 0.3s,
    text-shadow 0.3s;
  font-family: 'Rajdhani', sans-serif;
  letter-spacing: 1px;
  font-weight: 600;
  cursor: pointer;
}
.reg-link:hover {
  color: #fff;
  text-shadow: 0 0 8px var(--lp-accent-glow);
}

/* ===== 提交按钮 ===== */
.submit-btn {
  width: 100%;
  padding: 14px;
  border: none;
  border-radius: 8px;
  font-size: 13px;
  font-weight: 700;
  font-family: 'Rajdhani', sans-serif;
  letter-spacing: 4px;
  cursor: pointer;
  position: relative;
  overflow: hidden;
  transition: all 0.35s ease;
  background: linear-gradient(135deg, var(--lp-accent), #0077b6);
  color: #fff;
  box-shadow: 0 4px 24px rgba(0, 180, 216, 0.25);
  transform: translateZ(0);
}

.submit-btn:hover:not(:disabled) {
  box-shadow: 0 6px 32px rgba(0, 180, 216, 0.4);
  transform: translateY(-1px);
}

.submit-btn:active:not(:disabled) {
  transform: translateY(0);
  box-shadow: 0 2px 16px rgba(0, 180, 216, 0.2);
}

.submit-btn:disabled {
  cursor: not-allowed;
  opacity: 0.85;
}

/* 按钮扫光 */
.submit-btn::before {
  content: '';
  position: absolute;
  top: 0;
  left: -100%;
  width: 50%;
  height: 100%;
  background: linear-gradient(90deg, transparent, rgba(255, 255, 255, 0.12), transparent);
  animation: btnSweep 3.5s ease-in-out infinite 1s;
}

@keyframes btnSweep {
  0% {
    left: -100%;
  }
  45% {
    left: 150%;
  }
  100% {
    left: 150%;
  }
}

/* 按钮脉冲 */
.submit-btn::after {
  content: '';
  position: absolute;
  inset: 0;
  border-radius: inherit;
  box-shadow: inset 0 0 0 0 rgba(255, 255, 255, 0);
  animation: btnPulse 2.5s ease-in-out infinite;
}

@keyframes btnPulse {
  0%,
  100% {
    box-shadow: inset 0 0 0 0 rgba(255, 255, 255, 0);
  }
  50% {
    box-shadow: inset 0 0 20px rgba(255, 255, 255, 0.05);
  }
}

.submit-btn.loading {
  pointer-events: none;
  opacity: 0.85;
}

.btn-text {
  position: relative;
  z-index: 1;
}

.btn-spinner {
  display: none;
  position: relative;
  z-index: 1;
}

.submit-btn.loading .btn-text {
  display: none;
}
.submit-btn.loading .btn-spinner {
  display: inline-flex;
  align-items: center;
  gap: 8px;
}

.spin-dot {
  width: 5px;
  height: 5px;
  background: #fff;
  border-radius: 50%;
  animation: dotBounce 1.2s ease-in-out infinite;
}
.spin-dot:nth-child(2) {
  animation-delay: 0.15s;
}
.spin-dot:nth-child(3) {
  animation-delay: 0.3s;
}

@keyframes dotBounce {
  0%,
  80%,
  100% {
    transform: scale(0.5);
    opacity: 0.4;
  }
  40% {
    transform: scale(1);
    opacity: 1;
  }
}

/* ===== 底部状态栏 ===== */
.status-bar {
  margin-top: 24px;
  padding-top: 18px;
  border-top: 1px solid rgba(0, 180, 216, 0.06);
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
}

.status-dot {
  width: 5px;
  height: 5px;
  border-radius: 50%;
  background: var(--lp-accent);
  box-shadow: 0 0 8px rgba(0, 180, 216, 0.5);
  animation: sPulse 2s ease-in-out infinite;
  transform: translateZ(0);
}

@keyframes sPulse {
  0%,
  100% {
    opacity: 1;
  }
  50% {
    opacity: 0.35;
  }
}

.status-text {
  font-family: 'Rajdhani', sans-serif;
  font-size: 10px;
  letter-spacing: 3px;
  color: var(--lp-muted);
}

/* ===== 响应式 ===== */
@media (max-width: 480px) {
  .auth-card {
    padding: 32px 22px 28px;
  }
  .logo-name {
    font-size: 22px;
    letter-spacing: 5px;
  }
  .coord-deco,
  .particle-counter {
    display: none;
  }
}

/* 尊重用户"减少动画"偏好：暂停无限循环动画，但保留瞬态过渡 */
@media (prefers-reduced-motion: reduce) {
  .ground-glow,
  .auth-card-border::before,
  .auth-card::before,
  .logo-mark::after,
  .submit-btn::before,
  .submit-btn::after,
  .status-dot,
  .spin-dot {
    animation-play-state: paused !important;
  }
}
</style>
