<template>
  <div class="smart-message-renderer" @click="handleActionClick">
    <!-- 文件信息显示（仅用户消息） -->
    <div
      v-if="message.role === 'user' && message.files && message.files.length > 0"
      class="message-files"
    >
      <div v-for="file in message.files" :key="file.file_id" class="file-info-item">
        <img :src="getFileIcon(file.filename)" :alt="file.filename" class="file-icon-img" />
        <div class="file-info-content">
          <span class="file-name">{{ file.filename }}</span>
          <span v-if="file.size" class="file-size">{{ formatFileSize(file.size) }}</span>
        </div>
      </div>
    </div>

    <div v-if="message.role === 'user' && messageSkills.length" class="message-skills">
      <div v-for="skill in messageSkills" :key="skill.name" class="message-skill">
        <span class="message-skill__mark">@</span>
        <span class="message-skill__name">{{ skill.name }}</span>
        <span v-if="skill.category" class="message-skill__category">
          {{ skill.category }}
        </span>
      </div>
    </div>

    <div v-if="message.role === 'user' && message.warehouse" class="message-warehouse">
      <span class="message-warehouse__icon">
        <img
          :src="knowledgeIcon"
          alt=""
          class="message-warehouse__icon-img"
        />
      </span>
      <span class="message-warehouse__name">{{ message.warehouse.warehouse_name }}</span>
    </div>

    <!-- 如果有结构化内容块 -->
    <template v-if="message.role === 'assistant'">
      <!-- 思考链：统一展示 技术分析 + 工具调用 + 业务思考过程 -->
      <ThinkingChain
        :thinking-blocks="message.thinkingBlocks || []"
        :tool-call-groups="message.toolCallGroups || []"
        :process-text-blocks="message.processTextBlocks || []"
        :is-streaming="isStreaming"
        :is-thinking="isThinking"
        :started-at="message.timestamp"
        :sanitize-and-render="sanitizeAndRender"
      />
      <!-- 正文文本 -->
      <div
        v-if="textContent"
        class="text-section markdown-body"
        data-tts-text
        v-markdown-html="renderedAnswer"
      ></div>
      <div v-if="isStreaming && textContent.trim()" class="answer-progress" role="status" aria-live="polite">
        <span class="answer-progress__loader" aria-hidden="true">
          <span v-for="index in 4" :key="index" class="answer-progress__square"></span>
        </span>
        <span class="answer-progress__text">正在回答</span>
      </div>
    </template>

    <!-- 向后兼容：如果没有结构化内容，使用原来的渲染方式 -->
    <div v-else>
      <!-- 用户消息显示为纯文本 -->
      <div class="user-text-content" v-html="sanitizePlainTextWithEmoji(message.content)"></div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, type Directive } from 'vue'
import { ElMessage } from 'element-plus'
import MarkdownIt from 'markdown-it'
import DOMPurify from 'dompurify'
import ThinkingChain from './ThinkingChain.vue'
import type { Message } from '@/types/chat'
import { convertEmojiToImage } from '@/utils/emojiConverter'
import { useChatStore } from '@/stores/chat'
import { getFileIcon } from '@/utils/fileUtils'
import { normalizeAnswerMarkdown, normalizeStreamingMarkdown } from '@/utils/markdownStream'
import { normalizeStreamingUrls } from '@/utils/markdownUrl'
import { copyText } from '@/utils/copyText'
import knowledgeIcon from '@/assets/icons/chat/icon-chat-knowledge.png'

interface Props {
  message: Message
  isStreaming?: boolean
}

const props = defineProps<Props>()

const messageSkills = computed(() => {
  const skills = props.message.skills?.length
    ? props.message.skills
    : props.message.skill
      ? [props.message.skill]
      : []
  const seen = new Set<string>()
  return skills.filter((skill) => {
    if (!skill?.name || seen.has(skill.name)) {
      return false
    }
    seen.add(skill.name)
    return true
  })
})

// ✅ 获取 chatStore 以监听流式传输状态
const chatStore = useChatStore()

