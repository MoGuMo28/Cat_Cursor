using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Diagnostics;
using System.Linq;

sealed class SettingsWindow:Form {
 readonly ToolTip hints=new ToolTip(); readonly Options opt;
 readonly Action<Options> save;
 readonly LiveRenderer preview=new LiveRenderer();
 readonly Clips clips=new Clips();
 readonly Timer tick=new Timer{Interval=33};
 readonly Stopwatch clock=Stopwatch.StartNew();
 readonly Color ink=Color.FromArgb(232,241,255),green=Color.FromArgb(86,224,226),mist=Color.FromArgb(19,31,51);
 readonly Panel left=new Panel(),right=new Panel();
 readonly PictureBox art=new PictureBox();
 readonly Button[] tabs=new Button[3];
 readonly Label status=new Label();
 ComboBox pet,motion,resource;
 Button pause;
 bool busy,paused,syncing;
 int page,angle;
 double elapsed,last;
 string candidate;
 Label LabelAt(Control p,string text,int x,int y,int w,int h,int size=10,bool bold=false){
  var l=new Label{Text=text,ForeColor=ink,TextAlign=ContentAlignment.MiddleLeft,Font=new Font(Font.FontFamily,size,bold?FontStyle.Bold:FontStyle.Regular),AutoEllipsis=true};
  l.SetBounds(x,y,w,h);p.Controls.Add(l);return l;
 }
 Button Btn(Control p,string text,int x,int y,int w,Action click,bool primary=false){
  var b=new Button{Text=text,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,ForeColor=primary?mist:green,BackColor=primary?green:Color.FromArgb(40,58,81)};
  if(text.Length==1){b.Font=new Font("Segoe MDL2 Assets",12);b.AccessibleName=x==131?"Play or pause":y==452?"Rotate":x==28?"Previous":"Next";hints.SetToolTip(b,b.AccessibleName);}b.FlatAppearance.BorderSize=0;b.SetBounds(x,y,w,36);b.Click+=(s,e)=>click();p.Controls.Add(b);return b;
 }
 ComboBox Pick(Control p,string[] items,int index,int x,int y,int w,Action<int> change){
  var c=new ComboBox{BackColor=Color.FromArgb(40,58,81),ForeColor=ink,DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat};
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
  var n=new NumericUpDown{BackColor=mist,ForeColor=ink,Minimum=min,Maximum=max,Value=value,BorderStyle=BorderStyle.FixedSingle};
  n.SetBounds(x,y,78,30);n.ValueChanged+=(s,e)=>{if(!syncing)change((int)n.Value);};p.Controls.Add(n);return n;
 }
 void Check(string text,int y,bool state,Action<bool> change){
  var box=new CheckBox{Checked=state,Text=text,ForeColor=ink,FlatStyle=FlatStyle.Standard};
  box.SetBounds(0,y,383,32);box.CheckedChanged+=(s,e)=>{change(box.Checked);Commit();};right.Controls.Add(box);
 }
 void Commit(){opt.Normalize();save(opt);}
 void Slider(string text,int y,int min,int max,int value,Action<int> change){
  LabelAt(right,text,0,y,260,28,11,true);
  var bar=new TrackBar{Minimum=min,Maximum=max,Value=value,TickStyle=TickStyle.None,AutoSize=false,BackColor=Color.FromArgb(13,23,39)};
  bar.SetBounds(0,y+36,388,34);right.Controls.Add(bar);
  var amount=Number(right,297,y,min,max,value,v=>bar.Value=v);
  bar.ValueChanged+=(s,e)=>{amount.Value=bar.Value;change(bar.Value);if(!syncing)Commit();};
  if(min==40){sizeBar=bar;sizeNumber=amount;}
 }
 TrackBar sizeBar;
 NumericUpDown sizeNumber;
 ComboBox pointer;
 public void Sync(){
  syncing=true;
  if(pet.SelectedIndex!=(int)opt.Coat){pet.SelectedIndex=(int)opt.Coat;SelectAction();}
  if(page==0 && sizeBar!=null){sizeBar.Value=opt.Scale;sizeNumber.Value=opt.Scale;pointer.SelectedIndex=(int)opt.Pointer;}
  if(page==1 && !right.ContainsFocus)ShowPage(1);
  syncing=false;
 }
 public SettingsWindow(Options o,Action<Options> apply){
  opt=o;save=apply;Text="Cat Cursor   /   Settings";Font=new Font("Segoe UI",10);
  FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
  ClientSize=new Size(820,560);BackColor=Color.FromArgb(13,23,39);
  left.SetBounds(0,0,360,560);left.BackColor=mist;Controls.Add(left);
  LabelAt(left,"Preview",28,20,185,44,17,true);
  pet=Pick(left,QuickMenu.Pets,(int)o.Coat,221,29,110,i=>{opt.Coat=(Pet)i;Commit();SelectAction();});
  art.SetBounds(28,75,304,260);art.SizeMode=PictureBoxSizeMode.Zoom;left.Controls.Add(art);
  motion=Pick(left,Clips.Names,2,28,354,304,i=>SelectAction());
  Btn(left,"",28,402,92,()=>Cycle(-1));
  pause=Btn(left,"",131,402,98,()=>{paused=!paused;pause.Text=paused?"":"";},true);
  Btn(left,"",240,402,92,()=>Cycle(1));
  Btn(left,"",28,452,92,()=>{angle=(angle+1)%8;paused=false;pause.Text="";});
  Btn(left,"Try on desktop",131,452,201,()=>{if(Trial!=null)Trial(motion.SelectedIndex,candidate);});
  status.SetBounds(28,500,305,40);status.ForeColor=green;status.AutoEllipsis=true;left.Controls.Add(status);
  string[] names={"Appearance","Actions","Library"};
  for(int i=0;i<3;i++){int n=i;tabs[i]=Btn(this,names[i],391+134*i,29,124,()=>ShowPage(n));}
  right.SetBounds(392,90,404,452);right.AutoScroll=true;Controls.Add(right);
  SelectAction();ShowPage(0);
  tick.Tick+=(s,e)=>Preview();tick.Start();
  FormClosed+=(s,e)=>{tick.Dispose();hints.Dispose();art.Image=null;clips.Dispose();preview.Dispose();};
 }
 public Action<int,string> Trial;
 void Cycle(int step){motion.SelectedIndex=(motion.SelectedIndex+step+16)%16;SelectAction();}
 void SelectAction(){
  candidate=opt.Slots[Clips.Slot(opt,motion.SelectedIndex)];Restart();
  if(page==2)ShowPage(2);
 }
 void Restart(){
  art.Image=null;clips.Dispose();elapsed=0;paused=false;pause.Text="";last=clock.Elapsed.TotalMilliseconds;
  status.Text=String.IsNullOrEmpty(candidate)?"Default  ·  "+Clips.Names[motion.SelectedIndex]:Path.GetFileNameWithoutExtension(candidate);
 }
 async void Preview(){
  double now=clock.Elapsed.TotalMilliseconds,dt=now-last;last=now;
  if(paused||WindowState==FormWindowState.Minimized)return;
  elapsed+=dt;
  if(busy)return;
  busy=true;
  try{
   var custom=clips.Frame(candidate,elapsed);
   if(custom!=null){art.Image=custom;return;}
   if(!String.IsNullOrEmpty(candidate))status.Text="Unavailable · Showing default";
   string cmd=String.Format(System.Globalization.CultureInfo.InvariantCulture,"{0:F2} 128 128 600 600 100 {1} 1 5 1 preview={2}={3}",elapsed,Clips.Coats[(int)opt.Coat],Clips.Keys[motion.SelectedIndex],angle*Math.PI/4);
   await preview.Render(cmd);
   if(!IsDisposed){art.Image=preview.Image;art.Invalidate();}
  }catch(Exception){if(!IsDisposed){tick.Stop();status.Text="Reopen Settings to retry";}}
  finally{busy=false;}
 }
 void ShowPage(int index){
  page=index;
  for(int i=0;i<3;i++){tabs[i].BackColor=i==index?green:mist;tabs[i].ForeColor=i==index?mist:green;}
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
  }else if(index==1){
   LabelAt(right,"Mouse",0,0,320,38,14,true);
   Check("Paw on click",48,opt.Paws,v=>opt.Paws=v);
   Check("Roll on scroll",90,opt.Roll,v=>opt.Roll=v);
   Check("React to shaking",132,opt.Shake,v=>opt.Shake=v);
   Check("Show yarn ball",174,opt.YarnBall,v=>opt.YarnBall=v);
   LabelAt(right,"Rest",0,235,320,38,14,true);
   LabelAt(right,"Sit after (s)",0,288,280,30);
   LabelAt(right,"Lie down after (s, 0 = off)",0,337,280,30);
   var sleep=Number(right,297,338,0,7200,opt.Sleep,v=>{opt.Sleep=v;Commit();});
   Number(right,297,289,1,3600,opt.Sit,v=>{opt.Sit=v;Commit();sleep.Value=opt.Sleep;});
   sleep.Leave+=(s,e)=>sleep.Value=opt.Sleep;
  }else Library();
  right.ResumeLayout();
 }
 void Library(){
  int slot=Clips.Slot(opt,motion.SelectedIndex);
  LabelAt(right,QuickMenu.Pets[(int)opt.Coat]+"  /  "+motion.Text,0,0,380,40,15,true);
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
