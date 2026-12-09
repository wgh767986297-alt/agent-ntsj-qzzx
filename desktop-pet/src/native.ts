import { invoke } from '@tauri-apps/api/core'
import type { ModeResult, PetAction, PetSettings } from './types'

export const native = {
  petReady: () => invoke<void>('pet_ready'),
  getPetAction: () => invoke<PetAction | null>('get_pet_action'),
  setPetAction: (action: PetAction | null) => invoke<void>('set_pet_action', { action }),
  getSettings: () => invoke<PetSettings>('get_settings'),
  saveSettings: (settings: PetSettings) => invoke<PetSettings>('save_settings', { settings }),
  openProject: () => invoke<void>('open_project'),
  chooseBrowser: () => invoke<string | null>('choose_browser'),
  showPetMenu: () => invoke<void>('show_pet_menu'),
  hidePetMenu: () => invoke<void>('hide_pet_menu'),
  runMenuAction: (action: 'open' | 'settings' | 'desktop' | 'float' | 'hide' | 'exit') => invoke<void>('run_menu_action', { action }),
  setMode: (mode: 'desktop' | 'float') => invoke<ModeResult>('set_mode', { mode }),
  setScale: (scale: number) => invoke<void>('set_scale', { scale }),
  savePosition: () => invoke<void>('save_position'),
  showSettings: () => invoke<void>('show_settings'),
}
