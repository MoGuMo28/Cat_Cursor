using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed class PetInput : IDisposable {
 delegate IntPtr Hook(int code,IntPtr message,IntPtr data);
 [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int type,Hook callback,IntPtr module,uint thread);
 [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
 [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr message,IntPtr data);
 [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);
 [StructLayout(LayoutKind.Sequential)] struct CursorInfo {public int size,flags;public IntPtr handle;public Point position;}
 [DllImport("user32.dll")] static extern bool GetCursorInfo(ref CursorInfo info);
 public bool Busy {
  get {
   var info=new CursorInfo{size=Marshal.SizeOf(typeof(CursorInfo))};
   return GetCursorInfo(ref info) && info.flags==1 &&
    (info.handle==Cursors.WaitCursor.Handle || info.handle==Cursors.AppStarting.Handle);
  }
 }
 readonly Hook callback;
 readonly IntPtr hook;
 readonly Action<Point,int> move;
 public PetInput(Action<Point,int> move){
  this.move=move;
  callback=Mouse;
  hook=SetWindowsHookEx(14,callback,GetModuleHandle(null),0);
 }
 IntPtr Mouse(int code,IntPtr message,IntPtr data){
  if(code>=0 && message.ToInt32()==0x200)
   move(new Point(Marshal.ReadInt32(data),Marshal.ReadInt32(data,4)),Marshal.ReadInt32(data,16));
  return CallNextHookEx(hook,code,message,data);
 }
 public void Dispose(){if(hook!=IntPtr.Zero)UnhookWindowsHookEx(hook);}
}
