import createRenderer from '../../src/frame'
import drawGirl from '../../src/whaleGirl'
import {game} from './play'
const $=(id:string)=>document.getElementById(id)!
const mode=location.search.slice(1)||(/Android|iPhone|iPad|Mobile/i.test(navigator.userAgent)?'mobile':'desktop')
document.body.className=mode
const invoke=window.__TAURI__?.core.invoke
const action=(name:string)=>invoke?.('action',{name})
const store='catcursor.v1'
const prefs={coat:'black',Size:100,Opacity:100,'Sit after (s)':1,'Sleep after (s)':5,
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
let selected=0,yaw=0,start=0,preview=mode!=='mobile'
function save(){localStorage.setItem(store,JSON.stringify(prefs))}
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
 $('actions').querySelectorAll('canvas').forEach((c,i)=>poster(c,prefs.coat,i))
 if(mode==='menu')document.querySelector('b').textContent=names[coats.indexOf(prefs.coat)]
}
window.onstorage=e=>{
 if(e.key===store){Object.assign(prefs,JSON.parse(e.newValue||'{}'));if(mode!=='pet'){refresh();options()}}
}
let tab=0
const groups=[
 ['Size','Opacity','Use web motion','Max speed','Delay (ms)','FPS limit (0 = auto)'],
 ['Paws','Shake','Yarn ball','Sit after (s)','Sleep after (s)'],
 ['Sound','Volume','Walk','Run','Left','Right','Both']
]
function options(){
 choose('tabs',tab)
 $('options').replaceChildren()
 for(const key of groups[tab]){
  const row=document.createElement('label'),input=document.createElement('input')
  row.append(key)
  if(typeof prefs[key]==='boolean'){
   input.type='checkbox';input.checked=prefs[key]
   input.onchange=()=>{prefs[key]=input.checked;save()}
  }else{
   const slider=['Size','Opacity','Volume'].includes(key)
   input.type=slider?'range':'number'
   input.min=key==='Size'?'40':key==='Opacity'?'10':'0'
   input.max=key==='Size'?'300':slider?'100':key==='Max speed'?'9999':'1000'
   input.value=prefs[key]
   const value=document.createElement('strong')
   if(slider){value.textContent=input.value+'%';row.append(value)}
   input.oninput=()=>{
    if(!input.validity.valid||input.value==='')return
    prefs[key]=+input.value;value.textContent=input.value+'%';save()
   }
  }
  row.append(input);$('options').append(row)
 }
}
if(mode!=='pet'){
 coats.forEach((coat,i)=>poster(tile('pets',names[i],()=>{prefs.coat=coat;save();refresh()}),coat,0))
 if(mode!=='menu')labels.forEach((name,i)=>tile('actions',name,()=>{
   selected=i;preview=true;start=performance.now();choose('actions',i)
 }))
 choose('actions',0);refresh()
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
 ;['Appearance','Actions','Sound'].forEach((name,i)=>{
  const b=document.createElement('button');b.textContent=name
  b.onclick=()=>{tab=i;options()};$('tabs').append(b)
 });options()
 if(mode==='desktop'){
  stage.onpointerdown=e=>stage.setPointerCapture(e.pointerId)
  stage.onpointermove=e=>{if(stage.hasPointerCapture(e.pointerId))yaw+=e.movementX*Math.PI/160}
 }
 for(const id of ['pets','actions']){
  const el=$(id)
  el.onwheel=e=>{el.scrollLeft+=e.deltaY}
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
const render=renderer(stage)
const live=game(mode,stage,prefs,renderer,invoke,play,()=>{preview=false;choose('actions',-1)})
let last=-1,lastSound=''
async function tick(t:number){
 if(mode==='pet'||!preview)await live(t)
 else{
  const i=mode==='menu'?0:selected
  const elapsed=Math.max(0,t-start),clip=clips[i]
  const cycle=Math.floor(elapsed/1000/CatClips.clips[clip].duration)
  const key=i+':'+cycle+':'+start
  if(key!==lastSound&&[1,2,8,9,10].includes(i))play(labels[i])
  lastSound=key
  const limit=mode==='menu'?12:prefs['FPS limit (0 = auto)']
  if(!limit||last<0||t-last>=1000/limit-1){
   render([elapsed,128,128,500,500,100,prefs.coat,1,5,0,'preview='+clip+'='+yaw].join(' '))
   last=t
  }
 }
 requestAnimationFrame(tick)
}
requestAnimationFrame(tick)
