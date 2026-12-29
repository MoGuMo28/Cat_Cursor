import {gallery,windowKeys,styleOption} from '../macos/gallery'
import {yarn} from './yarn'
import {library,replace} from './library'
import createRenderer from '../../src/frame'
import drawGirl from '../../src/whaleGirl'
import {game,restFrameLimit} from './play'
const $=(id:string)=>document.getElementById(id)!
const mode=location.search.slice(1)||(/Android|iPhone|iPad|Mobile/i.test(navigator.userAgent)?'mobile':'desktop')
document.body.className=mode
const macSettings=mode==='desktop'&&window.catMacPreview
let updateGallery:undefined|(()=>void)
if(macSettings)windowKeys()
const invoke=window.__TAURI__?.core.invoke
const action=(name:string)=>invoke?.('action',{name})
const windows=/Windows/i.test(navigator.userAgent)
const store='catcursor.v1'
const prefs={Cursor:'System',coat:'black',Size:100,Opacity:100,'Sit after (s)':1,'Sleep after (s)':5,
  Shake:true,Paws:true,'Yarn ball':true,'Use web motion':false,'Max speed':1050,'Delay (ms)':115,
  'FPS limit (0 = auto)':0,Sound:true,Volume:35,Walk:true,Run:true,Left:true,Right:true,Both:true}
