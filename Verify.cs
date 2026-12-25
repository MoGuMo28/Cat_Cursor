using System;
using System.Runtime.InteropServices;
class Verify {
 public delegate bool Callback(IntPtr w,IntPtr p);
 [DllImport("user32")] static extern bool EnumWindows(Callback c,IntPtr p);
 [DllImport("user32")] static extern int GetWindowThreadProcessId(IntPtr w,out int pid);
 [DllImport("user32")] static extern bool GetWindowRect(IntPtr w,[Out]int[] a);
 [DllImport("user32")] static extern bool IsWindowVisible(IntPtr w);
 [DllImport("user32")] static extern IntPtr GetWindow(IntPtr w,int k);
 [DllImport("user32")] static extern int GetWindowLong(IntPtr w,int k);
 static void Main(){
 var f=new Follow(System.Drawing.Point.Empty);var o=new Options();var t=new System.Drawing.Point(1050,0);f.Step(t,.016,o);Console.WriteLine(f.X);for(int i=0;i<180;i++)f.Step(t,.016,o);Console.WriteLine(f.X);
 EnumWindows((w,p)=>{int id;GetWindowThreadProcessId(w,out id);
 if(IsWindowVisible(w) && System.Diagnostics.Process.GetProcessById(id).ProcessName=="CatCursor"){int[] a=new int[4];GetWindowRect(w,a);Console.WriteLine(w+" owner "+GetWindow(w,4)+" "+String.Join(",",a)+" "+GetWindowLong(w,-20).ToString("X"));}
 return true;},IntPtr.Zero);}
}
