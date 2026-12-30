using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;

static class Chrome {
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int data,int size);
 public static void Round(Form f){
  f.HandleCreated+=(s,e)=>{int corners=2;DwmSetWindowAttribute(f.Handle,33,ref corners,4);};
 }
 public static void Drag(Form f,Control c){
  Point offset=Point.Empty;
  c.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left)offset=f.PointToClient(Cursor.Position);};
  c.MouseMove+=(s,e)=>{
   if(c.Capture && e.Button==MouseButtons.Left){
    var p=Cursor.Position;var a=Screen.FromPoint(p).WorkingArea;
    f.Location=new Point(Math.Min(a.Right-80,Math.Max(a.Left-f.Width+100,p.X-offset.X)),Math.Max(a.Top,Math.Min(a.Bottom-46,p.Y-offset.Y)));
   }
  };
 }
}
sealed class RangeSlider:Control {
 public int Minimum,Maximum;
 int current;
 public event EventHandler ValueChanged;
 public int Value{
  get{return current;}
  set{
   int v=Math.Max(Minimum,Math.Min(Maximum,value));
   if(current==v)return;
   current=v;Invalidate();if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);
  }
 }
 public RangeSlider(){
  DoubleBuffered=true;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.Slider;
 }
 void Seek(int x){Value=Minimum+(int)Math.Round((Maximum-Minimum)*(x-10.0)/(Width-20));}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Focus();Seek(e.X);}}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture && e.Button==MouseButtons.Left)Seek(e.X);}
 protected override bool IsInputKey(Keys k){return (k>=Keys.Left && k<=Keys.Down)||base.IsInputKey(k);}
 protected override void OnKeyDown(KeyEventArgs e){
  base.OnKeyDown(e);
  if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Down)Value--;
  if(e.KeyCode==Keys.Right||e.KeyCode==Keys.Up)Value++;
  if(e.KeyCode==Keys.Home)Value=Minimum;
  if(e.KeyCode==Keys.End)Value=Maximum;
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  int x=10+(Width-20)*(current-Minimum)/(Maximum-Minimum);
  using(var b=new SolidBrush(ForeColor)){
   g.FillRectangle(Brushes.Gainsboro,10,15,Width-20,4);
   g.FillRectangle(b,10,15,x-10,4);
   g.FillEllipse(b,x-9,8,18,18);
   g.FillEllipse(Brushes.White,x-5,12,10,10);
   if(Focused && ShowFocusCues)g.DrawEllipse(Pens.DimGray,x-9,8,18,18);
  }
 }
}
