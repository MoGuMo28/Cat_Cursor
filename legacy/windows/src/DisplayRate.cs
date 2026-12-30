using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;

// Query the display containing the pet or preview, including after a hot plug.
sealed class DisplayRate {
 [StructLayout(LayoutKind.Explicit,Size=220)]
 struct Mode {
  [FieldOffset(68)] public ushort size;
  [FieldOffset(184)] public int frequency;
 }
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]
 static extern bool EnumDisplaySettings(string device,int mode,ref Mode info);
 double check;
 int hz=60;
 public int Target(Point location,double seconds,int cap){
  if(seconds>=check){
   check=seconds+.5;
   var m=new Mode{size=220};
   hz=EnumDisplaySettings(Screen.FromPoint(location).DeviceName,-1,ref m)&&m.frequency>1?m.frequency:60;
  }
  return cap==0?hz:Math.Min(hz,cap);
 }
 public static double Next(double now,double due,int rate){
  double step=1.0/rate;
  return Math.Max(now+step*.5,due+step);
 }
}
