<template>
  <div
    class="split-text-wrapper warp-text-wrapper"
    role="button"
    tabindex="0"
    title="移动鼠标体验字符弹力漂浮 · 点击重新激发动画"
    :aria-label="text"
    @click="replay"
    @keydown.enter.prevent="replay"
    @keydown.space.prevent="replay"
  >
    <h1
      ref="headlineRef"
      class="split-text-headline is-arriving"
      :style="headlineStyle"
      role="heading"
      aria-level="1"
      :aria-label="text"
    >
      <span>{{ text }}</span>
    </h1>
  </div>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { useTheme } from '@/composables/useTheme'

const props = withDefaults(
  defineProps<{
    text?: string
    fontSize?: string
    fontWeight?: string
    letterSpacing?: string
  }>(),
  {
    text: '南通公安智能体',
    fontSize: 'clamp(2.3rem, 4.6vw, 3.8rem)',
    fontWeight: '800',
    letterSpacing: '-0.03em',
  }
)

const { resolvedThemeMode } = useTheme()

const headlineRef = ref<HTMLHeadingElement | null>(null)

const headlineStyle = computed(() => ({
  fontSize: props.fontSize,
  fontWeight: props.fontWeight,
  letterSpacing: props.letterSpacing,
}))

const getInkColor = () => (resolvedThemeMode.value === 'dark' ? '#FFFFFF' : '#0F172A')

interface SpringState {
  y: number
  v: number
}

interface CharCenter {
  x: number
  y: number
}

// 源自 Web_AI_智能问答平台_全新旗舰设计.html 的 SplitTextEngine（字符逐字显影与鼠标弹簧漂浮物理）
class SplitTextEngine {
  private container: HTMLElement
  private text: string
  private delay = 45
  private duration = 950
  private stiffness = 180
  private damping = 19
  private color: string

  private revealed = false
  private busy = false
  private springs: SpringState[] = []
  private centers: CharCenter[] | null = null
  private pointer = { x: 0, y: 0, inside: false }
  private raf = 0
  private last = 0
  private movers: HTMLSpanElement[] = []
  private pieces: HTMLSpanElement[] = []
  private masks: HTMLSpanElement[] = []
  private timers = new Set<number>()
  private disposed = false
  private readonly hoverEnter = 'PointerEvent' in window ? 'pointerenter' : 'mouseenter'
  private readonly hoverMove = 'PointerEvent' in window ? 'pointermove' : 'mousemove'
  private readonly hoverLeave = 'PointerEvent' in window ? 'pointerleave' : 'mouseleave'

  constructor(options: { container: HTMLElement; text: string; color: string }) {
    this.container = options.container
    this.text = options.text
    this.color = options.color
  }

  init() {
    this.renderDOM()
    this.bindEvents()
    this.reveal()
  }

  setText(nextText: string) {
    if (nextText === this.text) return
    this.text = nextText
    this.clearTimers()
    this.renderDOM()
    this.reveal()
  }

  setColor(newColor: string) {
    this.color = newColor
    this.applyColor()
  }

  replay() {
    if (this.busy) return
    this.clearTimers()
    this.container.classList.remove('is-arriving')
    this.conceal(() => {
      this.scheduleTimer(() => {
        this.reveal()
      }, 50)
    })
  }

  destroy() {
    this.disposed = true
    this.clearTimers()
    if (this.raf) {
      cancelAnimationFrame(this.raf)
      this.raf = 0
    }
    this.container.removeEventListener(this.hoverEnter, this.onEnter)
    this.container.removeEventListener(this.hoverMove, this.onMove)
    this.container.removeEventListener(this.hoverLeave, this.onLeave)
    window.removeEventListener('resize', this.onResize)
  }

  private scheduleTimer(fn: () => void, ms: number) {
    const id = window.setTimeout(() => {
      this.timers.delete(id)
      if (!this.disposed) fn()
    }, ms)
    this.timers.add(id)
  }

  private clearTimers() {
    this.timers.forEach((id) => window.clearTimeout(id))
    this.timers.clear()
  }

