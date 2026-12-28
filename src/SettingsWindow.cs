using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Diagnostics;
using System.Linq;

sealed class SettingsWindow:Form {
 readonly ToolTip hints=new ToolTip(); readonly Options opt;
 readonly Action<Options> save;
 const int PreviewSize=354;
 readonly LiveRenderer preview=new LiveRenderer(PreviewSize);
 readonly Clips clips=new Clips();
 System.Threading.Timer tick;
 readonly DisplayRate refresh=new DisplayRate();
 int revision;
 Bitmap[] cache;
 void ClearFrames(){
  if(cache!=null)foreach(var frame in cache)if(frame!=null)frame.Dispose();
  cache=null;
 }
 void Wake(){
  if(!stopped && tick!=null)tick.Change(Math.Max(1,(int)Math.Round((due-clock.Elapsed.TotalSeconds)*1000)),-1);
 }
 volatile bool stopped;
 double due;
 double lastSoundTime;
 static readonly int[] periods={4000,720,440,4000,3200,2100,3600,2800,420,420,520,3600,2600,2800,1100,640};
 void Schedule(object ignored){
  if(stopped)return;
  try{BeginInvoke((Action)(()=>{
   if(!stopped)Preview();
  }));}catch(InvalidOperationException){}
 }
 readonly Stopwatch clock=Stopwatch.StartNew();
 readonly Color ink=Color.FromArgb(29,27,24),green=Color.FromArgb(65,65,65),mist=Color.FromArgb(246,246,243);
 readonly Panel left=new Panel(),right=new Panel();
 readonly PictureBox art=new PictureBox();
 readonly Button[] tabs=new Button[4];
 readonly Label status=new Label();
 ComboBox resource;
 int pet,motion=2;
 static readonly Bitmap portraits=new Bitmap(typeof(SettingsWindow).Assembly.GetManifestResourceStream("pets.png"));
 static readonly Bitmap actions=new Bitmap(typeof(SettingsWindow).Assembly.GetManifestResourceStream("actions.png"));
 readonly Font captionFont=new Font("Segoe UI Semibold",14,FontStyle.Regular,GraphicsUnit.Pixel);
 // Crop around each face so eyes remain distinct at 24 px.
 static readonly Rectangle[] faces={
  new Rectangle(19,0,78,78),new Rectangle(19,0,78,78),new Rectangle(20,12,84,84),
  new Rectangle(18,12,84,84),new Rectangle(20,17,78,78),new Rectangle(24,18,77,77),new Rectangle(18,0,96,96),new Rectangle(28,6,72,72)
 };
 readonly Color amber=Color.FromArgb(233,181,58);
 LoopStrip pets,motions;
 static readonly string[] captions={"Idle","Walk","Run","Sit","Spin","Rest","Sleep","Wake","Left","Right","Both","Dizzy","Purr","Drag","Call","Roll"};
 void Gallery(bool animals){
  var strip=new LoopStrip(animals?QuickMenu.Pets.Length:16,animals,()=>animals?pet:motion,()=>animals?0:pet,k=>{
   if(animals){pet=k;opt.Coat=(Pet)k;Commit();}
   else if(k==4){ToggleSpin();return;}
   else motion=k;
   SelectAction();
  },(g,k,r)=>{
   if(animals){
    var face=faces[k];face.Offset(128*k,0);
    g.DrawImage(portraits,new Rectangle(r.X+7,r.Y+7,24,24),face,GraphicsUnit.Pixel);
   }
   else{
    g.DrawImage(actions,new Rectangle(r.X+8,r.Y+8,62,62),96*k,96*pet,96,96,GraphicsUnit.Pixel);
    g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    using(var brush=new SolidBrush(ink))
    using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
     g.DrawString(captions[k],captionFont,brush,new RectangleF(r.X,84,r.Width,24),format);
   }
  });
  strip.BackColor=mist;strip.AccessibleName=animals?"Pets":"Animations";
  strip.SetBounds(0,animals?58:505,560,animals?86:112);
  if(animals)pets=strip;else motions=strip;
  left.Controls.Add(strip);
 }
 double angle;
 int dragX;
 bool busy,syncing;
 int page;
 double elapsed,last;
 string candidate;
 Label LabelAt(Control p,string text,int x,int y,int w,int h,int size=10,bool bold=false){
  var l=new Label{Text=text,ForeColor=ink,TextAlign=ContentAlignment.MiddleLeft,Font=new Font(Font.FontFamily,size,bold?FontStyle.Bold:FontStyle.Regular),AutoEllipsis=true};
  l.SetBounds(x,y,w,h);p.Controls.Add(l);return l;
 }
 Button Btn(Control p,string text,int x,int y,int w,Action click,bool primary=false){
  var b=new SoftButton{Text=text,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,ForeColor=ink,BackColor=primary?amber:Color.FromArgb(255,255,255)};
  b.FlatAppearance.BorderColor=Color.Gainsboro;b.FlatAppearance.BorderSize=p==right?1:0;b.SetBounds(x,y,w,36);b.Click+=(s,e)=>click();p.Controls.Add(b);return b;
 }
 ComboBox Pick(Control p,string[] items,int index,int x,int y,int w,Action<int> change){
  var c=new ComboBox{BackColor=Color.FromArgb(255,255,255),ForeColor=ink,DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat};
  c.DrawMode=DrawMode.OwnerDrawFixed;c.ItemHeight=22;
  c.DrawItem+=(s,e)=>{
   if(e.Index<0)return;
   var bg=(e.State & DrawItemState.Selected)!=0 && c.DroppedDown?green:c.BackColor;
   using(var fill=new SolidBrush(bg))e.Graphics.FillRectangle(fill,e.Bounds);
   TextRenderer.DrawText(e.Graphics,items[e.Index],Font,e.Bounds,bg==green?mist:ink,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
  };
  c.Items.AddRange(items);c.SelectedIndex=index;c.SetBounds(x,y,w,32);
  c.SelectionChangeCommitted+=(s,e)=>change(c.SelectedIndex);p.Controls.Add(c);return c;
 }
 NumericUpDown Number(Control p,int x,int y,int min,int max,int value,Action<int> change){
  var n=new NumericUpDown{BackColor=mist,ForeColor=ink,Minimum=min,Maximum=max,Value=value,TextAlign=HorizontalAlignment.Center,BorderStyle=BorderStyle.None};
  n.SetBounds(x+20,y+5,56,24);
  n.Controls[0].Visible=false;
  foreach(int increment in new[]{-1,1}){
   int step=increment;
   var key=new SoftButton{FlatStyle=FlatStyle.Flat,BackColor=mist,ForeColor=ink,Text=step<0?"−":"+",Cursor=Cursors.Hand};
   key.FlatAppearance.BorderSize=0;key.SetBounds(x+(step<0?0:60),y,20,28);
   key.Click+=(s,e)=>{if(step<0)n.DownButton();else n.UpButton();};p.Controls.Add(key);
  }
  n.ValueChanged+=(s,e)=>{if(!syncing)change((int)n.Value);};p.Controls.Add(n);n.SendToBack();return n;
 }
 void Check(string text,int y,bool state,Action<bool> change){
  var box=new CheckBox{Checked=state,Text=text,ForeColor=ink,Appearance=Appearance.Button,TextAlign=ContentAlignment.MiddleLeft,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
  box.FlatAppearance.BorderSize=0;box.FlatAppearance.CheckedBackColor=Color.White;box.FlatAppearance.MouseOverBackColor=mist;
  box.Paint+=(s,e)=>{
   var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   using(var fill=new SolidBrush(box.Checked?amber:Color.LightGray)){
    g.FillEllipse(fill,338,5,22,22);g.FillRectangle(fill,349,5,21,22);g.FillEllipse(fill,359,5,22,22);
    g.FillEllipse(Brushes.White,box.Checked?362:341,8,16,16);
   }
  };
  box.SetBounds(0,y,383,32);box.CheckedChanged+=(s,e)=>{change(box.Checked);Commit();};right.Controls.Add(box);
 }
 void Commit(){opt.Normalize();save(opt);}
 void Slider(string text,int y,int min,int max,int value,Action<int> change){
  LabelAt(right,text,0,y,260,28,11,true);
  var bar=new RangeSlider{Minimum=min,Maximum=max,Value=value,ForeColor=amber,AccessibleName=text,BackColor=Color.FromArgb(255,255,255)};
  bar.SetBounds(0,y+36,388,34);right.Controls.Add(bar);
  var amount=Number(right,297,y,min,max,value,v=>bar.Value=v);
  bar.ValueChanged+=(s,e)=>{amount.Value=bar.Value;change(bar.Value);if(!syncing)Commit();};
  if(min==40){sizeBar=bar;sizeNumber=amount;}
 }
 RangeSlider sizeBar;
 NumericUpDown sizeNumber;
 ComboBox pointer;
 public void Sync(){
  syncing=true;
  if(pet!=(int)opt.Coat){pet=(int)opt.Coat;pets.Reveal();SelectAction();}
  if(page==0 && sizeBar!=null){sizeBar.Value=opt.Scale;sizeNumber.Value=opt.Scale;pointer.SelectedIndex=(int)opt.Pointer;}
  if(page==1 && !right.ContainsFocus)ShowPage(1);
  syncing=false;
 }
 bool expanded;
 Button sidebar;
 void Sidebar(bool show){
  SuspendLayout();
  expanded=show;
  right.Visible=show;
  foreach(var tab in tabs)tab.Visible=show;
  int width=show?1000:560;
  var area=Screen.FromControl(this).WorkingArea;
  int x=Math.Max(area.Left,Math.Min(Left,area.Right-width));
  SetBounds(x,Top,width,640);
  sidebar.BackColor=show?amber:Color.White;
  hints.SetToolTip(sidebar,show?"Hide sidebar":"Show sidebar");
  ResumeLayout();
 }
 Button WindowKey(int x,string name,string icon,Action click){
  var b=new SoftButton{Symbol=icon,AccessibleName=name,Cursor=Cursors.Hand,BackColor=mist,ForeColor=ink,
   Font=new Font("Segoe MDL2 Assets",11),FlatStyle=FlatStyle.Flat};
  b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=Color.White;
  b.SetBounds(x,14,34,30);b.Click+=(s,e)=>click();hints.SetToolTip(b,name);left.Controls.Add(b);return b;
 }
 public SettingsWindow(Options o,Action<Options> apply){
  opt=o;save=apply;Text="Cat Cursor   /   Settings";Font=new Font("Segoe UI",10);
  FormBorderStyle=FormBorderStyle.None;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
  ClientSize=new Size(560,640);BackColor=Color.White;
  left.SetBounds(0,0,560,640);left.BackColor=mist;Controls.Add(left);
  pet=(int)o.Coat;
  Chrome.Round(this);Chrome.Drag(this,left);
  Chrome.Drag(this,LabelAt(left,"Pets",25,10,200,40,16,true));
  Icon=Icons.App;
  sidebar=WindowKey(420,"Toggle sidebar","sidebar",()=>Sidebar(!expanded));
  WindowKey(462,"Minimize","minimize",()=>WindowState=FormWindowState.Minimized);
  WindowKey(504,"Close","close",Close);
  KeyUp+=(s,e)=>{if(e.KeyCode==Keys.L)held=false;};
  Deactivate+=(s,e)=>held=false;
  KeyDown+=(s,e)=>{
   if(e.KeyData==Keys.L && !(ActiveControl is NumericUpDown) && !(ActiveControl is ComboBox)){
    if(!held)ToggleSpin();
    held=true;e.Handled=true;
   }
  };
  KeyPreview=true;KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape){if(expanded)Sidebar(false);else Close();}};
  Gallery(true);
  art.SetBounds(20,146,520,PreviewSize);art.SizeMode=PictureBoxSizeMode.Zoom;left.Controls.Add(art);
  art.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left && String.IsNullOrEmpty(candidate)){dragX=e.X;art.Capture=true;}};
  art.MouseMove+=(s,e)=>{
   if(!art.Capture||e.Button!=MouseButtons.Left||!String.IsNullOrEmpty(candidate)||dragX==e.X)return;
   angle=(angle+(e.X-dragX)*Math.PI/160)%(Math.PI*2);dragX=e.X;
   // Keep the in-flight frame. The next render picks up the latest angle.
   if(cache!=null){art.Image=preview.Image;ClearFrames();}
  };
  art.MouseUp+=(s,e)=>art.Capture=false;
  status.SetBounds(50,472,460,26);status.TextAlign=ContentAlignment.MiddleCenter;status.ForeColor=green;status.Visible=false;left.Controls.Add(status);status.BringToFront();
  Gallery(false);
  string[] names={"Appearance","Actions","Library","Sound"};
  for(int i=0;i<tabs.Length;i++){int n=i;tabs[i]=Btn(this,names[i],575+105*i,36,103,()=>ShowPage(n));}
  right.SetBounds(586,114,404,452);right.AutoScroll=true;Controls.Add(right);
  SelectAction();ShowPage(0);Sidebar(false);
  Shown+=(s,e)=>{if(tick==null)tick=new System.Threading.Timer(Schedule,null,0,-1);};
  Resize+=(s,e)=>{if(WindowState==FormWindowState.Minimized)SoundFx.StopPreview();};
  FormClosed+=(s,e)=>{stopped=true;if(spinning && Spin!=null)Spin(false);if(tick!=null)tick.Dispose();SoundFx.StopPreview();hints.Dispose();captionFont.Dispose();art.Image=null;ClearFrames();clips.Dispose();preview.Dispose();};
 }
 public Action<bool> Spin;
 bool spinning,held;
 void ToggleSpin(){
  motion=spinning?0:4;
  spinning=!spinning;
  if(Spin!=null)Spin(spinning);
  SelectAction();
 }
 void SelectAction(){
  if(motion!=4 && spinning){spinning=false;if(Spin!=null)Spin(false);}
  pets.Invalidate();motions.Reveal();
  candidate=opt.Slots[Clips.Slot(opt,motion)];Restart();
  if(page==2)ShowPage(2);
 }
 void Restart(){
  art.Image=null;ClearFrames();clips.Dispose();elapsed=0;revision++;lastSoundTime=0;SoundFx.StopPreview();last=clock.Elapsed.TotalMilliseconds;
  status.Visible=false;
  art.Cursor=String.IsNullOrEmpty(candidate)?Cursors.SizeWE:Cursors.Default;
  hints.SetToolTip(art,String.IsNullOrEmpty(candidate)?"Drag to rotate":Path.GetFileNameWithoutExtension(candidate));
 }
 bool Crossed(double cycle,double phase){
  return Math.Floor(cycle-phase)>Math.Floor(lastSoundTime-phase);
 }
 async void Preview(){
  double now=clock.Elapsed.TotalSeconds;
  if(busy)return;
  if(!Visible||WindowState==FormWindowState.Minimized){last=now*1000;due=now+.08;Wake();return;}
  int fps=refresh.Target(art.PointToScreen(new Point(260,177)),now,opt.FrameCap);
  due=DisplayRate.Next(now,due,fps);
  elapsed+=Math.Max(0,now*1000-last);last=now*1000;
  if(spinning && elapsed>=4000){ToggleSpin();Wake();return;}
  int version=revision;
  busy=true;
  try{
   var custom=clips.Frame(candidate,elapsed);
   double cycle=elapsed/(custom==null?periods[motion]:clips.Duration);
   if(motion>=8 && motion<=10 && Crossed(cycle,.4))SoundFx.Play(pet,motion,true);
   if(custom!=null && motion==1 && (Crossed(cycle,.25)||Crossed(cycle,.75)))SoundFx.Play(pet,1,true);
   if(custom!=null && motion==2 && (Crossed(cycle,.42)||Crossed(cycle,.98)))SoundFx.Play(pet,2,true);
   lastSoundTime=cycle;
   if(custom!=null){if(art.Image!=custom)art.Image=custom;return;}
   if(!String.IsNullOrEmpty(candidate)){status.Text="Unavailable · Showing default";status.Visible=true;}
   // Cache only short loops, bounded to 16 MiB. Long clips stay time-driven.
   int count=(int)Math.Ceiling(periods[motion]*fps/1000.0);
   int slot=(int)((elapsed%periods[motion])*count/periods[motion]);
   if(cache!=null && cache.Length!=count){art.Image=null;ClearFrames();}
   if(!art.Capture && count<=16*1024*1024/(PreviewSize*PreviewSize*4) && motion!=1 && motion!=2){
    if(cache==null)cache=new Bitmap[count];
    if(cache[slot]!=null){art.Image=cache[slot];return;}
   }
   double phaseTime=cache==null?elapsed:(slot+.5)*periods[motion]/count;
   string cmd=String.Format(System.Globalization.CultureInfo.InvariantCulture,"{0:F2} 128 128 600 600 100 {1} 1 5 1 preview={2}={3}",phaseTime,Clips.Coats[(int)opt.Coat],Clips.Keys[motion],angle);
   await preview.Render(cmd);
   if(!stopped&&version==revision){
    if((preview.Motion&512)!=0)SoundFx.Play(pet,motion,true);
    if(cache!=null)art.Image=cache[slot]=(Bitmap)preview.Image.Clone();
    else if(art.Image!=preview.Image)art.Image=preview.Image;else art.Invalidate();}
  }catch(Exception){if(!stopped){stopped=true;status.Visible=true;status.Text="Reopen Settings to retry";}}
  finally{busy=false;Wake();}
 }
 void ShowPage(int index){
  page=index;
  for(int i=0;i<tabs.Length;i++){tabs[i].BackColor=i==index?amber:mist;tabs[i].ForeColor=ink;}
  right.SuspendLayout();
  while(right.Controls.Count>0)right.Controls[0].Dispose();
  right.AutoScrollPosition=Point.Empty;
  if(index==0){
   Slider("Size (%)",0,40,400,opt.Scale,v=>opt.Scale=v);
   Slider("Opacity (%)",84,15,100,opt.Opacity,v=>opt.Opacity=v);
   LabelAt(right,"Cursor",0,172,150,32,11,true);
   pointer=Pick(right,new[]{"Arrow","Gold dot","Hidden","System"},(int)opt.Pointer,175,174,210,i=>{opt.Pointer=(PointerStyle)i;Commit();});
   Check("Resize with Ctrl + wheel",220,opt.WheelResize,v=>opt.WheelResize=v);
   Check("Use web motion",265,opt.WebMotion,v=>{opt.WebMotion=v;BeginInvoke((Action)(()=>ShowPage(0)));});
   if(!opt.WebMotion){
    LabelAt(right,"Max speed (px/s)",0,315,270,32);
    Number(right,297,318,50,8000,opt.Speed,v=>{opt.Speed=v;Commit();});
    LabelAt(right,"Delay (ms)",0,360,270,32);
    Number(right,297,363,10,1500,opt.Lag,v=>{opt.Lag=v;Commit();});
   }
   LabelAt(right,"FPS limit (0 = auto)",0,404,270,32);
   var limit=Number(right,297,404,0,500,opt.FrameCap,v=>{opt.FrameCap=v;Commit();});
   limit.Leave+=(s,e)=>limit.Value=opt.FrameCap;
  }else if(index==1){
   LabelAt(right,"Mouse",0,0,320,38,14,true);
   Check("Paw on click",48,opt.Paws,v=>opt.Paws=v);
   Check("Roll on scroll",90,opt.Roll,v=>opt.Roll=v);
   Check("React to shaking",132,opt.Shake,v=>opt.Shake=v);
   Check("Show yarn ball",174,opt.YarnBall,v=>opt.YarnBall=v);
   LabelAt(right,"Rest",0,208,320,38,14,true);
   LabelAt(right,"Sit after (s)",0,250,280,30);
   LabelAt(right,"Lie down after (s, 0 = off)",0,290,280,30);
   var sleep=Number(right,297,291,0,7200,opt.Sleep,v=>{opt.Sleep=v;Commit();});
   Number(right,297,251,1,3600,opt.Sit,v=>{opt.Sit=v;Commit();sleep.Value=opt.Sleep;});
   sleep.Leave+=(s,e)=>sleep.Value=opt.Sleep;
  }else if(index==3){
   Check("Sound effects",0,opt.SoundEnabled,v=>opt.SoundEnabled=v);
   Slider("Volume (%)",50,0,100,opt.Volume,v=>opt.Volume=v);
   LabelAt(right,"Movement",0,136,320,34,13,true);
   Check("Walk",176,opt.WalkSound,v=>opt.WalkSound=v);
   Check("Run",217,opt.RunSound,v=>opt.RunSound=v);
   LabelAt(right,"Paws",0,266,320,34,13,true);
   Check("Left paw",303,opt.LeftSound,v=>opt.LeftSound=v);
   Check("Right paw",344,opt.RightSound,v=>opt.RightSound=v);
   Check("Both paws",385,opt.BothSound,v=>opt.BothSound=v);
  }else Library();
  right.ResumeLayout();
 }
 void Library(){
  int slot=Clips.Slot(opt,motion);
  LabelAt(right,QuickMenu.Pets[(int)opt.Coat]+"  /  "+Clips.Names[motion],0,0,380,40,15,true);
  var ids=Directory.Exists(Clips.Root)?Directory.GetFiles(Clips.Root,"*.pet").Select(f=>Path.GetFileName(f)).OrderBy(f=>f).ToList():new System.Collections.Generic.List<string>();
  ids.Insert(0,null);
  resource=Pick(right,ids.Select(f=>f==null?"Default":Path.GetFileNameWithoutExtension(f)).ToArray(),Math.Max(0,ids.IndexOf(candidate)),0,57,385,i=>{candidate=ids[i];Restart();});
  var state=LabelAt(right,"",0,97,385,32);
  Action update=()=>state.Text="Active  ·  "+(String.IsNullOrEmpty(opt.Slots[slot])?"Default":Path.GetFileNameWithoutExtension(opt.Slots[slot]));
  update();
  Btn(right,"Apply",0,143,182,()=>{
   if(candidate!=null && clips.Frame(candidate,elapsed)==null){state.Text="Unavailable";return;}
   opt.Slots[slot]=candidate;Commit();update();
  },true);
  Btn(right,"Reset",198,143,187,()=>{candidate=opt.Slots[slot]=null;Commit();SelectAction();});
  LabelAt(right,"Import",0,211,370,40,14,true);
  LabelAt(right,"PNGs play by filename. GIFs keep their timing.",0,253,390,36);
  LabelAt(right,"FPS",0,306,50,28);
  var fps=Number(right,52,306,1,60,16,v=>{});
  LabelAt(right,"Cols",142,306,38,28);
  var cols=Number(right,180,306,1,240,1,v=>{});
  LabelAt(right,"Rows",269,306,46,28);
  var rows=Number(right,314,306,1,240,1,v=>{});
  Btn(right,"PNG / GIF",0,363,182,()=>Import(false,1,1,(int)fps.Value));
  Btn(right,"Sprite sheet",198,363,187,()=>Import(true,(int)cols.Value,(int)rows.Value,(int)fps.Value));
 }
 void Import(bool sheet,int cols,int rows,int fps){
  using(var dialog=new OpenFileDialog{Filter=sheet?"PNG|*.png":"PNG / GIF|*.png;*.gif",Multiselect=!sheet}){
   if(dialog.ShowDialog(this)!=DialogResult.OK)return;
   try{candidate=Clips.Import(dialog.FileNames,cols,rows,fps);Restart();ShowPage(2);}
   catch(Exception ex){MessageBox.Show(this,ex.Message,"Import failed");}
  }
 }
}
