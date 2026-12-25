using System;
using System.Drawing;
using System.Windows.Forms;
using System.ComponentModel;
using System.IO;
using System.Xml.Serialization;

public enum PointerStyle { 箭头, 金点, 隐藏, 系统默认 }
public enum Pet { 黑猫, 橘猫, 棕狗, 巴哥犬, 腊肠犬, 金丝熊, 灰兔 }
public class Options {
 [Category("外观"),DisplayName("宠物外观")] public Pet Coat {get;set;}
 [Category("互动"),DisplayName("毛线球"),Description("Ctrl + Alt + Y 显示或隐藏，按住球拖动，松开可甩球。")] public bool YarnBall {get;set;}
 [Category("跟随"),DisplayName("最高速度（像素/秒）")] public int Speed {get;set;}
 [Category("跟随"),DisplayName("跟随延迟（毫秒）")] public int Lag {get;set;}
 [Category("外观"),DisplayName("小猫大小（%）")] public int Scale {get;set;}
 [Category("外观"),DisplayName("小猫透明度（% 不透明）")] public int Opacity {get;set;}
 [Category("外观"),DisplayName("光标样式"),Description("箭头和金点位于小猫下层。系统默认由 Windows 置顶显示。")] public PointerStyle Pointer {get;set;}
 [Category("互动"),DisplayName("点击拍爪")] public bool Paws {get;set;}
 [Category("互动"),DisplayName("滚轮翻滚")] public bool Roll {get;set;}
 [Category("互动"),DisplayName("晃动鼠标触发动作")] public bool Shake {get;set;}
 [Category("休息"),DisplayName("坐下等待（秒）")] public int Sit {get;set;}
 [Category("休息"),DisplayName("趴下等待（秒，0 关闭）")] public int Sleep {get;set;}
 [Category("跟随"),DisplayName("网页跟随模式"),Description("关闭后使用自定义速度和延迟。")] public bool WebMotion {get;set;}
 [Category("外观"),DisplayName("Ctrl + 滚轮调整大小")] public bool WheelResize {get;set;}
 public Options(){WebMotion=WheelResize=true;Speed=1050;Lag=115;Scale=100;Opacity=100;Paws=Roll=Shake=true;Sit=1;Sleep=5;}
 static string path=Path.Combine(Application.StartupPath,"settings.xml");
 static XmlSerializer serializer=new XmlSerializer(typeof(Options));
 public void Normalize(){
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
class SettingsWindow:Form {
 public SettingsWindow(Options options,Action<Options> apply){
  Text="桌面小猫 · 设置";ClientSize=new Size(420,490);StartPosition=FormStartPosition.CenterScreen;
  Font=new Font("Microsoft YaHei UI",10);TopMost=true;
  var grid=new PropertyGrid{Dock=DockStyle.Fill,ToolbarVisible=false,SelectedObject=options};
  var reset=new Button{Text="恢复默认",AutoSize=true};
  var bar=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=45};
  bar.Controls.Add(reset);bar.Controls.Add(new Label{AutoSize=true,Text="修改后即时生效并保存",Padding=new Padding(6,8,0,0)});
  Controls.Add(grid);Controls.Add(bar);
  grid.PropertyValueChanged+=(s,e)=>{options.Normalize();apply(options);grid.Refresh();};
  reset.Click+=(s,e)=>{options=new Options();grid.SelectedObject=options;apply(options);};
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
