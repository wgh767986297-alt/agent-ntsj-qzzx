mod browser;
mod desktop;
mod pet_bridge;
mod settings;
mod updater;

use serde::Serialize;
use std::{
    sync::{Mutex, Once},
    time::{Duration, Instant},
};
use tauri::{
    menu::{Menu, MenuItemBuilder, PredefinedMenuItem},
    tray::TrayIconBuilder,
    AppHandle, Emitter, LogicalSize, Manager, PhysicalPosition, WebviewWindow,
};
use tauri_plugin_autostart::ManagerExt;

use settings::{PetSettings, Position};

struct AppState {
    bridge_start: Once,
    selected_action: Mutex<Option<String>>,
    settings: Mutex<Option<PetSettings>>,
    last_open: Mutex<Option<Instant>>,
}

#[derive(Serialize)]
#[serde(rename_all = "camelCase")]
struct ModeResult {
    mode: String,
    desktop_attached: bool,
    message: String,
}

fn ensure_settings<'a>(app: &AppHandle, guard: &'a mut Option<PetSettings>) -> &'a mut PetSettings {
    guard.get_or_insert_with(|| settings::load(app))
}

fn with_settings<R>(app: &AppHandle, f: impl FnOnce(&PetSettings) -> R) -> Result<R, String> {
    let state = app.state::<AppState>();
    let mut guard = state
        .settings
        .lock()
        .map_err(|_| "配置暂不可用".to_string())?;
    let current = ensure_settings(app, &mut guard);
    Ok(f(current))
}

fn update_settings(
    app: &AppHandle,
    update: impl FnOnce(&mut PetSettings),
) -> Result<PetSettings, String> {
    update_settings_with_event(app, update, true)
}

fn update_settings_with_event(
    app: &AppHandle,
    update: impl FnOnce(&mut PetSettings),
    emit_event: bool,
) -> Result<PetSettings, String> {
    let state = app.state::<AppState>();
    let mut guard = state
        .settings
        .lock()
        .map_err(|_| "配置暂不可用".to_string())?;
    let mut next = ensure_settings(app, &mut guard).clone();
    update(&mut next);
    settings::save(app, &next)?;
    *guard = Some(next.clone());
    if emit_event {
        let _ = app.emit("pet-settings-changed", &next);
    }
    Ok(next)
}

fn apply_scale(window: &WebviewWindow, scale: f64) -> Result<(), String> {
    let size = (180.0 * scale).round();
    window
        .set_size(LogicalSize::new(size, size))
        .map_err(|e| e.to_string())
}

fn show_floating(window: &WebviewWindow) -> Result<(), String> {
    desktop::detach(window)?;
    window.set_decorations(false).map_err(|error| error.to_string())?;
    window.set_shadow(false).map_err(|error| error.to_string())?;
    window.set_always_on_top(true).map_err(|error| error.to_string())?;
    window.show().map_err(|error| error.to_string())?;
    #[cfg(windows)]
    desktop::pin(window)?;
    Ok(())
}

fn apply_mode(window: &WebviewWindow, mode: &str) -> Result<ModeResult, String> {
    window.hide().map_err(|error| error.to_string())?;
    window.set_decorations(false).map_err(|error| error.to_string())?;
    window.set_shadow(false).map_err(|error| error.to_string())?;
    let floating = mode == "float";
    if floating {
        show_floating(window)?;
        return Ok(ModeResult {
            mode: "float".into(),
            desktop_attached: false,
            message: "悬浮置顶模式".into(),
        });
    }

    window.set_always_on_top(false).map_err(|e| e.to_string())?;
    match desktop::attach(window) {
        Ok(()) => {
            window.show().map_err(|e| e.to_string())?;
            Ok(ModeResult {
                mode: "desktop".into(),
                desktop_attached: true,
                message: "已挂载到 Windows 桌面层".into(),
            })
        }
        Err(attach_error) => {
            show_floating(window).map_err(|error| {
                format!("桌面层挂载失败：{attach_error}；恢复悬浮窗口失败：{error}")
            })?;
            Ok(ModeResult {
                mode: "float".into(),
                desktop_attached: false,
                message: format!("桌面层不可用，已回退悬浮模式：{attach_error}"),
            })
        }
    }
}