// ✅ 计算当前是否正在流式传输
const isStreaming = computed(() => props.isStreaming ?? chatStore.isStreaming)

const md = new MarkdownIt({
  html: true,
  linkify: true,
  typographer: true,
  breaks: true, // ✅ 新增：支持换行符转换为 <br>
})

md.renderer.rules.table_open = (tokens, index) => {
  let columns = 0
  for (let i = index + 1; i < tokens.length && tokens[i].type !== 'thead_close'; i += 1) {
    if (tokens[i].type === 'th_open') columns += 1
  }
  return `<div class="markdown-table-wrap"><table style="min-width:${columns * 96}px">\n`
}
md.renderer.rules.table_close = () => '</table></div>\n'

const escapeCode = (value: string) => value
  .replace(/&/g, '&amp;')
  .replace(/</g, '&lt;')
  .replace(/>/g, '&gt;')
  .replace(/"/g, '&quot;')
  .replace(/'/g, '&#39;')

const highlightCode = (code: string) => {
  let result = ''
  let cursor = 0
  const tokens = /\/\/[^\n]*|#[^\n]*|"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*'|\b(?:use|pub|public|struct|fn|def|impl|mut|let|const|int|return|async|await|import|export|class|function|interface|type|if|else|true|false|null)\b|\b\d+(?:\.\d+)?\b|\b[A-Za-z_]\w*(?=\()/g
  for (const match of code.matchAll(tokens)) {
    const part = match[0]
    const index = match.index
    const kind = part.startsWith('//') || part.startsWith('#') ? 'comment'
      : part.startsWith('"') || part.startsWith("'") ? 'string'
      : /^\d/.test(part) ? 'number'
      : code[index + part.length] === '(' ? 'function' : 'keyword'
    result += escapeCode(code.slice(cursor, index))
    result += `<span class="code-token--${kind}">${escapeCode(part)}</span>`
    cursor = index + part.length
  }
  return result + escapeCode(code.slice(cursor))
}

md.renderer.rules.fence = (tokens, index, _options, env: { partialLine?: number }) => {
  const token = tokens[index]
  if (token.map?.[0] === env.partialLine) return ''
  const language = token.info.trim().split(/\s+/)[0]?.match(/^[\w.+#-]{1,24}$/)?.[0].toLowerCase() || ''
  const displayLanguage = ({ js: 'JavaScript', ts: 'TypeScript', py: 'Python', python: 'Python', java: 'Java', json: 'JSON', rs: 'Rust', rust: 'Rust' } as Record<string, string>)[language] || language
  const languageLabel = `<span class="markdown-code-language">${displayLanguage}</span>`
  return `<div class="markdown-code-card"><div class="markdown-code-header"><span class="markdown-code-dots" aria-hidden="true"><i></i><i></i><i></i></span>${languageLabel}<button type="button" class="markdown-code-copy" aria-label="复制代码">复制代码</button></div><pre class="code-block"><code>${highlightCode(token.content)}</code></pre></div>\n`
}

// ✅ 修复 URL 中的空格问题 - 在渲染前预处理
const normalizeUrlsInText = (content: string): string => {
  if (!content) return content

  // ✅ 策略1: 处理 Markdown 链接格式 [text](url)
  // 匹配 [任意文本](URL) 格式，URL 可能包含空格
  const markdownLinkRegex = /\[([^\]]+)\]\(([^)]+)\)/g

  let processedContent = content.replace(markdownLinkRegex, (match, text, url) => {
    // 检查 URL 是否包含空格或其他需要编码的字符
    if (url.includes(' ') || url.includes('<') || url.includes('>')) {
      // 对 URL 进行编码处理
      const encodedUrl = encodeURI(url.trim())
      return `[${text}](${encodedUrl})`
    }
    return match
  })

  // ✅ 策略2: 处理纯文本中的 URL（非 Markdown 格式）
  // 匹配 http:// 或 https:// 开头的 URL，直到遇到明显的结束符
  const plainUrlRegex = /(https?:\/\/[^\s<>"'`\])]*[^\s<>"'`\]).,;!?])/g

  processedContent = processedContent.replace(plainUrlRegex, (url) => {
    // 检查 URL 是否包含空格
    if (url.includes(' ')) {
      // 将空格替换为 %20
      return url.replace(/\s+/g, '%20')
    }
    return url
  })

  return processedContent
}

// ✅ 自定义链接渲染规则，让所有链接在新标签页打开
md.renderer.rules.link_open = function (tokens, idx, options, env, self) {
  const token = tokens[idx]

  // 查找 href 属性
  const hrefIndex = token.attrIndex('href')
  if (hrefIndex >= 0) {
    const href = token.attrs![hrefIndex][1]

    // 为所有外部链接添加 target="_blank" 和 rel 属性
    token.attrSet('target', '_blank')
    token.attrSet('rel', 'noopener noreferrer')

    // 可选：为外部链接添加标识类名
    if (href.startsWith('http://') || href.startsWith('https://')) {
      token.attrSet('class', 'external-link')
    }
  }

  return self.renderToken(tokens, idx, options)
}

// 流式响应可能拆开标签，收到结束标签后才显示完整建议。
const processActionTags = (content: string): string => {
  if (!content) return content

  const normalizedContent = content
    .replace(/(<\/action>)[ \t]*(?:\r?\n[ \t]*)+(?=<action\s+cmd="InputChat")/gi, '$1 ')
    .replace(/(<\/action>)[ \t]*>(?=\s|$)/gi, '$1')
    .replace(/(^|\r?\n)[ \t]*\d+[.)、][ \t]*(?=<action\s+cmd="InputChat")/gim, '$1')
  // 匹配 <action cmd="...">text</action> 标签
  const actionRegex = /<action\s+cmd="([^"]*)"\s*>([\s\S]*?)<\/action>|<action(?=[\s>]|$)[\s\S]*$|<a(?:c(?:t(?:i(?:o)?)?)?)?$/gi
  let hasRenderedSuggestion = false

  return normalizedContent.replace(actionRegex, (_match, cmd: string | undefined, text: string | undefined, offset: number) => {
    const label = text?.trim()
    if (cmd === undefined || !label) return ''
    const escapedText = escapeHtml(label)
    if (cmd === 'InputChat') {
      const lineBreak = !hasRenderedSuggestion && normalizedContent.slice(0, offset).trim() ? '\n\n' : ''
      hasRenderedSuggestion = true
      return `${lineBreak}<button type="button" class="action-tag action-tag--clickable" data-action-text="${escapedText}">${escapedText}<span class="action-tag__arrow" aria-hidden="true"></span></button>`
    }
    // 其他 cmd 类型：仅样式区分，不可点击
    return `<span class="action-tag" data-action-cmd="${escapeHtml(cmd)}">${escapedText}</span>`
  })
}

// ✅ 清理并渲染内容，防止样式污染和 XSS 攻击
const sanitizeAndRender = (content: string, streaming = false) => {
  if (!content) return ''

  // ✅ 先修复 URL 中的空格问题
  const processedContent = normalizeStreamingUrls(normalizeStreamingMarkdown(processActionTags(normalizeAnswerMarkdown(content))))

  // 先通过 MarkdownIt 渲染
  const partialLine = streaming && !processedContent.endsWith('\n')
    ? processedContent.split('\n').length - 1
    : undefined
  const rendered = md.render(processedContent, { partialLine })

  // 转换emoji为图片 - 在 Markdown 渲染后进行
  const withEmojiImages = convertEmojiToImage(rendered)

  // 使用 DOMPurify 清理 HTML，只保留安全的标签和属性
  const clean = DOMPurify.sanitize(withEmojiImages, {
    ALLOWED_TAGS: [
      'p',
      'br',
      'strong',
      'em',
      'u',
      's',
      'code',
      'pre',
      'blockquote',
      'h1',
      'h2',
      'h3',
      'h4',
      'h5',
      'h6',
      'hr',
      'del',
      'ul',
      'ol',
      'li',
      'table',
      'thead',
      'tbody',
      'tr',
      'th',
      'td',
      'a',
      'img',
      'i',
      'div',
      'span',
      'button',
    ],
    ALLOWED_ATTR: [
      'href',
      'src',
      'alt',
      'title',
      'class',
      'target',
      'rel',
      'style',
      'crossorigin',
      'id',
      'data-fallback',
      'data-emoji-key',
      'data-action-text',
      'data-action-cmd',
      'role',
      'aria-label',
      'type',
    ],
    FORBID_TAGS: ['script', 'style', 'iframe', 'object', 'embed', 'form', 'input'],
    FORBID_ATTR: ['onload', 'onclick', 'onmouseover'],
  })

  const template = document.createElement('template')
  template.innerHTML = clean
  const suggestions = Array.from(template.content.querySelectorAll<HTMLButtonElement>('.action-tag--clickable'))
  if (suggestions.length) {
    const anchor = suggestions[0].closest('ol, ul') || suggestions[0].closest('p') || suggestions[0]
    const grid = document.createElement('div')
    grid.className = 'suggestion-grid'
    anchor.after(grid)
    suggestions.forEach((button) => grid.append(button))
    template.content.querySelectorAll('p, li, ol, ul').forEach((element) => {
      if (!element.textContent?.trim() && !element.querySelector('img, table, pre')) element.remove()
    })
  }

  return template.innerHTML
}

const escapeHtml = (content: string): string =>
  content
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;')

const sanitizePlainTextWithEmoji = (content: string) => {
  if (!content) return ''

  const withLineBreaks = escapeHtml(content).replace(/\r?\n/g, '<br>')
  const withEmojiImages = convertEmojiToImage(withLineBreaks)

  return DOMPurify.sanitize(withEmojiImages, {
    ALLOWED_TAGS: ['br', 'img', 'span'],
    ALLOWED_ATTR: [
      'src',
      'alt',
      'title',
      'class',
      'data-fallback',
      'data-emoji-key',
      'role',
      'aria-label',
    ],
    FORBID_TAGS: ['script', 'style', 'iframe', 'object', 'embed', 'form', 'input'],
    FORBID_ATTR: ['onload', 'onclick', 'onmouseover'],
  })
}

// ✅ 根据文件扩展名获取对应的图标路径
// ✅ 格式化文件大小
const formatFileSize = (bytes: number): string => {
  if (bytes === 0) return '0 B'
  const k = 1024
  const sizes = ['B', 'KB', 'MB', 'GB']
  const i = Math.floor(Math.log(bytes) / Math.log(k))
  return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i]
}

