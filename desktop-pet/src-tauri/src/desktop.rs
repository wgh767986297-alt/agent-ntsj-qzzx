#[cfg(windows)]
mod windows {
    use std::{ffi::c_void, ptr};
    use tauri::WebviewWindow;
    use windows_sys::core::BOOL;
    use windows_sys::Win32::{
        Foundation::{HWND, LPARAM, POINT, RECT},
        Graphics::Gdi::ScreenToClient,
        UI::WindowsAndMessaging::{
            EnumWindows, FindWindowExW, FindWindowW, GetParent, GetShellWindow, GetWindowLongW,
            GetWindowRect, SendMessageTimeoutW, SetParent, SetWindowLongW, SetWindowPos, GWL_STYLE,
            HWND_TOPMOST, SMTO_ABORTIFHUNG, SWP_FRAMECHANGED, SWP_NOACTIVATE, SWP_NOMOVE,
            SWP_NOSIZE, WS_CHILD, WS_POPUP,
        },
    };

    const SPAWN_WORKER_MESSAGE: u32 = 0x052C;

    fn wide(value: &str) -> Vec<u16> {
        value.encode_utf16().chain(Some(0)).collect()
    }

    unsafe extern "system" fn find_worker(window: HWND, output: LPARAM) -> BOOL {
        let shell_view = FindWindowExW(
            window,
            ptr::null_mut(),
            wide("SHELLDLL_DefView").as_ptr(),
            ptr::null(),
        );
        if !shell_view.is_null() {
            let worker = FindWindowExW(
                ptr::null_mut(),
                window,
                wide("WorkerW").as_ptr(),
                ptr::null(),
            );
            if !worker.is_null() {
                *(output as *mut HWND) = worker;
                return 0;
            }
        }
        1
    }

    unsafe fn desktop_worker() -> Result<HWND, String> {
        let mut desktop_host = FindWindowW(wide("Progman").as_ptr(), ptr::null());
        if desktop_host.is_null() {
            desktop_host = GetShellWindow();
        }
        if desktop_host.is_null() {
            return Err("未找到 Windows 桌面窗口".into());
        }
        let mut result = 0usize;
        let sent = SendMessageTimeoutW(
            desktop_host,
            SPAWN_WORKER_MESSAGE,
            0x0D,
            0,
            SMTO_ABORTIFHUNG,
            1000,
            &mut result,
        );
        if sent == 0 {
            return Err("Windows 桌面层未响应".into());
        }
        let mut worker: HWND = ptr::null_mut();
        EnumWindows(Some(find_worker), &mut worker as *mut HWND as isize);
        Ok(if worker.is_null() {
            desktop_host
        } else {
            worker
        })
    }

    fn hwnd(window: &WebviewWindow) -> Result<HWND, String> {
        window
            .hwnd()
            .map(|handle| handle.0 as *mut c_void)
            .map_err(|error| error.to_string())
    }

    pub fn attach(window: &WebviewWindow) -> Result<(), String> {
        unsafe {
            let child = hwnd(window)?;
            let worker = desktop_worker()?;
            if GetParent(child) == worker {
                return Ok(());
            }
            let mut rect = RECT::default();
            if GetWindowRect(child, &mut rect) == 0 {
                return Err("无法读取桌宠位置".into());
            }
            let mut point = POINT {
                x: rect.left,
                y: rect.top,
            };
            if ScreenToClient(worker, &mut point) == 0 {
                return Err("无法转换桌面层坐标".into());
            }
            let style = GetWindowLongW(child, GWL_STYLE) as u32;
            SetWindowLongW(child, GWL_STYLE, ((style & !WS_POPUP) | WS_CHILD) as i32);
            SetParent(child, worker);
            if GetParent(child) != worker {
                SetWindowLongW(child, GWL_STYLE, style as i32);
                return Err("桌宠挂载到桌面层失败".into());
            }
            SetWindowPos(
                child,
                ptr::null_mut(),
                point.x,
                point.y,
                0,
                0,
                SWP_NOSIZE | SWP_NOACTIVATE | SWP_FRAMECHANGED,
            );
            Ok(())
        }
    }

    pub fn detach(window: &WebviewWindow) -> Result<(), String> {
        unsafe {
            let child = hwnd(window)?;
            let style = GetWindowLongW(child, GWL_STYLE) as u32;
            if style & WS_CHILD == 0 {
                return Ok(());
            }
            let mut rect = RECT::default();
            if GetWindowRect(child, &mut rect) == 0 {
                return Err("无法读取桌宠位置".into());
            }
            SetParent(child, ptr::null_mut());
            if !GetParent(child).is_null() {
                return Err("无法从桌面层分离桌宠".into());
            }
            SetWindowLongW(child, GWL_STYLE, ((style & !WS_CHILD) | WS_POPUP) as i32);
            SetWindowPos(
                child,
                ptr::null_mut(),
                rect.left,
                rect.top,
                0,
                0,
                SWP_NOSIZE | SWP_NOACTIVATE | SWP_FRAMECHANGED,
            );
            Ok(())
        }
    }

    pub fn pin(window: &WebviewWindow) -> Result<(), String> {
        let child = hwnd(window)?;
        if unsafe {
            SetWindowPos(child, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE)
        } == 0 {
            return Err(std::io::Error::last_os_error().to_string());
        }
        Ok(())
    }
}

#[cfg(windows)]
pub use windows::{attach, detach, pin};

#[cfg(not(windows))]
pub fn attach(_window: &tauri::WebviewWindow) -> Result<(), String> {
    Err("桌面模式仅支持 Windows".into())
}

#[cfg(not(windows))]
pub fn detach(_window: &tauri::WebviewWindow) -> Result<(), String> {
    Ok(())
}

