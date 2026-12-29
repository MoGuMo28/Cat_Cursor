using System;
using System.Drawing;
using System.Windows.Forms;

sealed class QuickMenu:Form {
 public static readonly string[] Pets={"Black cat","Ginger cat","Dog","Pug","Dachshund","Hamster","Rabbit","Whale Girl"};
 static readonly Bitmap atlas=new Bitmap(typeof(QuickMenu).Assembly.GetManifestResourceStream("pets.png"));
 static readonly Color amber=Color.FromArgb(233,181,58),line=Color.FromArgb(228,227,221);
 readonly ToolTip hints=new ToolTip();
 readonly Options opt;
 Button Item(int x,int y,int w,int h,string title,Action click){
  var b=new Button{FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,AccessibleName=title};
  b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=Color.White;
  b.SetBounds(x,y,w,h);b.Click+=(s,e)=>{click();if(!IsDisposed)Invalidate(true);};Controls.Add(b);return b;
 }
 void Row(int y,string glyph,string title,Func<bool> state,Action click){
  var b=Item(9,y,270,44,title,click);
  b.Paint+=(s,e)=>{
   var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   Theme.DrawText(g,title,b.Font,new Rectangle(46,0,160,b.Height),b.ForeColor,StringAlignment.Near);
   Icons.Draw(g,glyph,new Rectangle(12,11,22,22));
   if(state!=null){bool enabled=state();
    int x=214;
    using(var brush=new SolidBrush(enabled?amber:line)){
     g.FillEllipse(brush,x,11,22,22);g.FillRectangle(brush,x+11,11,20,22);g.FillEllipse(brush,x+20,11,22,22);
    }
    g.FillEllipse(Brushes.White,x+(enabled?23:3),14,16,16);
   }else if(title=="Settings")Icons.Draw(g,"next",new Rectangle(237,13,18,18));
  };
 }
 public QuickMenu(Options o,Action apply,Action yarn,Action pointer,Action settings,Action quit){
  opt=o;Text="Cat Cursor";Font=new Font(Theme.Typeface,10);
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;DoubleBuffered=true;
  StartPosition=FormStartPosition.Manual;ClientSize=new Size(288,322);
  BackColor=Color.FromArgb(246,246,243);ForeColor=Color.FromArgb(29,27,24);Chrome.Round(this);
  Chrome.Drag(this,this);
  var close=Item(246,6,34,30,"",Close);
  close.AccessibleName="Close";
  close.Paint+=(s,e)=>Icons.Draw(e.Graphics,"close",new Rectangle(8,6,18,18));
  for(int i=0;i<Pets.Length;i++){
   int k=i;
   var b=Item(12+i*33,104,32,42,"",()=>{o.Coat=(Pet)k;apply();});
   b.AccessibleName=Pets[i];hints.SetToolTip(b,Pets[i]);
   b.Paint+=(s,e)=>{e.Graphics.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
    e.Graphics.DrawImage(atlas,new Rectangle(1,4,30,30),128*k,0,128,128,GraphicsUnit.Pixel);
    if((int)o.Coat==k)using(var brush=new SolidBrush(amber))e.Graphics.FillRectangle(brush,5,39,22,2);};
  }
  Row(161,"yarn","Yarn ball",()=>o.YarnBall,yarn);
  Row(218,"settings","Settings",null,settings);
  Row(262,"quit","Quit",null,()=>{Close();quit();});
  var p=Cursor.Position;var a=Screen.FromPoint(p).WorkingArea;
  Location=new Point(Math.Max(a.Left,Math.Min(p.X-Width/2,a.Right-Width)),Math.Max(a.Top,Math.Min(p.Y-Height,a.Bottom-Height)));
  FormClosed+=(s,e)=>hints.Dispose();
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  using(var pen=new Pen(line)){
   g.DrawRectangle(pen,0,0,Width-1,Height-1);
   foreach(int y in new[]{154,211})g.DrawLine(pen,16,y,272,y);
  }
  g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAlias;
  using(var f=new Font(Theme.Typeface,17,FontStyle.Bold))
  using(var b=new SolidBrush(ForeColor))g.DrawString(Text,f,b,16,23);
  g.DrawString(Pets[(int)opt.Coat],Font,Brushes.DimGray,19,60);
  g.DrawImage(atlas,new Rectangle(167,11,82,82),128*(int)opt.Coat,0,128,128,GraphicsUnit.Pixel);
 }
}
