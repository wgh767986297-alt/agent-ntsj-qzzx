export const GENIE_OPEN_DURATION = 470
export const GENIE_CLOSE_DURATION = 175

export type GenieDirection = 'top' | 'bottom' | 'left' | 'right'

export function clamp(v: number, min: number, max: number): number {
  return v < min ? min : v > max ? max : v
}

export function lerp(a: number, b: number, t: number): number {
  return a + (b - a) * t
}

export function smoothstep(edge0: number, edge1: number, x: number): number {
  const t = clamp((x - edge0) / (edge1 - edge0), 0, 1)
  return t * t * (3 - 2 * t)
}

export function easeOutCubic(t: number): number {
  const u = clamp(t, 0, 1)
  return 1 - Math.pow(1 - u, 3)
}

export function easeOutQuart(t: number): number {
  const u = clamp(t, 0, 1)
  return 1 - Math.pow(1 - u, 4)
}

export function cubicBezier(x1: number, y1: number, x2: number, y2: number, t: number): number {
  const u = clamp(t, 0, 1)
  const cx = 3 * x1
  const bx = 3 * (x2 - x1) - cx
  const ax = 1 - cx - bx
  const cy = 3 * y1
  const by = 3 * (y2 - y1) - cy
  const ay = 1 - cy - by

  let x = u
  for (let i = 0; i < 6; i++) {
    const fx = ((ax * x + bx) * x + cx) * x - u
    const dfx = (3 * ax * x + 2 * bx) * x + cx
    if (Math.abs(dfx) < 1e-6) break
    x -= fx / dfx
  }
  x = clamp(x, 0, 1)
  return ((ay * x + by) * x + cy) * x
}

export function openProgressFromU(u: number): number {
  return cubicBezier(0.28, 0.04, 0.14, 1.0, u)
}

export function closeProgressFromU(u: number): number {
  return 1 - cubicBezier(0.42, 0.0, 0.22, 1.0, u)
}

export function invertCurve(
  fn: (u: number) => number,
  targetP: number,
  decreasing: boolean,
): number {
  let lo = 0
  let hi = 1
  for (let i = 0; i < 14; i++) {
    const mid = (lo + hi) * 0.5
    const val = fn(mid)
    if (decreasing ? val > targetP : val < targetP) {
      lo = mid
    } else {
      hi = mid
    }
  }
  return (lo + hi) * 0.5
}

export function prefersReducedMotion(): boolean {
  return (
    typeof window !== 'undefined' &&
    Boolean(window.matchMedia?.('(prefers-reduced-motion: reduce)').matches)
  )
}

/**
 * 为任意菜单容器注入 LeiBox 风格滑动悬浮胶囊（.genie-hover-pill）
 */
export function attachGenieHoverPill(
  container: HTMLElement | null | undefined,
  itemSelector: string,
): () => void {
  if (typeof document === 'undefined' || !container) return () => undefined

  if (getComputedStyle(container).position === 'static') {
    container.style.position = 'relative'
  }

  let pill = container.querySelector<HTMLDivElement>(':scope > .genie-hover-pill')
  if (!pill) {
    pill = document.createElement('div')
    pill.className = 'genie-hover-pill'
    pill.setAttribute('aria-hidden', 'true')
    container.prepend(pill)
  }

  const movePillTo = (item: HTMLElement | null) => {
    if (!pill || !item || !container.contains(item)) {
      pill?.classList.remove('is-visible')
      return
    }
    const containerRect = container.getBoundingClientRect()
    const itemRect = item.getBoundingClientRect()
    const offsetTop = itemRect.top - containerRect.top + container.scrollTop
    const offsetLeft = itemRect.left - containerRect.left
    pill.style.width = `${itemRect.width}px`
    pill.style.height = `${itemRect.height}px`
    pill.style.transform = `translate3d(${offsetLeft.toFixed(1)}px, ${offsetTop.toFixed(1)}px, 0)`
    pill.classList.toggle('is-danger', item.classList.contains('is-danger') || item.classList.contains('danger'))
    pill.classList.add('is-visible')
  }

  const hidePill = () => {
    pill?.classList.remove('is-visible')
  }

  const onPointerOver = (event: MouseEvent) => {
    const target = event.target as HTMLElement | null
    const item = target?.closest<HTMLElement>(itemSelector) ?? null
    if (item && container.contains(item)) {
      movePillTo(item)
    }
  }

  const onFocusIn = (event: FocusEvent) => {
    const target = event.target as HTMLElement | null
    const item = target?.closest<HTMLElement>(itemSelector) ?? null
    if (item && container.contains(item)) {
      movePillTo(item)
    }
  }

  const hoverOver = 'PointerEvent' in window ? 'pointerover' : 'mouseover'
  const hoverLeave = 'PointerEvent' in window ? 'pointerleave' : 'mouseleave'
  container.addEventListener(hoverOver, onPointerOver)
  container.addEventListener(hoverLeave, hidePill)
  container.addEventListener('focusin', onFocusIn)
  container.addEventListener('focusout', hidePill)

  return () => {
    container.removeEventListener(hoverOver, onPointerOver)
    container.removeEventListener(hoverLeave, hidePill)
    container.removeEventListener('focusin', onFocusIn)
    container.removeEventListener('focusout', hidePill)
    pill?.remove()
  }
}