// ✅ 提取纯文本内容
const textContent = computed(() => {
  const blocks = props.message.contentBlocks
  if (!blocks?.length) return props.message.content
  return blocks
    .filter((block) => block.type === 'text')
    .map((block) => block.content)
    .join('\n\n')
})

const isThinking = computed(() => isStreaming.value)
const renderedAnswer = computed(() => sanitizeAndRender(textContent.value, isStreaming.value))

// 保留已有节点及横向滚动位置，只同步净化后的 HTML 中有变化的内容。
const patchMarkdownChildren = (current: ParentNode, incoming: ParentNode) => {
  const children = Array.from(incoming.childNodes)
  children.forEach((next, index) => {
    const previous = current.childNodes[index]
    if (!previous) {
      current.appendChild(next)
    } else if (!previous.isEqualNode(next)) {
      if (previous instanceof Element && next instanceof Element &&
        previous.tagName === next.tagName && previous.className === next.className &&
        previous.getAttribute('data-action-text') === next.getAttribute('data-action-text')) {
        for (const name of previous.getAttributeNames()) {
          if (!next.hasAttribute(name)) previous.removeAttribute(name)
        }
        for (const { name, value } of Array.from(next.attributes)) {
          if (previous.getAttribute(name) !== value) previous.setAttribute(name, value)
        }
        if (!previous.classList.contains('markdown-code-copy')) patchMarkdownChildren(previous, next)
      } else if (previous.nodeType === Node.TEXT_NODE && next.nodeType === Node.TEXT_NODE) {
        previous.nodeValue = next.nodeValue
      } else {
        current.replaceChild(next, previous)
      }
    }
  })
  while (current.childNodes.length > children.length) current.lastChild?.remove()
}

