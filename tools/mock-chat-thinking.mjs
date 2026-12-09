import { readFile } from 'node:fs/promises'
import { setTimeout as delay } from 'node:timers/promises'
import { fileURLToPath } from 'node:url'
import vue from '@vitejs/plugin-vue'
import { build, preview } from 'vite'

const url = 'http://127.0.0.1:5180'
const fixture = JSON.parse(await readFile(new URL('./fixtures/chat-thinking.json', import.meta.url), 'utf8'))
const day = 24 * 60 * 60 * 1000
const markdownAnswer = await readFile(new URL('./fixtures/markdown-demo.md', import.meta.url), 'utf8')
const historySamples = [
  [0, 'Markdown 排版演示', '展示一份带标题、清单、表格和代码的汇总。', markdownAnswer],
  [0, '周末未归档巡查记录汇总', '帮我汇总周末还没归档的巡查记录。', '周末共有 3 条记录待归档。2 条缺现场照片，1 条需补充处理结果。'],
  [0, '值班交接事项梳理', '需要给接班人员交代哪些事项？', '请确认待回访点位、重点时段和联系人，并在交接表里标明负责人。'],
  [1, '巡查回访记录整理', '帮我整理昨天的巡查回访记录。', '已完成 4 个点位的回访，其中 1 个仍需复查。建议注明下一次复查时间。'],
  [4, '社区走访文书要点', '走访记录一般应该填哪些内容？', '记录走访时间、地点、沟通事项和后续安排。涉及个人信息时仅填写工作所需内容。'],
  [12, '每周工作简报提纲', '帮我列一份本周简报提纲。', '可以按工作进展、待协调问题和下周安排组织。每项注明负责人及预计完成时间。'],
]
const mockHistory = new Map(historySamples.map(([daysAgo, title, question, answer], index) => {
  const sessionId = `mock-history-${index + 1}`
  const timestamp = Date.now() - daysAgo * day - index * 60_000
  const content = JSON.stringify([
    { id: `${sessionId}-question`, role: 'user', content: question, timestamp },
    { id: `${sessionId}-answer`, role: 'assistant', content: answer, timestamp },
  ])
  return [sessionId, { sessionId, title, content, create_time: timestamp, update_time: timestamp }]
}))

const entry = `<!doctype html><meta charset="utf-8"><title>思考流程演示</title><script>
localStorage.setItem('auth_token', 'mock-thinking-preview')
localStorage.setItem('user_account', 'mock-preview')
localStorage.setItem('user_profile', JSON.stringify({ name: '演示账号' }))
localStorage.setItem('desktop_pet_link_enabled', 'false')
location.replace('/')
</script>`

const replies = new Map([
  ['/chatApi/check_behavior', { is_sensitive: false, message: '' }],
  ['/chatApi/abort', { status: 'success' }],
  ['/chatApi/model_list', { status: 'success', data: [{ name: '演示通用模型' }, { name: '演示深度推理模型' }] }],
  ['/chatApi/knowledge/warehouse/list', { data: [] }],
  ['/serverApi/skill_list', { status: 'succeed', data: { list: [], total: 0 } }],
])

const historyRoutes = new Set(['/selectByIdMsg', '/insertMsg', '/updateMsg', '/deleteLogicMsg'])

async function handleHistory(req, res, route) {
  res.setHeader('Content-Type', 'application/json; charset=utf-8')
  try {
    let body = ''
    for await (const chunk of req.setEncoding('utf8')) body += chunk
    const { sessionId, title, content, limit } = JSON.parse(body)
    if (route === '/selectByIdMsg') {
      const records = sessionId ? [mockHistory.get(sessionId)].filter(Boolean) : [...mockHistory.values()]
      records.sort((a, b) => b.update_time - a.update_time)
      res.end(JSON.stringify({ status: 'succeed', data: records.slice(0, limit) }))
      return
    }
    if (route === '/deleteLogicMsg') {
      mockHistory.delete(sessionId)
    } else {
      const now = Date.now()
      mockHistory.set(sessionId, {
        sessionId,
        title,
        content,
        create_time: mockHistory.get(sessionId)?.create_time ?? now,
        update_time: now,
      })
    }
    res.end(JSON.stringify({ status: 'succeed' }))
  } catch {
    res.statusCode = 400
    res.end(JSON.stringify({ status: 'error', message: '无效的演示请求' }))
  }
}

async function streamThinking(res) {
  const connection = new AbortController()
  res.once('close', () => connection.abort())
  res.writeHead(200, {
    'Content-Type': 'text/event-stream; charset=utf-8',
    'Cache-Control': 'no-cache',
  })
  res.flushHeaders()
  try {
    for (const { delayMs, event } of fixture) {
      await delay(delayMs, undefined, { signal: connection.signal })
      res.write(`data: ${typeof event === 'string' ? event : JSON.stringify(event)}\n\n`)
    }
    res.end()
  } catch (error) {
    if (!connection.signal.aborted) res.destroy(error)
  }
}

const config = {
  configFile: false,
  envFile: false,
  envPrefix: 'QZZX_MOCK_PUBLIC_',
  root: fileURLToPath(new URL('../', import.meta.url)),
  cacheDir: 'node_modules/.vite-mock-chat-thinking',
  resolve: { alias: { '@': fileURLToPath(new URL('../src', import.meta.url)) } },
  build: {
    outDir: 'node_modules/.cache/qzzx-mock-chat-thinking',
    emptyOutDir: true,
  },
  logLevel: 'warn',
  preview: {
    host: '127.0.0.1',
    port: 5180,
    strictPort: true,
    headers: { 'Content-Security-Policy': "connect-src 'self'" },
  },
  plugins: [
    vue({ template: { compilerOptions: { isCustomElement: (tag) => tag === 'micro-app' } } }),
    {
      name: 'mock-thinking-preview',
      transformIndexHtml(html) {
        return html.replace(/<link\b[^>]*\bhref="https:\/\/[^"]+"[^>]*>\s*/g, '')
      },
      configurePreviewServer(vite) {
        vite.middlewares.use((req, res, next) => {
          const path = new URL(req.url, url).pathname
          if (path === '/__mock/entry') {
            res.setHeader('Content-Type', 'text/html; charset=utf-8')
            res.end(entry)
          } else if (req.method === 'POST' && path === '/chatApi/chat') {
            req.resume()
            void streamThinking(res)
          } else if (req.method === 'POST' && path.startsWith('/serverApi/') && historyRoutes.has(path.slice('/serverApi'.length))) {
            void handleHistory(req, res, path.slice('/serverApi'.length))
          } else if (replies.has(path)) {
            req.resume()
            res.setHeader('Content-Type', 'application/json; charset=utf-8')
            res.end(JSON.stringify(replies.get(path)))
          } else {
            next()
          }
        })
      },
    },
  ],
}

await build(config)
await preview(config)
console.log(`思考流程演示：${url}/__mock/entry`)
console.log('发送“汇总周末未归档巡查记录”即可播放，约 16 秒。')