#[tauri::command]
fn pet_ready(app: AppHandle, window: WebviewWindow) -> Result<(), String> {
    if window.label() != "pet" {
        return Err("无效的桌宠窗口".into());
    }
    let mode = with_settings(&app, |current| current.window_mode.clone())?;
    let result = apply_mode(&window, &mode).or_else(|_| apply_mode(&window, "float"))?;
    if result.mode != mode {
        update_settings(&app, |current| current.window_mode = result.mode)?;
    }
    app.state::<AppState>()
        .bridge_start
        .call_once(|| pet_bridge::start(app.clone()));
    Ok(())
}

fn open_project_inner(app: &AppHandle) -> Result<(), String> {
    let state = app.state::<AppState>();
    let mut last = state
        .last_open
        .lock()
        .map_err(|_| "浏览器正在启动".to_string())?;
    if last.is_some_and(|time| time.elapsed() < Duration::from_millis(900)) {
        return Ok(());
    }
    let current = with_settings(app, Clone::clone)?;
    browser::open(&current)?;
    *last = Some(Instant::now());
    Ok(())
}

fn show_settings_inner(app: &AppHandle) -> Result<(), String> {
    let window = app.get_webview_window("settings").ok_or("设置窗口不可用")?;
    window.show().map_err(|e| e.to_string())?;
    window.set_focus().map_err(|e| e.to_string())
}

fn hide_menu_inner(app: &AppHandle) {
    if let Some(window) = app.get_webview_window("menu") {
        let _ = window.hide();
    }
}

fn show_pet_menu_inner(app: &AppHandle) -> Result<(), String> {
    let pet = app.get_webview_window("pet").ok_or("宠物窗口不可用")?;
    let menu = app.get_webview_window("menu").ok_or("菜单窗口不可用")?;
    let pet_position = pet.outer_position().map_err(|e| e.to_string())?;
    let pet_size = pet.outer_size().map_err(|e| e.to_string())?;
    let menu_size = menu.outer_size().map_err(|e| e.to_string())?;
    let monitor = pet
        .current_monitor()
        .map_err(|e| e.to_string())?
        .or_else(|| pet.primary_monitor().ok().flatten())
        .ok_or("无法获取显示器信息")?;
    let origin = monitor.position();
    let size = monitor.size();
    let right = pet_position.x + pet_size.width as i32 + 8;
    let left = pet_position.x - menu_size.width as i32 - 8;
    let x = if right + menu_size.width as i32 <= origin.x + size.width as i32 {
        right
    } else {
        left.max(origin.x + 8)
    };
    let max_y = origin.y + size.height as i32 - menu_size.height as i32 - 8;
    let y = pet_position.y.clamp(origin.y + 8, max_y.max(origin.y + 8));
    menu.set_position(PhysicalPosition::new(x, y))
        .map_err(|e| e.to_string())?;
    menu.show().map_err(|e| e.to_string())?;
    menu.set_focus().map_err(|e| e.to_string())
}

fn set_mode_inner(app: &AppHandle, mode: &str) -> Result<ModeResult, String> {
    if mode != "desktop" && mode != "float" {
        return Err("未知窗口模式".into());
    }
    let window = app.get_webview_window("pet").ok_or("宠物窗口不可用")?;
    let result = apply_mode(&window, mode)?;
    update_settings(app, |settings| settings.window_mode = result.mode.clone())?;
    Ok(result)
}

#[tauri::command]
fn get_settings(app: AppHandle) -> Result<PetSettings, String> {
    let mut current = with_settings(&app, Clone::clone)?;
    if let Ok(enabled) = app.autolaunch().is_enabled() {
        current.auto_start = enabled;
    }
    Ok(current)
}

#[tauri::command]
fn save_settings(app: AppHandle, settings: PetSettings) -> Result<PetSettings, String> {
    let old = with_settings(&app, Clone::clone)?;
    let mut next = update_settings(&app, |current| {
        let last_position = current.last_position.clone();
        *current = settings;
        current.last_position = last_position;
    })?;
    if let Some(window) = app.get_webview_window("pet") {
        let applied = apply_scale(&window, next.pet_scale)
            .and_then(|_| apply_mode(&window, &next.window_mode));
        let mode_result = match applied {
            Ok(result) => result,
            Err(error) => {
                let _ = apply_mode(&window, "float");
                let _ = window.show();
                let _ = update_settings(&app, |current| *current = old.clone());
                return Err(error);
            }
        };
        if next.window_mode != mode_result.mode {
            next = update_settings(&app, |current| {
                current.window_mode = mode_result.mode.clone()
            })?;
        }
    }
    let auto_start_result = if next.auto_start {
        app.autolaunch().enable()
    } else {
        app.autolaunch().disable()
    };
    if let Err(error) = auto_start_result {
        let _ = update_settings(&app, |current| *current = old.clone());
        return Err(format!("开机自启设置失败：{error}"));
    }
    Ok(next)
}

