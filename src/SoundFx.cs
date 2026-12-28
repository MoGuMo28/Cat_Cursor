using System;
using System.Runtime.InteropServices;
using System.Threading;

public static class SoundFx {
 const int Rate=22050;
 static readonly object Gate=new object();
 static readonly AutoResetEvent Changed=new AutoResetEvent(false);
 static readonly byte[][] Cache=new byte[7*16][];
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
 public static void Play(int pet,int action,bool preview){
  if((uint)pet>=7 || (uint)action>=16)return;
  lock(Gate) if(volume>0) Request(pet*16+action,preview);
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
 static readonly double[] Pitch={490,385,225,165,295,2350,860};
 static readonly int[] Duration={240,310,350,170,340,315,590,360,105,120,215,380,670,510,480,390};

 static byte[] Render(int pet,int action){
  double[] mix=new double[Rate*Duration[action]/1000];
  Random random=new Random(101+pet*16+action);
  double f=Pitch[pet];
  double weight=pet==5?.42:pet==6?.75:pet<2?.78:1;
  switch(action){
   case 1: case 2: case 8: case 9: case 10:
    int count=action==2?4:action==1?3:action==10?2:1;
    for(int j=0;j<count;j++)
     Touch(mix,random,j*(action==2?78:100),100,weight,
           (action==9?198:163)*(1+.09*(j%2))/weight);
    break;
   case 3: case 5: case 11: case 15:
    Touch(mix,random,0,Duration[action],.48*weight,235/weight);
    Touch(mix,random,Duration[action]-135,135,weight,111/weight);
    if(action==11||action==15) Voice(mix,random,15,210,f,.32,pet,action);
    break;
   case 4:
    for(int j=0;j<3;j++)Touch(mix,random,j*91,155,.55*weight,(180+j*65)/weight);
    break;
   case 14:
    if(pet>=2){
     Voice(mix,random,0,195,f,.88,pet,action);
     Voice(mix,random,238,235,f*.89,.75,pet,action);
     if(pet==6)Touch(mix,random,315,150,1,105);
    } else Voice(mix,random,0,480,f,.86,pet,action);
    break;
   default:
    Voice(mix,random,0,Duration[action],f,action==0?.32:.59,pet,action);
    break;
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

 // Soft pad impact with a falling resonance and a brushed noise tail.
 static void Touch(double[] dst,Random rng,int start,int ms,double amp,double hz){
  double phase=0,noise=0;
  int offset=start*Rate/1000,n=Math.Min(ms*Rate/1000,dst.Length-offset);
  for(int i=0;i<n;i++){
   double x=(double)i/n;
   phase+=Tau*hz*(1+.65*Math.Exp(-14*x))/Rate;
   noise+=.38*(2*rng.NextDouble()-1-noise);
   double env=Math.Min(1,i/48.0)*(1-x)*Math.Exp(-4*x);
   dst[offset+i]+=amp*env*(.76*Math.Sin(phase)+noise*(.85+2*x));
  }
 }

 static void Voice(double[] dst,Random rng,int start,int ms,double f,double amp,int pet,int action){
  bool dog=pet>=2&&pet<=4, breath=action==6||action==12;
  int offset=start*Rate/1000,n=Math.Min(ms*Rate/1000,dst.Length-offset);
  double phase=0,air=0,flutter=0;
  for(int i=0;i<n;i++){
   double x=(double)i/n,t=(double)i/Rate;
   air+=.24*(2*rng.NextDouble()-1-air);
   flutter+=.012*(air-flutter);
   double arch=Math.Sin(Math.PI*x);
   double bend=action==7?.68+.54*x:action==13?.69+.5*arch:
               dog?1.28-.63*x:.84+.38*arch-.16*x;
   double env=dog&&!breath?Math.Min(1,t*145)*Math.Exp(-3*x)*(1-x):arch;
   double pulse=.5+.5*Math.Sin(Tau*(pet==3?31:24)*t+2*x);
   double hz=f*bend*(1+.019*Math.Sin(Tau*7*t)+flutter*(dog?1.6:.4));
   if(breath)hz=(pet<2?89:dog?73:205)*(1+.09*arch);
   phase+=Tau*hz/Rate;
   double tone=Math.Sin(phase)+.39*Math.Sin(2*phase+.3)+.2*Math.Sin(3*phase);
   double s;
   if(breath){
    double rumble=action==12&&pet<2?.72:.25;
    s=(.25+.75*pulse)*(rumble*tone+1.25*air);
   } else if(dog){
    s=(.75+.25*pulse)*(.72*tone+.32*Math.Sin(5*phase)+air*(pet==3?1.45:.77));
   } else if(pet>=5){
    s=(pet==5?.44:.23)*Math.Sin(phase)+air*(pet==5?.21:1.1);
   } else {
    s=.68*tone+.24*arch*Math.Sin(4*phase)+.26*air;
   }
   dst[offset+i]+=amp*env*s;
  }
 }
}
