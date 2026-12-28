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
 readonly Color ink=Color.FromArgb(29,27,24),green=Color.FromArgb(65,65,65),mist=Color.FromArgb(246,246,243);
 readonly Panel left=new Panel(),right=new Panel();
 readonly PictureBox art=new PictureBox();
 readonly Button[] tabs=new Button[3];
 readonly Label status=new Label();
 ComboBox resource;
 int pet,motion=2;
 static readonly Bitmap portraits=new Bitmap(typeof(SettingsWindow).Assembly.GetManifestResourceStream("pets.png"));
 static readonly Bitmap actions=new Bitmap(typeof(SettingsWindow).Assembly.GetManifestResourceStream("actions.png"));
 readonly Button[] tiles=new Button[23];
 readonly Color amber=Color.FromArgb(233,181,58);
 void Gallery(bool animals){
  for(int i=0;i<(animals?7:16);i++){
   int k=i;
   string title=animals?QuickMenu.Pets[i]:Clips.Names[i];
   var b=new Button{AccessibleName=title,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,BackColor=mist};
   tiles[animals?i:i+7]=b;
   b.FlatAppearance.BorderSize=0;
   b.FlatAppearance.MouseOverBackColor=mist;
   b.SetBounds(animals?24+i*74:23+i%8*65,animals?54:441+i/8*84,animals?69:62,animals?72:80);
   hints.SetToolTip(b,title);
   b.Paint+=(sender,e)=>{
    var g=e.Graphics;g.Clear(mist);
    bool active=k==(animals?pet:motion);
    g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    using(var path=new System.Drawing.Drawing2D.GraphicsPath()){
     int x=b.Width-26,y=b.Height-26;
     path.AddArc(2,2,24,24,180,90);path.AddArc(x,2,24,24,270,90);
     path.AddArc(x,y,24,24,0,90);path.AddArc(2,y,24,24,90,90);path.CloseFigure();
     g.FillPath(active?Brushes.Cornsilk:Brushes.White,path);
     if(active||b.ClientRectangle.Contains(b.PointToClient(Cursor.Position))||b.Focused)
      using(var pen=new Pen(amber,2))g.DrawPath(pen,path);
    }
    if(animals)g.DrawImage(portraits,new Rectangle(7,7,56,56),128*k,0,128,128,GraphicsUnit.Pixel);
    else{
     g.DrawImage(actions,new Rectangle(4,2,54,54),96*k,96*pet,96,96,GraphicsUnit.Pixel);
     string caption=new[]{"Idle","Walk","Run","Sit","Spin","Rest","Sleep","Wake","Left","Right","Both","Dizzy","Purr","Drag","Call","Roll"}[k];
     TextRenderer.DrawText(g,caption,SystemFonts.MessageBoxFont,new Rectangle(0,53,b.Width,20),ink,TextFormatFlags.HorizontalCenter);
    }
   };
   b.Click+=(sender,e)=>{
    if(animals){pet=k;opt.Coat=(Pet)k;Commit();}
    else motion=k;
    SelectAction();
   };
   left.Controls.Add(b);
  }
 }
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
  var b=new Button{Text=text,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,ForeColor=ink,BackColor=primary?amber:Color.FromArgb(255,255,255)};
  if(text.Length==1){b.Font=new Font("Segoe MDL2 Assets",12);b.AccessibleName=x==145?"Play or pause":x==201?"Rotate":x==56?"Previous":"Next";hints.SetToolTip(b,b.AccessibleName);}b.FlatAppearance.BorderColor=Color.Gainsboro;b.FlatAppearance.BorderSize=p==right?1:0;b.SetBounds(x,y,w,36);b.Click+=(s,e)=>click();p.Controls.Add(b);return b;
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
   var key=new Button{FlatStyle=FlatStyle.Flat,BackColor=mist,ForeColor=ink,Text=step<0?"−":"+",Cursor=Cursors.Hand};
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
  if(pet!=(int)opt.Coat){pet=(int)opt.Coat;SelectAction();}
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
  var b=new Button{Text=icon,AccessibleName=name,Cursor=Cursors.Hand,BackColor=mist,ForeColor=ink,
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
  sidebar=WindowKey(420,"Toggle sidebar","\uE700",()=>Sidebar(!expanded));
  sidebar.Text="";
  sidebar.Paint+=(s,e)=>{
   using(var pen=new Pen(ink,1.5f)){
    e.Graphics.DrawRectangle(pen,8,8,18,14);
    e.Graphics.DrawLine(pen,20,8,20,22);
   }
  };
  WindowKey(462,"Minimize","\uE921",()=>WindowState=FormWindowState.Minimized);
  WindowKey(504,"Close","\uE8BB",Close);
  KeyPreview=true;KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape){if(expanded)Sidebar(false);else Close();}};
  Gallery(true);
  art.SetBounds(148,127,264,230);art.SizeMode=PictureBoxSizeMode.Zoom;left.Controls.Add(art);
  Btn(left,"",56,221,44,()=>Cycle(-1));
  pause=Btn(left,"",145,354,48,()=>{paused=!paused;pause.Text=paused?"":"";},true);
  Btn(left,"",460,221,44,()=>Cycle(1));
  Btn(left,"",201,354,48,()=>{angle=(angle+1)%8;paused=false;pause.Text="";});
  Btn(left,"Try on desktop",257,354,158,()=>{if(Trial!=null)Trial(motion,candidate);});
  LabelAt(left,"Animations",25,397,190,40,16,true);
  status.SetBounds(219,404,314,30);status.TextAlign=ContentAlignment.MiddleRight;status.ForeColor=green;status.AutoEllipsis=true;left.Controls.Add(status);
  Gallery(false);
  string[] names={"Appearance","Actions","Library"};
  for(int i=0;i<3;i++){int n=i;tabs[i]=Btn(this,names[i],583+134*i,36,124,()=>ShowPage(n));}
  right.SetBounds(586,114,404,452);right.AutoScroll=true;Controls.Add(right);
  SelectAction();ShowPage(0);Sidebar(false);
  tick.Tick+=(s,e)=>Preview();tick.Start();
  FormClosed+=(s,e)=>{tick.Dispose();hints.Dispose();art.Image=null;clips.Dispose();preview.Dispose();};
 }
 public Action<int,string> Trial;
 void Cycle(int step){motion=(motion+step+16)%16;SelectAction();}
 void SelectAction(){
  foreach(var tile in tiles)tile.Invalidate();
  candidate=opt.Slots[Clips.Slot(opt,motion)];Restart();
  if(page==2)ShowPage(2);
 }
 void Restart(){
  art.Image=null;clips.Dispose();elapsed=0;paused=false;pause.Text="";last=clock.Elapsed.TotalMilliseconds;
  status.Text=String.IsNullOrEmpty(candidate)?QuickMenu.Pets[pet]+"  /  "+Clips.Names[motion]:Path.GetFileNameWithoutExtension(candidate);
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
   string cmd=String.Format(System.Globalization.CultureInfo.InvariantCulture,"{0:F2} 128 128 600 600 100 {1} 1 5 1 preview={2}={3}",elapsed,Clips.Coats[(int)opt.Coat],Clips.Keys[motion],angle*Math.PI/4);
   await preview.Render(cmd);
   if(!IsDisposed){art.Image=preview.Image;art.Invalidate();}
  }catch(Exception){if(!IsDisposed){tick.Stop();status.Text="Reopen Settings to retry";}}
  finally{busy=false;}
 }
 void ShowPage(int index){
  page=index;
  for(int i=0;i<3;i++){tabs[i].BackColor=i==index?amber:mist;tabs[i].ForeColor=ink;}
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
