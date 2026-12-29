#[cfg(desktop)]
mod desktop;
#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    let builder = tauri::Builder::default();
    #[cfg(desktop)]
    let builder = builder.setup(desktop::setup)
        .invoke_handler(tauri::generate_handler![desktop::input,desktop::action]);
    builder.run(tauri::generate_context!()).expect("Cat Cursor failed to start");
}
