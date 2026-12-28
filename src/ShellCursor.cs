using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// Start and Search can occupy a shell layer above ordinary topmost windows.
sealed class ShellCursor {
 [StructLayout(LayoutKind.Sequential)]
 struct Info {public int icon,x,y;public IntPtr mask,color;}
 [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point pt);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out int pid);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern IntPtr CreateIconIndirect(ref Info info);
 [DllImport("user32.dll")] static extern bool SetSystemCursor(IntPtr cursor,int id);
 [DllImport("user32.dll")] static extern bool DestroyCursor(IntPtr cursor);
 [DllImport("gdi32.dll")] static extern IntPtr CreateBitmap(int w,int h,uint planes,uint bits,IntPtr data);
 [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
 double nextCheck,nextPaint;
 bool overShell;
 public bool Active {get;private set;}
 static bool IsShell(IntPtr window){
  int pid;
  if(GetWindowThreadProcessId(window,out pid)==0 || pid==0)return false;
  try{
   using(var process=Process.GetProcessById(pid)){
    switch(process.ProcessName){
     case "StartMenuExperienceHost":case "SearchHost":case "SearchApp":return true;
    }
   }
  }catch(ArgumentException){}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
  return false;
 }
 public bool Needed(Point pt,double now){
  if(now>=nextCheck){
   nextCheck=now+.05;
   overShell=IsShell(WindowFromPoint(pt)) || IsShell(GetForegroundWindow());
  }
  return overShell;
 }
 public void Reset(){Active=false;nextPaint=nextCheck=0;}
 static bool Install(Bitmap image,int id){
  Info data=new Info{x=128,y=128};
  data.color=image.GetHbitmap(Color.FromArgb(0));
  data.mask=CreateBitmap(256,256,1,1,IntPtr.Zero);
  try{
   if(data.mask==IntPtr.Zero)return false;
   var cursor=CreateIconIndirect(ref data);
   if(cursor==IntPtr.Zero)return false;
   if(SetSystemCursor(cursor,id))return true;
   DestroyCursor(cursor);return false;
  }finally{DeleteObject(data.color);DeleteObject(data.mask);}
 }
 public bool Paint(Bitmap pet,Point origin,Point mouse,Bitmap arrow,int offset,int opacity,double now){
  if(now<nextPaint)return Active;
  nextPaint=now+1.0/30;
  using(var image=new Bitmap(256,256,PixelFormat.Format32bppPArgb))
  using(var g=Graphics.FromImage(image))
  using(var attributes=new ImageAttributes()){
   g.DrawImageUnscaled(arrow,128-offset,128-offset);
   float ratio=Math.Min(1f,216f/pet.Width);
   int size=(int)Math.Round(pet.Width*ratio);
   int x=(int)Math.Round((origin.X+pet.Width*.5-mouse.X)*ratio);
   int y=(int)Math.Round((origin.Y+pet.Height*.5-mouse.Y)*ratio);
   var dest=new Rectangle(128-size/2+Math.Max(-44,Math.Min(44,x)),128-size/2+Math.Max(-32,Math.Min(48,y)),size,size);
   attributes.SetColorMatrix(new ColorMatrix{Matrix33=opacity/100f});
   g.DrawImage(pet,dest,0,0,pet.Width,pet.Height,GraphicsUnit.Pixel,attributes);
   g.Flush();
   if(Install(image,32512)){
    Active=true;
    Install(image,32649);
    Install(image,32513);
   }
  }
  return Active;
 }
}
