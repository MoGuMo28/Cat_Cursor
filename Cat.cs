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
 Options options=Options.Load();
 Follow follow;
 double lastTick;
 Overlay pointer=new Overlay();
 Bitmap arrow=new Bitmap(32,32);
 Point lastPointer;
 SettingsWindow settings;
 bool guarded;
 void OpenSettings(){
  if(settings==null || settings.IsDisposed)settings=new SettingsWindow(options,Apply);
  settings.Show();settings.Activate();
 }
 void Apply(Options value){
  options=value;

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
  pointer.PaintAt(arrow,new Point(mouse.X-offset,mouse.Y-offset),100);
  SetWindowPos(pointer.Handle,Handle,0,0,0,0,0x213);
 }
 void SwitchPointer(){
  options.Pointer=hidden?PointerStyle.系统默认:PointerStyle.箭头;
  Apply(options);
  if(settings!=null && !settings.IsDisposed)settings.Refresh();
 } Bitmap sheet=new Bitmap(typeof(Cat).Assembly.GetManifestResourceStream("cat.png"));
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
  if(!hide){Restore();hidden=toggle.Checked=false;return;}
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
  if(events.Count<12)events.Add(name);
 } protected override void WndProc(ref Message m){
  if(m.Msg==786){SwitchPointer();}
  if(m.Msg==255){
   int header=8+2*IntPtr.Size;
   uint size=128;
   IntPtr data=Marshal.AllocHGlobal(128);
   try{
    if(GetRawInputData(m.LParam,0x10000003,data,ref size,header)==header+24 && Marshal.ReadInt32(data)==0){
     int flags=Marshal.ReadInt16(data,header+4);
     if(options.Paws && (flags&1)!=0)QueueAction((ModifierKeys&Keys.Control)!=0?"right":"left");
     if(options.Paws && (flags&4)!=0)QueueAction("right");
     if(options.Paws && (flags&16)!=0)QueueAction("both");
     if(options.Roll && (flags&0xc00)!=0)QueueAction("wheel"+(-Marshal.ReadInt16(data,header+6)));
    }
   }finally{Marshal.FreeHGlobal(data);}
  }
  base.WndProc(ref m);
 }
 Cat(){
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
  follow=new Follow(Cursor.Position);
  tray.Icon=Icon.FromHandle(sheet.Clone(new Rectangle(0,0,144,128),sheet.PixelFormat).GetHicon());
  tray.Text="Cat Cursor";
  tray.DoubleClick+=(s,e)=>OpenSettings();
  tray.ContextMenu=new ContextMenu(new[]{new MenuItem("设置…",(s,e)=>OpenSettings()),new MenuItem("切换系统光标    Ctrl+Alt+C",(s,e)=>SwitchPointer()),new MenuItem("-"),new MenuItem("伸懒腰",(s,e)=>QueueAction("stretch")),new MenuItem("喵喵",(s,e)=>QueueAction("meow")),new MenuItem("转圈",(s,e)=>QueueAction("loading")),new MenuItem("退出",(s,e)=>Close())});
  tray.Visible=true;

 }
 protected override void OnShown(EventArgs e){
  base.OnShown(e);
  Device d=new Device{page=1,usage=2,flags=256,window=Handle};
  if(!RegisterRawInputDevices(ref d,1,Marshal.SizeOf(d)))throw new Exception("Mouse registration failed");
  RegisterHotKey(Handle,1,0x4003,0x43);
  pointer.Show();timeBeginPeriod(1);lastTick=Now-.02;
  timer=new System.Threading.Timer(Schedule,null,0,4);
  var info=new ProcessStartInfo(Application.ExecutablePath,"watch "+Process.GetCurrentProcess().Id){UseShellExecute=false,CreateNoWindow=true};
  using(var ready=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"CatCursorReady"+Process.GetCurrentProcess().Id)){Process.Start(info);guarded=ready.WaitOne(3000);Apply(options);}
 }
 protected override void OnFormClosed(FormClosedEventArgs e){
  closing=true;timer.Dispose();timeEndPeriod(1);renderer.Dispose();if(hidden)ChangeCursor(false);tray.Dispose();pointer.Dispose();base.OnFormClosed(e);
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
  double now=Now;
  if(rendering || closing || now<nextFrame)return;
  nextFrame=Math.Max(now+.008,nextFrame+1.0/60);
  rendering=true;
  try{
   double dt=Math.Min(.05,now-lastTick);lastTick=now;
   follow.Step(mouse,dt,options);
   var center=new Point((int)Math.Round(follow.X),(int)Math.Round(follow.Y));
   string command=String.Format(System.Globalization.CultureInfo.InvariantCulture,
    "{0:F3} {1} {2} {3} {4} {5} {6}",now*1000,center.X,center.Y,
    options.Sit,options.Sleep,options.Shake?1:0,String.Join(" ",events));
   events.Clear();
   await renderer.Render(command);
   if(closing)return;
   int side=2*(96*options.Scale/100);
   Bitmap output=renderer.Image;
   if(side!=192){
    if(frame.Width!=side || frame.Height!=side){
     frame.Dispose();frame=new Bitmap(side,side,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
    }
    using(var g=Graphics.FromImage(frame)){
     g.CompositingMode=System.Drawing.Drawing2D.CompositingMode.SourceCopy;
     g.DrawImage(renderer.Image,new Rectangle(0,0,side,side));
    }
    output=frame;
   }
   PaintAt(output,new Point(center.X-side/2,center.Y-side/2),options.Opacity);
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





