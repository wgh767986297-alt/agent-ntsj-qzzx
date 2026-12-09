const TTS_API_URL = import.meta.env.VITE_TTS_API_URL || '/tts'

export async function synthesizeSpeech(text: string, signal: AbortSignal): Promise<Response> {
  const url = new URL(TTS_API_URL, window.location.href)
  const params = new URLSearchParams({
    text,
    text_lang: 'zh',
    ref_audio_path: import.meta.env.VITE_TTS_REF_AUDIO_PATH || 'sample.wav',
    prompt_lang: 'zh',
    text_split_method: 'cut0',
    seed: '410290328',
    batch_size: '1',
    top_k: '5',
    top_p: '0.85',
    temperature: '0.65',
    media_type: 'wav',
    streaming_mode: 'true',
  })
  const promptText = import.meta.env.VITE_TTS_PROMPT_TEXT?.trim()
  if (promptText) params.set('prompt_text', promptText)
  url.search = params.toString()

  const response = await fetch(url, { signal, cache: 'no-store' })
  if (!response.ok) {
    const body = await response.text()
    let detail = body
    try {
      const parsed = JSON.parse(body) as { detail?: unknown; message?: unknown; Exception?: unknown }
      detail = String(parsed.detail || parsed.Exception || parsed.message || body)
    } catch {
      // 非 JSON 错误保留原文。
    }
    throw new Error(`HTTP ${response.status}${detail ? `：${detail.slice(0, 300)}` : ''}`)
  }
  return response
}
