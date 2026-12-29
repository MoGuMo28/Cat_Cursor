use std::{io::Read,process::{Child,Command,Stdio},sync::{Mutex,atomic::{AtomicBool,Ordering}}};
use std::os::windows::process::CommandExt;
static WATCH:Mutex<Option<Child>>=Mutex::new(None);
static DRAG:AtomicBool=AtomicBool::new(false);

type Event=unsafe extern "system" fn(isize,u32,isize,i32,i32,u32,u32);
#[link(name="user32")]
extern "system" {
    fn SetWinEventHook(first:u32,last:u32,module:isize,callback:Event,pid:u32,tid:u32,flags:u32)->isize;
    fn CreateCursor(module:isize,x:i32,y:i32,w:i32,h:i32,and:*const u8,xor:*const u8)->isize;
    fn SetSystemCursor(cursor:isize,id:u32)->i32;
    fn SystemParametersInfoW(action:u32,param:u32,value:isize,flags:u32)->i32;
}
unsafe extern "system" fn event(_:isize,id:u32,_:isize,_:i32,_:i32,_:u32,_:u32){
    DRAG.store(matches!(id,0xe|0x8021),Ordering::Relaxed);
}
pub fn hooks(){
    unsafe{
        SetWinEventHook(0xe,0xf,0,event,0,0,2);
        SetWinEventHook(0x8021,0x8023,0,event,0,0,2);
    }
}
pub fn dragging(down:bool)->bool{
    if !down{DRAG.store(false,Ordering::Relaxed);}
    down && DRAG.load(Ordering::Relaxed)
}
fn restore(){unsafe{SystemParametersInfoW(0x57,0,0,0);}}
pub fn guard()->bool{
    if std::env::args().nth(1).as_deref()!=Some("--restore-cursor"){return false}
    let mut buf=[0u8;1];
    let _=std::io::stdin().read(&mut buf);
    restore();
    true
}
fn mask(style:&str)->[u8;128]{
    let mut bits=[255u8;128];
    let circles:&[(i32,i32,i32)]=match style{
        "Black Dot"=>&[(15,15,5)],
        "Cat Paw"=>&[(15,19,6),(6,13,3),(12,7,3),(20,7,3),(25,13,3)],
        _=>&[]
    };
    for y in 0..32i32 { for x in 0..32i32 {
        if circles.iter().any(|&(a,b,r)|(x-a).pow(2)+(y-b).pow(2)<=r*r){
            bits[(y*4+x/8) as usize]&=!(128>>(x%8));
        }
    }}
    bits
}
pub fn cursor(style:&str)->Result<(),String>{
    let mut watch=WATCH.lock().map_err(|_|"cursor guard unavailable")?;
    if style=="System"{
        if let Some(mut child)=watch.take(){drop(child.stdin.take());let _=child.wait();restore();}
        return Ok(())
    }
    if !matches!(style,"Black Dot"|"Cat Paw"|"Hidden"){return Err("invalid cursor".into())}
    if watch.is_none(){
        let exe=std::env::current_exe().map_err(|e|e.to_string())?;
        let child=Command::new(exe).arg("--restore-cursor").stdin(Stdio::piped()).creation_flags(0x08000000)
            .spawn().map_err(|e|e.to_string())?;
        *watch=Some(child);
    }
    let and=mask(style);
    let xor=[0u8;128];
    for id in [32512,32513,32514,32515,32516,32642,32643,32644,32645,32646,32648,32649,32650,32651]{
        unsafe {
            let h=CreateCursor(0,15,15,32,32,and.as_ptr(),xor.as_ptr());
            if h==0 || SetSystemCursor(h,id)==0{
                restore();return Err("Could not apply cursor".into())
            }
        }
    }
    Ok(())
}
#[test]
fn shapes(){
    assert!(mask("Hidden").iter().all(|x|*x==255));
    assert_ne!(mask("Black Dot"),mask("Cat Paw"));
    assert_ne!(mask("Black Dot")[61],255);
}
