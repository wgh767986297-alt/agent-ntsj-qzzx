const viewportGap = 8
const tooltipGap = 10

let dismissActiveTip: ((action: Element) => void) | null = null

export function dismissActionTooltip(action: Element) {
  dismissActiveTip?.(action)
}

export function initActionTooltips() {
  let activeAction: HTMLElement | null = null
  let activeTip: HTMLElement | null = null
  let sourceTip: HTMLElement | null = null
  let contentObserver: MutationObserver | null = null
  let detachObserver: MutationObserver | null = null
  let showFrame = 0

  const positionTip = () => {
    if (!activeAction || !activeTip || !activeAction.isConnected) return

    const actionRect = activeAction.getBoundingClientRect()
    const tipWidth = activeTip.offsetWidth
    const tipHeight = activeTip.offsetHeight
    const preferBottom = activeAction.classList.contains('tip-bottom')
    const roomAbove = actionRect.top >= tipHeight + tooltipGap + viewportGap
    const roomBelow = window.innerHeight - actionRect.bottom >= tipHeight + tooltipGap + viewportGap
    const placeBelow = preferBottom ? roomBelow || !roomAbove : !roomAbove && roomBelow

    let left = actionRect.left + (actionRect.width - tipWidth) / 2
    if (activeAction.classList.contains('tip-left')) left = actionRect.left
    if (activeAction.classList.contains('tip-right')) left = actionRect.right - tipWidth

    activeTip.style.left = `${Math.max(viewportGap, Math.min(left, window.innerWidth - tipWidth - viewportGap))}px`
    activeTip.style.top = `${Math.max(viewportGap, Math.min(
      placeBelow ? actionRect.bottom + tooltipGap : actionRect.top - tipHeight - tooltipGap,
      window.innerHeight - tipHeight - viewportGap,
    ))}px`
    activeTip.classList.toggle('is-below', placeBelow)
  }

  const hideTip = () => {
    cancelAnimationFrame(showFrame)
    contentObserver?.disconnect()
    contentObserver = null
    detachObserver?.disconnect()
    detachObserver = null
    activeAction?.classList.remove('has-portal-tip')
    activeAction = null
    sourceTip = null
    const tip = activeTip
    activeTip = null
    if (!tip) return
    tip.classList.remove('is-visible')
    window.setTimeout(() => tip.remove(), 180)
  }

  dismissActiveTip = (action) => {
    if (activeAction && action.contains(activeAction)) hideTip()
  }

  const showTip = (action: HTMLElement) => {
    if (action.hasAttribute('data-tooltip-suspended')) return
    if (activeAction === action) return
    hideTip()
    const source = action.querySelector<HTMLElement>(':scope > .symboolic-tip')
    if (!source) return

    const tip = source.cloneNode(true) as HTMLElement
    tip.classList.add('symboolic-tip--portal')
    tip.setAttribute('aria-hidden', 'true')
    document.body.appendChild(tip)
    activeAction = action
    activeTip = tip
    sourceTip = source
    action.classList.add('has-portal-tip')
    positionTip()
    showFrame = requestAnimationFrame(() => tip.classList.add('is-visible'))

    contentObserver = new MutationObserver(() => {
      if (!activeTip || !sourceTip) return
      activeTip.textContent = sourceTip.textContent
      positionTip()
    })
    contentObserver.observe(source, { childList: true, characterData: true, subtree: true })

    detachObserver = new MutationObserver(() => {
      if (activeAction && !activeAction.isConnected) hideTip()
    })
    detachObserver.observe(document.body, { childList: true, subtree: true })
  }

  const findAction = (target: EventTarget | null) =>
    target instanceof Element ? target.closest<HTMLElement>('.symboolic-action') : null

  document.addEventListener('pointerover', (event) => {
    const action = findAction(event.target)
    if (action) showTip(action)
  })
  document.addEventListener('focusin', (event) => {
    const action = findAction(event.target)
    if (action) showTip(action)
  })
  document.addEventListener('pointerout', (event) => {
    if (!activeAction || !activeAction.contains(event.target as Node)) return
    if (activeAction.contains(event.relatedTarget as Node)) return
    if (!activeAction.contains(document.activeElement)) hideTip()
  })
  document.addEventListener('focusout', (event) => {
    if (!activeAction || !activeAction.contains(event.target as Node)) return
    if (activeAction.contains(event.relatedTarget as Node)) return
    if (!activeAction.matches(':hover')) hideTip()
  })
  window.addEventListener('scroll', positionTip, true)
  window.addEventListener('resize', positionTip)

  return hideTip
}
