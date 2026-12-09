import { agentSkillApi } from '@/api/agentSkills'

export interface SkillApiItem {
  name: string
  description?: string
  category?: string
}

let cachedSkills: SkillApiItem[] | null = null
let preloadPromise: Promise<SkillApiItem[]> | null = null

export const preloadSkillsCache = async (): Promise<SkillApiItem[]> => {
  if (cachedSkills) return cachedSkills
  if (preloadPromise) return preloadPromise

  preloadPromise = agentSkillApi
    .listAll()
    .then((skills) => {
      cachedSkills = skills
      return cachedSkills
    })
    .catch((error) => {
      cachedSkills = null
      throw error
    })
    .finally(() => {
      preloadPromise = null
    })

  return preloadPromise
}

export const invalidateSkillsCache = () => {
  cachedSkills = null
  preloadPromise = null
}

export const searchCachedSkills = async (query: string): Promise<SkillApiItem[]> => {
  const skills = await preloadSkillsCache()
  const normalizedQuery = query.trim().toLowerCase()

  return skills
    .filter(
      (skill) =>
        !normalizedQuery ||
        skill.name.toLowerCase().includes(normalizedQuery) ||
        skill.description?.toLowerCase().includes(normalizedQuery) ||
        skill.category?.toLowerCase().includes(normalizedQuery),
    )
}

export const getCachedSkillItems = (): SkillApiItem[] => cachedSkills || []