export interface GenieCardHandle {
  open: (direction?: GenieDirection) => void
  close: (direction?: GenieDirection, onDone?: () => void) => void
  destroy: () => void
}

/**
 * GenieMenu 3D 空间展开/收缩控制器（用于独立浮层菜单，无按钮遮挡覆盖层）
 */
export function createGenieCardController(options: {
  card: HTMLElement
  content: HTMLElement
}): GenieCardHandle {
  const { card, content } = options
  let progress = 0
  let animU = 0
  let directionSign = -1
  let isOpen = false
  let rafId = 0
  let lastTime = 0
  let closeCallback: (() => void) | null = null
  let currentDir: GenieDirection = 'bottom'

  const render = (p: number) => {
    const cp = clamp(p, 0, 1)
    card.dataset.progress = cp.toFixed(4)

    const cardOpacity = smoothstep(0.0, 0.22, cp)
    const sx = lerp(0.46, 1.0, easeOutQuart(cp))
    const sy = lerp(0.38, 1.0, easeOutCubic(cp))

    const tiltDecay = 1 - Math.pow(smoothstep(0.04, 0.96, cp), 0.92)
    const rotSign = currentDir === 'top' ? -1 : 1
    const rotX = 36 * tiltDecay * rotSign

    const zArc =
      lerp(-70, 0, easeOutCubic(cp)) +
      14 * Math.sin(cp * Math.PI) * smoothstep(0.15, 0.72, cp)

    const baseOffset = currentDir === 'top' ? 28 : -28
    const baseY = lerp(baseOffset, 0, easeOutQuart(cp))
    const cushion =
      3.5 * Math.sin(clamp((cp - 0.22) / 0.78, 0, 1) * Math.PI) * (1 - cp * 0.35) * rotSign
    const ty = baseY + cushion
    const tx = lerp(3, 0, easeOutCubic(cp))

    const floatBoost = Math.sin(cp * Math.PI)
    const shadowY = lerp(8, 18, cp) + floatBoost * 8
    const shadowBlur = lerp(18, 42, cp) + floatBoost * 14
    const shadowAlpha = (lerp(0.06, 0.14, cp) + floatBoost * 0.04).toFixed(3)
    const dynRadius = lerp(28, 20, smoothstep(0.0, 0.65, cp))

    card.style.opacity = cardOpacity.toFixed(3)
    card.style.borderRadius = `${dynRadius.toFixed(1)}px`
    card.style.transformOrigin = currentDir === 'top' ? '85% 100%' : '85% 0%'
    card.style.transform =
      `perspective(900px) translate3d(${tx.toFixed(2)}px, ${ty.toFixed(2)}px, ${zArc.toFixed(2)}px) ` +
      `rotateX(${rotX.toFixed(2)}deg) scale3d(${sx.toFixed(4)}, ${sy.toFixed(4)}, 1)`
    card.style.boxShadow =
      `0 ${shadowY.toFixed(1)}px ${shadowBlur.toFixed(1)}px rgba(0, 0, 0, ${shadowAlpha}), ` +
      `0 4px 12px rgba(0, 0, 0, 0.06)`

    const contentVis =
      directionSign < 0 ? smoothstep(0.45, 0.96, cp) : smoothstep(0.18, 0.72, cp)
    const contentBlur = (1 - contentVis) * 9
    content.style.opacity = contentVis.toFixed(3)
    content.style.filter = contentBlur > 0.08 ? `blur(${contentBlur.toFixed(2)}px)` : 'none'
  }

  const tick = (now: number) => {
    if (!lastTime) lastTime = now
    const rawDt = Math.min(now - lastTime, 50)
    lastTime = now

    const duration = directionSign > 0 ? GENIE_OPEN_DURATION : GENIE_CLOSE_DURATION
    animU = clamp(animU + rawDt / duration, 0, 1)
    progress = directionSign > 0 ? openProgressFromU(animU) : closeProgressFromU(animU)
    render(progress)

    if (animU >= 1) {
      progress = directionSign > 0 ? 1 : 0
      render(progress)
      rafId = 0
      lastTime = 0
      if (!isOpen && closeCallback) {
        const cb = closeCallback
        closeCallback = null
        cb()
      }
    } else {
      rafId = requestAnimationFrame(tick)
    }
  }

  const startLoop = (nextOpen: boolean) => {
    isOpen = nextOpen
    directionSign = nextOpen ? 1 : -1

    if (prefersReducedMotion()) {
      cancelAnimationFrame(rafId)
      rafId = 0
      lastTime = 0
      animU = 1
      progress = nextOpen ? 1 : 0
      render(progress)
      if (!isOpen && closeCallback) {
        const cb = closeCallback
        closeCallback = null
        cb()
      }
      return
    }

    animU = nextOpen
      ? invertCurve(openProgressFromU, progress, false)
      : invertCurve(closeProgressFromU, progress, true)

    if (!rafId) {
      lastTime = 0
      rafId = requestAnimationFrame(tick)
    }
  }

  return {
    open(direction = 'bottom') {
      closeCallback = null
      currentDir = direction
      startLoop(true)
    },
    close(direction = 'bottom', onDone) {
      currentDir = direction
      closeCallback = onDone ?? null
      startLoop(false)
    },
    destroy() {
      cancelAnimationFrame(rafId)
      rafId = 0
      closeCallback = null
    },
  }
}