  private renderDOM() {
    this.container.innerHTML = ''
    const words = this.text.split(' ')
    let charIndex = 0
    this.movers = []
    this.pieces = []
    this.masks = []
    this.springs = []
    this.centers = null

    const fragment = document.createDocumentFragment()

    words.forEach((word, wIdx) => {
      if (wIdx > 0) {
        const space = document.createElement('span')
        space.className = 'split-space'
        space.innerHTML = '&nbsp;'
        fragment.appendChild(space)
      }

      if (word === '·') {
        const sepWord = document.createElement('span')
        sepWord.className = 'split-word split-separator-word'

        const mask = document.createElement('span')
        mask.className = 'split-char-mask'

        const charEl = document.createElement('span')
        charEl.className = 'split-char is-hidden'
        charEl.textContent = '·'
        charEl.dataset.index = String(charIndex)

        mask.appendChild(charEl)
        sepWord.appendChild(mask)
        fragment.appendChild(sepWord)

        this.masks.push(mask)
        this.pieces.push(charEl)
        this.movers.push(charEl)
        this.springs.push({ y: 0, v: 0 })
        charIndex++
        return
      }

      const wordEl = document.createElement('span')
      wordEl.className = 'split-word'

      Array.from(word).forEach((ch) => {
        const mask = document.createElement('span')
        mask.className = 'split-char-mask'

        const charEl = document.createElement('span')
        charEl.className = 'split-char is-hidden'
        charEl.textContent = ch
        charEl.dataset.index = String(charIndex)

        mask.appendChild(charEl)
        wordEl.appendChild(mask)

        this.masks.push(mask)
        this.pieces.push(charEl)
        this.movers.push(charEl)
        this.springs.push({ y: 0, v: 0 })
        charIndex++
      })

      fragment.appendChild(wordEl)
    })

    this.container.appendChild(fragment)
    this.applyColor()
  }

  private applyColor() {
    this.container.style.color = this.color
  }

  private measure() {
    const box = this.container.getBoundingClientRect()
    this.centers = this.movers.map((node, i) => {
      const rect = node.getBoundingClientRect()
      return {
        x: rect.left + rect.width / 2 - box.left,
        y: rect.top + rect.height / 2 - box.top - (this.springs[i]?.y || 0),
      }
    })
  }

  private wake() {
    if (this.raf || this.disposed) return
    this.last = performance.now()
    this.raf = requestAnimationFrame(this.tick)
  }

  private tick = (now: number) => {
    this.raf = 0
    if (this.disposed) return

    const dt = Math.min(0.032, Math.max(0.001, (now - this.last) / 1000))
    this.last = now

    if (!this.centers) this.measure()

    const em = parseFloat(getComputedStyle(this.container).fontSize) || 48
    const lift = em * 0.22
    const radius = em * 1.25
    let moving = false

    this.movers.forEach((node, i) => {
      const spring = this.springs[i] || (this.springs[i] = { y: 0, v: 0 })
      let target = 0
      if (this.pointer.inside && this.revealed && this.centers && this.centers[i]) {
        const spot = this.centers[i]
        const dx = (spot.x - this.pointer.x) / radius
        const dy = (spot.y - this.pointer.y) / (radius * 1.4)
        target = -lift * Math.exp(-(dx * dx + dy * dy) * 0.5)
      }

      spring.v += (this.stiffness * (target - spring.y) - this.damping * spring.v) * dt
      spring.y += spring.v * dt

      if (Math.abs(target - spring.y) < 0.02 && Math.abs(spring.v) < 0.05) {
        spring.y = target
        spring.v = 0
      } else {
        moving = true
      }

      if (this.revealed && !this.busy) {
        node.style.transform =
          Math.abs(spring.y) > 0.01
            ? `translate3d(0, ${spring.y.toFixed(2)}px, 0)`
            : 'translate3d(0, 0, 0)'
      }
    })

    if (moving) {
      this.raf = requestAnimationFrame(this.tick)
    }
  }

