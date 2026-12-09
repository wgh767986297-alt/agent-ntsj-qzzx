import { onUnmounted, ref } from 'vue'
import { ElMessage } from 'element-plus'

const TARGET_SAMPLE_RATE = 16000
const FRAME_SAMPLE_COUNT = 1600
const CONNECT_TIMEOUT_MS = 8000
const FINAL_RESULT_TIMEOUT_MS = 2500

interface TranscriptionWord {
  w?: string
}

interface TranscriptionWordGroup {
  cw?: TranscriptionWord[]
}

interface TranscriptionPayloadResult {
  sn?: number
  ls?: boolean
  msgtype?: string
  ws?: TranscriptionWordGroup[]
}

interface TranscriptionResponse {
  header?: {
    code?: number
    message?: string
    status?: number
  }
  payload?: {
    result?: TranscriptionPayloadResult
  }
}

export interface RealtimeTranscriptionResult {
  text: string
  isFinal: boolean
  status: number
}

export interface RealtimeTranscriptionConfig {
  serverUrl?: string
  appId?: string
  bizId?: string
  resIdList?: string[]
  engineParameters?: Record<string, string | number | boolean>
}

const createRequestId = (): string => {
  if (typeof crypto.randomUUID === 'function') return crypto.randomUUID()
  return `${Date.now()}-${Math.random().toString(16).slice(2)}`
}

