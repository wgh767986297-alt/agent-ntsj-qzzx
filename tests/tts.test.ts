import assert from 'node:assert/strict'
import test from 'node:test'
import { consumeWavStream } from '../src/utils/ttsWavStream.ts'
import { filterUnsupportedSpeech, splitSpeechText } from '../src/utils/ttsText.ts'

test('WAV 流跨网络分块和单字节边界时保留全部采样', async () => {
  const samples = [-32768, -1234, 0, 1234, 32767]
  const wav = new Uint8Array(44 + samples.length * 2)
  const view = new DataView(wav.buffer)
  const label = (offset: number, value: string) => {
    for (let index = 0; index < value.length; index += 1) wav[offset + index] = value.charCodeAt(index)
  }
  label(0, 'RIFF')
  label(8, 'WAVE')
  label(12, 'fmt ')
  view.setUint32(16, 16, true)
  view.setUint16(20, 1, true)
  view.setUint16(22, 1, true)
  view.setUint32(24, 32000, true)
  view.setUint16(34, 16, true)
  label(36, 'data')
  samples.forEach((sample, index) => view.setInt16(44 + index * 2, sample, true))

  const boundaries = [5, 19, 43, 45, 49, wav.length]
  let start = 0
  const response = new Response(new ReadableStream<Uint8Array>({
    start(controller) {
      boundaries.forEach((end) => {
        controller.enqueue(wav.subarray(start, end))
        start = end
      })
      controller.close()
    },
  }))
  const played: number[] = []
  await consumeWavStream(response, new AbortController().signal, ({ channels, sampleRate }) => {
    assert.equal(sampleRate, 32000)
    played.push(...channels[0])
  })
  assert.equal(played.length, samples.length)
  played.forEach((value, index) => assert.ok(Math.abs(value - samples[index] / 32768) < 0.00001))
})

test('英文和带声调拼音被过滤，中文句子仍完整进入分段', () => {
  const text = '第一句。GPT-SoVITS 不读 zhōng guó。第二句有2026年数据。https://example.com后面是第三句。'
  const filtered = filterUnsupportedSpeech(text)
  assert.doesNotMatch(filtered, /[\p{Script=Latin}]/u)
  const segments = splitSpeechText(text)
  assert.match(segments.join(''), /第一句。/)
  assert.match(segments.join(''), /第二句有2026年数据。/)
  assert.match(segments.join(''), /后面是第三句。/)
  assert.equal(segments.join('').replace(/\s/g, ''), filtered.replace(/\s/g, ''))
})

test('较长回答切成多段时不丢中文句子', () => {
  const sentences = Array.from({ length: 12 }, (_, index) => `这是第${index + 1}句完整的中文朗读内容。`)
  const segments = splitSpeechText(sentences.join(''))
  assert.ok(segments.length > 1)
  assert.equal(segments.join(''), sentences.join(''))
})
