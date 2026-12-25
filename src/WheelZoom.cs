using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed class WheelZoom : IDisposable {
 delegate IntPtr MouseProc(int code,IntPtr msg,IntPtr data);
 [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int type,MouseProc handler,IntPtr module,uint thread);
 [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
 [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr msg,IntPtr data);
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);
 readonly MouseProc callback;
 readonly Control owner;
 readonly Action<int> change;
 readonly IntPtr handle;
 int remainder;
 public bool Enabled=true;
 public bool Installed {get{return handle!=IntPtr.Zero;}}
 public WheelZoom(Control owner,Action<int> change){
  this.owner=owner;this.change=change;
  callback=ProcessWheel;
  handle=SetWindowsHookEx(14,callback,GetModuleHandle(null),0);
 }
 IntPtr ProcessWheel(int code,IntPtr msg,IntPtr data){
  if(code>=0 && msg.ToInt32()==0x20a && Enabled && (GetAsyncKeyState(17)&0x8000)!=0 && !owner.IsDisposed){
   remainder+=Marshal.ReadInt16(data,10);
   int ticks=remainder/120;
   remainder%=120;
   if(ticks!=0)owner.BeginInvoke(change,ticks);
   return new IntPtr(1);
  }
  return CallNextHookEx(handle,code,msg,data);
 }
 public void Dispose(){if(Installed)UnhookWindowsHookEx(handle);}
}
