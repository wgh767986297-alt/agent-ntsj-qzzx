import { nextTick, ref } from 'vue'

export interface ScrollManagerOptions {
  threshold?: number
  programmaticQuietMs?: number
  catchUpDelayMs?: number
}

export function useScrollManager(options: ScrollManagerOptions | number = {}) {
  const normalizedOptions = typeof options === 'number' ? { threshold: options } : options
  const { threshold = 50, programmaticQuietMs = 350, catchUpDelayMs = 100 } = normalizedOptions

  const isUserScrolling = ref(false)
  const isAtBottom = ref(true)

  let containerRef: HTMLElement | null = null
  let contentRef: HTMLElement | null = null
  let lastScrollTop = 0
  let lastProgrammaticScrollTime = 0
  let catchUpTimer: ReturnType<typeof setTimeout> | null = null
  let debounceRAF: number | null = null
  let smoothScrollRAF: number | null = null
  let resizeScrollRAF: number | null = null
  let resizeObserver: ResizeObserver | null = null
  let isResizeScrolling = false

  const checkIsAtBottom = (wrapRef?: HTMLElement | null): boolean => {
    const el = wrapRef || containerRef
    if (!el) return true
    return el.scrollHeight - el.scrollTop - el.clientHeight <= threshold
  }

  const stopResizeObserver = () => {
    resizeObserver?.disconnect()
    resizeObserver = null
    if (resizeScrollRAF !== null) {
      cancelAnimationFrame(resizeScrollRAF)
      resizeScrollRAF = null
    }
    contentRef = null
  }

  const startResizeObserver = () => {
    stopResizeObserver()
    if (!containerRef || typeof ResizeObserver === 'undefined') return

    contentRef = (containerRef.firstElementChild as HTMLElement | null) || containerRef
    resizeObserver = new ResizeObserver(() => {
      // 内容增长造成的底部距离变化不代表用户主动离开底部。
      if (!containerRef || isUserScrolling.value || resizeScrollRAF !== null) return

      resizeScrollRAF = requestAnimationFrame(() => {
        resizeScrollRAF = null
        if (!containerRef || isUserScrolling.value) return

        isResizeScrolling = true
        lastProgrammaticScrollTime = performance.now()
        containerRef.scrollTop = containerRef.scrollHeight
        lastScrollTop = containerRef.scrollTop
        isAtBottom.value = true

        requestAnimationFrame(() => {
          isResizeScrolling = false
          if (!isUserScrolling.value && !checkIsAtBottom()) scheduleCatchUp()
        })
      })
    })
    resizeObserver.observe(contentRef)
  }

  const bindContainer = (el: HTMLElement | null | undefined) => {
    if (!el) return
    containerRef = el
    lastScrollTop = el.scrollTop
    isAtBottom.value = checkIsAtBottom()
  }

  const clearTimers = () => {
    if (catchUpTimer !== null) {
      clearTimeout(catchUpTimer)
      catchUpTimer = null
    }
    if (debounceRAF !== null) {
      cancelAnimationFrame(debounceRAF)
      debounceRAF = null
    }
    if (smoothScrollRAF !== null) {
      cancelAnimationFrame(smoothScrollRAF)
      smoothScrollRAF = null
    }
    if (resizeScrollRAF !== null) {
      cancelAnimationFrame(resizeScrollRAF)
      resizeScrollRAF = null
    }
  }

  const unbindContainer = () => {
    stopResizeObserver()
    clearTimers()
    containerRef = null
  }

  const scheduleCatchUp = () => {
    if (!containerRef) return
    if (catchUpTimer !== null) clearTimeout(catchUpTimer)

    catchUpTimer = setTimeout(() => {
      catchUpTimer = null
      if (!containerRef || !containerRef.isConnected || isUserScrolling.value) return
      if (checkIsAtBottom()) {
        isAtBottom.value = true
        return
      }

      lastProgrammaticScrollTime = performance.now()
      containerRef.scrollTop = containerRef.scrollHeight
      lastScrollTop = containerRef.scrollTop
      isAtBottom.value = true
    }, catchUpDelayMs)
  }

  const handleScrollEvent = () => {
    if (!containerRef || isResizeScrolling) return

    const currentScrollTop = containerRef.scrollTop
    const atBottom = checkIsAtBottom()
    const isProgrammatic = performance.now() - lastProgrammaticScrollTime < programmaticQuietMs
    const movedUp = currentScrollTop < lastScrollTop - 2

    if (movedUp) {
      isUserScrolling.value = true
      isAtBottom.value = false
      lastScrollTop = currentScrollTop
      return
    }

    if (isProgrammatic) {
      isAtBottom.value = atBottom
      if (atBottom) isUserScrolling.value = false
      lastScrollTop = currentScrollTop
      return
    }

    isAtBottom.value = atBottom
    if (atBottom) {
      isUserScrolling.value = false
    }
    lastScrollTop = currentScrollTop

    if (debounceRAF !== null) cancelAnimationFrame(debounceRAF)
    debounceRAF = requestAnimationFrame(() => {
      debounceRAF = null
      isAtBottom.value = checkIsAtBottom()
    })
  }

  const onScroll = () => handleScrollEvent()

  const onUserWheelUp = (event: WheelEvent) => {
    if (event.deltaY < 0) pauseAutoScroll()
  }

  const onUserTouchMove = (startY: number, currentY: number) => {
    if (currentY > startY) pauseAutoScroll()
  }

  const scrollForce = () => {
    if (!containerRef || isUserScrolling.value) return

    lastProgrammaticScrollTime = performance.now()
    containerRef.scrollTop = containerRef.scrollHeight
    lastScrollTop = containerRef.scrollTop
    isAtBottom.value = true
    nextTick(() => {
      if (!isUserScrolling.value) scheduleCatchUp()
    })
  }

  const scrollSmooth = () => {
    if (!containerRef || (isUserScrolling.value && !checkIsAtBottom())) return
    if (smoothScrollRAF !== null) cancelAnimationFrame(smoothScrollRAF)

    smoothScrollRAF = requestAnimationFrame(() => {
      smoothScrollRAF = null
      if (!containerRef || (isUserScrolling.value && !checkIsAtBottom())) return

      lastProgrammaticScrollTime = performance.now()
      if ('scrollBehavior' in document.documentElement.style &&
        !window.matchMedia?.('(prefers-reduced-motion: reduce)').matches) {
        containerRef.scrollTo({ top: containerRef.scrollHeight, behavior: 'smooth' })
      } else {
        containerRef.scrollTop = containerRef.scrollHeight
      }
      lastScrollTop = containerRef.scrollTop
      nextTick(() => {
        isAtBottom.value = checkIsAtBottom()
      })
    })
  }

  const onMessagesChanged = (force = false) => {
    if (force) scrollForce()
    else scrollSmooth()
  }

  const scrollToBottomImmediate = () => {
    if (!containerRef) return
    clearTimers()
    isUserScrolling.value = false
    lastProgrammaticScrollTime = performance.now()

    nextTick(() => {
      if (!containerRef) return
      containerRef.scrollTop = containerRef.scrollHeight
      lastScrollTop = containerRef.scrollTop
      requestAnimationFrame(() => {
        isAtBottom.value = true
      })
    })
  }

  const smartScrollToBottom = (wrapRef: HTMLElement | null | undefined, force = false) => {
    if (wrapRef && wrapRef !== containerRef) bindContainer(wrapRef)
    onMessagesChanged(force)
  }

  const scrollToBottom = (wrapRef?: HTMLElement | null) => {
    if (wrapRef && wrapRef !== containerRef) bindContainer(wrapRef)
    scrollToBottomImmediate()
  }

  const scrollToBottomSmooth = (wrapRef?: HTMLElement | null) => {
    if (wrapRef && wrapRef !== containerRef) bindContainer(wrapRef)
    if (!containerRef) return
    if (window.matchMedia?.('(prefers-reduced-motion: reduce)').matches) {
      scrollToBottomImmediate()
      return
    }

    clearTimers()
    // 平滑滚动到达底部前，暂停新内容触发的自动滚动，避免中途跳跃。
    isUserScrolling.value = true
    isAtBottom.value = false
    lastProgrammaticScrollTime = performance.now()
    containerRef.scrollTo({ top: containerRef.scrollHeight, behavior: 'smooth' })
  }

  const handleScroll = (wrapRef?: HTMLElement | null) => {
    if (wrapRef && wrapRef !== containerRef) bindContainer(wrapRef)
    onScroll()
  }

  function pauseAutoScroll() {
    isUserScrolling.value = true
    isAtBottom.value = false
    if (catchUpTimer !== null) {
      clearTimeout(catchUpTimer)
      catchUpTimer = null
    }
  }

  return {
    isUserScrolling,
    isAtBottom,
    bindContainer,
    unbindContainer,
    startResizeObserver,
    stopResizeObserver,
    checkIsAtBottom,
    onScroll,
    onMessagesChanged,
    onUserWheelUp,
    onUserTouchMove,
    scrollToBottomImmediate,
    smartScrollToBottom,
    scrollToBottom,
    scrollToBottomSmooth,
    handleScroll,
    pauseAutoScroll,
  }
}
