<template>
  <div class="login-page">
    <LoginWaveBackground />

    <div class="login-shell">
      <aside class="brand-area">
        <div class="brand-inner">
          <div class="brand-top">
            <div class="brand-emblem" aria-hidden="true">
              <img :src="appLogoIcon" alt="" />
            </div>
            <span class="brand-org">南通市公安局</span>
          </div>

          <h1
            ref="titleRef"
            class="brand-title"
            aria-label="南通公安智能体"
            @mousemove="onTitleMouseMove"
            @mouseleave="onTitleMouseLeave"
          >
            <span
              v-for="(char, index) in titleChars"
              :key="`${char}-${index}`"
              class="title-char-hover"
              :style="{
                transform: charOffsets[index]
                  ? `translate3d(0, ${charOffsets[index].toFixed(2)}px, 0)`
                  : 'translate3d(0, 0, 0)',
              }"
            >
              <span class="title-char-mask" aria-hidden="true">
                <span
                  class="title-char"
                  :style="{ animationDelay: `${80 + index * 45}ms` }"
                >
                  {{ char }}
                </span>
              </span>
            </span>
          </h1>

          <div class="brand-desc-block">
            <p class="brand-desc">
              面向情报指挥、案件研判与知识协同的智能工作平台，<br />
              支撑高效检索、深度分析与闭环处置。
            </p>
          </div>

          <ul class="capability-grid" aria-label="平台核心能力">
            <li
              v-for="(item, index) in capabilities"
              :key="item.title"
              class="capability-item"
              :style="{ animationDelay: `${280 + index * 70}ms` }"
            >
              <div class="capability-head">
                <span class="capability-icon" aria-hidden="true">
                  <component :is="item.icon" />
                </span>
                <strong class="capability-title">{{ item.title }}</strong>
              </div>
              <p class="capability-desc">{{ item.desc }}</p>
            </li>
          </ul>
        </div>
      </aside>

      <main class="login-panel-wrapper">
        <section class="login-panel" aria-label="登录">
          <header class="login-panel-header">
            <h2>欢迎回来</h2>
          </header>

          <LoginForm :loading="loading" @submit="handleSubmit" />

          <p class="signup-link">
            还没有账号？
            <a href="#" @click.prevent="goRegister">立即注册</a>
          </p>

          <footer class="panel-footer">© 南通市公安局</footer>
        </section>
      </main>
    </div>
  </div>
</template>

<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'
import { ChatDotRound, Connection, Document, Search } from '@element-plus/icons-vue'
import LoginForm from '@/components/login/LoginForm.vue'
import LoginWaveBackground from '@/components/login/LoginWaveBackground.vue'
import type { LoginFormData } from '@/components/login/LoginForm.vue'
import { authApi, decodeJwtPayload } from '@/api/auth'
import { saveAuth } from '@/utils/auth'
import { isChunkLoadError } from '@/utils/chunkLoadRecovery'
import { getClientIp } from '@/utils/clientIp'
import appLogoIcon from '@/assets/icons/chat/icon-jh.png'

const router = useRouter()
const route = useRoute()
const loading = ref(false)
const titleRef = ref<HTMLHeadingElement | null>(null)

const titleChars = Array.from('南通公安智能体')
const charOffsets = reactive<number[]>(Array.from({ length: titleChars.length }, () => 0))

const capabilities = [
  {
    title: '智能问答',
    desc: '全天候警务语义交互与法规解读',
    icon: ChatDotRound,
  },
  {
    title: '知识检索',
    desc: '海量法规文书与案卷秒级召回',
    icon: Search,
  },
  {
    title: '报告生成',
    desc: '警情态势研判专报一键成文',
    icon: Document,
  },
  {
    title: '线索研判',
    desc: '多维要素关联与穿透分析',
    icon: Connection,
  },
]

const onTitleMouseMove = (event: MouseEvent) => {
  if (!titleRef.value) return
  if (typeof window.matchMedia === 'function' && window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
    return
  }
  const chars = titleRef.value.querySelectorAll<HTMLElement>('.title-char-hover')
  chars.forEach((el, idx) => {
    const rect = el.getBoundingClientRect()
    const cx = rect.left + rect.width / 2
    const cy = rect.top + rect.height / 2
    const dx = (cx - event.clientX) / 70
    const dy = (cy - event.clientY) / 90
    const influence = Math.exp(-(dx * dx + dy * dy) * 0.55)
    charOffsets[idx] = -10 * influence
  })
}

const onTitleMouseLeave = () => {
  for (let i = 0; i < charOffsets.length; i++) {
    charOffsets[i] = 0
  }
}

