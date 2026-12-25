using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

sealed class Yarn : Overlay {
 readonly Bitmap ball=new Bitmap(64,56);
 double x,y,vx,vy;
 Rectangle bounds;
 public Point Center {get{return new Point((int)x,(int)y);}}
 protected override CreateParams CreateParams {
  get {var cp=base.CreateParams;cp.ExStyle &= ~0x20;return cp;}
 }
 public bool Hit(Point pt){
  double dx=pt.X-x,dy=pt.Y-y;
  return dx*dx+dy*dy<=23*23;
 }
 public Yarn(){
  using(var g=Graphics.FromImage(ball))
  using(var thread=new Pen(Color.FromArgb(158,46,75),3))
  using(var light=new Pen(Color.FromArgb(255,184,175),2)){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.DrawBezier(thread,30,38,45,63,53,29,61,44);
   g.FillEllipse(Brushes.White,9,5,46,46);
   g.FillEllipse(Brushes.LightCoral,11,7,42,42);
   g.DrawEllipse(thread,12,8,40,40);
   using(var path=new GraphicsPath()){path.AddEllipse(12,8,40,40);g.SetClip(path);}
   for(int i=0;i<4;i++){
    g.DrawBezier(thread,16+i*4,16-i*2,16,29,35,42-i*3,46+i,40-i*4);
    g.DrawArc(light,22+i*4,10+i*2,21,34,199,99);
   }
  }
 }
 public void Place(Point mouse){
  bounds=Screen.FromPoint(mouse).WorkingArea;
  x=mouse.X+(mouse.X<bounds.Left+bounds.Width/2?95:-95);y=mouse.Y;
  vx=vy=0;
  if(!Visible)Show();
  Step(mouse,false,0);
 }
 public void Kick(Point hit,double yaw=0,int paw=1,double scale=1.16){
  double dx=x-hit.X,dz=(y-hit.Y)/.6,d=Math.Sqrt(dx*dx+dz*dz);
  if(d>22+26*scale)return;
  double angle=yaw+(paw==3?0:paw==1?-.22:.22);
  double factor=d>4?.45/d:0;
  double ax=Math.Sin(angle)+dx*factor,az=Math.Cos(angle)+dz*factor;
  double speed=(760+160*scale)*(paw==3?1.4:1)/Math.Max(.01,Math.Sqrt(ax*ax+az*az));
  vx=vx*.2+ax*speed;
  vy=vy*.2+az*speed*.6;
 }
 public void Step(Point mouse,bool held,double dt){
  if(held){
   bounds=Screen.FromPoint(mouse).WorkingArea;
   if(dt>0){
    double mix=1-Math.Exp(-dt*20);
    vx+=mix*(Math.Max(-1100,Math.Min(1100,(mouse.X-x)/dt))-vx);
    vy+=mix*(Math.Max(-1100,Math.Min(1100,(mouse.Y-y)/dt))-vy);
   }
   x=mouse.X;y=mouse.Y;
  }else{
   x+=vx*dt;y+=vy*dt;
   vx*=Math.Exp(-2.2*dt);vy*=Math.Exp(-2.2*dt);
  }
  if(x<bounds.Left+22||x>bounds.Right-22)vx*=-.78;
  if(y<bounds.Top+22||y>bounds.Bottom-22)vy*=-.78;
  x=Math.Max(bounds.Left+22,Math.Min(bounds.Right-22,x));
  y=Math.Max(bounds.Top+22,Math.Min(bounds.Bottom-22,y));
  PaintAt(ball,new Point((int)x-32,(int)y-28),100);
 }
 protected override void Dispose(bool disposing){if(disposing)ball.Dispose();base.Dispose(disposing);}
}
