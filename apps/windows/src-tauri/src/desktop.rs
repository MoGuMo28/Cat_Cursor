use tauri::{App,Manager,WebviewWindow,WebviewUrl,WebviewWindowBuilder,PhysicalPosition,PhysicalSize};
use tauri::tray::{TrayIconBuilder,TrayIconEvent,MouseButtonState};

#[cfg(target_os="windows")]
fn buttons()->u8 {
    #[link(name="user32")]
    extern "system" {fn GetAsyncKeyState(key:i32)->i16;}
    unsafe { (GetAsyncKeyState(1)<0) as u8 | (((GetAsyncKeyState(2)<0) as u8)<<1) }
}
#[derive(serde::Deserialize)]
pub struct Point { x:i32, y:i32, dpi:f64 }
#[derive(serde::Serialize)]
struct Area { x:i32, y:i32, width:u32, height:u32 }
#[derive(serde::Serialize)]
#[serde(rename_all = "camelCase")]
pub struct InputFrame {
    x:f64, y:f64, buttons:u8, dpi:f64, area:Area, ball_visible:bool, edges:Vec<BallEdge>
}
#[derive(serde::Serialize)]
struct BallEdge { x:f64, y:f64, down:bool }

#[tauri::command]
pub fn input(window:WebviewWindow,x:Option<i32>,y:Option<i32>,size:u32,ball:Option<Point>)->Result<InputFrame,String>{
    if window.label()!="pet" {return Err("pet only".into())}
    let p=window.cursor_position().map_err(|e|e.to_string())?;
    if let (Some(x),Some(y))=(x,y){
        if (64..=2048).contains(&size){
            let pos=PhysicalPosition::new(x,y);
            if window.outer_position().ok()!=Some(pos){let _=window.set_position(pos);}
            if window.inner_size().ok().map(|s|s.width)!=Some(size){let _=window.set_size(PhysicalSize::new(size,size));}
        }
    }
    let b=buttons();
    #[cfg(windows)]
    let b=b|if crate::win::dragging(b&1!=0){4}else{0};
    let screen=window.monitor_from_point(p.x,p.y).map_err(|e|e.to_string())?
        .or_else(|| window.current_monitor().ok().flatten()).ok_or("No display")?;
    let a=screen.work_area();
    let area=Area{x:a.position.x,y:a.position.y,width:a.size.width,height:a.size.height};
    let mut visible=false;
    if let Some(view)=window.app_handle().get_webview_window("yarn"){
        visible=view.is_visible().unwrap_or(false);
        if let Some(center)=ball.filter(|c|visible && c.dpi>0.0 && c.dpi<=8.0){
            let r=(28.0*center.dpi).round() as i32;
            let _=view.set_position(PhysicalPosition::new(center.x.saturating_sub(r),center.y.saturating_sub(r)));
        }
    }
    Ok(InputFrame{x:p.x,y:p.y,buttons:b,dpi:screen.scale_factor(),area,ball_visible:visible,edges:vec![]})
}

#[tauri::command]
pub fn action(window:WebviewWindow,name:String){
    let app=window.app_handle();
    match name.as_str(){
        "ball-on"|"ball-off"=>if let Some(ball)=app.get_webview_window("yarn"){
            if name=="ball-on" && !ball.is_visible().unwrap_or(false){let _=ball.show();if let Some(pet)=app.get_webview_window("pet"){let _=pet.set_always_on_top(true);}}else if name=="ball-off"{let _=ball.hide();}
        },
        "drag"=>{let _=window.start_dragging();}
        "hide"=>{let _=window.hide();}
        "min"=>{let _=window.minimize();}
        "quit"=>app.exit(0),
        "show"=>if let Some(w)=app.get_webview_window("main"){
            let _=w.show();let _=w.unminimize();let _=w.set_focus();
        },
        "wide"|"narrow"=>{
            let width=if name=="wide"{1000.}else{560.};
            let _=window.set_size(tauri::LogicalSize::new(width,640.));
            if let (Ok(Some(m)),Ok(p),Ok(s))=(window.current_monitor(),window.outer_position(),window.outer_size()){
                let edge=m.position().x+m.size().width as i32-s.width as i32;
                if p.x>edge {let _=window.set_position(PhysicalPosition::new(edge.max(m.position().x),p.y));}
            }
        }
        _=>{}
    }
}
pub fn setup(app:&mut App)->Result<(),Box<dyn std::error::Error>>{
    #[cfg(windows)]
    crate::win::hooks();
    let main=app.get_webview_window("main").unwrap();
    let hide=main.clone();
    main.on_window_event(move |e|if let tauri::WindowEvent::CloseRequested{api,..}=e{api.prevent_close();let _=hide.hide();});
    let pet=WebviewWindowBuilder::new(app,"pet",WebviewUrl::App("index.html?pet".into()))
        .transparent(true).decorations(false).shadow(false).always_on_top(true).skip_taskbar(true)
        .focused(false).focusable(false).visible(true).inner_size(256.,256.).build()?;
    pet.set_ignore_cursor_events(true)?;
    let ball=WebviewWindowBuilder::new(app,"yarn",WebviewUrl::App("index.html?yarn".into()))
        .transparent(true).decorations(false).shadow(false).always_on_top(true).skip_taskbar(true)
        .focused(false).visible(false).resizable(false).inner_size(56.,56.).build()?;
    if let Some(m)=main.current_monitor()?{
        let a=m.work_area();
        ball.set_position(PhysicalPosition::new(a.position.x+100,a.position.y+a.size.height as i32-155))?;
    }
    let menu=WebviewWindowBuilder::new(app,"menu",WebviewUrl::App("index.html?menu".into()))
        .decorations(false).always_on_top(true).skip_taskbar(true).visible(false).resizable(false)
        .inner_size(288.,322.).build()?;
    let hide=menu.clone();
    menu.on_window_event(move|e|if let tauri::WindowEvent::CloseRequested{api,..}=e{api.prevent_close();let _=hide.hide();});
    TrayIconBuilder::new().icon(app.default_window_icon().unwrap().clone())
        .tooltip("Cat Cursor Next").on_tray_icon_event(move |_,event|{
            if let TrayIconEvent::Click{position:p,button_state:MouseButtonState::Up,..}=event{
                if let (Ok(Some(m)),Ok(s))=(menu.monitor_from_point(p.x,p.y),menu.outer_size()){
                    let a=m.work_area();
                    let x=(p.x as i32-s.width as i32/2).min(a.position.x+a.size.width as i32-s.width as i32).max(a.position.x);
                    let y=(p.y as i32-s.height as i32).min(a.position.y+a.size.height as i32-s.height as i32).max(a.position.y);
                    let _=menu.set_position(PhysicalPosition::new(x,y));
                }
                let _=menu.show();let _=menu.set_focus();
            }
        }).build(app)?;
    Ok(())
}

#[tauri::command]
pub fn cursor(window:WebviewWindow,style:String)->Result<(),String>{
    if window.label()!="main"{return Err("settings only".into())}
    #[cfg(windows)]
    return crate::win::cursor(&style);
    #[cfg(not(windows))]
    if style=="System"{Ok(())}else{Err("System cursor in use".into())}
}
