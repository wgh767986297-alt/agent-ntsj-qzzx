export type DesktopPetChatState =
  | 'idle'
  | 'greeting'
  | 'thinking'
  | 'answering'
  | 'success'
  | 'explaining'
  | 'error'

export type DesktopPetConnectionStatus = 'connected' | 'connecting' | 'disconnected'

const BRIDGE_URL = 'ws://127.0.0.1:47653'
const RECONNECT_DELAY = 1500
const ENABLED_STORAGE_KEY = 'desktop_pet_link_enabled'
const PET_LAUNCH_URL = 'qzzxpet://open'

let socket: WebSocket | null = null
let reconnectTimer: number | undefined
let latestState: DesktopPetChatState | null = null
let isSpeaking = false
let shouldReconnect = false
let reconnectDelay = RECONNECT_DELAY
let connectionStatus: DesktopPetConnectionStatus = 'disconnected'
const connectionListeners = new Set<(status: DesktopPetConnectionStatus) => void>()

const setConnectionStatus = (status: DesktopPetConnectionStatus) => {
  if (connectionStatus === status) return
  connectionStatus = status
  connectionListeners.forEach((listener) => listener(status))
}

export const getDesktopPetConnectionStatus = () => connectionStatus

export const onDesktopPetConnectionChange = (listener: (status: DesktopPetConnectionStatus) => void) => {
  connectionListeners.add(listener)
  listener(connectionStatus)
  return () => connectionListeners.delete(listener)
}

export const launchDesktopPet = () => {
  window.location.href = PET_LAUNCH_URL
}

export const isDesktopPetLinkEnabled = () => {
  if (typeof window === 'undefined') return true
  return window.localStorage.getItem(ENABLED_STORAGE_KEY) !== 'false'
}

const GREETING_PATTERN = /^(?:你好|您好|嗨|哈喽|哈啰|hello|hi|早上好|上午好|中午好|下午好|晚上好|早安|晚安|在吗)(?:呀|啊|哇|哦|啦|喽|么|吗)?$/i

export const isDesktopPetGreeting = (content: string) => {
  const normalized = content.trim().replace(/[\s，。！？、,.!?~～]+/g, '')
  return GREETING_PATTERN.test(normalized)
}

const sendLatestState = (state: DesktopPetChatState = isSpeaking ? 'explaining' : latestState ?? 'idle') => {
  if (socket?.readyState !== WebSocket.OPEN) return
  socket.send(JSON.stringify({ type: 'chat-state', state }))
  // 敬礼只发送一次，重连或结束朗读时恢复研判。
  if (state === 'greeting') latestState = 'thinking'
}

const scheduleReconnect = () => {
  if (!shouldReconnect || reconnectTimer !== undefined) return
  reconnectTimer = window.setTimeout(() => {
    reconnectTimer = undefined
    connectDesktopPet()
  }, reconnectDelay)
  reconnectDelay = Math.min(reconnectDelay * 2, 15000)
}

const connectDesktopPet = () => {
  if (typeof window === 'undefined' || !isDesktopPetLinkEnabled()) return
  if (socket && socket.readyState <= WebSocket.OPEN) return

  try {
    setConnectionStatus('connecting')
    const connection = new WebSocket(BRIDGE_URL)
    socket = connection
    connection.addEventListener('open', () => {
      if (socket !== connection) return
      reconnectDelay = RECONNECT_DELAY
      setConnectionStatus('connected')
      sendLatestState()
    })
    connection.addEventListener('close', () => {
      if (socket !== connection) return
      socket = null
      setConnectionStatus('disconnected')
      scheduleReconnect()
    })
    connection.addEventListener('error', () => connection.close())
  } catch {
    socket = null
    setConnectionStatus('disconnected')
    scheduleReconnect()
  }
}

export const startDesktopPetLink = () => {
  if (!isDesktopPetLinkEnabled()) return
  shouldReconnect = true
  connectDesktopPet()
}

export const emitDesktopPetState = (state: DesktopPetChatState) => {
  latestState = state
  if (isSpeaking || !isDesktopPetLinkEnabled()) return
  shouldReconnect = true
  connectDesktopPet()
  sendLatestState()
}

export const setDesktopPetSpeaking = (speaking: boolean) => {
  if (isSpeaking === speaking) return
  isSpeaking = speaking
  if (!isDesktopPetLinkEnabled()) return
  shouldReconnect = true
  connectDesktopPet()
  sendLatestState()
}

export const setDesktopPetLinkEnabled = (enabled: boolean) => {
  if (typeof window === 'undefined') return
  window.localStorage.setItem(ENABLED_STORAGE_KEY, String(enabled))

  window.clearTimeout(reconnectTimer)
  reconnectTimer = undefined
  shouldReconnect = enabled

  if (enabled) {
    reconnectDelay = RECONNECT_DELAY
    connectDesktopPet()
    sendLatestState()
    return
  }

  latestState = 'idle'
  sendLatestState('idle')
  socket?.close()
  socket = null
  setConnectionStatus('disconnected')
}
