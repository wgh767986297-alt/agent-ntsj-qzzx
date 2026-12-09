use std::{thread, time::Duration};
use tauri::AppHandle;
use tauri_plugin_updater::UpdaterExt;

async fn check_and_install(app: AppHandle) -> tauri_plugin_updater::Result<()> {
    let root_ca = reqwest::Certificate::from_pem(include_bytes!("../certs/update-root-ca.crt"))?;
    let updater = app
        .updater_builder()
        .configure_client(move |client| client.tls_certs_merge([root_ca.clone()]))
        .build()?;
    if let Some(update) = updater.check().await? {
        update.download_and_install(|_, _| {}, || {}).await?;
        app.restart();
    }
    Ok(())
}

pub fn start(app: AppHandle) {
    if cfg!(debug_assertions) {
        return;
    }
    thread::spawn(move || {
        thread::sleep(Duration::from_secs(10));
        loop {
            if let Err(error) = tauri::async_runtime::block_on(check_and_install(app.clone())) {
                eprintln!("桌宠更新检查失败：{error}");
            }
            thread::sleep(Duration::from_secs(30 * 60));
        }
    });
}
