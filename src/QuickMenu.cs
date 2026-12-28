using System;
using System.Drawing;
using System.Windows.Forms;

sealed class QuickMenu:Form {
 public static readonly string[] Pets={"Black cat","Ginger cat","Dog","Pug","Dachshund","Hamster","Rabbit"};
 static readonly Bitmap atlas=new Bitmap(typeof(QuickMenu).Assembly.GetManifestResourceStream("pets.png"));
 static readonly Color amber=Color.FromArgb(233,181,58),line=Color.FromArgb(228,227,221);
 readonly ToolTip hints=new ToolTip();
 readonly Options opt;
 Button Item(int x,int y,int w,int h,string title,Action click){
  var b=new Button{FlatStyle=FlatStyle.Flat,Text=title,Cursor=Cursors.Hand,AccessibleName=title};
  b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=Color.White;
  b.SetBounds(x,y,w,h);b.Click+=(s,e)=>{Close();click();};Controls.Add(b);return b;
 }
 static readonly Font symbols=new Font("Segoe MDL2 Assets",12);
 void Row(int y,string glyph,string title,bool? state,Action click){
  var b=Item(9,y,270,44,title,click);
  b.Padding=new Padding(44,0,0,0);b.TextAlign=ContentAlignment.MiddleLeft;
  b.Paint+=(s,e)=>{
   var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   g.DrawString(glyph,symbols,Brushes.DimGray,12,14);
   if(state.HasValue){
    int x=214;
    using(var brush=new SolidBrush(state.Value?amber:line)){
     g.FillEllipse(brush,x,11,22,22);g.FillRectangle(brush,x+11,11,20,22);g.FillEllipse(brush,x+20,11,22,22);
    }
    g.FillEllipse(Brushes.White,x+(state.Value?23:3),14,16,16);
   }else if(title=="Settings")g.DrawString("\uE76C",symbols,Brushes.DimGray,236,14);
  };
 }
 public QuickMenu(Options o,Action apply,Action yarn,Action pointer,Action settings,Action quit){
  opt=o;Text="Cat Cursor";Font=new Font("Segoe UI Semibold",10);
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;DoubleBuffered=true;
  StartPosition=FormStartPosition.Manual;ClientSize=new Size(288,366);
  BackColor=Color.FromArgb(246,246,243);ForeColor=Color.FromArgb(29,27,24);Chrome.Round(this);
  Item(246,6,34,30,"×",()=>{});
  for(int i=0;i<Pets.Length;i++){
   int k=i;
   var b=Item(11+i*38,104,37,42,"",()=>{o.Coat=(Pet)k;apply();});
   b.AccessibleName=Pets[i];hints.SetToolTip(b,Pets[i]);
   b.Paint+=(s,e)=>{e.Graphics.DrawImage(atlas,new Rectangle(2,3,33,33),128*k,0,128,128,GraphicsUnit.Pixel);
    if((int)o.Coat==k)using(var brush=new SolidBrush(amber))e.Graphics.FillRectangle(brush,6,39,25,2);};
  }
  Row(161,"\uE916","Yarn ball",o.YarnBall,yarn);
  Row(205,"\uE962","System cursor",o.Pointer==PointerStyle.系统默认,pointer);
  Row(262,"\uE713","Settings",null,settings);
  Row(306,"\uE7E8","Quit",null,quit);
  var p=Cursor.Position;var a=Screen.FromPoint(p).WorkingArea;
  Location=new Point(Math.Max(a.Left,Math.Min(p.X-Width/2,a.Right-Width)),Math.Max(a.Top,Math.Min(p.Y-Height,a.Bottom-Height)));
  KeyPreview=true;KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Close();};
  Deactivate+=(s,e)=>{if(Visible)Close();};FormClosed+=(s,e)=>hints.Dispose();
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  using(var pen=new Pen(line)){
   g.DrawRectangle(pen,0,0,Width-1,Height-1);
   foreach(int y in new[]{154,255})g.DrawLine(pen,16,y,272,y);
  }
  using(var f=new Font("Segoe UI",17,FontStyle.Bold))
  using(var b=new SolidBrush(ForeColor))g.DrawString(Text,f,b,16,23);
  g.DrawString(Pets[(int)opt.Coat],Font,Brushes.DimGray,19,60);
  g.DrawImage(atlas,new Rectangle(167,11,82,82),128*(int)opt.Coat,0,128,128,GraphicsUnit.Pixel);
 }
}