const updateMarkdown = (el: HTMLElement, html: string) => {
  const template = document.createElement('template')
  template.innerHTML = html
  patchMarkdownChildren(el, template.content)
}

const vMarkdownHtml: Directive<HTMLElement, string> = {
  mounted: (el, { value }) => updateMarkdown(el, value),
  updated: (el, { value, oldValue }) => {
    if (value !== oldValue) updateMarkdown(el, value)
  },
}

// ✅ 定义emit事件
const emit = defineEmits<{
  (e: 'send-message', text: string): void
}>()

// ✅ action 标签点击事件委托
const handleActionClick = async (e: MouseEvent) => {
  const copyButton = (e.target as HTMLElement).closest<HTMLButtonElement>('.markdown-code-copy')
  if (copyButton) {
    const code = copyButton.closest('.markdown-code-card')?.querySelector('pre code')?.textContent
    if (!code) return
    try {
      await copyText(code)
      copyButton.textContent = '已复制'
      window.setTimeout(() => { copyButton.textContent = '复制代码' }, 1500)
    } catch {
      ElMessage.error('当前浏览器无法复制，请手动选中内容复制')
    }
    return
  }
  const el = (e.target as HTMLElement).closest?.('.action-tag--clickable')
  if (el) {
    const text = el.getAttribute('data-action-text')
    if (text) emit('send-message', text)
  }
}
</script>

