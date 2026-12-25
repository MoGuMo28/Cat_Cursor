using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Automation;

sealed class DragGesture : IDisposable {
 [StructLayout(LayoutKind.Sequential)]
 struct GuiInfo {
  public int size,flags;
  public IntPtr active,focus,capture,menu,move,caret;
  public int left,top,right,bottom;
 }
 delegate void EventProc(IntPtr hook,uint code,IntPtr window,int obj,int child,uint thread,uint time);
 [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr mod,EventProc callback,uint process,uint thread,uint flags);
 [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);
 [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint thread,ref GuiInfo info);
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,System.Text.StringBuilder text,int size);
 readonly EventProc callback;
 readonly IntPtr systemHook,objectHook;
 Point origin;
 int pressedAt;
 bool nativeDrag;
 public bool Finished {get;private set;}
 Task<Func<bool>> slider;
 Task<bool> changed;
 double nextProbe;
 public bool Down {get;private set;}
 public bool Ball {get;private set;}
 public bool Active {get;private set;}
 public Point BallOffset {get;private set;}
 public DragGesture(){
  callback=Observe;
  systemHook=SetWinEventHook(0x0e,0x0f,IntPtr.Zero,callback,0,0,2);
  objectHook=SetWinEventHook(0x8021,0x8023,IntPtr.Zero,callback,0,0,2);
 }
 void Observe(IntPtr hook,uint code,IntPtr window,int obj,int child,uint thread,uint time){
  if(!Down || Ball || unchecked((int)time-pressedAt)<0)return;
  if(code==0x0e || code==0x8021)nativeDrag=true;
  else if(nativeDrag || Active)Finished=true;
 }
 public void Begin(Point pt,bool ball,Point ballCenter){
  origin=pt;pressedAt=Environment.TickCount;Ball=ball;Down=true;
  BallOffset=ball?new Point(ballCenter.X-pt.X,ballCenter.Y-pt.Y):Point.Empty;
  if(!ball)slider=Task.Run(()=>WatchValue(pt));
 }
 // A control type alone never proves that the user has dragged anything.
 static Func<bool> WatchValue(Point p){
  try{
   var el=AutomationElement.FromPoint(new System.Windows.Point(p.X,p.Y));
   for(int i=0;i<4 && el!=null;i++){
    var t=el.Current.ControlType;
    if(t==ControlType.Slider || t==ControlType.ScrollBar){
     object raw;
     if(!el.TryGetCurrentPattern(RangeValuePattern.Pattern,out raw))break;
     var range=(RangeValuePattern)raw;
     double before=range.Current.Value;
     return ()=>range.Current.Value!=before;
    }
    if(t==ControlType.Window || t==ControlType.Edit || t==ControlType.Button)break;
    el=TreeWalker.ControlViewWalker.GetParent(el);
   }
  }catch(Exception){}
  return null;
 }
 bool SliderChanged(double now){
  if(slider==null || !slider.IsCompleted || slider.Result==null)return false;
  if(changed!=null && (!changed.IsCompleted || changed.Result))return changed.IsCompleted;
  if(now>=nextProbe){
   nextProbe=now+.05;
   var probe=slider.Result;
   changed=Task.Run(()=>{try{return probe();}catch(Exception){return false;}});
  }
  return false;
 }
 static bool NativeMove(){
  var info=new GuiInfo{size=Marshal.SizeOf(typeof(GuiInfo))};
  if(!GetGUIThreadInfo(0,ref info))return false;
  if(info.move!=IntPtr.Zero && (info.flags&2)!=0)return true;
  if(info.capture==IntPtr.Zero)return false;
  var name=new System.Text.StringBuilder(128);
  GetClassName(info.capture,name,name.Capacity);
  return name.ToString().StartsWith("OleDND",StringComparison.OrdinalIgnoreCase);
 }
 public bool Released {get{return (GetAsyncKeyState(1)&0x8000)==0;}}
 public bool StartIfReady(Point mouse,double now){
  if(!Down || Active || Finished)return false;
  double x=mouse.X-origin.X,y=mouse.Y-origin.Y;
  if(x*x+y*y<=16)return false;
  if(!Ball && !nativeDrag && !NativeMove() && !SliderChanged(now))return false;
  Active=true;
  return true;
 }
 public void End(){
  Down=Active=Ball=Finished=nativeDrag=false;
  slider=null;changed=null;nextProbe=0;
 }
 public void Dispose(){
  if(systemHook!=IntPtr.Zero)UnhookWinEvent(systemHook);
  if(objectHook!=IntPtr.Zero)UnhookWinEvent(objectHook);
 }
}
