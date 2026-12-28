using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Windows.Forms;

static class Portable {
 const string Digest="78B0A5EE4686EF95707D2B982AE0CCE074EFC5456EDB58B557C4A65913706537";
 public static readonly string Root=Path.Combine(Application.StartupPath,".runtime",Digest.Substring(0,16));
 public static readonly string Node=Path.Combine(Root,"node.exe");
 public static void Prepare(){
  if(!Environment.Is64BitOperatingSystem)throw new PlatformNotSupportedException("Windows x64 is required.");
  if(File.Exists(Node) && File.Exists(Path.Combine(Root,@"node_modules\@napi-rs\canvas\index.js")) &&
     File.Exists(Path.Combine(Root,@"node_modules\@napi-rs\canvas-win32-x64-msvc\skia.win32-x64-msvc.node")))return;
  string stage=Root+"-"+Guid.NewGuid().ToString("N");
  try{
   Directory.CreateDirectory(Path.GetDirectoryName(stage));
   using(var input=new FileStream(stage+".zip",FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,65536,FileOptions.DeleteOnClose))
   using(var sha=SHA256.Create()){
    for(int i=0;i<17;i++){
     string part=Path.Combine(Application.StartupPath,"assets","runtime-win-x64.zip."+i.ToString("D2"));
     using(var file=File.OpenRead(part))file.CopyTo(input);
    }
    input.Position=0;
    if(BitConverter.ToString(sha.ComputeHash(input)).Replace("-","")!=Digest)
     throw new InvalidDataException("The runtime archive is damaged. Download the complete folder again.");
    input.Position=0;
    using(var zip=new ZipArchive(input,ZipArchiveMode.Read))zip.ExtractToDirectory(stage);
   }
   if(Directory.Exists(Root))Directory.Move(Root,stage+".old");
   Directory.Move(stage,Root);
  }finally{
   if(Directory.Exists(stage))Directory.Delete(stage,true);
  }
 }
}
