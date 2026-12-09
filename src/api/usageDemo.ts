import type { UsageDay, UsageDetail, UsageDetailItem, UsageMe, UsageModel, UsageOverview, UsageRange, UsageRank, UsageSort, UsageSummary, UsageTotals, UsageUser } from './usage'

const names = ['张三', '李四', '王五', '赵六', '陈敏', '刘洋', '周宁', '吴静']
const users = names.map((username, index) => ({
  usr: `32010019900101${String(index + 1).padStart(4, '0')}`,
  username,
}))
const models = ['Qwen3.5-397B-A17B', 'GAPro-Qwen3.5-397B', 'Qwen3-32B']
const dateString = (date: Date) => [date.getFullYear(), String(date.getMonth() + 1).padStart(2, '0'), String(date.getDate()).padStart(2, '0')].join('-')
const records: UsageDetailItem[] = []
const today = new Date()

for (let dayOffset = 0; dayOffset < 365; dayOffset++) {
  const day = new Date(today)
  day.setDate(day.getDate() - dayOffset)
  for (let userIndex = 0; userIndex < users.length; userIndex++) {
    const user = users[userIndex]!
    const count =
      dayOffset < 30
        ? (dayOffset + userIndex * 2) % 4
        : (dayOffset * 3 + userIndex * 5 + Math.floor(dayOffset / 7)) % 5 === 0
          ? 0
          : ((dayOffset + userIndex * 2) % 4) + ((dayOffset + userIndex) % 2)
    for (let item = 0; item < count; item++) {
      const prompt_tokens = 850 + ((dayOffset * 173 + userIndex * 337 + item * 593) % 4600)
      const completion_tokens = 240 + ((dayOffset * 97 + userIndex * 211 + item * 307) % 1500)
      records.push({
        id: records.length + 1,
        ...user,
        session_id: `demo-${dayOffset}-${userIndex}-${item}`,
        model: models[(userIndex + item) % models.length]!,
        prompt_tokens,
        completion_tokens,
        cached_tokens: Math.floor(prompt_tokens * 0.12),
        total_tokens: prompt_tokens + completion_tokens,
        llm_calls: 1 + (item % 3),
        tool_calls: (userIndex + item) % 4,
        elapsed_ms: 1600 + prompt_tokens * 2,
        source: 'api',
        created_at: `${dateString(day)} ${String(9 + item * 2).padStart(2, '0')}:18:30`,
      })
    }
  }
}

const inRange = (range: UsageRange) =>
  records.filter((item) => item.created_at.slice(0, 10) >= range.start_date && item.created_at.slice(0, 10) <= range.end_date)

const totals = (items: UsageDetailItem[]): UsageTotals => {
  const sum = (field: 'prompt_tokens' | 'completion_tokens' | 'cached_tokens' | 'total_tokens' | 'llm_calls' | 'tool_calls' | 'elapsed_ms') =>
    items.reduce((value, item) => value + item[field], 0)
  return {
    requests: items.length,
    prompt_tokens: sum('prompt_tokens'),
    completion_tokens: sum('completion_tokens'),
    cached_tokens: sum('cached_tokens'),
    total_tokens: sum('total_tokens'),
    llm_calls: sum('llm_calls'),
    tool_calls: sum('tool_calls'),
    elapsed_ms: sum('elapsed_ms'),
    users: new Set(items.map((item) => item.usr)).size,
    avg_tokens_per_request: items.length ? Math.round(sum('total_tokens') / items.length) : 0,
    last_active_at: items.length ? items[0]!.created_at : null,
  }
}

const byDay = (items: UsageDetailItem[]): UsageDay[] =>
  [...new Set(items.map((item) => item.created_at.slice(0, 10)))].sort().map((day) => {
    const total = totals(items.filter((item) => item.created_at.startsWith(day)))
    return { day, requests: total.requests, prompt_tokens: total.prompt_tokens, completion_tokens: total.completion_tokens, total_tokens: total.total_tokens }
  })

const byModel = (items: UsageDetailItem[]): UsageModel[] =>
  [...new Set(items.map((item) => item.model))].map((model) => {
    const total = totals(items.filter((item) => item.model === model))
    return { model, requests: total.requests, total_tokens: total.total_tokens, prompt_tokens: total.prompt_tokens, completion_tokens: total.completion_tokens }
  })

const byUser = (items: UsageDetailItem[]): UsageUser[] =>
  [...new Set(items.map((item) => item.usr))].map((usr) => {
    const own = items.filter((item) => item.usr === usr)
    const total = totals(own)
    return { usr, username: own[0]!.username, ...total }
  })

const rankUsers = (items: UsageDetailItem[], by: UsageSort): UsageRank[] => {
  const sorted = byUser(items).sort((a, b) => b[by] - a[by])
  return sorted.map((user, index) => ({
    rank: sorted.findIndex((item) => item[by] === user[by]) + 1,
    usr: user.usr,
    username: user.username,
    value: user[by],
    requests: user.requests,
    total_tokens: user.total_tokens,
  }))
}

export const usageDemoApi = {
  async me(params: UsageRange & { usr: string; username?: string }): Promise<UsageMe> {
    const all = inRange(params)
    const own = all.filter((item) => item.usr === params.usr)
    const ranking = rankUsers(all, 'total_tokens')
    const position = ranking.find((item) => item.usr === params.usr)
    return {
      ...params,
      username: params.username || '演示用户',
      totals: totals(own),
      rank: position ? { rank: position.rank, total_users: ranking.length, value: position.value, percentile: Math.round((ranking.length - position.rank) / ranking.length * 1000) / 10 } : null,
      by_day: byDay(own),
      by_model: byModel(own),
    }
  },
  async overview(params: UsageRange): Promise<UsageOverview> {
    const items = inRange(params)
    return { ...params, totals: totals(items), by_day: byDay(items), by_model: byModel(items), top_users: rankUsers(items, 'total_tokens').slice(0, 5) }
  },
  async summary(params: UsageRange & { keyword?: string; by: UsageSort; limit: number; offset: number }): Promise<UsageSummary> {
    const keyword = params.keyword?.trim() || ''
    const items = inRange(params).filter((item) => !keyword || item.usr.includes(keyword) || item.username.includes(keyword))
    return { ...params, by: params.by, limit: params.limit, offset: params.offset, totals: totals(items), items: byUser(items).sort((a, b) => b[params.by] - a[params.by]).slice(params.offset, params.offset + params.limit) }
  },
  async ranking(params: UsageRange & { by: UsageSort; limit: number }): Promise<{ items: UsageRank[] }> {
    return { items: rankUsers(inRange(params), params.by).slice(0, params.limit) }
  },
  async detail(params: UsageRange & { usr: string; page: number; page_size: number }): Promise<UsageDetail> {
    const items = inRange(params).filter((item) => item.usr === params.usr)
    return { total: items.length, page: params.page, page_size: params.page_size, items: items.slice((params.page - 1) * params.page_size, params.page * params.page_size) }
  },
}
