type AudioChunk = { channels: Float32Array[]; sampleRate: number }

function appendBytes(left: Uint8Array, right: Uint8Array): Uint8Array {
  const combined = new Uint8Array(left.length + right.length)
  combined.set(left)
  combined.set(right, left.length)
  return combined
}

function chunkName(bytes: Uint8Array, offset: number): string {
  return String.fromCharCode(...bytes.subarray(offset, offset + 4))
}

function readHeader(bytes: Uint8Array): { length: number; channels: number; sampleRate: number } | null {
  if (bytes.length < 12) return null
  if (chunkName(bytes, 0) !== 'RIFF' || chunkName(bytes, 8) !== 'WAVE') {
    throw new Error('TTS 返回的不是 WAV 音频')
  }

  const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength)
  let offset = 12
  let channels = 0
  let sampleRate = 0
  while (offset + 8 <= bytes.length) {
    const name = chunkName(bytes, offset)
    const size = view.getUint32(offset + 4, true)
    if (name === 'data') {
      if (!channels || !sampleRate) throw new Error('TTS WAV 缺少音频格式信息')
      return { length: offset + 8, channels, sampleRate }
    }
    if (offset + 8 + size > bytes.length) return null
    if (name === 'fmt ') {
      if (size < 16 || view.getUint16(offset + 8, true) !== 1 || view.getUint16(offset + 22, true) !== 16) {
        throw new Error('TTS WAV 格式不是 16 位 PCM')
      }
      channels = view.getUint16(offset + 10, true)
      sampleRate = view.getUint32(offset + 12, true)
      if (!channels || channels > 2 || !sampleRate) throw new Error('TTS WAV 音频格式无效')
    }
    offset += 8 + size + (size % 2)
  }
  return null
}

export async function consumeWavStream(
  response: Response,
  signal: AbortSignal,
  onChunk: (chunk: AudioChunk) => void,
): Promise<void> {
  const reader = response.body?.getReader()
  if (!reader) throw new Error('浏览器不支持流式音频读取')

  let pending: Uint8Array<ArrayBufferLike> = new Uint8Array(0)
  let header: ReturnType<typeof readHeader> = null
  let totalFrames = 0
  try {
    while (true) {
      const { done, value } = await reader.read()
      if (signal.aborted) throw new DOMException('Playback cancelled', 'AbortError')
      if (value?.length) pending = appendBytes(pending, value)
      if (!header) {
        header = readHeader(pending)
        if (header) pending = pending.subarray(header.length)
      }
      if (header) {
        const frameBytes = header.channels * 2
        const frames = Math.floor(pending.length / frameBytes)
        if (frames >= Math.floor(header.sampleRate * 0.12) || (done && frames > 0)) {
          const channels = Array.from({ length: header.channels }, () => new Float32Array(frames))
          const pcm = new DataView(pending.buffer, pending.byteOffset, frames * frameBytes)
          for (let frame = 0; frame < frames; frame += 1) {
            for (let channel = 0; channel < header.channels; channel += 1) {
              channels[channel][frame] = pcm.getInt16((frame * header.channels + channel) * 2, true) / 32768
            }
          }
          onChunk({ channels, sampleRate: header.sampleRate })
          totalFrames += frames
          pending = pending.subarray(frames * frameBytes)
        }
      }
      if (done) break
    }
    if (!header || !totalFrames || pending.length) throw new Error('TTS 返回的音频不完整')
  } finally {
    reader.releaseLock()
  }
}