const handleSubmit = async (data: LoginFormData) => {
  loading.value = true

  try {
    const ip = await getClientIp()
    const loginResult = await authApi.login({
      idCard: data.idCard,
      password: data.password,
      loginip: ip,
    })
    const { token } = loginResult
    const tokenProfile = decodeJwtPayload(token)

    saveAuth(token, {
      ...tokenProfile,
      id: loginResult.id || tokenProfile.id,
      name: loginResult.name || tokenProfile.name,
      role: loginResult.role || tokenProfile.role,
      ip,
      company: loginResult.company,
      department: loginResult.department,
      idCard:
        loginResult.idCard ||
        tokenProfile.idCard ||
        data.idCard,
    })

    if (data.remember) {
      localStorage.setItem('login_id_card', data.idCard)
    } else {
      localStorage.removeItem('login_id_card')
    }

    const redirect = typeof route.query.redirect === 'string' ? route.query.redirect : '/'
    await router.replace(redirect)
  } catch (error) {
    if (isChunkLoadError(error)) return
    ElMessage.error(error instanceof Error ? error.message : '登录失败')
  } finally {
    loading.value = false
  }
}

const goRegister = () => {
  router.push('/register')
}
</script>

<style lang="scss" scoped>
.login-page {
  --login-primary: #2563eb;
  --login-text: #0f172a;
  --login-muted: #64748b;
  --login-brand: #0f172a;
  --login-brand-muted: #475569;
  --login-input-bg: rgba(255, 255, 255, 0.52);
  --login-input-focus-bg: rgba(255, 255, 255, 0.88);
  --login-input-border: rgba(255, 255, 255, 0.65);
  --login-input-hover-border: rgba(37, 99, 235, 0.45);
  --login-focus-ring: rgba(37, 99, 235, 0.14);
  --login-checkbox-bg: rgba(255, 255, 255, 0.85);
  --login-checkbox-border: rgba(148, 163, 184, 0.65);
  position: relative;
  isolation: isolate;
  display: flex;
  align-items: center;
  min-height: 100vh;
  min-height: 100dvh;
  padding: clamp(28px, 5vw, 72px);
  overflow-x: hidden;
  overflow-y: auto;
  background: #f4f7fc;
  color: var(--login-brand);
}

.login-shell {
  position: relative;
  z-index: 1;
  width: 100%;
  max-width: 1220px;
  margin: 0 auto;
  display: grid;
  grid-template-columns: minmax(0, 1.18fr) minmax(340px, 0.82fr);
  align-items: center;
  gap: clamp(36px, 5.5vw, 88px);
}

.brand-inner {
  max-width: 600px;
}

.brand-top {
  display: inline-flex;
  align-items: center;
  gap: 16px;
  margin-bottom: 22px;
  animation: login-arrive 540ms cubic-bezier(0.16, 1, 0.3, 1) both;
}

.brand-emblem {
  width: clamp(54px, 5vw, 66px);
  aspect-ratio: 1;
  flex-shrink: 0;
  filter: drop-shadow(0 8px 16px rgba(30, 64, 175, 0.16));

  img {
    display: block;
    width: 100%;
    height: 100%;
    object-fit: contain;
  }
}

.brand-org {
  color: #1e293b;
  font-size: clamp(19px, 1.8vw, 24px);
  font-weight: 700;
  letter-spacing: 0.1em;
}

.brand-title {
  margin: 0 0 22px;
  display: inline-flex;
  flex-wrap: nowrap;
  white-space: nowrap;
  font-size: clamp(40px, 4.4vw, 62px);
  font-weight: 850;
  line-height: 1.12;
  letter-spacing: -0.025em;
  color: var(--login-primary);
  user-select: none;
}

.title-char-hover {
  display: inline-block;
  transition: transform 240ms cubic-bezier(0.22, 1, 0.36, 1);
  will-change: transform;
}

.title-char-mask {
  display: inline-block;
  overflow: hidden;
  padding: 2px 0.012em 6px;
  margin-top: -2px;
}

.title-char {
  display: inline-block;
  color: var(--login-primary);
  animation: split-char-in 760ms cubic-bezier(0.16, 1, 0.3, 1) both;
}

.brand-desc-block {
  max-width: 520px;
  margin: 0 0 36px;
  animation: login-arrive 600ms 200ms cubic-bezier(0.16, 1, 0.3, 1) both;
}

.brand-desc {
  margin: 0;
  color: var(--login-brand-muted);
  font-size: 16.5px;
  line-height: 1.85;
  letter-spacing: 0.01em;
}

.capability-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px;
  margin: 0;
  padding: 0;
  list-style: none;
}

