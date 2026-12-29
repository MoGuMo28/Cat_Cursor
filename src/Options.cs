using System;
using System.Drawing;
using System.Windows.Forms;
using System.ComponentModel;
using System.IO;
using System.Xml.Serialization;

// Preserve the original settings.xml values while changing the display order.
public enum PointerStyle {
 [XmlEnum("金点")] BlackDot,
 [XmlEnum("箭头")] CatPaw,
 [XmlEnum("系统默认")] SystemCursor,
 [XmlEnum("隐藏")] Hidden
}
public enum Pet { 黑猫, 橘猫, 棕狗, 巴哥犬, 腊肠犬, 金丝熊, 灰兔, WhaleGirl }
public class Options {
 public Pet Coat {get;set;}
 public bool YarnBall {get;set;}
 public int FrameCap {get;set;}
 public bool WalkSound {get;set;}
 public bool RunSound {get;set;}
 public bool LeftSound {get;set;}
 public bool RightSound {get;set;}
 public bool BothSound {get;set;}
 public bool SoundEnabled {get;set;}
 public int Volume {get;set;}
 public int Speed {get;set;}
 public int Lag {get;set;}
 public int Scale {get;set;}
 public int Opacity {get;set;}
 public PointerStyle Pointer {get;set;}
 public bool Paws {get;set;}
 public bool Roll {get;set;}
 public bool Shake {get;set;}
 public int Sit {get;set;}
 public int Sleep {get;set;}
 public bool WebMotion {get;set;}
 public bool WheelResize {get;set;}
 public string[] Slots=new string[Clips.Coats.Length*16];
 public Options(){WalkSound=RunSound=LeftSound=RightSound=BothSound=SoundEnabled=true;Volume=35;WebMotion=false;Pointer=PointerStyle.BlackDot;YarnBall=true;WheelResize=true;Speed=1050;Lag=115;Scale=100;Opacity=100;Paws=Roll=Shake=true;Sit=1;Sleep=5;}
 static string path=Path.Combine(Application.StartupPath,"settings.xml");
 static XmlSerializer serializer=new XmlSerializer(typeof(Options));
 public void Normalize(){
  if(Slots==null || Slots.Length!=Clips.Coats.Length*16)Array.Resize(ref Slots,Clips.Coats.Length*16);
  Volume=Math.Max(0,Math.Min(100,Volume));FrameCap=FrameCap==0?0:Math.Max(24,Math.Min(500,FrameCap));
  Speed=Math.Max(50,Math.Min(8000,Speed));Lag=Math.Max(10,Math.Min(1500,Lag));
  Scale=Math.Max(40,Math.Min(400,Scale));Opacity=Math.Max(15,Math.Min(100,Opacity));
  Sit=Math.Max(1,Math.Min(3600,Sit));Sleep=Sleep<=0?0:Math.Max(Sit+1,Math.Min(7200,Sleep));
 }
 public static Options Load(){
  try{using(var f=File.OpenRead(path)){var o=(Options)serializer.Deserialize(f);o.Normalize();return o;}}
  catch(Exception){return new Options();}
 }
 public void Save(){
  using(var f=File.Create(path+".tmp"))serializer.Serialize(f,this);
  if(File.Exists(path))File.Replace(path+".tmp",path,null);else File.Move(path+".tmp",path);
 }
}
class Follow {
 public double X,Y,Velocity;
 public Follow(Point start){X=start.X;Y=start.Y;}
 public void Step(Point target,double dt,Options o){
  double dx=target.X-X,dy=target.Y-Y,d=Math.Sqrt(dx*dx+dy*dy);
  if(d==0){Velocity=0;return;}
  double stride=Math.Min(o.Speed*dt,Math.Max(Math.Min(d,40*dt),d*(1-Math.Exp(-1000*dt/o.Lag))));
  Velocity=dt>0?stride/dt:0;
  if(stride>=d){X=target.X;Y=target.Y;return;}
  X+=dx*stride/d;Y+=dy*stride/d;
 }
}
