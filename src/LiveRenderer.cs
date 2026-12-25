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
 readonly byte[] pixels=new byte[192*192*4];
 public readonly Bitmap Image=new Bitmap(192,192,PixelFormat.Format32bppPArgb);
 public LiveRenderer(){
  var launch=new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"nodejs","node.exe"),"src/animate.js"){
   WorkingDirectory=Application.StartupPath,UseShellExecute=false,CreateNoWindow=true,
   RedirectStandardInput=true,RedirectStandardOutput=true
  };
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
  var data=Image.LockBits(new Rectangle(0,0,192,192),ImageLockMode.WriteOnly,Image.PixelFormat);
  try{Marshal.Copy(pixels,0,data.Scan0,pixels.Length);}finally{Image.UnlockBits(data);}
 }
 public void Dispose(){
  if(!worker.HasExited)worker.StandardInput.Close();
  worker.Dispose();
 }
}