Object.assign(prefs,JSON.parse(localStorage.getItem(store)||'{}'))
const coats=['black','orange','dog','pug','dachshund','hamster','rabbit','whaleGirl']
const names=['Black cat','Ginger cat','Dog','Pug','Dachshund','Hamster','Rabbit','Whale Girl']
const clips=CatClips.names
const labels='Idle Walk Run Sit Spin Rest Sleep Wake Left Right Both Dizzy Purr Drag Call Roll'.split(' ')
const stage=$('stage') as HTMLCanvasElement
const renderer=(c:HTMLCanvasElement)=>createRenderer(c,drawGirl)
const sound=()=>{
 let audio:AudioContext
 return (key:string)=>{
  if(!prefs.Sound||!prefs[key]||!prefs.Volume)return
  audio??=new AudioContext()
  if(audio.state==='suspended')audio.resume()
  const osc=audio.createOscillator(),gain=audio.createGain(),t=audio.currentTime
  const walk=key==='Walk'||key==='Run'
  osc.frequency.setValueAtTime(walk?190:340,t)
  osc.frequency.exponentialRampToValueAtTime(walk?380:85,t+.043)
  osc.frequency.exponentialRampToValueAtTime(95,t+.088)
  gain.gain.setValueAtTime(0,t)
  gain.gain.linearRampToValueAtTime(prefs.Volume*(walk?.001:.002),t+.006)
  gain.gain.exponentialRampToValueAtTime(.0001,t+.095)
  osc.connect(gain).connect(audio.destination);osc.start();osc.stop(t+.1)
 }
}
const play=sound()
let selected=macSettings?2:0,yaw=0,start=0,preview=mode!=='mobile'
function save(){if(mode==='desktop'||mode==='menu')action(prefs['Yarn ball']?'ball-on':'ball-off');localStorage.setItem(store,JSON.stringify(prefs))}
function choose(group:string,i:number){
 Array.from($(group).children).forEach((b,k)=>b.classList.toggle('active',i===k))
}
function tile(group:string,name:string,click:()=>void){
 const b=document.createElement('button')
 b.title=name;b.onclick=click;b.setAttribute('aria-label',name)
 const c=document.createElement('canvas');c.width=c.height=160;b.append(c)
 if(group==='actions')b.append(name)
 $(group).append(b)
 return c
}
function poster(c,coat,i){
 renderer(c)('300 128 128 500 500 100 '+coat+' 1 5 0 preview='+clips[i]+'=0')
}
function refresh(){
 choose('pets',coats.indexOf(prefs.coat))
 $('yarn').classList.toggle('active',prefs['Yarn ball'])
 if(updateGallery)updateGallery()
 else $('actions').querySelectorAll('canvas').forEach((c,i)=>poster(c,prefs.coat,i))
 if(tab===2)options()
 if(mode==='menu')document.querySelector('b').textContent=names[coats.indexOf(prefs.coat)]
}
window.onstorage=e=>{
 if(e.key===store){Object.assign(prefs,JSON.parse(e.newValue||'{}'));if(!['pet','yarn','float'].includes(mode)){refresh();options()}}
}
let tab=0
const groups=[
 ['Size','Opacity','Cursor','Use web motion','Max speed','Delay (ms)','FPS limit (0 = auto)'],
 ['Paws','Shake','Yarn ball','Sit after (s)','Sleep after (s)'],
 [],['Sound','Volume','Walk','Run','Left','Right','Both']
]
function options(){
 choose('tabs',tab)
 if(tab===2)return library($('options'),prefs.coat,selected,names[coats.indexOf(prefs.coat)]+' / '+labels[selected])
 $('options').replaceChildren()
 if(tab===1&&/Android/i.test(navigator.userAgent)&&invoke){
  const note=document.createElement('p')
  for(const title of ['Start overlay','Stop overlay']){
   const b=document.createElement('button');b.textContent=title
   b.onclick=async()=>{
    try{await invoke('overlay',{coat:title==='Start overlay'?prefs.coat:''});note.textContent='Done'}
    catch(e){note.textContent=String(e)}
   }
   $('options').append(b)
  }
  $('options').append(note)
 }
 for(const key of groups[tab]){
  const row=document.createElement('label'),input=document.createElement('input')
  row.append(key)
  if(key==='Cursor'){
   if(mode==='mobile')continue
   const select=document.createElement('select')
   for(const style of ['Black Dot','Cat Paw','System','Hidden']){
    const option=new Option(style,style);option.disabled=!windows&&style!=='System';select.add(option)
   }
   select.value=windows?prefs.Cursor:'System'
   select.onchange=async()=>{
    try{await invoke?.('cursor',{style:select.value});prefs.Cursor=select.value}
    catch{prefs.Cursor=select.value='System'}
    save()
   }
   row.append(select);$('options').append(row);continue
  }
  if(typeof prefs[key]==='boolean'){
   input.type='checkbox';input.checked=prefs[key]
   input.onchange=()=>{prefs[key]=input.checked;save()}
  }else{
   const slider=['Size','Opacity','Volume'].includes(key)
   input.type=slider?'range':'number'
   input.min=key==='Size'?'40':key==='Opacity'?'10':'0'
   input.max=key==='Size'?'300':slider?'100':key==='Max speed'?'9999':'1000'
   if(macSettings&&key==='Size')input.max='400'
   input.value=prefs[key]
   const value=document.createElement('strong')
   if(slider){value.textContent=input.value+'%';row.append(value)}
   input.oninput=()=>{
    if(!input.validity.valid||input.value==='')return
    prefs[key]=+input.value;value.textContent=input.value+'%';save()
   }
  }
  row.append(input);$('options').append(row)
  if(macSettings)styleOption(row,key,input)
 }
}
if(mode==='yarn'){yarn(stage,invoke)}else if(mode==='float'){
 document.body.className='pet'
 prefs.coat=coats.includes(location.hash.slice(1))?location.hash.slice(1):'black'
 window.pose=(name:string)=>{selected=Math.max(0,clips.indexOf(name));start=performance.now()}
 prefs.Sound=false
}else if(mode!=='pet'){
 coats.forEach((coat,i)=>poster(tile('pets',names[i],()=>{prefs.coat=coat;save();refresh()}),coat,0))
 if(mode!=='menu')labels.forEach((name,i)=>tile('actions',name,()=>{
   selected=i;preview=true;start=performance.now();choose('actions',i);if(tab===2)options()
 }))
 if(macSettings)updateGallery=gallery(()=>coats.indexOf(prefs.coat))
 choose('actions',selected);refresh()
 for(const name of ['min','hide','show','quit'])$(name).onclick=()=>action(name)
 $('yarn').onclick=()=>{prefs['Yarn ball']=!prefs['Yarn ball'];save();refresh()}
 document.querySelector('header').onpointerdown=e=>{
  if(!e.target.closest('button')&&mode!=='mobile')action('drag')
 }
 const aside=document.querySelector('aside')
 $('prefs').onclick=()=>{
  aside.hidden=!aside.hidden;$('prefs').classList.toggle('active',!aside.hidden)
  if(mode!=='mobile')action(aside.hidden?'narrow':'wide')
 }
 ;['Appearance','Actions','Library','Sound'].forEach((name,i)=>{
  const b=document.createElement('button');b.textContent=name
  b.onclick=()=>{tab=i;options()};$('tabs').append(b)
 });options()
 if(mode==='desktop'){
  stage.onpointerdown=e=>stage.setPointerCapture(e.pointerId)
  stage.onpointermove=e=>{if(stage.hasPointerCapture(e.pointerId))yaw+=e.movementX*Math.PI/160}
 }
 for(const id of ['pets','actions']){
  const el=$(id)
  el.onwheel=e=>{if(Math.abs(e.deltaY)>Math.abs(e.deltaX)){e.preventDefault();el.scrollLeft+=e.deltaY}}
  let down=false,x=0,moved=false
  el.onpointerdown=e=>{if(e.pointerType==='mouse'){down=true;x=e.clientX}moved=false}
  el.onpointermove=e=>{
   if(!down||!e.buttons||el.scrollWidth<=el.clientWidth)return
   if(moved||Math.abs(e.clientX-x)>4){el.setPointerCapture(e.pointerId);moved=true;el.scrollLeft+=x-e.clientX;x=e.clientX}
  }
  window.addEventListener('pointerup',()=>down=false)
  el.addEventListener('click',e=>{if(moved)e.stopPropagation()},true)
 }
}
if(mode==='desktop'){
 if(windows&&invoke&&prefs.Cursor!=='System')invoke('cursor',{style:prefs.Cursor}).catch(()=>{prefs.Cursor='System';save();options()})
 localStorage.removeItem('cat.ball')
 action(prefs['Yarn ball']?'ball-on':'ball-off')
}
if(mode!=='yarn'){
const render=renderer(stage)
const live=game(mode,stage,prefs,renderer,invoke,play,()=>{preview=false;choose('actions',-1)})
let last=-1,lastSound=''
async function tick(t:number){
 if((mode==='desktop'||mode==='menu')&&document.hidden){
  setTimeout(()=>requestAnimationFrame(tick),350);return
 }
 if(mode==='pet'||!preview)await live(t)
 else{
  const i=mode==='menu'?0:selected
  const elapsed=Math.max(0,t-start),clip=clips[i]
  const cycle=Math.floor(elapsed/1000/CatClips.clips[clip].duration)
  const key=i+':'+cycle+':'+start
  if(key!==lastSound&&[1,2,8,9,10].includes(i))play(labels[i])
  lastSound=key
  const cap=prefs['FPS limit (0 = auto)']
  const limit=mode==='menu'?10:mode==='float'?30:
   !document.hasFocus()&&mode==='desktop'?restFrameLimit(clip,cap):cap
  if(!limit||last<0||t-last>=1000/limit-1){
   render([elapsed,128,128,500,500,100,prefs.coat,1,5,0,'preview='+clip+'='+yaw].join(' '))
   replace(stage,prefs.coat,i,elapsed)
   last=t
  }
 }
 requestAnimationFrame(tick)
}
requestAnimationFrame(tick)

}