#[tauri::command]
fn open_project(app: AppHandle) -> Result<(), String> {
    open_project_inner(&app)
}

#[tauri::command]
fn choose_browser() -> Option<String> {
    rfd::FileDialog::new()
        .add_filter("浏览器程序", &["exe"])
        .pick_file()
        .map(|path| path.to_string_lossy().into_owned())
}

#[tauri::command]
fn set_mode(app: AppHandle, mode: String) -> Result<ModeResult, String> {
    set_mode_inner(&app, &mode)
}

#[tauri::command]
fn set_scale(app: AppHandle, scale: f64) -> Result<(), String> {
    if ![0.8, 1.0, 1.2, 1.5].contains(&scale) {
        return Err("宠物大小无效".into());
    }
    let window = app.get_webview_window("pet").ok_or("宠物窗口不可用")?;
    apply_scale(&window, scale)?;
    update_settings(&app, |settings| settings.pet_scale = scale)?;
    Ok(())
}

#[tauri::command]
fn save_position(app: AppHandle) -> Result<(), String> {
    let window = app.get_webview_window("pet").ok_or("宠物窗口不可用")?;
    let position = window.outer_position().map_err(|e| e.to_string())?;
    update_settings_with_event(
        &app,
        |settings| {
            settings.last_position = Some(Position {
                x: position.x,
                y: position.y,
            })
        },
        false,
    )?;
    Ok(())
}

#[tauri::command]
fn show_settings(app: AppHandle) -> Result<(), String> {
    show_settings_inner(&app)
}

fn make_menu(app: &AppHandle, tray: bool) -> tauri::Result<Menu<tauri::Wry>> {
    let show = MenuItemBuilder::with_id("show", "显示或隐藏桌宠").build(app)?;
    let open = MenuItemBuilder::with_id("open", "打开问答系统").build(app)?;
    let desktop = MenuItemBuilder::with_id("desktop", "桌面模式").build(app)?;
    let float = MenuItemBuilder::with_id("float", "悬浮置顶模式").build(app)?;
    let settings = MenuItemBuilder::with_id("settings", "桌宠设置...").build(app)?;
    let exit = MenuItemBuilder::with_id("exit", "退出").build(app)?;
    let sep = PredefinedMenuItem::separator(app)?;
    if tray {
        Menu::with_items(
            app,
            &[&show, &open, &sep, &desktop, &float, &settings, &exit],
        )
    } else {
        Menu::with_items(
            app,
            &[&open, &sep, &desktop, &float, &settings, &show, &exit],
        )
    }
}

#[tauri::command]
fn show_pet_menu(app: AppHandle, window: WebviewWindow) -> Result<(), String> {
    let _ = window;
    show_pet_menu_inner(&app)
}

#[tauri::command]
fn hide_pet_menu(app: AppHandle) {
    hide_menu_inner(&app);
}

#[tauri::command]
fn get_pet_action(app: AppHandle) -> Result<Option<String>, String> {
    app.state::<AppState>().selected_action.lock()
        .map(|value| value.clone()).map_err(|_| "动作状态暂不可用".into())
}

#[tauri::command]
fn set_pet_action(app: AppHandle, action: Option<String>) -> Result<(), String> {
    if let Some(value) = action.as_deref() {
        if !matches!(value, "idle" | "greeting" | "explaining" | "thinking") {
            return Err("未知桌宠动作".into());
        }
    }
    {
        let state = app.state::<AppState>();
        let mut selected = state.selected_action.lock().map_err(|_| "动作状态暂不可用")?;
        *selected = action.clone();
    }
    app.emit("pet-action-changed", &action).map_err(|error| error.to_string())?;
    hide_menu_inner(&app);
    Ok(())
}

#[tauri::command]
fn run_menu_action(app: AppHandle, action: String) -> Result<(), String> {
    let result = match action.as_str() {
        "open" => open_project_inner(&app),
        "settings" => show_settings_inner(&app),
        "desktop" | "float" => set_mode_inner(&app, &action).map(|_| ()),
        "hide" => app
            .get_webview_window("pet")
            .ok_or_else(|| "宠物窗口不可用".to_string())?
            .hide()
            .map_err(|error| error.to_string()),
        "exit" => {
            app.exit(0);
            Ok(())
        }
        _ => Err("未知菜单操作".into()),
    };
    if result.is_ok() {
        hide_menu_inner(&app);
    }
    result
}

