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

sealed class LoopStrip:Control {
 readonly int pitch,diameter,count;
 readonly Func<int> selected,variant;
 readonly Action<int> choose;
 readonly Action<Graphics,int,Rectangle> paintItem;
 readonly Timer settle=new Timer{Interval=8};
 readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
 double offset,target,velocity,start,lastMove,lastTick;
 int anchor,cachedSelection=-1,cachedVariant=-1;
 bool pressed,dragged;
 Bitmap ribbon;
 double Now {get{return clock.Elapsed.TotalSeconds;}}
 double Center {get{return (count-1)*pitch*.5;}}
 bool Overflow {get{return (count-1)*pitch+diameter+4>Width;}}
 public LoopStrip(int length,bool compact,Func<int> current,Func<int> appearance,Action<int> pick,Action<Graphics,int,Rectangle> draw){
  pitch=compact?54:88;diameter=compact?38:78;
  count=length;selected=current;variant=appearance;choose=pick;paintItem=draw;
  DoubleBuffered=true;Cursor=Cursors.Hand;TabStop=true;
  settle.Tick+=(s,e)=>Advance();
 }
 protected override void OnSizeChanged(EventArgs e){
  base.OnSizeChanged(e);
  if(selected==null)return;
  settle.Stop();velocity=0;
  offset=target=Overflow?selected()*pitch:Center;
  ClearRibbon();Invalidate();
 }
 int Wrap(int n){return (n%count+count)%count;}
 int Index(int x){return (int)Math.Round((offset+x-Width/2.0)/pitch);}
 void MoveTo(double pos,double speed=0){
  target=Overflow?pos:Center;velocity=speed;lastTick=Now;settle.Start();
 }
 void Settle(double speed){
  if(!Overflow){MoveTo(Center,Math.Max(-350,Math.Min(350,speed)));return;}
  speed=Math.Max(-3600,Math.Min(3600,speed));
  MoveTo(Math.Round((offset+speed*.17)/pitch)*pitch,speed);
 }
 void Advance(){
  if(pressed)return;
  double now=Now,dt=now-lastTick;lastTick=now;
  // Exact damped spring solution keeps the release smooth across delayed frames.
  double rate=Overflow?13:17,damping=Overflow?0:12;
  double delta=offset-target,decay=Math.Exp(-rate*dt);
  if(damping==0){
   double v=velocity+rate*delta;
   offset=target+(delta+v*dt)*decay;
   velocity=(velocity-rate*v*dt)*decay;
  }else{
   double a=Math.Cos(damping*dt),b=Math.Sin(damping*dt);
   double v=(velocity+rate*delta)/damping;
   offset=target+decay*(a*delta+b*v);
   velocity=decay*(a*velocity-b*(delta*damping+rate*v));
  }
  if(Math.Abs(offset-target)<.2 && Math.Abs(velocity)<4){
   offset=target=Overflow?Wrap((int)Math.Round(target/pitch))*pitch:Center;
   velocity=0;settle.Stop();
  }
  Invalidate();
 }
 public void Reveal(){
  if(pressed)return;
  int n=selected();
  MoveTo((n+count*Math.Round((offset/pitch-n)/count))*pitch);
  Invalidate();
 }
 protected override void OnMouseDown(MouseEventArgs e){
  base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;
  Focus();settle.Stop();Capture=true;pressed=true;dragged=false;
  anchor=e.X;start=offset;velocity=0;lastMove=Now;
 }
 protected override void OnMouseMove(MouseEventArgs e){
  base.OnMouseMove(e);if(!pressed)return;
  if(Math.Abs(e.X-anchor)>4)dragged=true;
  if(!dragged)return;
  double now=Now,dt=Math.Max(.001,now-lastMove),next=start+anchor-e.X;
  if(!Overflow){
   double range=Math.Max(8,(Width-(count-1)*pitch-diameter)*.48);
   next=Center+range*Math.Tanh((next-Center)/range);
  }
  velocity+=((next-offset)/dt-velocity)*(1-Math.Exp(-dt*24));
  lastMove=now;
  if((int)Math.Round(offset)!=(int)Math.Round(next))Invalidate();
  offset=next;
 }
 protected override void OnMouseUp(MouseEventArgs e){
  if(pressed&&e.Button==MouseButtons.Left){
   pressed=false;Capture=false;
   int n=Index(e.X);
   if(!dragged && ClientRectangle.Contains(e.Location) && (Overflow||n>=0&&n<count)){
    choose(Wrap(n));Reveal();
   }else Settle(dragged?velocity*Math.Exp(-30*(Now-lastMove)):0);
  }
  base.OnMouseUp(e);
 }
 protected override void OnMouseCaptureChanged(EventArgs e){
  if(pressed&&!Capture){pressed=false;Settle(0);}
  base.OnMouseCaptureChanged(e);
 }
 protected override void OnMouseWheel(MouseEventArgs e){
  if(!pressed&&Overflow)MoveTo((Math.Round(target/pitch)-Math.Sign(e.Delta))*pitch);
 }
 protected override bool IsInputKey(Keys k){return k==Keys.Left||k==Keys.Right||base.IsInputKey(k);}
 protected override void OnKeyDown(KeyEventArgs e){
  if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right){choose(Wrap(selected()+(e.KeyCode==Keys.Left?-1:1)));Reveal();}
  base.OnKeyDown(e);
 }
 void ClearRibbon(){if(ribbon!=null)ribbon.Dispose();ribbon=null;}
 void PrepareRibbon(){
  int current=selected(),style=variant();
  if(ribbon!=null&&current==cachedSelection&&style==cachedVariant)return;
  ClearRibbon();cachedSelection=current;cachedVariant=style;
  // The strip is opaque. Keep antialiased labels on the same background as the window.
  ribbon=new Bitmap(count*pitch,Height,System.Drawing.Imaging.PixelFormat.Format32bppRgb);
  using(var g=Graphics.FromImage(ribbon))
  using(var pen=new Pen(Color.FromArgb(233,181,58),2)){
   g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
   g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   g.PixelOffsetMode=PixelOffsetMode.Half;
   for(int k=0;k<count;k++){
    var rect=new Rectangle(k*pitch+(pitch-diameter)/2,42-diameter/2,diameter,diameter);
    g.FillEllipse(k==current?Brushes.Cornsilk:Brushes.White,rect);
    if(k==current)g.DrawEllipse(pen,rect);
    paintItem(g,k,rect);
   }
  }
 }
 protected override void OnPaint(PaintEventArgs e){
  PrepareRibbon();
  var g=e.Graphics;
  int x=(int)Math.Round((Width-pitch)*.5-offset);
  if(!Overflow){g.DrawImageUnscaled(ribbon,x,0);return;}
  x%=ribbon.Width;if(x>0)x-=ribbon.Width;
  for(;x<Width;x+=ribbon.Width)g.DrawImageUnscaled(ribbon,x,0);
  foreach(bool right in new[]{false,true}){
   var edge=new Rectangle(right?Width-32:0,0,32,Height);
   var clear=Color.FromArgb(0,BackColor);
   using(var brush=new LinearGradientBrush(new Point(edge.Left-1,0),new Point(edge.Right+1,0),right?clear:BackColor,right?BackColor:clear))g.FillRectangle(brush,edge);
  }
 }
 protected override void Dispose(bool disposing){if(disposing){settle.Dispose();ClearRibbon();}base.Dispose(disposing);}
}