<style scoped>
.smart-message-renderer {
  width: 100%;
  max-width: 100%;
  overflow-wrap: break-word;
  word-wrap: break-word;
}

/* 文件信息样式 */
.message-files {
  margin-bottom: 12px;
  padding: 8px 0;
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  border-bottom: 1px solid rgba(255, 255, 255, 0.24);
}

.file-info-item {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  background: rgba(255, 255, 255, 0.16);
  border: 1px solid rgba(255, 255, 255, 0.3);
  border-radius: 10px;
  padding: 6px 10px;
  transition: all 0.2s;
}

.file-icon-img {
  width: 24px;
  height: 24px;
  object-fit: contain;
  flex-shrink: 0;
}

.file-info-content {
  display: flex;
  flex-direction: column;
  gap: 2px;
  min-width: 0;
}

.file-name {
  font-weight: 500;
  max-width: 150px;
  overflow: hidden;
  color: #ffffff;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-size: 12px;
  line-height: 1.4;
}

.file-size {
  color: #94a3b8;
  font-size: 11px;
  line-height: 1.3;
}

.message-skills {
  max-width: 100%;
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  margin-bottom: 10px;
}

.message-skill {
  width: fit-content;
  max-width: 100%;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 5px 10px;
  border: 1px solid rgba(255, 255, 255, 0.34);
  border-radius: 999px;
  color: #ffffff;
  background: rgba(255, 255, 255, 0.16);
  font-size: 12px;
  font-weight: 700;
}

.message-skill__mark {
  width: 18px;
  height: 18px;
  display: grid;
  place-items: center;
  border-radius: 50%;
  color: #1d4ed8;
  background: rgba(255, 255, 255, 0.92);
  line-height: 1;
}