fn handle_menu(app: &AppHandle, id: &str) {
    let result = match id {
        "open" => open_project_inner(app),
        "settings" => show_settings_inner(app),
        "desktop" | "float" => set_mode_inner(app, id).map(|_| ()),
        "show" => {
            if let Some(window) = app.get_webview_window("pet") {
                if window.is_visible().unwrap_or(false) {
                    window.hide().map_err(|error| error.to_string())
                } else {
                    window.show().map_err(|error| error.to_string())
                }
            } else {
                Err("宠物窗口不可用".into())
            }
        }
        "exit" => {
            app.exit(0);
            Ok(())
        }
        _ => Ok(()),
    };
    if let Err(message) = result {
        let _ = app.emit("pet-error", &message);
        rfd::MessageDialog::new()
            .set_level(rfd::MessageLevel::Error)
            .set_title("桌宠操作失败")
            .set_description(&message)
            .show();
    }
}

pub fn run() {
    tauri::Builder::default()
        .plugin(tauri_plugin_single_instance::init(|app, _args, _cwd| {
            if let Some(window) = app.get_webview_window("pet") {
                let _ = window.show();
            }
        }))
        .plugin(tauri_plugin_deep_link::init())
        .plugin(tauri_plugin_updater::Builder::new().build())
        .plugin(
            tauri_plugin_autostart::Builder::new()
                .app_name("情指助手桌宠")
                .build(),
        )
        .manage(AppState {
            bridge_start: Once::new(),
            selected_action: Mutex::new(None),
            settings: Mutex::new(None),
            last_open: Mutex::new(None),
        })
        .setup(|app| {
            let handle = app.handle().clone();
            let settings = with_settings(&handle, Clone::clone)?;
            if settings.auto_start {
                if let Err(error) = handle.autolaunch().enable() {
                    let _ = app.emit("pet-error", format!("默认开机自启设置失败：{error}"));
                }
            }
            if let Some(window) = app.get_webview_window("pet") {
                let _ = apply_scale(&window, settings.pet_scale);
                let visible_position = settings.last_position.filter(|position| {
                    window.available_monitors().is_ok_and(|monitors| {
                        monitors.iter().any(|monitor| {
                            let origin = monitor.position();
                            let size = monitor.size();
                            position.x >= origin.x
                                && position.y >= origin.y
                                && position.x < origin.x + size.width as i32 - 40
                                && position.y < origin.y + size.height as i32 - 40
                        })
                    })
                });
                if let Some(position) = visible_position {
                    let _ = window.set_position(PhysicalPosition::new(position.x, position.y));
                } else if let Ok(Some(monitor)) = window.primary_monitor() {
                    let size = monitor.size();
                    let origin = monitor.position();
                    let x = origin.x + size.width as i32 - 240;
                    let y = origin.y + size.height as i32 - 300;
                    let _ = window.set_position(PhysicalPosition::new(x, y));
                }
            }
            let menu = make_menu(&handle, true)?;
            let mut tray = TrayIconBuilder::new().menu(&menu).tooltip("情指助手桌宠");
            if let Some(icon) = app.default_window_icon() {
                tray = tray.icon(icon.clone());
            }
            tray.build(app)?;
            updater::start(handle);
            Ok(())
        })
        .on_menu_event(|app, event| handle_menu(app, &event.id().0))
        .on_window_event(|window, event| {
            if window.label() == "settings" {
                if let tauri::WindowEvent::CloseRequested { api, .. } = event {
                    api.prevent_close();
                    let _ = window.hide();
                }
            }
            if window.label() == "menu" {
                if let tauri::WindowEvent::Focused(false) = event {
                    let _ = window.hide();
                }
            }
        })
        .invoke_handler(tauri::generate_handler![
            pet_ready,
            get_settings,
            save_settings,
            open_project,
            choose_browser,
            set_mode,
            set_scale,
            save_position,
            show_settings,
            show_pet_menu,
            hide_pet_menu,
            get_pet_action,
            set_pet_action,
            run_menu_action
        ])
        .run(tauri::generate_context!())
        .expect("桌宠启动失败");
}
