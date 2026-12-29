#[cfg(windows)]
mod win;
#[cfg(target_os="android")]
mod android;
#[cfg(windows)]
mod desktop;
#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    #[cfg(windows)]
    if win::guard(){return}
    let builder = tauri::Builder::default();
    #[cfg(windows)]
    let builder = builder.setup(desktop::setup)
        .invoke_handler(tauri::generate_handler![desktop::input,desktop::cursor,desktop::move_ball,desktop::action]);
    #[cfg(target_os="android")]
    let builder=builder.plugin(android::init()).invoke_handler(tauri::generate_handler![android::overlay]);
    builder.run(tauri::generate_context!()).expect("Cat Cursor failed to start");
}
