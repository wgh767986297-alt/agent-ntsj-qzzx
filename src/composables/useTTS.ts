import { onUnmounted, ref } from 'vue'
import { synthesizeSpeech } from '@/api/tts'
import { setDesktopPetSpeaking } from '@/utils/desktopPetBridge'
import { splitSpeechText } from '@/utils/ttsText'
import { consumeWavStream } from '@/utils/ttsWavStream'

function playSegment(
  audioContext: AudioContext,
  buffer: AudioBuffer,
  signal: AbortSignal,
): Promise<void> {
  return new Promise((resolve, reject) => {
    const source = audioContext.createBufferSource()
    source.buffer = buffer
    source.connect(audioContext.destination)

    const finish = () => {
      signal.removeEventListener('abort', stopSource)
      source.onended = null
      source.disconnect()
      setDesktopPetSpeaking(false)
      resolve()
    }
    const stopSource = () => {
      try {
        source.stop()
      } catch {
        // 部分浏览器对已结束的音频节点调用 stop 会抛出异常。
      } finally {
        finish()
      }
    }

    source.onended = finish
    signal.addEventListener('abort', stopSource, { once: true })
    try {
      source.start()
      setDesktopPetSpeaking(true)
    } catch (error) {
      reject(error)
      finish()
    }
  })
}

async function playStreamingSegment(
  audioContext: AudioContext,
  response: Response,
  signal: AbortSignal,
): Promise<void> {
  if (!response.body) {
    const wav = await response.arrayBuffer()
    const buffer = await audioContext.decodeAudioData(wav)
    await playSegment(audioContext, buffer, signal)
    return
  }

  const sources = new Set<AudioBufferSourceNode>()
  let nextStart = audioContext.currentTime + 0.08
  let lastEnded: Promise<void> | null = null
  const stopSources = () => {
    sources.forEach((source) => {
      try { source.stop() } catch { /* 已播放完成的节点无需再停止。 */ }
    })
  }
  signal.addEventListener('abort', stopSources, { once: true })

  try {
    await consumeWavStream(response, signal, ({ channels, sampleRate }) => {
      if (signal.aborted) return
      const buffer = audioContext.createBuffer(channels.length, channels[0].length, sampleRate)
      channels.forEach((samples, index) => buffer.getChannelData(index).set(samples))
      const source = audioContext.createBufferSource()
      source.buffer = buffer
      source.connect(audioContext.destination)
      sources.add(source)
      lastEnded = new Promise<void>((resolve) => {
        source.onended = () => {
          sources.delete(source)
          source.disconnect()
          resolve()
        }
      })
      const start = Math.max(nextStart, audioContext.currentTime + 0.04)
      source.start(start)
      nextStart = start + buffer.duration
      setDesktopPetSpeaking(true)
    })
    if (lastEnded) await lastEnded
  } catch (error) {
    stopSources()
    throw error
  } finally {
    signal.removeEventListener('abort', stopSources)
    setDesktopPetSpeaking(false)
  }
}

export function useTTS() {
  const readingMessageId = ref<string | null>(null)
  let activeController: AbortController | null = null
  let activeContext: AudioContext | null = null

  function stop() {
    if (!activeController) return

    activeController.abort()
    activeController = null
    const context = activeContext
    activeContext = null
    void context?.close?.().catch(() => undefined)

    readingMessageId.value = null
    setDesktopPetSpeaking(false)
  }

  async function speak(messageId: string, text: string) {
    stop()
    const segments = splitSpeechText(text)
    const firstSegment = segments[0]
    if (!firstSegment) return

    const controller = new AbortController()
    const { signal } = controller
    activeController = controller
    readingMessageId.value = messageId

    try {
      const AudioContextClass = window.AudioContext ??
        (window as Window & { webkitAudioContext?: typeof AudioContext }).webkitAudioContext
      if (!AudioContextClass) throw new Error('当前浏览器不支持语音播放')
      const context = new AudioContextClass()
      activeContext = context
      await context.resume?.()
      if (signal.aborted) return

      function prepareSegment(index: number, segment: string) {
        const preparation = (async () => {
          try {
            const response = await synthesizeSpeech(segment, signal)
            if (signal.aborted) throw new Error('Playback cancelled')
            return response
          } catch (error) {
            throw new Error(`第 ${index + 1} 段语音合成失败：${error instanceof Error ? error.message : String(error)}`)
          }
        })()
        // 预取失败时，等播放到对应段落再提示。
        void preparation.catch(() => undefined)
        return preparation
      }

      let currentResponse = prepareSegment(0, firstSegment)

      for (let index = 0; index < segments.length; index += 1) {
        const response = await currentResponse
        if (signal.aborted) return

        const nextText = segments[index + 1]
        const nextResponse = nextText ? prepareSegment(index + 1, nextText) : undefined

        try {
          await playStreamingSegment(context, response, signal)
        } catch (error) {
          throw new Error(`第 ${index + 1} 段音频播放失败：${error instanceof Error ? error.message : String(error)}`)
        }
        if (signal.aborted || !nextResponse) break
        currentResponse = nextResponse
      }
    } catch (error) {
      if (!signal.aborted) throw error
    } finally {
      if (activeController === controller) stop()
    }
  }

  onUnmounted(stop)

  return { readingMessageId, speak, stop }
}
