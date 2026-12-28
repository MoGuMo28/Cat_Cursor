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
 // The coil normals rotate with the sphere. The loose end and light stay outside.
 const double Radius=20;
 readonly double[,] axes={{.52,-.72,.46},{.44,.75,.49},{-.81,-.15,.57},{.07,.45,.89}};
 readonly PointF[] points=new PointF[29];
 bool painted;
 public Yarn(){
  for(int i=0;i<axes.GetLength(0);i++){
   double n=Math.Sqrt(axes[i,0]*axes[i,0]+axes[i,1]*axes[i,1]+axes[i,2]*axes[i,2]);
   for(int j=0;j<3;j++)axes[i,j]/=n;
  }
 }
 void Roll(double dx,double dy){
  double distance=Math.Sqrt(dx*dx+dy*dy);
  if(distance<.00001)return;
  double u=-dy/distance,v=dx/distance;
  double c=Math.Cos(distance/Radius),s=Math.Sin(distance/Radius);
  for(int i=0;i<axes.GetLength(0);i++){
   double a=axes[i,0],b=axes[i,1],z=axes[i,2],dot=(u*a+v*b)*(1-c);
   axes[i,0]=a*c+v*z*s+u*dot;
   axes[i,1]=b*c-u*z*s+v*dot;
   axes[i,2]=z*c+(u*b-v*a)*s;
  }
 }
 void Coil(Graphics g,int i,double level,Pen groove,Pen strand,Pen glint){
  double a=axes[i,0],b=axes[i,1],z=axes[i,2],h=Math.Sqrt(a*a+b*b);
  double u=h<1e-9?1:a/h,v=h<1e-9?0:b/h;
  double r=Math.Sqrt(1-level*level);
  // Clip each winding at the horizon instead of drawing through the back.
  double limit=Math.Acos(Math.Max(-1,Math.Min(1,-level*z/Math.Max(1e-9,h*r))));
  if(limit<.001)return;
  double delta=2*limit/(points.Length-1),co=Math.Cos(delta),si=Math.Sin(delta);
  double f=r*Math.Cos(limit),t=-r*Math.Sin(limit);
  for(int k=0;k<points.Length;k++){
   double along=level*h-z*f;
   points[k]=new PointF((float)(32+Radius*(u*along-v*t)),(float)(28+Radius*(v*along+u*t)));
   double next=f*co-t*si;t=t*co+f*si;f=next;
  }
  g.DrawLines(groove,points);g.DrawLines(strand,points);
  g.TranslateTransform(-.35f,-.65f);g.DrawLines(glint,points);g.ResetTransform();
 }
 void DrawBall(){
  using(var g=Graphics.FromImage(ball))
  using(var thread=new Pen(Color.FromArgb(158,46,75),3))
  using(var groove=new Pen(Color.FromArgb(175,54,82),4.4f))
  using(var strand=new Pen(Color.FromArgb(243,116,127),3.1f))
  using(var glint=new Pen(Color.FromArgb(255,180,167),1.1f))
  using(var shade=new LinearGradientBrush(new Point(25,9),new Point(39,47),Color.FromArgb(36,255,233,211),Color.FromArgb(70,100,12,47))){
   g.Clear(Color.Transparent);
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.DrawBezier(thread,30,38,45,63,53,29,61,44);
   g.FillEllipse(Brushes.White,9,5,46,46);
   g.FillEllipse(Brushes.LightCoral,11,7,42,42);
   using(var path=new GraphicsPath()){path.AddEllipse(12,8,40,40);g.SetClip(path);}
   for(int i=0;i<axes.GetLength(0);i++)
    for(int j=-2;j<=2;j++)Coil(g,i,j*.19,groove,strand,glint);
   g.FillEllipse(shade,12,8,40,40);g.ResetClip();
   g.DrawEllipse(thread,12,8,40,40);
  }
 }
 public void Place(Point mouse){
  bounds=Screen.FromPoint(mouse).WorkingArea;
  x=mouse.X+(mouse.X<bounds.Left+bounds.Width/2?95:-95);y=mouse.Y;
  vx=vy=0;painted=false;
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
  double oldX=x,oldY=y;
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
  if(painted){
   if((int)x==(int)oldX && (int)y==(int)oldY)return;
   Roll((int)x-(int)oldX,(int)y-(int)oldY);
  }
  DrawBall();painted=true;
  PaintAt(ball,new Point((int)x-32,(int)y-28),100);
 }
 protected override void Dispose(bool disposing){if(disposing)ball.Dispose();base.Dispose(disposing);}
}