.capability-item {
  display: flex;
  flex-direction: column;
  gap: 8px;
  padding: 16px 18px;
  border: 1px solid rgba(255, 255, 255, 0.85);
  border-radius: 16px;
  background: rgba(255, 255, 255, 0.54);
  box-shadow:
    0 10px 26px -14px rgba(30, 64, 175, 0.12),
    inset 0 1px 0 rgba(255, 255, 255, 0.9);
  animation: login-arrive 520ms cubic-bezier(0.16, 1, 0.3, 1) both;
  transition:
    transform 0.24s cubic-bezier(0.16, 1, 0.3, 1),
    background 0.24s ease,
    border-color 0.24s ease,
    box-shadow 0.24s ease;

  &:hover {
    transform: translateY(-2px);
    background: rgba(255, 255, 255, 0.82);
    border-color: rgba(37, 99, 235, 0.24);
    box-shadow:
      0 14px 32px -12px rgba(37, 99, 235, 0.16),
      inset 0 1px 0 rgba(255, 255, 255, 0.96);

    .capability-icon {
      background: rgba(37, 99, 235, 0.14);
      color: #1d4ed8;
    }
  }
}

.capability-head {
  display: flex;
  align-items: center;
  gap: 10px;
}

.capability-icon {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 32px;
  height: 32px;
  flex-shrink: 0;
  border-radius: 9px;
  background: rgba(37, 99, 235, 0.08);
  color: #2563eb;
  transition:
    background 0.22s ease,
    color 0.22s ease;

  :deep(svg) {
    width: 16px;
    height: 16px;
  }
}

.capability-title {
  color: #0f172a;
  font-size: 15px;
  font-weight: 650;
}

.capability-desc {
  margin: 0;
  color: #64748b;
  font-size: 13px;
  line-height: 1.5;
}

.login-panel-wrapper {
  display: flex;
  justify-content: center;
  min-width: 0;
}

.login-panel {
  position: relative;
  width: min(100%, 432px);
  padding: clamp(28px, 3.3vw, 44px);
  overflow: hidden;
  border: 1px solid rgba(255, 255, 255, 0.62);
  border-radius: 26px;
  background: rgba(244, 248, 255, 0.78);
  color-scheme: light;
  color: var(--login-text);
  box-shadow:
    0 24px 56px -18px rgba(15, 23, 42, 0.14),
    inset 0 1px 0 rgba(255, 255, 255, 0.75);
  animation: login-arrive 520ms 120ms cubic-bezier(0.16, 1, 0.3, 1) both;
}

@supports ((backdrop-filter: blur(1px)) or (-webkit-backdrop-filter: blur(1px))) {
  .login-panel {
    background: rgba(255, 255, 255, 0.04);
    -webkit-backdrop-filter: blur(22px) saturate(135%);
    backdrop-filter: blur(22px) saturate(135%);
  }
}

.login-panel-header {
  display: block;
  text-align: left;
  margin-bottom: 26px;

  h2 {
    margin: 0;
    color: var(--login-text);
    font-size: 34px;
    font-weight: 800;
    letter-spacing: -0.02em;
    line-height: 1.2;
  }
}

.signup-link {
  margin: 24px 0 0;
  color: var(--login-muted);
  font-size: 14px;
  text-align: center;

  a {
    color: var(--login-primary);
    font-weight: 600;
    text-decoration: none;

    &:hover {
      text-decoration: underline;
    }
  }
}

.panel-footer {
  margin-top: 22px;
  color: #94a3b8;
  font-size: 12px;
  text-align: center;
}

@keyframes split-char-in {
  from {
    opacity: 0;
    transform: translateY(105%);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}

@keyframes login-arrive {
  from {
    opacity: 0;
    transform: translateY(12px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}

@media (max-width: 900px) {
  .login-page {
    align-items: flex-start;
    padding: 34px 24px;
  }

  .login-shell {
    grid-template-columns: minmax(0, 1fr);
    gap: 34px;
  }

  .brand-inner {
    margin: 0 auto;
    max-width: 520px;
  }

  .brand-top {
    margin-bottom: 18px;
  }

  .brand-desc-block {
    margin-bottom: 26px;
  }
}

@media (max-width: 540px) {
  .login-page {
    padding: 24px 18px;
  }

  .brand-top {
    gap: 12px;
  }

  .brand-emblem {
    width: 46px;
  }

  .brand-org {
    font-size: 17px;
  }

  .brand-title {
    font-size: clamp(28px, 7.6vw, 38px);
    margin-bottom: 16px;
  }

  .brand-desc {
    font-size: 15px;

    br {
      display: none;
    }
  }

  .capability-grid {
    grid-template-columns: minmax(0, 1fr);
    gap: 12px;
  }

  .login-panel {
    padding: 26px 22px;
  }
}

@media (prefers-reduced-motion: reduce) {
  .brand-top,
  .title-char,
  .brand-desc-block,
  .capability-item,
  .login-panel {
    animation: ui-fade-in 220ms ease-out both;
    animation-delay: 0ms !important;
  }

  .title-char-hover,
  .capability-item,
  .capability-icon {
    transition: none;
  }
}
</style>
