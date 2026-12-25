using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Automation;

sealed class DragGesture {
 [StructLayout(LayoutKind.Sequential)]
 struct GuiInfo {
  public int size,flags;
  public IntPtr active,focus,capture,menu,move,caret;
  public int left,top,right,bottom;
 }
 [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint thread,ref GuiInfo info);
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 Point origin;
 double start;
 Task<bool> hit;
 public bool Down {get;private set;}
 public bool Ball {get;private set;}
 public bool Active {get;private set;}
 public void Begin(Point pt,double now,bool ball){
  origin=pt;start=now;Ball=ball;Down=true;Active=false;
  hit=ball?null:Task.Run(()=>IsObject(pt));
 }
 static bool IsObject(Point p){
  try{
   var el=AutomationElement.FromPoint(new System.Windows.Point(p.X,p.Y));
   for(int i=0;i<5 && el!=null;i++){
    var t=el.Current.ControlType;
    if(t==ControlType.ListItem || t==ControlType.DataItem || t==ControlType.TreeItem ||
       t==ControlType.Slider || t==ControlType.Thumb || t==ControlType.TitleBar ||
       t==ControlType.TabItem || t==ControlType.Image || t==ControlType.Hyperlink ||
       t==ControlType.HeaderItem || t==ControlType.ScrollBar)return true;
    if(t==ControlType.Window || t==ControlType.Button || t==ControlType.Edit)break;
    el=TreeWalker.ControlViewWalker.GetParent(el);
   }
  }catch(Exception){return false;}
  return false;
 }
 public bool Released {get{return (GetAsyncKeyState(1)&0x8000)==0;}}
 public bool StartIfReady(Point mouse,double now){
  if(!Down||Active)return false;
  double x=mouse.X-origin.X,y=mouse.Y-origin.Y;
  bool moved=x*x+y*y>16;
  if(!moved && now-start<.22)return false;
  if(!Ball && !(hit.Status==TaskStatus.RanToCompletion && hit.Result)){
   var info=new GuiInfo{size=Marshal.SizeOf(typeof(GuiInfo))};
   if(!GetGUIThreadInfo(0,ref info) || (info.move==IntPtr.Zero && (!moved || info.capture==IntPtr.Zero)))return false;
  }
  Active=true;
  return true;
 }
 public void End(){Down=Active=Ball=false;hit=null;}
}
