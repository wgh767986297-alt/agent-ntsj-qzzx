use serde::{Deserialize, Serialize};
use std::{fs, path::PathBuf};
use tauri::{AppHandle, Manager};

#[derive(Clone, Serialize, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct Position {
    pub x: i32,
    pub y: i32,
}

#[derive(Clone, Serialize, Deserialize)]
#[serde(default, rename_all = "camelCase")]
pub struct PetSettings {
    pub target_url: String,
    pub browser_type: String,
    pub custom_browser_path: String,
    pub allow_http_origin: String,
    pub window_mode: String,
    pub pet_scale: f64,
    pub auto_start: bool,
    pub last_position: Option<Position>,
}

impl Default for PetSettings {
    fn default() -> Self {
        Self {
            target_url: "https://10.36.9.182:860".into(),
            browser_type: "system".into(),
            custom_browser_path: String::new(),
            allow_http_origin: String::new(),
            window_mode: "float".into(),
            pet_scale: 1.0,
            auto_start: true,
            last_position: None,
        }
    }
}

fn file_path(app: &AppHandle) -> Result<PathBuf, String> {
    let dir = app.path().app_config_dir().map_err(|e| e.to_string())?;
    fs::create_dir_all(&dir).map_err(|e| e.to_string())?;
    Ok(dir.join("settings.json"))
}

pub fn load(app: &AppHandle) -> PetSettings {
    file_path(app)
        .ok()
        .and_then(|path| fs::read_to_string(path).ok())
        .and_then(|data| serde_json::from_str(&data).ok())
        .unwrap_or_default()
}

pub fn save(app: &AppHandle, settings: &PetSettings) -> Result<(), String> {
    crate::browser::validate_settings(settings)?;
    let path = file_path(app)?;
    let data = serde_json::to_vec_pretty(settings).map_err(|e| e.to_string())?;
    fs::write(&path, data).map_err(|e| e.to_string())
}
