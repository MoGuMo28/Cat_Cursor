using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Windows.Forms;

sealed class Clips : IDisposable {
 public static readonly string Root=Path.Combine(Application.StartupPath,"library");
 public static readonly string[] Coats={"black","orange","dog","pug","dachshund","hamster","rabbit","whaleGirl"};
 public static readonly string[] Keys="idle walk run sit loading lieDown sleep wake pawLeft pawRight pawBoth spinFall purr360 stretch meow roll".Split(' ');
 public static readonly string[] Names="Idle|Walk|Run|Sit|Spin|Lie down|Sleep|Wake up|Left paw|Right paw|Both paws|Dizzy|Cuddle|Stretch & drag|Call|Roll".Split('|');
 public static int Slot(Options o,int action){return (int)o.Coat*16+action;}
 public static string FileFor(string id){
  if(String.IsNullOrEmpty(id)||id!=Path.GetFileName(id)||!id.EndsWith(".pet"))return null;
  return Path.Combine(Root,id);
 }
 public static string Import(string[] files,int columns,int rows,int fps){
  Directory.CreateDirectory(Root);
  string id=Path.GetFileNameWithoutExtension(files[0])+"-"+Guid.NewGuid().ToString("N").Substring(0,8)+".pet";
  string path=FileFor(id);
  Array.Sort(files,(a,b)=>NaturalCompare(a,b));
  try{
   using(var writer=new BinaryWriter(File.Create(path))){
    int count=0;
    foreach(string file in files){
     using(var picture=Image.FromFile(file)){
      if(picture.Width*1L*picture.Height>32000000)throw new Exception("Maximum image size is 32 megapixels.");
      bool gif=picture.RawFormat.Guid==ImageFormat.Gif.Guid;
      if(!gif && picture.RawFormat.Guid!=ImageFormat.Png.Guid)throw new Exception("Choose a PNG or GIF.");
      int n=gif && ImageAnimator.CanAnimate(picture)?picture.GetFrameCount(FrameDimension.Time):1;
      byte[] delays=n>1 && Array.IndexOf(picture.PropertyIdList,20736)>=0?picture.GetPropertyItem(20736).Value:null;
      int cols=gif?1:columns, lines=gif?1:rows;
      if(picture.Width%cols!=0 || picture.Height%lines!=0)throw new Exception("The grid must divide the image evenly.");
      int w=picture.Width/cols,h=picture.Height/lines;
      for(int i=0;i<n*cols*lines;i++){
       if(++count>240)throw new Exception("Maximum 240 frames per clip.");
       if(n>1)picture.SelectActiveFrame(FrameDimension.Time,i);
       int ms=delays!=null && delays.Length>=4*i+4?BitConverter.ToInt32(delays,i*4)*10:1000/fps;
       using(var frame=new Bitmap(256,256))
       using(var g=Graphics.FromImage(frame))
       using(var stream=new MemoryStream()){
        double scale=152.0/Math.Max(w,h);
        int dw=Math.Max(1,(int)(w*scale)),dh=Math.Max(1,(int)(h*scale));
        g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        g.DrawImage(picture,new Rectangle(128-dw/2,128-dh/2,dw,dh),(i%cols)*w,(i/cols%lines)*h,w,h,GraphicsUnit.Pixel);
        frame.Save(stream,ImageFormat.Png);
        writer.Write(Math.Max(16,Math.Min(60000,ms)));
        writer.Write((int)stream.Length);
        writer.Write(stream.ToArray());
       }
      }
     }
    }
   }
   return id;
  }catch{if(File.Exists(path))File.Delete(path);throw;}
 }
 [System.Runtime.InteropServices.DllImport("shlwapi.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,EntryPoint="StrCmpLogicalW",ExactSpelling=true)]
 static extern int NaturalCompare(string a,string b);
 readonly List<Bitmap> frames=new List<Bitmap>();
 readonly List<int> ends=new List<int>();
 int duration;
 public int Duration {get{return duration;}}
 string current;
 double start;
 public int Count {get{return frames.Count;}}
 public Bitmap Frame(string id,double now){
  if(id!=current){
   Dispose();current=id;start=now;
   try{
    string file=FileFor(id);
    if(file==null || !File.Exists(file))return null;
    using(var r=new BinaryReader(File.OpenRead(file))){
     while(r.BaseStream.Position<r.BaseStream.Length){
      int delay=r.ReadInt32(),size=r.ReadInt32();
      if(delay<16 || delay>60000 || size<1 || size>1000000 || frames.Count>=240)throw new InvalidDataException();
      using(var stream=new MemoryStream(r.ReadBytes(size)))
      using(var image=Image.FromStream(stream)){
       if(image.Width!=256 || image.Height!=256)throw new InvalidDataException();
       frames.Add(new Bitmap(image));
      }
      duration+=delay;ends.Add(duration);
     }
    }
   }catch(Exception){Dispose();current=id;}
  }
  if(duration==0)return null;
  int t=(int)(Math.Max(0,now-start)%duration);
  int index=ends.BinarySearch(t);
  return frames[index<0?~index:index+1];
 }
 public void Dispose(){
  foreach(var frame in frames)frame.Dispose();
  frames.Clear();ends.Clear();duration=0;current=null;
 }
}