const resolveWebSocketUrl = (serverUrl?: string): string => {
  const configuredUrl = serverUrl || import.meta.env.VITE_ASR_WS_URL || '/asrWs/tuling/ast/v3'
  if (/^wss?:\/\//i.test(configuredUrl)) return configuredUrl

  const url = new URL(configuredUrl, window.location.href)
  url.protocol = window.location.protocol === 'https:' ? 'wss:' : 'ws:'
  return url.toString()
}

const resampleTo16Khz = (input: Float32Array, inputSampleRate: number): Int16Array => {
  if (inputSampleRate === TARGET_SAMPLE_RATE) {
    const output = new Int16Array(input.length)
    for (let index = 0; index < input.length; index += 1) {
      const sample = Math.max(-1, Math.min(1, input[index]))
      output[index] = sample < 0 ? sample * 0x8000 : sample * 0x7fff
    }
    return output
  }

  const ratio = inputSampleRate / TARGET_SAMPLE_RATE
  const outputLength = Math.max(1, Math.round(input.length / ratio))
  const output = new Int16Array(outputLength)

  for (let outputIndex = 0; outputIndex < outputLength; outputIndex += 1) {
    const start = Math.floor(outputIndex * ratio)
    const end = Math.min(input.length, Math.floor((outputIndex + 1) * ratio))
    let total = 0
    let count = 0

    for (let inputIndex = start; inputIndex < end; inputIndex += 1) {
      total += input[inputIndex]
      count += 1
    }

    const sample = Math.max(-1, Math.min(1, count > 0 ? total / count : input[start] || 0))
    output[outputIndex] = sample < 0 ? sample * 0x8000 : sample * 0x7fff
  }

  return output
}

const encodePcmBase64 = (samples: Int16Array): string => {
  const bytes = new Uint8Array(samples.buffer, samples.byteOffset, samples.byteLength)
  let binary = ''
  for (let index = 0; index < bytes.length; index += 1) {
    binary += String.fromCharCode(bytes[index])
  }
  return window.btoa(binary)
}

const appendSamples = (current: Int16Array, incoming: Int16Array): Int16Array => {
  const combined = new Int16Array(current.length + incoming.length)
  combined.set(current)
  combined.set(incoming, current.length)
  return combined
}

const getMicrophoneErrorMessage = (error: unknown): string => {
  const errorName = error instanceof DOMException ? error.name : ''
  if (errorName === 'NotAllowedError' || errorName === 'PermissionDeniedError') {
    return '麦克风权限被拒绝，请在浏览器地址栏中允许麦克风权限后重试'
  }
  if (errorName === 'NotFoundError' || errorName === 'DevicesNotFoundError') {
    return '未检测到麦克风设备，请检查设备连接'
  }
  if (errorName === 'NotReadableError' || errorName === 'TrackStartError') {
    return '麦克风可能被其他应用占用，请关闭占用程序后重试'
  }
  if (!window.isSecureContext) {
    return '浏览器仅允许 HTTPS 或 localhost 页面访问麦克风'
  }
  return error instanceof Error ? error.message : '无法访问麦克风'
}

export const useRealtimeTranscription = () => {
  const isConnecting = ref(false)
  const isConnected = ref(false)
  const isRecording = ref(false)
  const currentText = ref('')

  let socket: WebSocket | null = null
  let audioContext: AudioContext | null = null
  let mediaStream: MediaStream | null = null
  let audioSource: MediaStreamAudioSourceNode | null = null
  let processor: ScriptProcessorNode | null = null
  let pendingSamples: Int16Array<ArrayBufferLike> = new Int16Array(0)
  let connectTimer: number | null = null
  let finalResultTimer: number | null = null
  let intentionalClose = false
  let errorNotified = false
  let fallbackSentenceNumber = 0
  let hasSentFirstAudioFrame = false
  let activeRequest:
    | {
        traceId: string
        appId?: string
        bizId: string
        resIdList?: string[]
        engineParameters: Record<string, string | number | boolean>
      }
    | undefined
  const sentenceTexts = new Map<number, string>()

  const clearTimers = () => {
    if (connectTimer !== null) {
      window.clearTimeout(connectTimer)
      connectTimer = null
    }
    if (finalResultTimer !== null) {
      window.clearTimeout(finalResultTimer)
      finalResultTimer = null
    }
  }

  const stopAudioCapture = () => {
    if (processor) {
      processor.onaudioprocess = null
      processor.disconnect()
      processor = null
    }
    if (audioSource) {
      audioSource.disconnect()
      audioSource = null
    }
    mediaStream?.getTracks().forEach((track) => track.stop())
    mediaStream = null
    if (audioContext) {
      void audioContext.close()
      audioContext = null
    }
  }

  const closeSocket = () => {
    clearTimers()
    intentionalClose = true
    if (socket && socket.readyState < WebSocket.CLOSING) socket.close()
    socket = null
    stopAudioCapture()
    pendingSamples = new Int16Array(0)
    hasSentFirstAudioFrame = false
    activeRequest = undefined
    isConnecting.value = false
    isConnected.value = false
    isRecording.value = false
  }

  const notifyError = (message: string) => {
    if (!errorNotified) {
      errorNotified = true
      ElMessage.error(message)
    }
    closeSocket()
  }

  const sendFrame = (samples: Int16Array, status: 0 | 1 | 2) => {
    if (!socket || socket.readyState !== WebSocket.OPEN || !activeRequest) return

    const header: Record<string, unknown> = {
      traceId: activeRequest.traceId,
      bizId: activeRequest.bizId,
      status,
    }
    if (activeRequest.appId) header.appId = activeRequest.appId
    if (activeRequest.resIdList?.length) header.resIdList = activeRequest.resIdList

    socket.send(
      JSON.stringify({
        header,
        parameter: {
          engine: activeRequest.engineParameters,
        },
        payload: {
          audio: {
            audio: encodePcmBase64(samples),
          },
        },
      }),
    )
  }

  const sendAudioFrames = (flush = false) => {
    if (!socket || socket.readyState !== WebSocket.OPEN) return

    while (pendingSamples.length >= FRAME_SAMPLE_COUNT) {
      const frame = pendingSamples.slice(0, FRAME_SAMPLE_COUNT)
      pendingSamples = pendingSamples.slice(FRAME_SAMPLE_COUNT)
      sendFrame(frame, hasSentFirstAudioFrame ? 1 : 0)
      hasSentFirstAudioFrame = true
    }

    if (flush && pendingSamples.length > 0) {
      sendFrame(pendingSamples, hasSentFirstAudioFrame ? 1 : 0)
      hasSentFirstAudioFrame = true
      pendingSamples = new Int16Array(0)
    }
  }

  const requestMicrophone = async (): Promise<MediaStream> => {
    if (!navigator.mediaDevices?.getUserMedia) {
      throw new Error('当前浏览器不支持麦克风访问')
    }
    if (!window.isSecureContext) {
      throw new Error('浏览器仅允许 HTTPS 或 localhost 页面访问麦克风')
    }

    const devices = await navigator.mediaDevices.enumerateDevices()
    if (!devices.some((device) => device.kind === 'audioinput')) {
      throw new Error('未检测到麦克风设备，请检查设备连接')
    }

    const stream = await navigator.mediaDevices.getUserMedia({
      audio: {
        channelCount: 1,
        echoCancellation: true,
        noiseSuppression: true,
      },
    })
    if (!stream.getAudioTracks().some((track) => track.readyState === 'live')) {
      stream.getTracks().forEach((track) => track.stop())
      throw new Error('未检测到可用麦克风设备，请检查设备连接')
    }
    return stream
  }

  const startMicrophone = async () => {
    if (!mediaStream) {
      throw new Error('麦克风尚未准备就绪')
    }
    audioContext = new AudioContext()
    await audioContext.resume()
    audioSource = audioContext.createMediaStreamSource(mediaStream)
    processor = audioContext.createScriptProcessor(4096, 1, 1)
    processor.onaudioprocess = (event) => {
      if (!isRecording.value || !audioContext) return
      const pcm = resampleTo16Khz(event.inputBuffer.getChannelData(0), audioContext.sampleRate)
      pendingSamples = appendSamples(pendingSamples, pcm)
      sendAudioFrames()
    }
    audioSource.connect(processor)
    processor.connect(audioContext.destination)
  }

  const start = async (
    config: RealtimeTranscriptionConfig = {},
    onResult?: (result: RealtimeTranscriptionResult) => void,
  ) => {
    if (isConnecting.value || isConnected.value || isRecording.value) return

    intentionalClose = false
    errorNotified = false
    isConnecting.value = true
    currentText.value = ''
    sentenceTexts.clear()
    fallbackSentenceNumber = 0
    pendingSamples = new Int16Array(0)

    try {
      // 在建立 WebSocket 前先完成设备与权限校验，避免无麦克风时误报服务连接超时。
      mediaStream = await requestMicrophone()
    } catch (error) {
      notifyError(getMicrophoneErrorMessage(error))
      return
    }

    const requestId = createRequestId()
    activeRequest = {
      traceId: requestId,
      appId: config.appId,
      bizId: config.bizId || requestId,
      resIdList: config.resIdList,
      engineParameters: config.engineParameters || {},
    }

    try {
      socket = new WebSocket(resolveWebSocketUrl(config.serverUrl))
    } catch (error) {
      notifyError(error instanceof Error ? error.message : '语音转写服务地址无效')
      return
    }

    connectTimer = window.setTimeout(() => {
      notifyError('语音转写服务连接超时')
    }, CONNECT_TIMEOUT_MS)

    socket.onopen = async () => {
      if (connectTimer !== null) {
        window.clearTimeout(connectTimer)
        connectTimer = null
      }
      try {
        await startMicrophone()
        isConnected.value = true
        isConnecting.value = false
        isRecording.value = true
      } catch (error) {
        notifyError(getMicrophoneErrorMessage(error))
      }
    }

    socket.onmessage = async (event) => {
      let response: TranscriptionResponse
      try {
        response = JSON.parse(String(event.data)) as TranscriptionResponse
      } catch {
        notifyError('语音转写服务返回了无法解析的数据')
        return
      }

      const code = response.header?.code
      if (code !== 0) {
        notifyError(response.header?.message || `语音转写失败（${code ?? '未知错误'}）`)
        return
      }

      const status = response.header?.status ?? -1
      const result = response.payload?.result
      const resultText = result?.ws
        ?.flatMap((group) => group.cw || [])
        .map((word) => word.w || '')
        .join('')
        .trim()
      if (resultText) {
        const sentenceNumber = result?.sn ?? fallbackSentenceNumber
        sentenceTexts.set(sentenceNumber, resultText)
        if (result?.msgtype === 'sentence' && result.sn === undefined) fallbackSentenceNumber += 1
        currentText.value = [...sentenceTexts.entries()]
          .sort(([left], [right]) => left - right)
          .map(([, text]) => text)
          .join('')
        onResult?.({ text: currentText.value, isFinal: result?.ls === true || status === 2, status })
      }

      if (status === 2) closeSocket()
    }

    socket.onerror = () => {
      if (!intentionalClose) notifyError('无法连接语音转写服务')
    }

    socket.onclose = () => {
      const closedUnexpectedly = !intentionalClose && (isConnecting.value || isRecording.value)
      stopAudioCapture()
      clearTimers()
      socket = null
      isConnecting.value = false
      isConnected.value = false
      isRecording.value = false
      if (closedUnexpectedly && !errorNotified) notifyError('语音转写连接已断开')
    }
  }

  const stop = () => {
    stopAudioCapture()
    isRecording.value = false

    if (!socket || socket.readyState !== WebSocket.OPEN) {
      closeSocket()
      return
    }

    sendAudioFrames(true)
    if (!hasSentFirstAudioFrame) {
      sendFrame(new Int16Array([0]), 0)
    }
    sendFrame(new Int16Array([0]), 2)
    finalResultTimer = window.setTimeout(closeSocket, FINAL_RESULT_TIMEOUT_MS)
  }

  const disconnect = () => {
    closeSocket()
  }

  onUnmounted(disconnect)

  return {
    isConnecting,
    isConnected,
    isRecording,
    currentText,
    start,
    stop,
    disconnect,
  }
}
