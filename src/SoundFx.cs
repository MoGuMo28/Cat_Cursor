using System;
using System.Runtime.InteropServices;
using System.Threading;

public static class SoundFx {
 const int Rate=22050;
 static readonly object Gate=new object();
 static readonly AutoResetEvent Changed=new AutoResetEvent(false);
 static readonly byte[][] Cache=new byte[Clips.Coats.Length*16][];
 static GCHandle buffer;
 static int volume=70, key=-1, version;
 static bool isPreview;

 [DllImport("winmm.dll",EntryPoint="PlaySoundW",ExactSpelling=true)]
 static extern bool PlaySound(IntPtr data,IntPtr module,uint flags);

 static SoundFx(){
  new Thread(Worker){IsBackground=true,Name="Pet sounds"}.Start();
 }

 public static int Volume {
  get { lock(Gate) return volume; }
  set {
   lock(Gate){
    volume=Math.Max(0,Math.Min(100,value));
    if(volume==0) Request(-1,false);
   }
  }
 }
 static int enabledMask=-1;
 public static void Configure(Options o){
  int mask=(o.WalkSound?2:0)|(o.RunSound?4:0)|(o.LeftSound?256:0)|(o.RightSound?512:0)|(o.BothSound?1024:0);
  lock(Gate){
   enabledMask=mask;
   if(key>=0 && (mask&(1<<(key%16)))==0)Request(-1,false);
   Volume=o.SoundEnabled?o.Volume:0;
  }
 }
 public static void Play(int pet,int action,bool preview){
  if((uint)pet>=Clips.Coats.Length || (action!=1 && action!=2 && action!=8 && action!=9 && action!=10))return;
  lock(Gate) if(volume>0 && (enabledMask&(1<<action))!=0) Request(pet*16+action,preview);
 }
 public static void StopPreview(){
  lock(Gate) if(isPreview) Request(-1,false);
 }
 static void Request(int id,bool preview){
  key=id; isPreview=preview; version++; Changed.Set();
 }

 // Only the worker touches WinMM. Keep asynchronous WAV memory pinned
 // until PlaySound(NULL) has released it, including after natural completion.
 static void Worker(){
  int done=0;
  while(Changed.WaitOne()){
   int id,gain,ticket;
   lock(Gate){
    if(done==version)continue;
    done=ticket=version; id=key; gain=volume;
   }
   if(buffer.IsAllocated){
    if(!PlaySound(IntPtr.Zero,IntPtr.Zero,0))continue;
    buffer.Free();
   }
   if(id<0)continue;
   byte[] wav=Cache[id] ?? (Cache[id]=Render(id/16,id%16));
   if(gain!=100){
    wav=(byte[])wav.Clone();
    for(int i=44;i<wav.Length;i+=2){
     int s=(short)(wav[i]|wav[i+1]<<8)*gain/100;
     wav[i]=(byte)s; wav[i+1]=(byte)(s>>8);
    }
   }
   lock(Gate) if(ticket!=version)continue;
   buffer=GCHandle.Alloc(wav,GCHandleType.Pinned);
   // SND_MEMORY | SND_ASYNC | SND_NODEFAULT
   if(!PlaySound(buffer.AddrOfPinnedObject(),IntPtr.Zero,7))buffer.Free();
  }
 }

 const double Tau=2*Math.PI;
 // Each request is a single contact. The animation owns all timing.
 static byte[] Render(int pet,int action){
  bool running=action==2,pad=action==1||running;
  double[] mix=new double[Rate*(running?92:pad?126:96)/1000];
  double pitch=new double[]{1.06,1,.86,.93,.96,1.25,1.12,1.16}[pet];
  double phase=0,noise=0;
  Random rng=new Random(24+pet);
  for(int i=0;i<mix.Length;i++){
   double t=(double)i/Rate,x=(double)i/mix.Length;
   // A soft squeeze and a tiny rising rebound, without a sharp click.
   double hz=pad ? 216+214*Math.Exp(-t*85)+105*Math.Exp(-Math.Pow((t-.063)/.021,2))
                 : (action==10?135:action==9?183:171)+190*Math.Exp(-t*135);
   phase+=Tau*pitch*hz*(running?1.12:1)/Rate;
   double env=(1-Math.Exp(-t*(pad?440:1200)))*Math.Pow(1-x,pad?1.8:2.8);
   noise+=.28*(rng.NextDouble()*2-1-noise);
   mix[i]=env*(pad ? .49*Math.Sin(phase)+.09*Math.Sin(phase*2)+.045*noise
                    : .87*Math.Sin(phase)+1.4*noise*Math.Exp(-t*44));
  }
  byte[] wav=new byte[44+2*mix.Length];
  using(var w=new System.IO.BinaryWriter(new System.IO.MemoryStream(wav))){
   w.Write(0x46464952); w.Write(wav.Length-8); w.Write(0x45564157);
   w.Write(0x20746d66); w.Write(16); w.Write((short)1); w.Write((short)1);
   w.Write(Rate); w.Write(Rate*2); w.Write((short)2); w.Write((short)16);
   w.Write(0x61746164); w.Write(wav.Length-44);
   foreach(double s in mix)w.Write((short)(28500*Math.Tanh(s)));
  }
  return wav;
 }

}
