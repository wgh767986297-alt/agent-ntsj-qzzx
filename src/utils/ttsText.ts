const MAX_SEGMENT_CHARACTERS = 60
const MAX_ENCODED_TEXT_LENGTH = 500
const SPEECH_EXCLUDED = '.markdown-code-header, .action-tag--clickable, button'
const SPEECH_BLOCK = /^(?:P|DIV|H[1-6]|BLOCKQUOTE|PRE|LI|TR)$/
const SUGGESTION_HEADING = /^(?:[💡✨]\s*)?智能建议\s*[：:]?$/u
const HAS_SPEAKABLE_TEXT = /[\p{Script=Han}\p{N}]/u

export function filterUnsupportedSpeech(text: string): string {
  return text
    .replace(/(?:https?:\/\/|www\.)[A-Za-z0-9._~:/?#@!$&'()*+,;=%-]+/gi, ' ')
    .replace(/[\p{Script=Latin}\p{Mark}][\p{Script=Latin}\p{Mark}\p{N}'’_\/-]*/gu, ' ')
    .replace(/[\t ]+/g, ' ')
    .replace(/\s+([，。！？；：、])/g, '$1')
}

export function getAnswerSpeechText(answer: HTMLElement): string {
  const lines: string[] = []
  const visit = (node: Node) => {
    if (node.nodeType === Node.TEXT_NODE) {
      lines.push(node.nodeValue ?? '')
      return
    }
    if (!(node instanceof HTMLElement) || node.matches(SPEECH_EXCLUDED)) return
    if (node.tagName === 'BR') {
      lines.push('\n')
      return
    }
    const block = SPEECH_BLOCK.test(node.tagName)
    if (block) lines.push('\n')
    node.childNodes.forEach(visit)
    if (node.tagName === 'TH' || node.tagName === 'TD') lines.push('，')
    if (block) lines.push('\n')
  }
  visit(answer)
  const text = lines.join('').split(/\r?\n/).map((line) => line.trim())
    .filter((line) => line && !SUGGESTION_HEADING.test(line))
    .join('\n')
  const speechText = filterUnsupportedSpeech(text)
  return HAS_SPEAKABLE_TEXT.test(speechText) ? speechText : ''
}

export function splitSpeechText(text: string): string[] {
  const characters = Array.from(filterUnsupportedSpeech(text).replace(/[^\S\n]+/g, ' ').replace(/\n\s*\n/g, '\n').trim())
  // 以实际的查询参数编码计算长度，给 GET 请求行留出余量。
  const encodedLengths = characters.map(
    (character) => new URLSearchParams({ t: character }).toString().length - 2,
  )
  const segments: string[] = []

  for (let start = 0; start < characters.length; ) {
    let end = start
    let encodedLength = 0
    let sentenceEnd = start
    let phraseEnd = start

    while (
      end < characters.length &&
      end - start < MAX_SEGMENT_CHARACTERS &&
      encodedLength + encodedLengths[end] <= MAX_ENCODED_TEXT_LENGTH
    ) {
      const character = characters[end]
      encodedLength += encodedLengths[end]
      end += 1
      if (
        /[。！？!?\n]/.test(character) ||
        (character === '.' && /\s/.test(characters[end] ?? ''))
      ) {
        sentenceEnd = end
      } else if (/[，、；：,;:\s]/.test(character)) {
        phraseEnd = end
      }
    }

    if (end < characters.length) {
      const minPreferredEnd = start + Math.ceil((end - start) / 2)
      if (sentenceEnd >= minPreferredEnd) end = sentenceEnd
      else if (phraseEnd >= minPreferredEnd) end = phraseEnd
    }

    const segment = characters.slice(start, end).join('').trim()
    if (HAS_SPEAKABLE_TEXT.test(segment)) segments.push(segment)
    start = end
  }

  return segments
}