.message-skill__name {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.message-skill__category {
  max-width: 120px;
  overflow: hidden;
  padding-left: 6px;
  border-left: 1px solid rgb(37 100 235 / 51%);
  color: #e3e4e5;
  font-weight: 600;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.message-warehouse {
  width: fit-content;
  max-width: 100%;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 4px 10px;
  margin-bottom: 10px;
  border: 1px solid rgba(255, 255, 255, 0.35);
  border-radius: 999px;
  color: rgba(255, 255, 255, 0.92);
  background: rgba(255, 255, 255, 0.12);
  font-size: 12px;
  font-weight: 650;
}

.message-warehouse__icon {
  width: 18px;
  height: 18px;
  display: grid;
  place-items: center;
  flex-shrink: 0;
}

.message-warehouse__icon img {
  display: block;
  filter: brightness(0) invert(1);
}

.message-warehouse__icon-img {
  width: 14px;
  height: 14px;
}

.message-warehouse__name {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.user-text-content {
  color: inherit;
  line-height: 1.5;
  word-break: break-word;
  overflow-wrap: break-word;
}

.loading-dots::after {
  content: '...';
  animation: dots 1.5s steps(4, end) infinite;
}

@keyframes dots {
  0%,
  20% {
    content: '';
  }
  40% {
    content: '.';
  }
  60% {
    content: '..';
  }
  80%,
  100% {
    content: '...';
  }
}

.text-section {
  line-height: 1.8;
  font-size: 17px;
  max-width: 100%;
  overflow-wrap: break-word;
  word-wrap: break-word;
}

.answer-progress {
  --answer-loader-color: #334155;
  --answer-loader-idle-opacity: 0.28;
  --answer-loader-glow: transparent;
  --answer-text-color: #334155;
  display: flex;
  width: fit-content;
  align-items: center;
  gap: 8px;
  margin-top: 10px;
  color: var(--answer-text-color);
  font-size: 15px;
  font-weight: 600;
  line-height: 20px;
}

:global(html[data-theme='dark']) .answer-progress {
  --answer-loader-color: #e0f2fe;
  --answer-loader-idle-opacity: 0.16;
  --answer-loader-glow: rgba(56, 189, 248, 0.85);
  --answer-text-color: #94a3b8;
}

:global(html[data-theme='dark']) .answer-progress__loader {
  grid-template-columns: repeat(2, 6px);
  grid-template-rows: repeat(2, 6px);
}

.answer-progress__loader {
  display: grid;
  grid-template-columns: repeat(2, 5px);
  grid-template-rows: repeat(2, 5px);
  gap: 2px;
  flex-shrink: 0;
}

.answer-progress__square {
  background: var(--answer-loader-color);
  opacity: var(--answer-loader-idle-opacity);
  animation: answer-square-pulse 1.2s linear infinite;
}

.answer-progress__square:nth-child(2) { animation-delay: -0.9s; }
.answer-progress__square:nth-child(4) { animation-delay: -0.6s; }
.answer-progress__square:nth-child(3) { animation-delay: -0.3s; }

@keyframes answer-square-pulse {
  0%, 24% {
    opacity: 1;
    transform: scale(1.2);
    box-shadow: 0 0 8px 1px var(--answer-loader-glow);
  }
  25%, 100% {
    opacity: var(--answer-loader-idle-opacity);
    transform: scale(0.8);
    box-shadow: none;
  }
}

@supports ((background-clip: text) or (-webkit-background-clip: text)) {
  .answer-progress__text {
    background-image: linear-gradient(
      105deg,
      var(--answer-text-color) 38%,
      #fff 50%,
      var(--answer-text-color) 62%
    );
    background-size: 240% 100%;
    -webkit-background-clip: text;
    background-clip: text;
    -webkit-text-fill-color: transparent;
    animation: answer-text-sweep 2s linear infinite;
  }
}

@keyframes answer-text-sweep {
  from { background-position: 100% 0; }
  to { background-position: 0 0; }
}

@media (prefers-reduced-motion: reduce) {
  .answer-progress__square { animation: none; opacity: 0.85; transform: none; }
  .answer-progress__text { animation: none; background: none; -webkit-text-fill-color: currentColor; }
}

/* ✅ 深度选择器：确保 markdown-body 内的所有元素都不会溢出 */
:deep(.markdown-body) {
  max-width: 100%;
  overflow-x: clip;
}

:deep(.markdown-body > *:first-child) {
  margin-top: 0 !important;
}

:deep(.markdown-body > *:last-child) {
  margin-bottom: 0 !important;
}

:deep(.markdown-body *) {
  max-width: 100%;
  box-sizing: border-box;
}

:deep(.markdown-body strong) {
  font-weight: 760;
}

:deep(.markdown-body h1),
:deep(.markdown-body h2),
:deep(.markdown-body h3),
:deep(.markdown-body h4) {
  margin: 1.25em 0 0.5em;
  color: var(--fg-text-main);
  line-height: 1.4;
  font-weight: 700;
}

:deep(.markdown-body h1) { font-size: 1.35em; }
:deep(.markdown-body h2) { font-size: 1.22em; }
:deep(.markdown-body h3) { font-size: 1.1em; }
:deep(.markdown-body h4) { font-size: 1em; }
:deep(.markdown-body h5),
:deep(.markdown-body h6) { margin: 1em 0 0.5em; font-size: 0.95em; }
:deep(.markdown-body p) { margin: 0 0 0.85em; }
:deep(.markdown-body a) { color: var(--fg-accent); text-decoration: underline; text-underline-offset: 3px; }
:deep(.markdown-body del) { color: var(--fg-text-muted); }
:deep(.markdown-body hr) { margin: 1.2em 0; border: 0; border-top: 1px solid var(--app-border); }
:deep(.markdown-body ul),
:deep(.markdown-body ol) { margin: 0.5em 0 1em; padding-left: 1.5em; }
:deep(.markdown-body li + li) { margin-top: 0.3em; }
:deep(.markdown-body li > ul),
:deep(.markdown-body li > ol) { margin: 0.35em 0; }

:deep(.markdown-body .markdown-table-wrap) {
  max-width: 100%;
  margin: 1em 0;
  overflow-x: auto;
  border: 1px solid var(--app-border);
  border-radius: 14px;
  background: #fff;
}

:deep(.markdown-body .markdown-table-wrap table) { width: 100%; table-layout: fixed; border-collapse: collapse; font-size: 0.83em; }
:deep(.markdown-body th),
:deep(.markdown-body td) { padding: 11px 14px; border-bottom: 1px solid var(--app-border); text-align: left; overflow-wrap: break-word; }
:deep(.markdown-body th) { background: #f0eff7; color: #242344; font-weight: 650; }
:deep(.markdown-body tr:last-child td) { border-bottom: 0; }
:deep(.markdown-body tbody tr:hover td) { background: #f7f7fb; }

:deep(.markdown-body .markdown-code-card) {
  max-width: 100%;
  margin: 1em 0;
  overflow: hidden;
  border: 1px solid var(--app-border);
  border-radius: 14px;
  background: #fff;
}

:deep(.markdown-body .markdown-code-header) {
  display: grid;
  grid-template-columns: 1fr auto 1fr;
  align-items: center;
  min-height: 38px;
  padding: 0 12px;
  border-bottom: 1px solid var(--app-border);
  background: #f0eff7;
}

:deep(.markdown-body .markdown-code-dots) { display: flex; gap: 6px; }
:deep(.markdown-body .markdown-code-dots i) { width: 10px; height: 10px; border-radius: 50%; background: #ff5f56; }
:deep(.markdown-body .markdown-code-dots i:nth-child(2)) { background: #ffbd2e; }
:deep(.markdown-body .markdown-code-dots i:nth-child(3)) { background: #27c93f; }
:deep(.markdown-body .markdown-code-language) { grid-column: 2; color: #75809a; font: 11px ui-monospace, SFMono-Regular, Consolas, monospace; }
:deep(.markdown-body .markdown-code-language:empty) { display: none; }
:deep(.markdown-body .markdown-code-copy) {
  grid-column: 3;
  grid-row: 1;
  justify-self: end;
  padding: 3px 8px;
  border: 1px solid var(--app-border);
  border-radius: 7px;
  background: #e7e7f1;
  color: #48516a;
  font-size: 11px;
  font-family: inherit;
  cursor: pointer;
}

:deep(.markdown-body .markdown-code-copy:hover) { color: var(--fg-accent); }

:deep(.markdown-body .markdown-code-card pre) {
  margin: 0;
  padding: 16px;
  overflow-x: auto;
  white-space: pre;
  border: 0;
  border-radius: 0;
  background: #fff;
  color: #242344;
  line-height: 1.6;
  font-size: 0.78em;
}

:deep(.markdown-body .markdown-code-card pre code) { color: inherit; background: transparent; }
:deep(.markdown-body .code-token--keyword) { color: #ed3158; font-weight: 600; }
:deep(.markdown-body .code-token--string) { color: #13845f; }
:deep(.markdown-body .code-token--number),
:deep(.markdown-body .code-token--function) { color: #6156d7; }
:deep(.markdown-body .code-token--comment) { color: #8a91a5; font-style: italic; }

:global(html[data-theme='dark'] .markdown-body .markdown-table-wrap),
:global(html[data-theme='dark'] .markdown-body .markdown-code-card) { background: #0e1424 !important; border-color: #293048; }
:global(html[data-theme='dark'] .markdown-body .markdown-code-header),
:global(html[data-theme='dark'] .markdown-body th) { background: #1b233b !important; color: #f0f2fc; border-color: #293048; }
:global(html[data-theme='dark'] .markdown-body tbody tr) { background: #0e1424 !important; }
:global(html[data-theme='dark'] .markdown-body td) { color: #e8eaf5; border-color: #293048; }
:global(html[data-theme='dark'] .markdown-body tbody tr:hover td) { background: #19223a !important; }
:global(html[data-theme='dark'] .markdown-body .markdown-code-card pre) { background: #0e1424 !important; color: #e8eaf5 !important; border: 0; }
:global(html[data-theme='dark'] .markdown-body .markdown-code-copy) { background: #252e49; color: #e4e8f5; border-color: #35405e; }

:deep(.markdown-body :not(pre) > code) {
  padding: 2px 5px;
  border-radius: 4px;
  background: var(--app-panel-muted);
  font-size: 0.87em;
}

:deep(.markdown-body blockquote) {
  margin: 1em 0;
  padding: 2px 0 2px 14px;
  border-left: 3px solid var(--fg-accent);
  color: var(--fg-text-sub);
}

:deep(.markdown-body pre),
:deep(.markdown-body code),
:deep(.markdown-body table),
:deep(.markdown-body img) {
  max-width: 100%;
}

:deep(img.emoji-image) {
  display: inline-block;
  width: 1em;
  height: 1em;
  margin: 0;
  object-fit: contain;
  vertical-align: -0.12em;
}

:deep(.action-tag--clickable) {
  display: flex;
  align-items: center;
  justify-content: space-between;
  min-width: 0;
  width: 100%;
  cursor: pointer;
  padding: 8px 12px;
  margin: 0;
  border-radius: 12px;
  background: var(--app-panel-muted);
  border: 1px solid var(--app-border);
  color: inherit;
  font-family: inherit;
  font-size: 14px;
  text-align: left;
  transition: background 0.2s ease;
  animation: suggestion-enter 240ms ease-out both;
}

:deep(.suggestion-grid) {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 8px;
  margin: 12px 0;
}

@media (max-width: 640px) {
  :deep(.suggestion-grid) {
    grid-template-columns: 1fr;
  }
}

:deep(.markdown-body li:has(.action-tag--clickable)) {
  list-style: none;
  margin-top: 0;
}

:deep(.markdown-body li:has(.action-tag--clickable) p) {
  margin: 0;
}

:deep(.markdown-body ol:has(> li .action-tag--clickable)),
:deep(.markdown-body ul:has(> li .action-tag--clickable)) {
  margin: 0;
  padding-left: 0;
}

:deep(.action-tag--clickable:hover) {
  background: var(--app-hover);
}

@keyframes suggestion-enter {
  from { opacity: 0; transform: translateY(5px); }
  to { opacity: 1; transform: translateY(0); }
}

@media (prefers-reduced-motion: reduce) {
  :deep(.action-tag--clickable) { animation: none; }
}

:deep(.action-tag__arrow) {
  width: 7px;
  height: 7px;
  margin-left: 7px;
  border-top: 1.5px solid currentColor;
  border-right: 1.5px solid currentColor;
  transform: rotate(45deg);
}

:deep(.action-tag--clickable:focus-visible) {
  outline: 2px solid var(--app-primary);
  outline-offset: 2px;
  border-radius: 2px;
}
</style>
