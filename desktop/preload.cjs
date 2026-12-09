const { contextBridge, ipcRenderer } = require('electron')

contextBridge.exposeInMainWorld('pet', {
  openChat: () => ipcRenderer.invoke('open-chat'),
  openMenu: () => ipcRenderer.send('open-menu'),
  getSettings: () => ipcRenderer.invoke('get-settings'),
  saveSettings: (settings) => ipcRenderer.invoke('save-settings', settings),
  chooseBrowser: () => ipcRenderer.invoke('choose-browser'),
  closeSettings: () => ipcRenderer.send('close-settings'),
})
