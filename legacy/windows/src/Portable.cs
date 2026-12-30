using System;
using System.IO;
using System.Windows.Forms;

static class Portable {
 public static readonly string Root=Path.Combine(Application.StartupPath,"runtime");
 public static readonly string Node=Path.Combine(Root,"node.exe");
 public static void Prepare(){
  if(!Environment.Is64BitOperatingSystem)throw new PlatformNotSupportedException("Windows x64 is required.");
  foreach(string path in new[]{Node,Path.Combine(Root,@"node_modules\@napi-rs\canvas\index.js"),
    Path.Combine(Root,@"node_modules\@napi-rs\canvas-win32-x64-msvc\skia.win32-x64-msvc.node")})
   if(!File.Exists(path))throw new FileNotFoundException("Missing runtime file: "+path);
 }
}
