use serde::Deserialize;
use std::{net::TcpListener, thread};
use tauri::{AppHandle, Emitter};
use tungstenite::{
    accept_hdr_with_config,
    handshake::server::{ErrorResponse, Request, Response},
    http::{header::ORIGIN, StatusCode},
    protocol::WebSocketConfig,
};

const BRIDGE_ADDRESS: &str = "127.0.0.1:47653";
const ALLOWED_ORIGINS: [&str; 3] = [
    "http://127.0.0.1:5173",
    "http://localhost:5173",
    "https://10.36.9.182:860",
];

#[derive(Deserialize)]
struct BridgeMessage {
    #[serde(rename = "type")]
    kind: String,
    state: String,
}

fn valid_state(state: &str) -> bool {
    matches!(
        state,
        "idle" | "greeting" | "thinking" | "answering" | "success" | "explaining" | "error"
    )
}

fn allowed_origin(request: &Request, project_origin: Option<&str>) -> bool {
    request
        .headers()
        .get(ORIGIN)
        .and_then(|value| value.to_str().ok())
        .is_some_and(|origin| ALLOWED_ORIGINS.contains(&origin) || project_origin == Some(origin))
}

fn forbidden_response() -> ErrorResponse {
    let mut response = ErrorResponse::new(Some("仅允许已配置的 Web 项目连接".into()));
    *response.status_mut() = StatusCode::FORBIDDEN;
    response
}

fn handle_connection(app: &AppHandle, stream: std::net::TcpStream) {
    let config = WebSocketConfig::default()
        .read_buffer_size(4096)
        .max_message_size(Some(1024))
        .max_frame_size(Some(1024));
    let callback = |request: &Request, response: Response| {
        let project_origin = crate::with_settings(app, |current| {
            crate::browser::validate_url(current)
                .ok()
                .map(|url| url.origin().ascii_serialization())
        })
        .ok()
        .flatten();
        if allowed_origin(request, project_origin.as_deref()) {
            Ok(response)
        } else {
            Err(forbidden_response())
        }
    };
    let Ok(mut socket) = accept_hdr_with_config(stream, callback, Some(config)) else {
        return;
    };

    while let Ok(message) = socket.read() {
        let Ok(text) = message.to_text() else {
            continue;
        };
        let Ok(event) = serde_json::from_str::<BridgeMessage>(text) else {
            continue;
        };
        if event.kind == "chat-state" && valid_state(&event.state) {
            let _ = app.emit_to("pet", "pet-chat-state", event.state);
        }
    }
}

pub fn start(app: AppHandle) {
    thread::spawn(move || {
        let Ok(listener) = TcpListener::bind(BRIDGE_ADDRESS) else {
            let _ = app.emit_to("pet", "pet-error", "桌宠通信端口 47653 被占用");
            return;
        };
        for stream in listener.incoming().flatten() {
            let connection_app = app.clone();
            thread::spawn(move || handle_connection(&connection_app, stream));
        }
    });
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn accepts_only_known_chat_states() {
        for state in [
            "idle",
            "greeting",
            "thinking",
            "answering",
            "success",
            "explaining",
            "error",
        ] {
            assert!(valid_state(state));
        }
        assert!(!valid_state("open-browser"));
        assert!(!valid_state("../../settings"));
    }
}
