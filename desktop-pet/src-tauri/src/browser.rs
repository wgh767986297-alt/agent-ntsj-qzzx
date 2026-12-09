use std::{
    env,
    path::{Path, PathBuf},
    process::Command,
};
use url::Url;
use winreg::{
    enums::{HKEY_CURRENT_USER, HKEY_LOCAL_MACHINE, KEY_READ, KEY_WOW64_32KEY, KEY_WOW64_64KEY},
    RegKey,
};

use crate::settings::PetSettings;

pub fn validate_url(settings: &PetSettings) -> Result<Url, String> {
    let url = Url::parse(&settings.target_url).map_err(|_| "项目地址格式错误".to_string())?;
    if url.host_str().is_none() || url.username() != "" || url.password().is_some() {
        return Err("项目地址无效，不能包含账号信息".into());
    }
    match url.scheme() {
        "https" => Ok(url),
        "http" if validate_http_origin(&settings.allow_http_origin, &url) => Ok(url),
        "http" => Err("HTTP 地址须在设置中填写完全一致的允许来源".into()),
        _ => Err("仅允许 HTTPS，或显式允许的 HTTP 地址".into()),
    }
}

fn validate_http_origin(value: &str, target: &Url) -> bool {
    let Ok(origin) = Url::parse(value.trim()) else {
        return false;
    };
    origin.scheme() == "http"
        && origin.host_str().is_some()
        && origin.username().is_empty()
        && origin.password().is_none()
        && origin.path() == "/"
        && origin.query().is_none()
        && origin.fragment().is_none()
        && origin.origin() == target.origin()
}

fn valid_exe(path: &Path) -> bool {
    path.is_file()
        && path
            .extension()
            .is_some_and(|ext| ext.eq_ignore_ascii_case("exe"))
}

fn find_browser(browser: &str) -> Result<PathBuf, String> {
    let (exe, folder) = match browser {
        "chrome" => ("chrome.exe", "Google\\Chrome\\Application"),
        "edge" => ("msedge.exe", "Microsoft\\Edge\\Application"),
        "firefox" => ("firefox.exe", "Mozilla Firefox"),
        _ => return Err("未知浏览器类型".into()),
    };
    let key = format!(r"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\{exe}");
    for hive in [HKEY_CURRENT_USER, HKEY_LOCAL_MACHINE] {
        for flags in [KEY_READ | KEY_WOW64_64KEY, KEY_READ | KEY_WOW64_32KEY] {
            if let Ok(key) = RegKey::predef(hive).open_subkey_with_flags(&key, flags) {
                if let Ok(value) = key.get_value::<String, _>("") {
                    let candidate = PathBuf::from(value.trim().trim_matches('"'));
                    if valid_exe(&candidate) {
                        return Ok(candidate);
                    }
                }
            }
        }
    }
    for root in ["PROGRAMFILES", "PROGRAMFILES(X86)", "LOCALAPPDATA"] {
        if let Some(base) = env::var_os(root) {
            let candidate = PathBuf::from(base).join(folder).join(exe);
            if valid_exe(&candidate) {
                return Ok(candidate);
            }
        }
    }
    Err(format!("未找到 {browser}，请安装或选择自定义浏览器程序"))
}

pub fn validate_settings(settings: &PetSettings) -> Result<(), String> {
    validate_url(settings)?;
    if !["system", "chrome", "edge", "firefox", "custom"].contains(&settings.browser_type.as_str())
    {
        return Err("未知浏览器类型".into());
    }
    if settings.browser_type == "custom" && !valid_exe(Path::new(&settings.custom_browser_path)) {
        return Err("请选择有效的本地 .exe 浏览器程序".into());
    }
    if !["desktop", "float"].contains(&settings.window_mode.as_str()) {
        return Err("未知窗口模式".into());
    }
    if ![0.8, 1.0, 1.2, 1.5].contains(&settings.pet_scale) {
        return Err("宠物大小无效".into());
    }
    Ok(())
}

#[cfg(windows)]
fn open_system(url: &str) -> Result<(), String> {
    use windows_sys::Win32::UI::Shell::ShellExecuteW;
    let operation: Vec<u16> = "open\0".encode_utf16().collect();
    let url: Vec<u16> = format!("{url}\0").encode_utf16().collect();
    let result = unsafe {
        ShellExecuteW(
            std::ptr::null_mut(),
            operation.as_ptr(),
            url.as_ptr(),
            std::ptr::null(),
            std::ptr::null(),
            1,
        )
    };
    if result as isize <= 32 {
        Err("系统默认浏览器启动失败".into())
    } else {
        Ok(())
    }
}

pub fn open(settings: &PetSettings) -> Result<(), String> {
    let url = validate_url(settings)?.to_string();
    if settings.browser_type == "system" {
        return open_system(&url);
    }
    let executable = if settings.browser_type == "custom" {
        let path = PathBuf::from(&settings.custom_browser_path);
        if !valid_exe(&path) {
            return Err("自定义浏览器路径无效".into());
        }
        path
    } else {
        find_browser(&settings.browser_type)?
    };
    let mut command = Command::new(executable);
    if ["chrome", "edge"].contains(&settings.browser_type.as_str()) {
        command.arg("--new-window");
    }
    command
        .arg(url)
        .spawn()
        .map_err(|e| format!("浏览器启动失败：{e}"))?;
    Ok(())
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn rejects_untrusted_schemes_and_credentials() {
        let mut settings = PetSettings::default();
        settings.target_url = "file:///C:/secret.txt".into();
        assert!(validate_url(&settings).is_err());
        settings.target_url = "https://user:pass@example.com/".into();
        assert!(validate_url(&settings).is_err());
    }

    #[test]
    fn http_requires_exact_explicit_origin() {
        let mut settings = PetSettings::default();
        settings.target_url = "http://intranet.example.local/app".into();
        assert!(validate_url(&settings).is_err());
        settings.allow_http_origin = "http://other.example.local".into();
        assert!(validate_url(&settings).is_err());
        settings.allow_http_origin = "http://intranet.example.local".into();
        assert!(validate_url(&settings).is_ok());
        settings.allow_http_origin = "http://intranet.example.local/".into();
        assert!(validate_url(&settings).is_ok());
        settings.allow_http_origin = "http://intranet.example.local/path".into();
        assert!(validate_url(&settings).is_err());
    }

    #[test]
    fn validates_browser_mode_and_scale() {
        let mut settings = PetSettings::default();
        assert!(validate_settings(&settings).is_ok());

        settings.browser_type = "custom".into();
        settings.custom_browser_path = r"C:\nonexistent\browser.exe".into();
        assert!(validate_settings(&settings).is_err());

        settings.browser_type = "edge".into();
        settings.window_mode = "unknown".into();
        assert!(validate_settings(&settings).is_err());

        settings.window_mode = "float".into();
        settings.pet_scale = 2.0;
        assert!(validate_settings(&settings).is_err());
    }
}
