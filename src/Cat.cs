using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
class Overlay : Form {
 [DllImport("user32")] protected static extern bool SetProcessDPIAware();
 [DllImport("user32")] static extern bool UpdateLayeredWindow(IntPtr w,IntPtr dc,ref Point pos,ref Size size,IntPtr src,ref Point origin,int key,ref int blend,int flags);
 [DllImport("gdi32")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32")] static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32")] static extern bool DeleteDC(IntPtr dc);
 protected override CreateParams CreateParams { get {var p=base.CreateParams;p.ExStyle|=0x80800a0;return p;} }
 protected override bool ShowWithoutActivation {get{return true;}}
 public Overlay(){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;}
 public void PaintAt(Bitmap frame,Point pos,int opacity){
  var zero=Point.Empty;var size=frame.Size;
  int blend=0x01000000|((opacity*255/100)<<16);
  var dc=CreateCompatibleDC(IntPtr.Zero);var bmp=frame.GetHbitmap(Color.FromArgb(0));var before=SelectObject(dc,bmp);
  bool ok=UpdateLayeredWindow(Handle,IntPtr.Zero,ref pos,ref size,dc,ref zero,0,ref blend,2);
  SelectObject(dc,before);DeleteObject(bmp);DeleteDC(dc);
  if(!ok)throw new InvalidOperationException("Overlay failed");
 }
}
class Cat : Overlay {
 readonly ShellCursor shellCursor=new ShellCursor();
 readonly Yarn yarn=new Yarn();
 readonly string[] coats={"black","orange","dog","pug","dachshund","hamster","rabbit"};
 readonly DragGesture drag=new DragGesture();
 double nextOrderCheck;
 [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd,int cmd);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd,out WindowRect rect);
 [StructLayout(LayoutKind.Sequential)] struct WindowRect {public int Left,Top,Right,Bottom;}
 void MaintainOrder(){
  if(Now<nextOrderCheck)return;
  nextOrderCheck=Now+.05;
  var above=GetWindow(Handle,3);
  bool raise=false;
  WindowRect current;
  if(!GetWindowRect(Handle,out current))return;
  Rectangle catBox=Rectangle.FromLTRB(current.Left,current.Top,current.Right,current.Bottom);
  for(int n=0;n<64 && above!=IntPtr.Zero;n++,above=GetWindow(above,3)){
   WindowRect r;
   if(!IsWindowVisible(above)||!GetWindowRect(above,out r))continue;
   var box=Rectangle.FromLTRB(r.Left,r.Top,r.Right,r.Bottom);
   if(box.IntersectsWith(catBox)||box.IntersectsWith(pointer.Bounds)||(yarn.Visible&&box.IntersectsWith(yarn.Bounds))){
    raise=true;break;
   }
  }
  const uint flags=0x213;
  if(raise)SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,flags);
  if(raise||GetWindow(pointer.Handle,3)!=Handle)SetWindowPos(pointer.Handle,Handle,0,0,0,0,flags);
  if(yarn.Visible && GetWindow(yarn.Handle,3)!=pointer.Handle)SetWindowPos(yarn.Handle,pointer.Handle,0,0,0,0,flags);
 }
 void EndDrag(bool cancelled){
  if(!drag.Down)return;
  if(drag.Active)QueueAction("drop");
  else if(drag.Ball && !cancelled){
   if(!options.Paws)yarn.Kick(Cursor.Position);
   if(options.Paws)QueueAction("left");
  }
  drag.End();
 }
 void UpdateDrag(Point mouse){
  if(!drag.Down)return;
  if(drag.Finished || drag.Released){EndDrag(false);return;}
  if(drag.StartIfReady(mouse,Now)){
   trialStart=-10;
   QueueAction(drag.Ball?"yarn":"grab");
  }
 } void ToggleYarn(){
  options.YarnBall=!options.YarnBall;
  Apply(options);
 }
 void ConfigureMenu(){
  var menu=new ContextMenuStrip();
  menu.Items.Add("设置与动画预览…",null,(s,e)=>OpenSettings());
  var pets=new ToolStripMenuItem("切换宠物");
  foreach(Pet item in Enum.GetValues(typeof(Pet))){
   Pet choice=item;
   pets.DropDownItems.Add(choice.ToString(),null,(s,e)=>{options.Coat=choice;Apply(options);});
  }
  menu.Items.Add(pets);
  var ball=menu.Items.Add("毛线球",null,(s,e)=>ToggleYarn());
  menu.Opening+=(s,e)=>{
   ball.Text=(yarn.Visible?"收起":"放出")+"毛线球    Ctrl+Alt+Y";
   foreach(ToolStripMenuItem pet in pets.DropDownItems)pet.Checked=pet.Text==options.Coat.ToString();
  };
  menu.Items.Add("切换系统光标    Ctrl+Alt+C",null,(s,e)=>SwitchPointer());
  menu.Items.Add(new ToolStripSeparator());



  menu.Items.Add("退出",null,(s,e)=>Close());
  tray.ContextMenuStrip=menu;
 }
 Options options=Options.Load();
 WheelZoom zoom;
 void ResizePet(int steps){
  if(closing)return;
  options.Scale=Math.Max(40,Math.Min(400,options.Scale+steps*10));
  Apply(options);
 }
 Follow follow;
 double lastTick;
 Overlay pointer=new Overlay();
 Bitmap arrow=new Bitmap(32,32);
 Point lastPointer;
 SettingsWindow settings;
 readonly Clips custom=new Clips();
 double trialStart=-10;
 int trialAction;
 string trialId;
 bool guarded;
 void OpenSettings(){
  if(settings==null || settings.IsDisposed){
   settings=new SettingsWindow(options,Apply);
   settings.Trial=(index,id)=>{trialStart=Now;trialAction=index;trialId=id;};
  }
  settings.Show();settings.Activate();
 }
 void Apply(Options value){
  options=value;
  if(zoom!=null)zoom.Enabled=options.WheelResize;
  tray.Text="Cat Cursor · "+options.Scale+"%";
  if(settings!=null && !settings.IsDisposed)settings.Sync();
  if(options.YarnBall!=yarn.Visible){
   if(drag.Ball)EndDrag(true);
   if(options.YarnBall)yarn.Place(Cursor.Position);else yarn.Hide();
  }

  if(guarded && hidden!=(options.Pointer!=PointerStyle.系统默认))ChangeCursor(!hidden);
  using(var g=Graphics.FromImage(arrow)){
   g.Clear(Color.Transparent);
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   if(options.Pointer==PointerStyle.箭头){
    var shape=new[]{new Point(1,1),new Point(2,22),new Point(7,17),new Point(11,26),new Point(15,24),new Point(11,15),new Point(19,15)};
    g.FillPolygon(Brushes.White,shape);g.DrawPolygon(Pens.Black,shape);
   }else if(options.Pointer==PointerStyle.金点){
    g.FillEllipse(Brushes.Black,0,0,9,9);g.FillEllipse(Brushes.Gold,1,1,7,7);
   }
  }
  UpdatePointer(Cursor.Position);
  try{options.Save();}catch(System.IO.IOException){tray.ShowBalloonTip(2000,"桌面小猫","设置文件暂时无法写入",ToolTipIcon.Warning);}
 }
 [DllImport("user32")] static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int width,int height,uint flags);
 void UpdatePointer(Point mouse){
  lastPointer=mouse;
  int offset=options.Pointer==PointerStyle.金点?4:1;
  pointer.PaintAt(arrow,new Point(mouse.X-offset,mouse.Y-offset),shellCursor.Active?0:100);
  SetWindowPos(pointer.Handle,Handle,0,0,0,0,0x213);
 }
 void SwitchPointer(){
  options.Pointer=hidden?PointerStyle.系统默认:PointerStyle.箭头;
  Apply(options);
  if(settings!=null && !settings.IsDisposed)settings.Sync();
 }
 Bitmap frame=new Bitmap(144,128,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
 System.Threading.Timer timer;
 int scheduled;
 double nextFrame;
 NotifyIcon tray=new NotifyIcon();
 Stopwatch watch=Stopwatch.StartNew();
 [DllImport("user32.dll")] static extern bool SetSystemCursor(IntPtr h,int id);
 [DllImport("user32.dll")] static extern IntPtr CreateCursor(IntPtr h,int x,int y,int width,int height,byte[] and,byte[] xor);
 [DllImport("user32.dll")] static extern bool SystemParametersInfo(int action,int param,IntPtr data,int flags);
 [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(ref Device d,uint count,int size);
 [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr raw,uint command,IntPtr buffer,ref uint size,int header);
 [StructLayout(LayoutKind.Sequential)] struct Device {public ushort page,usage;public int flags;public IntPtr window;}
 static void Restore(){SystemParametersInfo(0x57,0,IntPtr.Zero,0);}
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr w,int id,uint mods,uint key);
 bool hidden;
 MenuItem toggle=new MenuItem("隐藏系统光标");
 void ChangeCursor(bool hide){
  if(!hide){Restore();shellCursor.Reset();hidden=toggle.Checked=false;return;}
  byte[] mask=new byte[128];
  for(int i=0;i<mask.Length;i++)mask[i]=255;
  foreach(int id in new[]{32512,32513,32514,32515,32516,32642,32643,32644,32645,32646,32648,32649,32650,32651}){
   IntPtr h=CreateCursor(IntPtr.Zero,0,0,32,32,mask,new byte[128]);
   if(h!=IntPtr.Zero && SetSystemCursor(h,id))hidden=true;
  }
  toggle.Checked=hidden;
 }
 [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint period);
 [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint period);
 readonly LiveRenderer renderer=new LiveRenderer();
 readonly System.Collections.Generic.List<string> events=new System.Collections.Generic.List<string>();
 bool rendering,closing;
 double Now{get{return watch.Elapsed.TotalSeconds;}}
 void QueueAction(string name){
  if(events.Count<12 || name=="drop" || name=="grab" || name=="yarn")events.Add(name);
 } protected override void WndProc(ref Message m){
  if(m.Msg==786){
   switch(m.WParam.ToInt32()){
    case 1:SwitchPointer();break;
    case 2:ToggleYarn();break;
   }
  }
  if(m.Msg==255){
   int header=8+2*IntPtr.Size;
   uint size=128;
   IntPtr data=Marshal.AllocHGlobal(128);
   try{
    if(GetRawInputData(m.LParam,0x10000003,data,ref size,header)==header+24 && Marshal.ReadInt32(data)==0){
     int flags=Marshal.ReadInt16(data,header+4);
     if((flags&1)!=0){
      EndDrag(true);
      Point pt=Cursor.Position;
      bool ball=yarn.Visible && yarn.Hit(pt);
      bool ctrl=(ModifierKeys&Keys.Control)!=0;
      drag.Begin(pt,ball,yarn.Center);
      if(options.Paws && !ball)QueueAction(ctrl?"right":"left");
     }
     if((flags&2)!=0)EndDrag(false);
     if(options.Paws && (flags&4)!=0)QueueAction("right");
     if(options.Paws && (flags&16)!=0)QueueAction("both");
     if(options.Roll && (ModifierKeys&Keys.Control)==0 && (flags&0xc00)!=0)QueueAction("wheel"+(-Marshal.ReadInt16(data,header+6)));
    }
   }finally{Marshal.FreeHGlobal(data);}
  }
  base.WndProc(ref m);
 }
 Cat(){
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
  follow=new Follow(Cursor.Position);
  using(var icon=new Bitmap(typeof(Cat).Assembly.GetManifestResourceStream("tray.png")))
   tray.Icon=Icon.FromHandle(icon.GetHicon());
  tray.Text="Cat Cursor";
  tray.DoubleClick+=(s,e)=>OpenSettings();
  ConfigureMenu();
  tray.Visible=true;

 }
 protected override void OnShown(EventArgs e){
  base.OnShown(e);
  Device d=new Device{page=1,usage=2,flags=256,window=Handle};
  if(!RegisterRawInputDevices(ref d,1,Marshal.SizeOf(d)))throw new Exception("Mouse registration failed");
  RegisterHotKey(Handle,1,0x4003,0x43);
  RegisterHotKey(Handle,2,0x4003,0x59);
  zoom=new WheelZoom(this,ResizePet);
  if(!zoom.Installed)tray.ShowBalloonTip(3000,"桌面小猫","滚轮快捷键未能启用，可在设置中调整大小。",ToolTipIcon.Warning);
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"--settings")>=0)BeginInvoke((Action)OpenSettings);
  pointer.Show();timeBeginPeriod(1);lastTick=Now-.02;
  timer=new System.Threading.Timer(Schedule,null,0,4);
  var info=new ProcessStartInfo(Application.ExecutablePath,"watch "+Process.GetCurrentProcess().Id){UseShellExecute=false,CreateNoWindow=true};
  using(var ready=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"CatCursorReady"+Process.GetCurrentProcess().Id)){Process.Start(info);guarded=ready.WaitOne(3000);Apply(options);}
 }
 protected override void OnFormClosed(FormClosedEventArgs e){
  closing=true;if(zoom!=null)zoom.Dispose();drag.Dispose();timer.Dispose();custom.Dispose();timeEndPeriod(1);renderer.Dispose();if(hidden)ChangeCursor(false);tray.Dispose();yarn.Dispose();pointer.Dispose();base.OnFormClosed(e);
 }
 void Schedule(object state){
  if(closing || System.Threading.Interlocked.Exchange(ref scheduled,1)!=0)return;
  try{
   BeginInvoke((Action)(()=>{
    System.Threading.Interlocked.Exchange(ref scheduled,0);
    if(!closing)DrawCat();
   }));
  }catch(InvalidOperationException){}
 }
 async void DrawCat(){
  Point mouse=Cursor.Position;
  if(mouse!=lastPointer)UpdatePointer(mouse);
  MaintainOrder();
  double now=Now;
  if(rendering || closing || now<nextFrame)return;
  nextFrame=Math.Max(now+.008,nextFrame+1.0/60);
  rendering=true;
  try{
   double dt=Math.Min(.05,now-lastTick);lastTick=now;
   UpdateDrag(mouse);
   Point target=mouse;
   if(yarn.Visible){
    if(drag.Ball)target.Offset(drag.BallOffset);
    yarn.Step(target,drag.Active && drag.Ball,dt);
    if(drag.Ball)target=yarn.Center;
   }
   if(drag.Active||options.WebMotion){follow.X=target.X;follow.Y=target.Y;}
   else follow.Step(mouse,dt,options);
   var desktop=SystemInformation.VirtualScreen;
   int scale=options.Scale;
   string command=String.Format(System.Globalization.CultureInfo.InvariantCulture,
    "{0:F3} {1} {2} {3} {4} {5} {6} {7} {8} {9} {10}",now*1000,
    (int)Math.Round(follow.X)-desktop.Left,(int)Math.Round(follow.Y)-desktop.Top,
    desktop.Width,desktop.Height,scale,coats[(int)options.Coat],options.Sit,
    options.Sleep,options.Shake?1:0,String.Join(" ",events));
   bool trial=now-trialStart<4 && !drag.Active;
   if(trial)command+=" preview="+Clips.Keys[trialAction]+"=0="+(int)((now-trialStart)*1000);
   events.Clear();
   await renderer.Render(command);
   if(closing)return;
   var origin=renderer.Origin;
   origin.Offset(desktop.Location);
   if(trial)origin=new Point(mouse.X-128*scale/100,mouse.Y-128*scale/100);
   if(yarn.Visible && !drag.Active && renderer.Paw!=0){
    var hit=renderer.Hit;
    hit.Offset(desktop.Location);
    yarn.Kick(hit,renderer.Yaw,renderer.Paw,scale*.0116);
   }
   int side=(int)Math.Round(256*scale/100.0);
   int action=renderer.Motion;
   string id=trial?trialId:action>=0 && action<16?options.Slots[Clips.Slot(options,action)]:null;
   Bitmap output=custom.Frame(id,now*1000)??renderer.Image;
   if(side!=256){
    if(frame.Width!=side || frame.Height!=side){
     frame.Dispose();frame=new Bitmap(side,side,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
    }
    using(var g=Graphics.FromImage(frame)){
     g.CompositingMode=System.Drawing.Drawing2D.CompositingMode.SourceCopy;
     g.DrawImage(output,new Rectangle(0,0,side,side));
    }
    output=frame;
   }
   Point current=Cursor.Position;
   bool wasShell=shellCursor.Active;
   if(hidden && shellCursor.Needed(current,Now) &&
      shellCursor.Paint(output,origin,current,arrow,options.Pointer==PointerStyle.金点?4:1,options.Opacity,Now)){
    if(!wasShell){
     PaintAt(output,origin,0);
     UpdatePointer(current);
    }
    return;
   }
   if(wasShell){
    shellCursor.Reset();
    ChangeCursor(true);
    UpdatePointer(current);
   }
   PaintAt(output,origin,options.Opacity);
  }catch(Exception error){
   if(!closing){
    if(hidden)ChangeCursor(false);
    System.IO.File.WriteAllText(System.IO.Path.Combine(Application.StartupPath,"render-error.txt"),error.ToString());
    Close();
   }
  }finally{rendering=false;}
 } [STAThread] static void Main(string[] args){
  if(args.Length==2 && args[0]=="watch"){
   try{
    var parent=Process.GetProcessById(int.Parse(args[1]));
    if(parent.MainModule.FileName!=Application.ExecutablePath)return;
    using(var ready=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"CatCursorReady"+args[1])){
     ready.Set();parent.WaitForExit();
    }
   }finally{Restore();}
   return;
  }
  bool fresh;
  using(var guard=new System.Threading.Mutex(true,"CatCursorDesktop",out fresh)){
   if(!fresh)return;
   SetProcessDPIAware();
   try{Application.Run(new Cat());}finally{Restore();}
  }
 }
}
