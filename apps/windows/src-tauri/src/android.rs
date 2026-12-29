use tauri::{plugin::{Builder,PluginHandle,TauriPlugin},Manager,Wry};
struct Overlay(PluginHandle<Wry>);
#[derive(serde::Serialize)]
struct Args { coat:String }
#[tauri::command]
pub async fn overlay(app:tauri::AppHandle,coat:String)->Result<(),String>{
    let state=app.state::<Overlay>();
    state.0.run_mobile_plugin_async("overlay",Args{coat}).await.map_err(|e|e.to_string())
}
pub fn init()->TauriPlugin<Wry>{
    Builder::new("floating").setup(|app,api|{
        let handle=api.register_android_plugin("com.mogumo.catcursor","OverlayPlugin")?;
        app.manage(Overlay(handle));
        Ok(())
    }).build()
}
