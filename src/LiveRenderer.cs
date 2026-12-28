using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Threading.Tasks;

sealed class LiveRenderer:IDisposable {
 readonly Process worker;
 readonly byte[] pixels;
 public readonly Bitmap Image;
 public Point Origin {get{return new Point(BitConverter.ToInt32(pixels,0),BitConverter.ToInt32(pixels,4));}}
 public Point Hit {get{return new Point(BitConverter.ToInt32(pixels,8),BitConverter.ToInt32(pixels,12));}}
 public float Yaw {get{return BitConverter.ToSingle(pixels,16);}}
 public int Motion {get{return BitConverter.ToInt32(pixels,24);}}
 public int Paw {get{return BitConverter.ToInt32(pixels,20);}}
 public LiveRenderer(int side=256){
  pixels=new byte[28+side*side*4];
  Image=new Bitmap(side,side,PixelFormat.Format32bppPArgb);
  var launch=new ProcessStartInfo(Portable.Node,"src/animate.js "+side){
   WorkingDirectory=Application.StartupPath,UseShellExecute=false,CreateNoWindow=true,
   RedirectStandardInput=true,RedirectStandardOutput=true
  };
  launch.EnvironmentVariables["NODE_PATH"]=Path.Combine(Portable.Root,"node_modules");
  worker=Process.Start(launch);
 }
 public async Task Render(string command){
  worker.StandardInput.WriteLine(command);
  var stream=worker.StandardOutput.BaseStream;
  await Task.Run(()=>{
   int offset=0;
   while(offset<pixels.Length){
    int count=stream.Read(pixels,offset,pixels.Length-offset);
    if(count==0)throw new EndOfStreamException();
    offset+=count;
   }
  });
  var data=Image.LockBits(new Rectangle(0,0,Image.Width,Image.Height),ImageLockMode.WriteOnly,Image.PixelFormat);
  try{Marshal.Copy(pixels,28,data.Scan0,pixels.Length-28);}finally{Image.UnlockBits(data);}
 }
 public void Dispose(){
  if(!worker.HasExited)worker.StandardInput.Close();
  worker.Dispose();
 }
}