  private locate(e: MouseEvent) {
    const box = this.container.getBoundingClientRect()
    this.pointer.x = e.clientX - box.left
    this.pointer.y = e.clientY - box.top
  }

  private onEnter = (e: MouseEvent) => {
    if (window.matchMedia?.('(prefers-reduced-motion: reduce)').matches) return
    this.locate(e)
    this.pointer.inside = true
    if (!this.revealed || this.busy) return
    this.measure()
    this.wake()
  }

  private onMove = (e: MouseEvent) => {
    if (window.matchMedia?.('(prefers-reduced-motion: reduce)').matches) return
    this.locate(e)
    this.pointer.inside = true
    if (!this.revealed || this.busy) return
    if (!this.centers) this.measure()
    this.wake()
  }

  private onLeave = () => {
    this.pointer.inside = false
    this.wake()
  }

  private onResize = () => {
    this.centers = null
  }

  private bindEvents() {
    this.container.addEventListener(this.hoverEnter, this.onEnter)
    this.container.addEventListener(this.hoverMove, this.onMove)
    this.container.addEventListener(this.hoverLeave, this.onLeave)
    window.addEventListener('resize', this.onResize)
  }

  private reveal() {
    this.busy = true
    this.revealed = false

    this.springs.forEach((s) => {
      s.y = 0
      s.v = 0
    })
    this.masks.forEach((m) => {
      m.style.overflow = 'hidden'
    })

    const total = this.pieces.length
    if (total === 0) {
      this.busy = false
      this.revealed = true
      return
    }

    let completed = 0

    this.pieces.forEach((piece, index) => {
      const charDelay = index * this.delay
      piece.style.transition = 'none'
      piece.classList.add('is-hidden')
      piece.style.removeProperty('transform')
      piece.style.removeProperty('opacity')
      piece.style.removeProperty('filter')

      piece.style.setProperty('--headline-delay', `${charDelay}ms`)
      piece.style.setProperty('--headline-duration', `${this.duration}ms`)
      piece.classList.add('is-revealing')
      piece.addEventListener('animationend', () => {
        completed++
        if (completed === total && !this.disposed && this.pieces.includes(piece)) {
          this.finishReveal()
        }
      }, { once: true })
    })

    const maxTime = total * this.delay + this.duration + 100
    this.scheduleTimer(() => {
      if (!this.revealed) {
        this.finishReveal()
      }
    }, maxTime)
  }

  private finishReveal() {
    this.busy = false
    this.revealed = true
    this.masks.forEach((m) => {
      m.style.overflow = 'visible'
    })
    this.pieces.forEach((p) => {
      p.classList.remove('is-hidden', 'is-revealing')
      p.style.transform = 'translate3d(0, 0, 0)'
      p.style.opacity = '1'
      p.style.filter = 'blur(0px)'
      p.style.transition = 'none'
    })
    this.measure()
  }

  private conceal(callback: () => void) {
    this.busy = true
    this.revealed = false
    this.centers = null

    this.masks.forEach((m) => {
      m.style.overflow = 'hidden'
    })

    const total = this.pieces.length
    if (total === 0) {
      callback()
      return
    }

    let completed = 0
    let done = false
    const exitDuration = 320
    const exitDelay = 25

    const finish = () => {
      if (done || this.disposed) return
      done = true
      callback()
    }

    this.pieces.forEach((piece, index) => {
      const delay = index * exitDelay
      piece.style.transition =
        `transform ${exitDuration}ms cubic-bezier(0.4, 0, 1, 1) ${delay}ms, ` +
        `opacity ${exitDuration}ms cubic-bezier(0.4, 0, 1, 1) ${delay}ms, ` +
        `filter ${exitDuration}ms cubic-bezier(0.4, 0, 1, 1) ${delay}ms`

      piece.style.transform = 'translate3d(0, 100%, 0)'
      piece.style.opacity = '0'
      piece.style.filter = 'blur(6px)'

      const onConcealEnd = (e: TransitionEvent) => {
        if (e.propertyName === 'transform') {
          piece.removeEventListener('transitionend', onConcealEnd)
          completed++
          if (completed >= total) {
            finish()
          }
        }
      }
      piece.addEventListener('transitionend', onConcealEnd)
    })

    this.scheduleTimer(finish, total * exitDelay + exitDuration + 50)
  }
}

