using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

sealed class SoftLabel:Label {
 protected override void OnPaint(PaintEventArgs e){
  Theme.DrawText(e.Graphics,Text,Font,ClientRectangle,ForeColor,
   TextAlign==ContentAlignment.MiddleRight?StringAlignment.Far:StringAlignment.Near);
 }
}

static class Theme {
 // Grayscale coverage keeps small text free of RGB subpixel fringes.
 public static void DrawText(Graphics g,string text,Font font,Rectangle bounds,Color color,StringAlignment align){
  g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAlias;
  using(var format=new StringFormat(StringFormatFlags.NoWrap){
   Alignment=align,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter})
  using(var brush=new SolidBrush(color))g.DrawString(text,font,brush,bounds,format);
 }
 static readonly System.Drawing.Text.PrivateFontCollection fonts=new System.Drawing.Text.PrivateFontCollection();
 public static readonly FontFamily Typeface;
 [System.Runtime.InteropServices.DllImport("gdi32.dll")]
 static extern IntPtr AddFontMemResourceEx(IntPtr data,int length,IntPtr reserved,out uint count);
 static Theme(){
  // Keep the font data alive for both GDI (native controls) and GDI+.
  foreach(string style in new[]{"Regular","Bold"}){
   using(var stream=typeof(Theme).Assembly.GetManifestResourceStream("Fredoka-"+style+".ttf"))
   using(var reader=new System.IO.BinaryReader(stream)){
    var bytes=reader.ReadBytes((int)stream.Length);
    var data=System.Runtime.InteropServices.Marshal.AllocHGlobal(bytes.Length);
    System.Runtime.InteropServices.Marshal.Copy(bytes,0,data,bytes.Length);
    uint count;
    AddFontMemResourceEx(data,bytes.Length,IntPtr.Zero,out count);
    fonts.AddMemoryFont(data,bytes.Length);
   }
  }
  Typeface=fonts.Families[0];
 }
 public static GraphicsPath Pill(int w,int h){
  var p=new GraphicsPath();
  int d=h-2;
  p.AddArc(1,1,d,d,90,180);p.AddArc(w-d-1,1,d,d,270,180);p.CloseFigure();
  return p;
 }
 public static void DrawCursor(Graphics g,PointerStyle style){
  g.SmoothingMode=SmoothingMode.AntiAlias;
  if(style==PointerStyle.BlackDot){
   g.FillEllipse(Brushes.White,0,0,10,10);
   g.FillEllipse(Brushes.Black,1,1,8,8);
  }else if(style==PointerStyle.CatPaw){
   using(var pad=new GraphicsPath())
   using(var outline=new Pen(Color.White,3))
   using(var pink=new SolidBrush(Color.FromArgb(255,155,157))){
    pad.AddBezier(4,14,4,12,7,8,10,8);
    pad.AddBezier(10,8,13,8,16,12,16,14);
    pad.AddBezier(16,14,16,20,12,16,10,17);
    pad.AddBezier(10,17,8,16,4,20,4,14);
    foreach(var pt in new[]{new Point(1,6),new Point(5,2),new Point(11,2),new Point(15,6)})
     pad.AddEllipse(pt.X,pt.Y,4,5);
    g.DrawPath(outline,pad);g.FillPath(pink,pad);g.DrawPath(Pens.Black,pad);
   }
  }
 }
}

sealed class ChoiceButton:Button {
 readonly string[] choices;
 readonly Action<int> changed;
 int index;
 public int SelectedIndex{
  get{return index;}
  set{index=value;Text=choices[index];Invalidate();}
 }
 public ChoiceButton(string[] items,int initial,Action<int> onChange){
  choices=items;changed=onChange;SelectedIndex=initial;Cursor=Cursors.Hand;
  FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;DoubleBuffered=true;
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.Clear(Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var path=Theme.Pill(Width,Height)){
   g.FillPath(Brushes.WhiteSmoke,path);
   if(Focused)g.DrawPath(Pens.Goldenrod,path);
  }
  Theme.DrawText(g,Text,Font,new Rectangle(15,0,Width-48,Height),ForeColor,
   StringAlignment.Near);
  using(var pen=new Pen(ForeColor,1.8f)){
   pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
   g.DrawLines(pen,new[]{new Point(Width-25,15),new Point(Width-20,20),new Point(Width-15,15)});
  }
 }
 protected override void OnClick(EventArgs e){
  base.OnClick(e);
  var menu=new ToolStripDropDown{Padding=Padding.Empty,AutoSize=true,DropShadowEnabled=true};
  var list=new Panel{BackColor=Color.White,Width=Width,Height=Math.Min(8,choices.Length)*36+10,AutoScroll=true};
  int width=Width-12-(choices.Length>8?SystemInformation.VerticalScrollBarWidth:0);
  for(int i=0;i<choices.Length;i++){
   int n=i;
   var row=new SoftButton{Font=Font,Text=choices[i],ForeColor=ForeColor,Cursor=Cursors.Hand,
    BackColor=i==index?Color.FromArgb(255,226,149):Color.FromArgb(248,248,245)};
   row.SetBounds(6,5+36*i,width,35);
   row.Click+=(s,args)=>{menu.Close();if(n!=index){SelectedIndex=n;changed(n);}};
   list.Controls.Add(row);
  }
  var host=new ToolStripControlHost(list){Margin=Padding.Empty,Padding=Padding.Empty,AutoSize=false,Size=list.Size};
  menu.Items.Add(host);
  menu.Opened+=(s,args)=>{
   using(var path=new GraphicsPath()){
    int w=menu.Width-28,h=menu.Height-28;
    path.AddArc(0,0,28,28,180,90);path.AddArc(w,0,28,28,270,90);
    path.AddArc(w,h,28,28,0,90);path.AddArc(0,h,28,28,90,90);
    path.CloseFigure();menu.Region=new Region(path);
   }
   list.Controls[index].Focus();
  };
  menu.Closed+=(s,args)=>{if(IsHandleCreated && !IsDisposed)BeginInvoke((Action)menu.Dispose);else menu.Dispose();};
  menu.Show(this,new Point(0,Height+4));
 }
}
