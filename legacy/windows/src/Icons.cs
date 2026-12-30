using System;
using System.Drawing;
using System.Drawing.Drawing2D;

public static class Icons {
 static readonly Icon app=new Icon(typeof(Icons).Assembly.GetManifestResourceStream("CatDesktop.ico"),32,32);
 public static Icon App { get { return app; } }

 public static void Draw(Graphics g,string name,Rectangle rect){
  int d=Math.Min(rect.Width,rect.Height);
  if(d<=0)return;
  var saved=g.Save();
  try{
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.TranslateTransform(rect.X+(rect.Width-d)/2f,rect.Y+(rect.Height-d)/2f);
   g.ScaleTransform(d/24f,d/24f);
   using(var p=new Pen(Color.FromArgb(53,49,43),2)){
    p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
    switch(name){
     case "pause":p.Width=4;g.DrawLine(p,8,6,8,18);g.DrawLine(p,16,6,16,18);break;
     case "play":g.FillPolygon(p.Brush,new[]{new Point(6,3),new Point(21,12),new Point(6,21)});break;
     case "rotate":g.DrawArc(p,4,4,16,16,10,310);g.DrawLines(p,new[]{new Point(18,2),new Point(18,8),new Point(12,8)});break;
     case "sidebar":
      g.DrawLine(p,4,7,20,7);g.DrawLine(p,4,17,20,17);
      g.FillEllipse(Brushes.White,6,4,6,6);g.DrawEllipse(p,6,4,6,6);
      g.FillEllipse(Brushes.White,12,14,6,6);g.DrawEllipse(p,12,14,6,6);break;
     case "minimize":g.DrawLine(p,5,16,19,16);break;
     case "close":g.DrawLine(p,5,5,19,19);g.DrawLine(p,19,5,5,19);break;
     case "next":g.DrawLines(p,new[]{new Point(9,5),new Point(16,12),new Point(9,19)});break;
     case "quit":g.DrawArc(p,4,5,16,16,-55,290);g.DrawLine(p,12,2,12,12);break;
     case "settings":
      g.DrawEllipse(p,5,5,14,14);g.DrawEllipse(p,9,9,6,6);
      g.TranslateTransform(12,12);p.Width=3;
      for(int i=0;i<8;i++){g.DrawLine(p,0,7,0,9);g.RotateTransform(45);}
      break;
     case "yarn":
      g.DrawEllipse(p,2,3,17,17);g.DrawBezier(p,3,15,7,10,12,8,17,7);
      g.DrawBezier(p,6,18,10,13,13,12,19,10);
      g.DrawBezier(p,11,20,16,10,19,23,22,18);g.DrawLine(p,5,6,10,10);break;
    }
   }
  }finally{g.Restore(saved);}
 }
}
