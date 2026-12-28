using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

sealed class SoftButton : Button {
 public string Symbol;
 bool hover;
 public SoftButton(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;DoubleBuffered=true;}
 protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;
  g.Clear(Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
  int d=Math.Min(Width,Height)-4;int y=(Height-d)/2;
  using(var path=new GraphicsPath()){
   path.AddArc(2,y,d,d,90,180);path.AddArc(Width-d-2,y,d,d,270,180);path.CloseFigure();
   using(var brush=new SolidBrush(hover?ControlPaint.Light(BackColor,.32f):BackColor))g.FillPath(brush,path);
   if(hover||Focused&&ShowFocusCues||BackColor==Parent.BackColor)
    using(var pen=new Pen(hover||Focused&&ShowFocusCues?Color.Goldenrod:Color.Gainsboro))g.DrawPath(pen,path);
  }
  if(Symbol!=null)Icons.Draw(g,Symbol,new Rectangle((Width-20)/2,(Height-20)/2,20,20));
  else TextRenderer.DrawText(g,Text,Font,ClientRectangle,ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter);
 }
}

// Keep a continuous offset so crossing the last item never jumps the pointer.
sealed class LoopStrip:Control {
 readonly int Pitch;
 readonly int diameter;
 readonly int count;
 readonly Func<int> selected;
 readonly Action<int> choose;
 readonly Action<Graphics,int,Rectangle> paintItem;
 readonly Timer settle=new Timer{Interval=15};
 double offset,target;
 int anchor;
 double start;
 bool pressed,dragged;
 public LoopStrip(int length,bool compact,Func<int> current,Action<int> pick,Action<Graphics,int,Rectangle> draw){
  Pitch=compact?80:88;diameter=compact?64:78;
  count=length;selected=current;choose=pick;paintItem=draw;
  DoubleBuffered=true;Cursor=Cursors.Hand;TabStop=true;
  offset=target=selected()*Pitch;
  settle.Tick+=(s,e)=>{
   offset+=(target-offset)*.32;
   if(Math.Abs(offset-target)<.4){offset=target;settle.Stop();}
   Invalidate();
  };
 }
 int Wrap(int n){return (n%count+count)%count;}
 int Index(int x){return (int)Math.Round((offset+x-Width/2.0)/Pitch);}
 void MoveTo(double pos){target=pos;settle.Start();}
 public void Reveal(){
  int n=selected();
  MoveTo((n+count*Math.Round((offset/Pitch-n)/count))*Pitch);
  Invalidate();
 }
 protected override void OnMouseDown(MouseEventArgs e){
  base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;
  Focus();settle.Stop();Capture=true;pressed=true;dragged=false;anchor=e.X;start=offset;
 }
 protected override void OnMouseMove(MouseEventArgs e){
  base.OnMouseMove(e);if(!pressed)return;
  if(Math.Abs(e.X-anchor)>4)dragged=true;
  if(dragged){offset=start+anchor-e.X;Invalidate();}
 }
 protected override void OnMouseUp(MouseEventArgs e){
  if(pressed&&e.Button==MouseButtons.Left){
   pressed=false;Capture=false;
   if(dragged)MoveTo(Math.Round(offset/Pitch)*Pitch);
   else if(ClientRectangle.Contains(e.Location)){choose(Wrap(Index(e.X)));Reveal();}
  }
  base.OnMouseUp(e);
 }
 protected override void OnMouseCaptureChanged(EventArgs e){
  if(pressed&&!Capture){pressed=false;MoveTo(Math.Round(offset/Pitch)*Pitch);}
  base.OnMouseCaptureChanged(e);
 }
 protected override void OnMouseWheel(MouseEventArgs e){MoveTo((Math.Round(target/Pitch)-Math.Sign(e.Delta))*Pitch);}
 protected override bool IsInputKey(Keys k){return k==Keys.Left||k==Keys.Right||base.IsInputKey(k);}
 protected override void OnKeyDown(KeyEventArgs e){
  if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right){choose(Wrap(selected()+(e.KeyCode==Keys.Left?-1:1)));Reveal();}
  base.OnKeyDown(e);
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  int center=Index(Width/2);
  for(int j=center-4;j<=center+4;j++){
   int x=(int)Math.Round(Width/2.0+j*Pitch-offset),k=Wrap(j);
   if(x<-42||x>Width+42)continue;
   var rect=new Rectangle(x-diameter/2,42-diameter/2,diameter,diameter);
   bool on=k==selected();
   g.FillEllipse(on?Brushes.Cornsilk:Brushes.White,rect);
   if(on)using(var pen=new Pen(Color.FromArgb(233,181,58),2))g.DrawEllipse(pen,rect);
   paintItem(g,k,rect);
  }
  foreach(bool right in new[]{false,true}){
   var edge=new Rectangle(right?Width-32:0,0,32,Height);
   var clear=Color.FromArgb(0,BackColor);
   using(var brush=new LinearGradientBrush(new Point(edge.Left-1,0),new Point(edge.Right+1,0),right?clear:BackColor,right?BackColor:clear))g.FillRectangle(brush,edge);
   using(var cover=new SolidBrush(BackColor))g.FillRectangle(cover,right?Width-2:0,0,2,Height);
  }
 }
 protected override void Dispose(bool disposing){if(disposing)settle.Dispose();base.Dispose(disposing);}
}