let engine: SplitTextEngine | null = null

const replay = () => {
  engine?.replay()
}

watch(resolvedThemeMode, () => {
  engine?.setColor(getInkColor())
})

watch(
  () => props.text,
  (nextText) => {
    engine?.setText(nextText)
  }
)

onMounted(() => {
  if (!headlineRef.value) return
  engine = new SplitTextEngine({
    container: headlineRef.value,
    text: props.text,
    color: getInkColor(),
  })
  engine.init()
})

onBeforeUnmount(() => {
  engine?.destroy()
  engine = null
})
</script>

<style scoped>
.split-text-wrapper {
  position: relative;
  cursor: pointer;
  user-select: none;
  width: 100%;
  max-width: 960px;
  margin: 6px auto 4px;
  display: flex;
  align-items: center;
  justify-content: center;
  text-align: center;
  transition: transform 0.25s cubic-bezier(0, 0, 0.2, 1);
  outline: none;
}

.split-text-wrapper:focus-visible {
  outline: 2px solid var(--fg-accent, #2563eb);
  outline-offset: 4px;
}

.split-text-wrapper:hover {
  transform: translateY(-1px);
}

.split-text-headline {
  margin: 0;
  padding: 0;
  display: inline-flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: center;
  gap: 0.1em;
  font-size: 2.3rem;
  font-size: clamp(2.3rem, 4.6vw, 3.8rem);
  font-weight: 800;
  letter-spacing: -0.03em;
  line-height: 1.25;
  color: #0f172a;
  text-shadow: 0 2px 14px rgba(99, 102, 241, 0.12);
  transition:
    color 0.3s ease,
    text-shadow 0.3s ease;
  overflow: visible;
}

.split-text-headline.is-arriving {
  animation: headline-arrive 560ms cubic-bezier(0.22, 0.8, 0.32, 1) both;
}

@keyframes headline-arrive {
  from { opacity: 0; transform: translateY(12px); }
  to { opacity: 1; transform: translateY(0); }
}

:global(html[data-theme='dark'] .split-text-headline) {
  color: #ffffff;
  text-shadow:
    0 4px 28px rgba(255, 255, 255, 0.16),
    0 1px 3px rgba(0, 0, 0, 0.5);
}

.split-text-headline :deep(.split-word) {
  display: inline-flex;
  align-items: center;
  white-space: nowrap;
}

.split-text-headline :deep(.split-separator-word) {
  opacity: 0.5;
  font-weight: 500;
  transform: scale(0.9);
  transition: opacity 0.3s ease;
  margin: 0 0.15em;
}

.split-text-headline :deep(.split-char-mask) {
  display: inline-block;
  overflow: hidden;
  vertical-align: baseline;
  line-height: inherit;
  padding: 0 0.015em;
  transition: overflow 0.2s ease;
}

.split-text-headline :deep(.split-char) {
  display: inline-block;
  will-change: transform, opacity;
  transform-origin: 50% 100%;
  transform: translate3d(0, 0, 0);
  opacity: 1;
  filter: blur(0px);
}

.split-text-headline :deep(.split-char.is-hidden) {
  transform: translateY(110%);
  opacity: 0;
  pointer-events: none;
}

.split-text-headline :deep(.split-space) {
  display: inline-block;
  width: 0.3em;
}

.split-text-headline :deep(.split-char.is-revealing) {
  animation: headline-reveal 950ms cubic-bezier(0.16, 1, 0.3, 1) both;
  animation-duration: var(--headline-duration, 950ms);
  animation-delay: var(--headline-delay, 0ms);
}

@keyframes headline-reveal {
  from { transform: translateY(110%); opacity: 0; }
  to { transform: translateY(0); opacity: 1; }
}

@media (prefers-reduced-motion: reduce) {
  .split-text-wrapper:hover {
    transform: none;
  }
}
</style>
